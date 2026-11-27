using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;

namespace QLBA.web.Services;

public sealed record ReporterSnapshot(
    string HoTen,
    string CapBac,
    string ChucVu,
    string DonVi);

public sealed record QuickMarkMealRequest(
    int KyChamComId,
    int QuanNhanId,
    DateOnly FromDate,
    DateOnly ToDate,
    bool Breakfast,
    bool Lunch,
    bool Dinner,
    bool CoAn,
    string? Reason,
    ReporterSnapshot Reporter);

public sealed class MealAttendanceService
{
    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public MealAttendanceService(ApplicationDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public async Task<KyChamCom> InitializeMonthAsync(
        int year,
        int month,
        string createdByUserId,
        int? scopedDonViId = null,
        CancellationToken cancellationToken = default)
    {
        ValidateMonth(year, month);

        var existing = await _context.KyChamComs
            .SingleOrDefaultAsync(x => x.Nam == year && x.Thang == month, cancellationToken);

        if (existing is not null)
        {
            return existing;
        }

        var firstDate = new DateOnly(year, month, 1);
        var lastDate = firstDate.AddMonths(1).AddDays(-1);
        var baseContribution = await _context.TieuChuanAns
            .Where(x => x.IsActive)
            .Select(x => (decimal?)x.MucDongCoBanNgay)
            .FirstOrDefaultAsync(cancellationToken) ?? 72_000m;

        var monthEntity = new KyChamCom
        {
            Nam = year,
            Thang = month,
            TuNgay = firstDate,
            DenNgay = lastDate,
            MucDongCoBanNgay = baseContribution,
            TrangThai = TrangThaiKyChamCom.DangMo
        };

        _context.KyChamComs.Add(monthEntity);

        var personnelQuery = _context.QuanNhans
            .AsNoTracking()
            .Include(x => x.TieuChuanAn)
            .Where(x => x.IsActive && x.TieuChuanAn != null && x.TieuChuanAn.IsActive);

        if (scopedDonViId.HasValue)
        {
            personnelQuery = personnelQuery.Where(x => x.DonViId == scopedDonViId.Value);
        }

        var personnel = await personnelQuery.ToListAsync(cancellationToken);
        var holidays = await _context.NgayLes
            .AsNoTracking()
            .Where(x => x.IsActive && x.Ngay >= firstDate && x.Ngay <= lastDate)
            .ToDictionaryAsync(x => x.Ngay, x => x.MucTienNgay, cancellationToken);

        var attendanceRows = new List<ChamCom>();

        foreach (var person in personnel)
        {
            var startDate = Max(firstDate, person.NgayVaoDonVi ?? firstDate);
            var endDate = Min(lastDate, person.NgayRaDonVi ?? lastDate);

            for (var date = startDate; date <= endDate; date = date.AddDays(1))
            {
                var dailyAmount = holidays.GetValueOrDefault(date, person.TieuChuanAn!.MucTienNgay);
                var amounts = MealAmountCalculator.Calculate(dailyAmount);

                foreach (var meal in amounts)
                {
                    attendanceRows.Add(new ChamCom
                    {
                        KyChamCom = monthEntity,
                        QuanNhanId = person.Id,
                        Ngay = date,
                        Buoi = meal.Key,
                        CoAn = true,
                        TienAnApDung = meal.Value
                    });
                }
            }
        }

        _context.ChamComs.AddRange(attendanceRows);
        await _context.SaveChangesAsync(cancellationToken);

        return monthEntity;
    }

    public async Task<int> QuickMarkAsync(
        QuickMarkMealRequest request,
        int? scopedDonViId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.ToDate < request.FromDate)
        {
            throw new ArgumentException("Ngày kết thúc phải sau hoặc bằng ngày bắt đầu.");
        }

        if (!request.Breakfast && !request.Lunch && !request.Dinner)
        {
            throw new ArgumentException("Phải chọn ít nhất một bữa ăn.");
        }

        if (!request.CoAn && string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new ArgumentException("Cắt cơm phải có lý do.");
        }

        ValidateReporter(request.Reporter);

        var month = await _context.KyChamComs
            .SingleOrDefaultAsync(x => x.Id == request.KyChamComId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy kỳ chấm cơm.");

        if (month.TrangThai == TrangThaiKyChamCom.DaKhoa)
        {
            throw new InvalidOperationException("Kỳ chấm cơm đã khóa.");
        }

        if (request.FromDate < month.TuNgay || request.ToDate > month.DenNgay)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                "Khoảng ngày nằm ngoài kỳ chấm cơm.");
        }

        var person = await _context.QuanNhans
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == request.QuanNhanId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy quân nhân.");

        if (scopedDonViId.HasValue && person.DonViId != scopedDonViId.Value)
        {
            throw new UnauthorizedAccessException("Không được sửa dữ liệu của đơn vị khác.");
        }

        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var localHour = _timeProvider.GetLocalNow().Hour;

        if (request.Breakfast
            && localHour < 12
            && request.FromDate <= today
            && request.ToDate >= today)
        {
            throw new InvalidOperationException(
                "Thay đổi báo trong buổi sáng chỉ được áp dụng từ bữa trưa.");
        }

        var meals = new List<BuoiAn>();
        if (request.Breakfast)
        {
            meals.Add(BuoiAn.Sang);
        }

        if (request.Lunch)
        {
            meals.Add(BuoiAn.Trua);
        }

        if (request.Dinner)
        {
            meals.Add(BuoiAn.Chieu);
        }

        var rows = await _context.ChamComs
            .Where(x => x.KyChamComId == month.Id
                        && x.QuanNhanId == person.Id
                        && x.Ngay >= request.FromDate
                        && x.Ngay <= request.ToDate
                        && meals.Contains(x.Buoi))
            .ToListAsync(cancellationToken);

        var updatedAt = _timeProvider.GetLocalNow().DateTime;

        foreach (var row in rows)
        {
            row.CoAn = request.CoAn;
            row.LyDo = request.CoAn ? null : request.Reason!.Trim();
            row.NguoiCapNhat = request.Reporter.HoTen.Trim();
            row.NguoiBaoCaoHoTen = request.Reporter.HoTen.Trim();
            row.NguoiBaoCaoCapBac = request.Reporter.CapBac.Trim();
            row.NguoiBaoCaoChucVu = request.Reporter.ChucVu.Trim();
            row.NguoiBaoCaoDonVi = request.Reporter.DonVi.Trim();
            row.CapNhatLuc = updatedAt;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return rows.Count;
    }

    private static void ValidateMonth(int year, int month)
    {
        if (year is < 2000 or > 2200)
        {
            throw new ArgumentOutOfRangeException(nameof(year));
        }

        if (month is < 1 or > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(month));
        }
    }

    private static void ValidateReporter(ReporterSnapshot reporter)
    {
        if (string.IsNullOrWhiteSpace(reporter.HoTen)
            || string.IsNullOrWhiteSpace(reporter.CapBac)
            || string.IsNullOrWhiteSpace(reporter.ChucVu)
            || string.IsNullOrWhiteSpace(reporter.DonVi))
        {
            throw new ArgumentException(
                "Phải nhập đủ họ tên, cấp bậc, chức vụ và đơn vị của người báo cáo.");
        }
    }

    private static DateOnly Max(DateOnly left, DateOnly right) =>
        left >= right ? left : right;

    private static DateOnly Min(DateOnly left, DateOnly right) =>
        left <= right ? left : right;
}
