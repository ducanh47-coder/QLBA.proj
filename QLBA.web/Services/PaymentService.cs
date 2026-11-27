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
}
