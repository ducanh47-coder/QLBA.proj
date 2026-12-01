using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;

namespace QLBA.web.Services;

public sealed record UpdateMenuMealRequest(
    BuoiAn Buoi,
    decimal SoSuatDuKien,
    IReadOnlyCollection<int> MonAnIds);

public sealed record UpdateMenuDayRequest(
    DateOnly Ngay,
    bool LaNgayLe,
    string? TenNgayLe,
    decimal? MucTienNgay,
    IReadOnlyCollection<UpdateMenuMealRequest> Buois);

public sealed record UpdateWeeklyMenuRequest(
    int ThucDonTuanId,
    IReadOnlyCollection<UpdateMenuDayRequest> Days);

public sealed class WeeklyMenuService
{
    private readonly ApplicationDbContext _context;

    public WeeklyMenuService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ThucDonTuan> CreateWeekAsync(
        DateOnly weekStart,
        string createdByUserId,
        CancellationToken cancellationToken = default)
    {
        if (weekStart.DayOfWeek != DayOfWeek.Monday)
        {
            throw new ArgumentException(
                "Tuần thực đơn phải bắt đầu vào thứ Hai.",
                nameof(weekStart));
        }

        if (await _context.ThucDonTuans.AnyAsync(
                x => x.TuNgay == weekStart,
                cancellationToken))
        {
            throw new InvalidOperationException(
                $"Tuần bắt đầu {weekStart:dd/MM/yyyy} đã có thực đơn.");
        }

        var weekEnd = weekStart.AddDays(6);
        var week = new ThucDonTuan
        {
            TuNgay = weekStart,
            DenNgay = weekEnd,
            TenTuan = $"Thực đơn tuần {weekStart:dd/MM} - {weekEnd:dd/MM/yyyy}",
            TrangThai = TrangThaiThucDon.Nhap,
            NguoiLapId = createdByUserId,
            CreatedAt = DateTime.UtcNow
        };
        var suggestions = await GetSuggestedDishesAsync(cancellationToken);

        for (var offset = 0; offset < 7; offset++)
        {
            var day = new ThucDonNgay
            {
                Ngay = weekStart.AddDays(offset)
            };

            foreach (var meal in new[] { BuoiAn.Sang, BuoiAn.Trua, BuoiAn.Chieu })
            {
                var menuMeal = new ThucDonBuoi
                {
                    Buoi = meal,
                    SoSuatDuKien = 0m
                };

                var dishes = GetSuggestedDishIds(meal, suggestions);
                var order = 0;
                foreach (var dishId in dishes)
                {
                    menuMeal.MonAns.Add(new MonAnTrongBuoi
                    {
                        MonAnId = dishId,
                        ThuTu = order++
                    });
                }

                day.Buois.Add(menuMeal);
            }

            week.Ngays.Add(day);
        }

        _context.ThucDonTuans.Add(week);
        await _context.SaveChangesAsync(cancellationToken);
        return week;
    }

