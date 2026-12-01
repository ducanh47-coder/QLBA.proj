using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.ViewModels;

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

public sealed record UpdateMealAttendanceRequest(
    int KyChamComId,
    int QuanNhanId,
    DateOnly Ngay,
    BuoiAn Buoi,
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
                AddAttendanceRows(
                    attendanceRows,
                    monthEntity,
                    person,
                    date,
                    holidays.GetValueOrDefault(date, person.TieuChuanAn!.MucTienNgay),
                    untilMeal: null);
            }
        }

        _context.ChamComs.AddRange(attendanceRows);
        var existingPaymentIds = await _context.ThanhToanTienAns
            .Where(x => x.Nam == year && x.Thang == month)
            .Select(x => x.QuanNhanId)
            .ToListAsync(cancellationToken);
        var paidDayCount = DateTime.DaysInMonth(year, month);

        foreach (var person in personnel.Where(x => x.DangDongTien
            && !existingPaymentIds.Contains(x.Id)))
        {
            var dailyAmount = person.TieuChuanAn?.MucDongCoBanNgay ?? baseContribution;
            var requiredAmount = paidDayCount * dailyAmount;
            _context.ThanhToanTienAns.Add(new ThanhToanTienAn
            {
                QuanNhanId = person.Id,
                Nam = year,
                Thang = month,
                SoNgayTinhPhi = paidDayCount,
                MucDongNgay = dailyAmount,
                SoTienPhaiDong = requiredAmount,
                SoTienDaDong = requiredAmount,
                NgayDong = firstDate,
                GhiChu = "Tự động ghi nhận đóng đủ đầu tháng"
            });
        }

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
        var month = await GetMonthAsync(request.KyChamComId, cancellationToken);
        EnsureMonthOpen(month);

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

        var meals = GetSelectedMeals(request.Breakfast, request.Lunch, request.Dinner);
        var rows = await _context.ChamComs
            .Where(x => x.KyChamComId == month.Id
                && x.QuanNhanId == person.Id
                && x.Ngay >= request.FromDate
                && x.Ngay <= request.ToDate
                && meals.Contains(x.Buoi))
            .ToListAsync(cancellationToken);
        var now = GetLocalNow();

        if (rows.Any(x => MealSchedule.IsLocked(x.Ngay, x.Buoi, now)))
        {
            throw new InvalidOperationException(
                "Khoảng cập nhật có bữa đã qua mốc khóa.");
        }

        foreach (var row in rows)
        {
            ApplyAttendance(row, request.CoAn, request.Reason, request.Reporter, now);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return rows.Count;
    }

    public async Task<MealMonthGridViewModel> GetMonthGridAsync(
        int year,
        int monthNumber,
        int? donViId,
        bool canEdit = true,
        CancellationToken cancellationToken = default)
    {
        var month = await _context.KyChamComs
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Nam == year && x.Thang == monthNumber,
                cancellationToken)
            ?? throw new InvalidOperationException(
                $"Tháng {monthNumber:00}/{year} chưa được khởi tạo.");
        var rows = await _context.ChamComs
            .AsNoTracking()
            .Include(x => x.QuanNhan)
                .ThenInclude(x => x!.DonVi)
            .Where(x => x.KyChamComId == month.Id)
            .ToListAsync(cancellationToken);
        var personIds = rows.Select(x => x.QuanNhanId).Distinct().ToArray();
        var histories = await _context.LichSuQuanNhanDonVis
            .AsNoTracking()
            .Include(x => x.DonVi)
            .Where(x => personIds.Contains(x.QuanNhanId))
            .ToListAsync(cancellationToken);
        var historyByPerson = histories
            .GroupBy(x => x.QuanNhanId)
            .ToDictionary(x => x.Key, x => (IReadOnlyCollection<LichSuQuanNhanDonVi>)x.ToList());
        var now = GetLocalNow();
        bool IsVisible(ChamCom attendance)
        {
            var history = historyByPerson.GetValueOrDefault(attendance.QuanNhanId);
            if (donViId.HasValue)
            {
                return history is not null && history.Count > 0
                    ? IsMemberOfUnitAt(
                        history,
                        donViId.Value,
                        attendance.Ngay,
                        attendance.Buoi)
                    : attendance.QuanNhan?.DonViId == donViId.Value;
            }

            return IsMemberAt(history, attendance.Ngay, attendance.Buoi);
        }

        var visibleRows = rows.Where(IsVisible).ToList();
        var days = Enumerable
            .Range(1, DateTime.DaysInMonth(year, monthNumber))
            .Select(dayNumber => new DateOnly(year, monthNumber, dayNumber))
            .Select(date => new MealDayColumnViewModel
            {
                Date = date,
                DayName = GetDayName(date.DayOfWeek),
                Meals = new[] { BuoiAn.Sang, BuoiAn.Trua, BuoiAn.Chieu }
                    .Select(meal => new MealDayTotalViewModel
                    {
                        Meal = meal,
                        TotalServings = visibleRows.Count(x =>
                            x.Ngay == date && x.Buoi == meal && x.CoAn)
                    })
                    .ToList()
            })
            .ToList();
        var persons = new List<MealPersonRowViewModel>();

        foreach (var group in visibleRows.GroupBy(x => x.QuanNhanId))
        {
            var first = group.First().QuanNhan
                ?? throw new InvalidOperationException("Dữ liệu chấm cơm thiếu quân nhân.");
            var history = historyByPerson.GetValueOrDefault(first.Id);
            var inRequestedUnit = !donViId.HasValue
                || first.DonViId == donViId.Value
                || history?.Any(x => x.DonViId == donViId.Value) == true;
            if (!inRequestedUnit)
            {
                continue;
            }

            var requestedUnitName = donViId.HasValue
                ? history?
                    .FirstOrDefault(x => x.DonViId == donViId.Value)?.DonVi?.TenDonVi
                    ?? first.DonVi?.TenDonVi
                : null;
            var row = new MealPersonRowViewModel
            {
                QuanNhanId = first.Id,
                MaQuanNhan = first.MaQuanNhan,
                HoTen = first.HoTen,
                TenDonVi = requestedUnitName ?? first.DonVi?.TenDonVi ?? string.Empty,
                BreakfastTotal = group.Count(x => x.Buoi == BuoiAn.Sang && x.CoAn),
                LunchTotal = group.Count(x => x.Buoi == BuoiAn.Trua && x.CoAn),
                DinnerTotal = group.Count(x => x.Buoi == BuoiAn.Chieu && x.CoAn)
            };

            foreach (var attendance in group)
            {
                var belongs = donViId.HasValue
                    ? history is not null && history.Count > 0
                        ? IsMemberOfUnitAt(
                            history,
                            donViId.Value,
                            attendance.Ngay,
                            attendance.Buoi)
                        : first.DonViId == donViId.Value
                    : IsMemberAt(history, attendance.Ngay, attendance.Buoi);
                if (!belongs)
                {
                    continue;
                }

                row.Cells[(attendance.Ngay, attendance.Buoi)] = new MealCellViewModel
                {
                    ChamComId = attendance.Id,
                    CoAn = attendance.CoAn,
                    Reason = attendance.LyDo,
                    CanEdit = canEdit
                        && month.TrangThai != TrangThaiKyChamCom.DaKhoa
                        && !MealSchedule.IsLocked(attendance.Ngay, attendance.Buoi, now)
                };
            }

            persons.Add(row);
        }

        return new MealMonthGridViewModel
        {
            Month = month,
            LocalNow = now,
            Days = days,
            Persons = persons
                .OrderBy(x => x.TenDonVi, StringComparer.CurrentCulture)
                .ThenBy(x => x.HoTen, StringComparer.CurrentCulture)
                .ToList()
        };
    }

    public async Task UpdateMealAsync(
        UpdateMealAttendanceRequest request,
        int? scopedDonViId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateReporter(request.Reporter);

        if (!request.CoAn && string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new ArgumentException("Bỏ tích chấm ăn phải nhập lý do.", nameof(request));
        }

        var now = GetLocalNow();
        if (MealSchedule.IsLocked(request.Ngay, request.Buoi, now))
        {
            throw new InvalidOperationException(
                $"Bữa {GetMealName(request.Buoi)} ngày {request.Ngay:dd/MM/yyyy} đã khóa.");
        }

        var month = await GetMonthAsync(request.KyChamComId, cancellationToken);
        EnsureMonthOpen(month);

        if (request.Ngay < month.TuNgay || request.Ngay > month.DenNgay)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Ngày nằm ngoài kỳ.");
        }

        var row = await _context.ChamComs
            .Include(x => x.QuanNhan)
            .SingleOrDefaultAsync(
                x => x.KyChamComId == request.KyChamComId
                    && x.QuanNhanId == request.QuanNhanId
                    && x.Ngay == request.Ngay
                    && x.Buoi == request.Buoi,
                cancellationToken)
            ?? throw new InvalidOperationException(
                "Không có ô chấm cơm phù hợp với thời điểm quân nhân thuộc danh sách.");

        if (scopedDonViId.HasValue)
        {
            var histories = await _context.LichSuQuanNhanDonVis
                .AsNoTracking()
                .Where(x => x.QuanNhanId == request.QuanNhanId)
                .ToListAsync(cancellationToken);
            var belongs = histories.Count > 0
                ? IsMemberOfUnitAt(histories, scopedDonViId.Value, request.Ngay, request.Buoi)
                : row.QuanNhan?.DonViId == scopedDonViId.Value;
            if (!belongs)
            {
                throw new UnauthorizedAccessException(
                    "Không được sửa dữ liệu của đơn vị khác.");
            }
        }

        ApplyAttendance(row, request.CoAn, request.Reason, request.Reporter, now);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task SyncPersonForOpenMonthsAsync(
        int personId,
        DateTime effectiveAt,
        CancellationToken cancellationToken = default)
    {
        var person = await _context.QuanNhans
            .Include(x => x.TieuChuanAn)
            .Include(x => x.DonVi)
            .SingleOrDefaultAsync(x => x.Id == personId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy quân nhân.");

        if (!person.IsActive || person.TieuChuanAn is null || !person.TieuChuanAn.IsActive)
        {
            return;
        }

        var date = DateOnly.FromDateTime(effectiveAt);
        var months = await _context.KyChamComs
            .Where(x => x.TrangThai == TrangThaiKyChamCom.DangMo
                && x.TuNgay <= date
                && x.DenNgay >= date)
            .ToListAsync(cancellationToken);

        foreach (var month in months)
        {
            if (person.DangDongTien
                && !await _context.ThanhToanTienAns.AnyAsync(
                    x => x.QuanNhanId == person.Id
                        && x.Nam == month.Nam
                        && x.Thang == month.Thang,
                    cancellationToken))
            {
                var chargeDays = month.DenNgay.DayNumber - DateOnly.FromDateTime(
                    MealSchedule.GetNextMealStart(effectiveAt)).DayNumber + 1;
                var dailyPayment = person.TieuChuanAn.MucDongCoBanNgay;
                var requiredAmount = Math.Max(0, chargeDays) * dailyPayment;
                _context.ThanhToanTienAns.Add(new ThanhToanTienAn
                {
                    QuanNhanId = person.Id,
                    Nam = month.Nam,
                    Thang = month.Thang,
                    SoNgayTinhPhi = Math.Max(0, chargeDays),
                    MucDongNgay = dailyPayment,
                    SoTienPhaiDong = requiredAmount,
                    SoTienDaDong = requiredAmount,
                    NgayDong = date,
                    GhiChu = "Tự động ghi nhận khi bổ sung vào danh sách giữa tháng"
                });
            }

            var existing = await _context.ChamComs
                .Where(x => x.KyChamComId == month.Id && x.QuanNhanId == person.Id)
                .Select(x => new { x.Ngay, x.Buoi })
                .ToListAsync(cancellationToken);
            var existingKeys = existing.Select(x => (x.Ngay, x.Buoi)).ToHashSet();
            var nextMeal = MealSchedule.GetNextMealStart(effectiveAt);
            var rows = new List<ChamCom>();
            var holidays = await _context.NgayLes
                .AsNoTracking()
                .Where(x => x.IsActive && x.Ngay >= month.TuNgay && x.Ngay <= month.DenNgay)
                .ToDictionaryAsync(x => x.Ngay, x => x.MucTienNgay, cancellationToken);

            for (var currentDate = DateOnly.FromDateTime(nextMeal);
                 currentDate <= month.DenNgay;
                 currentDate = currentDate.AddDays(1))
            {
                var amount = holidays.GetValueOrDefault(
                    currentDate,
                    person.TieuChuanAn.MucTienNgay);
                var temporary = new List<ChamCom>();
                AddAttendanceRows(
                    temporary,
                    month,
                    person,
                    currentDate,
                    amount,
                    untilMeal: currentDate == DateOnly.FromDateTime(nextMeal)
                        ? nextMeal.TimeOfDay
                        : null);

                rows.AddRange(temporary.Where(x =>
                    !existingKeys.Contains((x.Ngay, x.Buoi))));
            }

            _context.ChamComs.AddRange(rows);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> StopPersonFromAsync(
        int personId,
        DateTime effectiveAt,
        string reason,
        ReporterSnapshot reporter,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Phải có lý do dừng chấm cơm.", nameof(reason));
        }

        ValidateReporter(reporter);
        var nextMeal = MealSchedule.GetNextMealStart(effectiveAt);
        var fromDate = DateOnly.FromDateTime(nextMeal);
        var rows = await _context.ChamComs
            .Where(x => x.QuanNhanId == personId
                && x.KyChamCom!.TrangThai == TrangThaiKyChamCom.DangMo
                && x.Ngay >= fromDate)
            .ToListAsync(cancellationToken);
        var affected = rows.Where(x =>
            MealSchedule.GetMealDeadline(x.Ngay, x.Buoi) >= nextMeal).ToList();

        foreach (var row in affected)
        {
            ApplyAttendance(
                row,
                coAn: false,
                reason,
                reporter,
                effectiveAt);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return affected.Count;
    }

    private async Task<KyChamCom> GetMonthAsync(
        int monthId,
        CancellationToken cancellationToken) =>
        await _context.KyChamComs
            .SingleOrDefaultAsync(x => x.Id == monthId, cancellationToken)
        ?? throw new InvalidOperationException("Không tìm thấy kỳ chấm cơm.");

    private static void EnsureMonthOpen(KyChamCom month)
    {
        if (month.TrangThai == TrangThaiKyChamCom.DaKhoa)
        {
            throw new InvalidOperationException("Kỳ chấm cơm đã khóa.");
        }
    }

    private static List<BuoiAn> GetSelectedMeals(bool breakfast, bool lunch, bool dinner)
    {
        var meals = new List<BuoiAn>();
        if (breakfast)
        {
            meals.Add(BuoiAn.Sang);
        }

        if (lunch)
        {
            meals.Add(BuoiAn.Trua);
        }

        if (dinner)
        {
            meals.Add(BuoiAn.Chieu);
        }

        return meals;
    }

    private static void ApplyAttendance(
        ChamCom row,
        bool coAn,
        string? reason,
        ReporterSnapshot reporter,
        DateTime updatedAt)
    {
        row.CoAn = coAn;
        row.LyDo = coAn ? null : reason!.Trim();
        row.NguoiCapNhat = reporter.HoTen.Trim();
        row.NguoiBaoCaoHoTen = reporter.HoTen.Trim();
        row.NguoiBaoCaoCapBac = reporter.CapBac.Trim();
        row.NguoiBaoCaoChucVu = reporter.ChucVu.Trim();
        row.NguoiBaoCaoDonVi = reporter.DonVi.Trim();
        row.CapNhatLuc = updatedAt;
    }

    private static void AddAttendanceRows(
        ICollection<ChamCom> target,
        KyChamCom month,
        QuanNhan person,
        DateOnly date,
        decimal dailyAmount,
        TimeSpan? untilMeal)
    {
        foreach (var meal in MealAmountCalculator.Calculate(dailyAmount))
        {
            var deadline = MealSchedule.GetMealDeadline(date, meal.Key);
            if (untilMeal.HasValue && deadline.TimeOfDay < untilMeal.Value)
            {
                continue;
            }

            target.Add(new ChamCom
            {
                KyChamCom = month,
                QuanNhanId = person.Id,
                Ngay = date,
                Buoi = meal.Key,
                CoAn = true,
                TienAnApDung = meal.Value
            });
        }
    }

    private static bool IsMemberAt(
        IReadOnlyCollection<LichSuQuanNhanDonVi>? histories,
        DateOnly date,
        BuoiAn meal)
    {
        if (histories is null || histories.Count == 0)
        {
            return true;
        }

        var mealMoment = MealSchedule.GetMealDeadline(date, meal);
        return histories.Any(x =>
            x.TuThoiDiem <= mealMoment
            && (!x.DenThoiDiem.HasValue || x.DenThoiDiem.Value > mealMoment));
    }

    private static bool IsMemberOfUnitAt(
        IReadOnlyCollection<LichSuQuanNhanDonVi> histories,
        int donViId,
        DateOnly date,
        BuoiAn meal)
    {
        var mealMoment = MealSchedule.GetMealDeadline(date, meal);
        return histories.Any(x =>
            x.DonViId == donViId
            && x.TuThoiDiem <= mealMoment
            && (!x.DenThoiDiem.HasValue || x.DenThoiDiem.Value > mealMoment));
    }

    private DateTime GetLocalNow() =>
        _timeProvider.GetLocalNow().DateTime;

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

    private static string GetDayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Thứ Hai",
        DayOfWeek.Tuesday => "Thứ Ba",
        DayOfWeek.Wednesday => "Thứ Tư",
        DayOfWeek.Thursday => "Thứ Năm",
        DayOfWeek.Friday => "Thứ Sáu",
        DayOfWeek.Saturday => "Thứ Bảy",
        _ => "Chủ nhật"
    };

    private static string GetMealName(BuoiAn meal) => meal switch
    {
        BuoiAn.Sang => "sáng",
        BuoiAn.Trua => "trưa",
        BuoiAn.Chieu => "chiều",
        _ => meal.ToString()
    };
}
