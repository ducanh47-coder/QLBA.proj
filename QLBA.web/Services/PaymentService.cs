using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;

namespace QLBA.web.Services;

public sealed class PaymentService
{
    private readonly ApplicationDbContext _context;

    public PaymentService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ThanhToanTienAn> CreateMonthlyPaymentAsync(
        int personId,
        int year,
        int month,
        DateOnly paymentDate,
        decimal amountPaid,
        string? note,
        CancellationToken cancellationToken = default)
    {
        if (month is < 1 or > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(month));
        }

        var person = await _context.QuanNhans
            .Include(x => x.TieuChuanAn)
            .SingleOrDefaultAsync(x => x.Id == personId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy quân nhân.");

        if (!person.DangDongTien)
        {
            throw new InvalidOperationException("Quân nhân không thuộc đối tượng đóng tiền ăn.");
        }

        var exists = await _context.ThanhToanTienAns.AnyAsync(
            x => x.QuanNhanId == personId && x.Nam == year && x.Thang == month,
            cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException("Tháng này đã được ghi nhận thanh toán.");
        }

        var daysInMonth = DateTime.DaysInMonth(year, month);
        var dailyAmount = person.TieuChuanAn?.MucDongCoBanNgay ?? 72_000m;
        var requiredAmount = daysInMonth * dailyAmount;

        if (amountPaid != requiredAmount)
        {
            throw new InvalidOperationException(
                $"Số tiền phải đóng là {requiredAmount:N0} VNĐ.");
        }

        var payment = new ThanhToanTienAn
        {
            QuanNhanId = personId,
            Nam = year,
            Thang = month,
            SoNgayTinhPhi = daysInMonth,
            MucDongNgay = dailyAmount,
            SoTienPhaiDong = requiredAmount,
            SoTienDaDong = amountPaid,
            NgayDong = paymentDate,
            GhiChu = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
        };

        _context.ThanhToanTienAns.Add(payment);
        await _context.SaveChangesAsync(cancellationToken);
        return payment;
    }

    public async Task<int> EnsureMonthlyPaymentsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var attendanceMonth = await _context.KyChamComs
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Nam == year && x.Thang == month,
                cancellationToken)
            ?? throw new InvalidOperationException("Chưa khởi tạo kỳ chấm cơm của tháng.");
        var existingPersonIds = await _context.ThanhToanTienAns
            .Where(x => x.Nam == year && x.Thang == month)
            .Select(x => x.QuanNhanId)
            .ToListAsync(cancellationToken);
        var people = await _context.QuanNhans
            .AsNoTracking()
            .Include(x => x.TieuChuanAn)
            .Where(x => x.DangDongTien
                && !existingPersonIds.Contains(x.Id)
                && x.IsActive)
            .ToListAsync(cancellationToken);
        var dayCount = DateTime.DaysInMonth(year, month);

        foreach (var person in people)
        {
            var dailyAmount = person.TieuChuanAn?.MucDongCoBanNgay
                ?? attendanceMonth.MucDongCoBanNgay;
            var requiredAmount = dayCount * dailyAmount;
            _context.ThanhToanTienAns.Add(new ThanhToanTienAn
            {
                QuanNhanId = person.Id,
                Nam = year,
                Thang = month,
                SoNgayTinhPhi = dayCount,
                MucDongNgay = dailyAmount,
                SoTienPhaiDong = requiredAmount,
                SoTienDaDong = requiredAmount,
                NgayDong = attendanceMonth.TuNgay,
                GhiChu = "Tự động bổ sung khoản đóng đầu tháng"
            });
        }

        await _context.SaveChangesAsync(cancellationToken);
        return people.Count;
    }

    public async Task<RefundResult> CalculateRefundAsync(
        int personId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var person = await _context.QuanNhans
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == personId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy quân nhân.");

        if (!person.DangDongTien)
        {
            throw new InvalidOperationException("Quân nhân không thuộc đối tượng đóng tiền ăn.");
        }

        var attendanceMonth = await _context.KyChamComs
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Nam == year && x.Thang == month, cancellationToken)
            ?? throw new InvalidOperationException("Chưa khởi tạo kỳ chấm cơm của tháng.");

        var rows = await _context.ChamComs
            .AsNoTracking()
            .Where(x => x.KyChamComId == attendanceMonth.Id && x.QuanNhanId == personId)
            .ToListAsync(cancellationToken);

        var dailyStatuses = rows
            .GroupBy(x => x.Ngay)
            .OrderBy(x => x.Key)
            .Select(group => new DailyMealStatus(
                group.Key,
                Breakfast: group.Any(x => x.Buoi == BuoiAn.Sang && x.CoAn),
                Lunch: group.Any(x => x.Buoi == BuoiAn.Trua && x.CoAn),
                Dinner: group.Any(x => x.Buoi == BuoiAn.Chieu && x.CoAn),
                EntitledDailyAmount: group.Sum(x => x.TienAnApDung)))
            .ToList();

        return RefundCalculator.Calculate(
            dailyStatuses,
            attendanceMonth.MucDongCoBanNgay);
    }

    public async Task<ThanhToanTienAn> SettleAsync(
        int paymentId,
        DateOnly settledDate,
        string settledByUserId,
        CancellationToken cancellationToken = default)
    {
        var payment = await _context.ThanhToanTienAns
            .Include(x => x.QuanNhan)
            .SingleOrDefaultAsync(x => x.Id == paymentId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy khoản thanh toán.");

        if (payment.DaKetSo)
        {
            throw new InvalidOperationException("Khoản thanh toán đã được kết sổ.");
        }

        var monthEnd = new DateOnly(payment.Nam, payment.Thang, 1)
            .AddMonths(1)
            .AddDays(-1);
        var leftList = payment.QuanNhan is not null
            && (!payment.QuanNhan.IsActive
                || payment.QuanNhan.NgayRaDonVi.HasValue
                    && payment.QuanNhan.NgayRaDonVi.Value <= settledDate);
        if (settledDate <= monthEnd && !leftList)
        {
            throw new InvalidOperationException(
                "Chỉ được kết sổ sau ngày cuối tháng hoặc khi quân nhân đã rời danh sách.");
        }

        var refund = await CalculateRefundAsync(
            payment.QuanNhanId,
            payment.Nam,
            payment.Thang,
            cancellationToken);
        payment.DaKetSo = true;
        payment.NgayKetSo = settledDate;
        payment.SoTienHoan = refund.TotalAmount;
        payment.NguoiKetSoId = settledByUserId;
        await _context.SaveChangesAsync(cancellationToken);
        return payment;
    }
}