    public async Task<IReadOnlyList<ThucDonTuan>> GetWeeksAsync(
        int? year,
        int? month,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ThucDonTuans
            .AsNoTracking()
            .Include(x => x.Ngays)
            .AsQueryable();

        if (year.HasValue && month is >= 1 and <= 12)
        {
            var first = new DateOnly(year.Value, month.Value, 1);
            var last = first.AddMonths(1).AddDays(-1);
            query = query.Where(x => x.TuNgay <= last && x.DenNgay >= first);
        }

        return await query
            .OrderByDescending(x => x.TuNgay)
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateWeekAsync(
        UpdateWeeklyMenuRequest request,
        string updatedByUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var week = await _context.ThucDonTuans
            .Include(x => x.Ngays)
                .ThenInclude(x => x.Buois)
                    .ThenInclude(x => x.MonAns)
            .SingleOrDefaultAsync(
                x => x.Id == request.ThucDonTuanId,
                cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy thực đơn tuần.");

        if (week.TrangThai == TrangThaiThucDon.DaKhoa)
        {
            throw new InvalidOperationException("Thực đơn tuần đã khóa.");
        }

        if (request.Days.GroupBy(x => x.Ngay).Any(x => x.Count() > 1))
        {
            throw new ArgumentException("Mỗi ngày chỉ được cập nhật một lần.");
        }

        if (request.Days.Any(x => x.Ngay < week.TuNgay || x.Ngay > week.DenNgay))
        {
            throw new ArgumentException("Ngày cập nhật nằm ngoài tuần thực đơn.");
        }

        var dishIds = request.Days
            .SelectMany(x => x.Buois)
            .SelectMany(x => x.MonAnIds)
            .Distinct()
            .ToArray();
        var activeDishIds = await _context.MonAns
            .Where(x => dishIds.Contains(x.Id) && x.IsActive)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        if (activeDishIds.Count != dishIds.Length)
        {
            throw new InvalidOperationException(
                "Có món ăn không tồn tại hoặc đã ngừng sử dụng.");
        }

        foreach (var dayRequest in request.Days)
        {
            var day = week.Ngays.SingleOrDefault(x => x.Ngay == dayRequest.Ngay)
                ?? throw new InvalidOperationException(
                    $"Không tìm thấy ngày {dayRequest.Ngay:dd/MM/yyyy} trong thực đơn.");
            if (dayRequest.Buois.GroupBy(x => x.Buoi).Any(x => x.Count() > 1))
            {
                throw new ArgumentException("Mỗi buổi chỉ được cập nhật một lần.");
            }

            day.LaNgayLe = dayRequest.LaNgayLe;
            day.TenNgayLe = dayRequest.LaNgayLe
                ? Normalize(dayRequest.TenNgayLe)
                : null;
            day.MucTienNgay = dayRequest.LaNgayLe
                ? dayRequest.MucTienNgay
                : null;

            foreach (var mealRequest in dayRequest.Buois)
            {
                if (mealRequest.SoSuatDuKien < 0m)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(request),
                        "Số suất dự kiến không được âm.");
                }

                var meal = day.Buois.SingleOrDefault(x => x.Buoi == mealRequest.Buoi)
                    ?? throw new InvalidOperationException(
                        $"Thực đơn ngày {dayRequest.Ngay:dd/MM/yyyy} thiếu bữa {mealRequest.Buoi}.");
                meal.SoSuatDuKien = mealRequest.SoSuatDuKien;
                meal.MonAns.Clear();

                var order = 0;
                foreach (var dishId in mealRequest.MonAnIds.Distinct())
                {
                    meal.MonAns.Add(new MonAnTrongBuoi
                    {
                        MonAnId = dishId,
                        ThuTu = order++
                    });
                }
            }
        }

        week.NguoiLapId = updatedByUserId;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task LockWeekAsync(
        int weekId,
        string updatedByUserId,
        CancellationToken cancellationToken = default)
    {
        var week = await _context.ThucDonTuans
            .SingleOrDefaultAsync(x => x.Id == weekId, cancellationToken)
            ?? throw new InvalidOperationException("Không tìm thấy thực đơn tuần.");

        if (week.TrangThai == TrangThaiThucDon.DaKhoa)
        {
            return;
        }

        week.TrangThai = TrangThaiThucDon.DaKhoa;
        week.NguoiLapId = updatedByUserId;
        week.LockedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task<IReadOnlyList<SuggestedDish>> GetSuggestedDishesAsync(
        CancellationToken cancellationToken)
    {
        return await _context.MonAns
            .AsNoTracking()
            .Include(x => x.LoaiMonAn)
            .Where(x => x.IsActive && x.LoaiMonAn != null && x.LoaiMonAn.IsActive)
            .OrderBy(x => x.LoaiMonAn!.ThuTu)
            .ThenBy(x => x.TenMonAn)
            .Select(x => new SuggestedDish(
                x.Id,
                x.MaMon,
                x.TenMonAn,
                x.LoaiMonAn!.MaLoaiMon,
                x.LoaiMonAn.TenLoaiMon))
            .ToListAsync(cancellationToken);
    }

    private static IReadOnlyList<int> GetSuggestedDishIds(
        BuoiAn meal,
        IReadOnlyList<SuggestedDish> dishes)
    {
        var rice = dishes.FirstOrDefault(x =>
            Contains(x.CategoryCode, "chin", "com")
            || Contains(x.CategoryName, "cơm"))
            ?? dishes.FirstOrDefault(x =>
                x.Name.Contains("Cơm", StringComparison.OrdinalIgnoreCase));
        var result = new List<int>();
        if (rice is not null)
        {
            result.Add(rice.Id);
        }

        var meatCount = meal == BuoiAn.Sang ? 1 : 3;
        var vegetableCount = meal == BuoiAn.Sang ? 1 : 2;
        AddCategory(result, dishes, x => Contains(x.CategoryName, "mặn"), meatCount);
        AddCategory(
            result,
            dishes,
            x => Contains(x.CategoryName, "rau", "xào"),
            vegetableCount);
        AddCategory(result, dishes, x => Contains(x.CategoryName, "canh"), 1);

        if (meal != BuoiAn.Sang)
        {
            AddCategory(
                result,
                dishes,
                x => Contains(x.CategoryName, "tráng miệng", "trang mieng"),
                1);
        }

        return result.Distinct().ToList();
    }

    private static void AddCategory(
        ICollection<int> target,
        IReadOnlyList<SuggestedDish> dishes,
        Func<SuggestedDish, bool> predicate,
        int count)
    {
        foreach (var dish in dishes.Where(predicate).Take(count))
        {
            target.Add(dish.Id);
        }
    }

    private static bool Contains(string value, params string[] terms) =>
        terms.Any(term => value.Contains(term, StringComparison.OrdinalIgnoreCase));

    private sealed record SuggestedDish(
        int Id,
        string Code,
        string Name,
        string CategoryCode,
        string CategoryName);
}
