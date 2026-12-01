using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

var repoRoot = FindRepoRoot(Directory.GetCurrentDirectory());
var configuration = new ConfigurationBuilder()
    .SetBasePath(Path.Combine(repoRoot, "QLBA.web"))
    .AddJsonFile("appsettings.json", optional: false)
    .AddEnvironmentVariables()
    .Build();
var connectionString = configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Không tìm thấy chuỗi kết nối QLBA.");

var services = new ServiceCollection();
services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
services.AddLogging();
services.AddSingleton(TimeProvider.System);
services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();
services.AddScoped<InventoryService>();
services.AddScoped<PriceResolutionService>();
services.AddScoped<PurchasePlanCalculator>();
services.AddScoped<PurchasePlanService>();
services.AddScoped<MealAttendanceService>();
services.AddScoped<PaymentService>();

await using var provider = services.BuildServiceProvider();
await DbInitializer.InitializeAsync(provider);

await using var scope = provider.CreateAsyncScope();
var seeder = new OperationalRangeSeeder(
    scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(),
    scope.ServiceProvider.GetRequiredService<PurchasePlanService>(),
    scope.ServiceProvider.GetRequiredService<PaymentService>());

var fromDate = new DateOnly(2026, 11, 23);
var toDate = new DateOnly(2026, 12, 6);
// A new installation has no attendance periods yet. Initialize each required
// month before generating the operational range; existing periods are kept.
var attendanceService = scope.ServiceProvider.GetRequiredService<MealAttendanceService>();
for (var period = new DateOnly(fromDate.Year, fromDate.Month, 1);
     period <= toDate;
     period = period.AddMonths(1))
{
    await attendanceService.InitializeMonthAsync(period.Year, period.Month, "operational-seed");
}

var result = await seeder.SeedAsync(fromDate, toDate);

Console.WriteLine(
    $"Đã tạo dữ liệu vận hành {fromDate:dd/MM/yyyy} - {toDate:dd/MM/yyyy}:");
Console.WriteLine($"- Chấm cơm: {result.AttendanceRows} ô, {result.AbsentMeals} lượt cắt.");
Console.WriteLine($"- Thực đơn: {result.WeeklyMenus} tuần.");
Console.WriteLine($"- Bảng kê mua hàng: {result.PurchasePlans} bảng.");
Console.WriteLine($"- Phiếu nhập: {result.ImportDocuments} phiếu.");
Console.WriteLine($"- Phiếu xuất: {result.IssueDocuments} phiếu.");
Console.WriteLine($"- Kiểm kê: {result.StockCounts} phiếu.");
Console.WriteLine($"- Báo cáo quân số: {result.PersonnelReports} báo cáo.");
Console.WriteLine($"- Thanh toán tháng 11 đã kết sổ: {result.SettledPayments}.");

static string FindRepoRoot(string startDirectory)
{
    var directory = new DirectoryInfo(startDirectory);
    while (directory is not null)
    {
        if (File.Exists(Path.Combine(directory.FullName, "QLBA.slnx")))
        {
            return directory.FullName;
        }

        directory = directory.Parent;
    }

    throw new DirectoryNotFoundException("Không tìm thấy thư mục gốc chứa QLBA.slnx.");
}

internal sealed record SeedResult(
    int AttendanceRows,
    int AbsentMeals,
    int WeeklyMenus,
    int PurchasePlans,
    int ImportDocuments,
    int IssueDocuments,
    int StockCounts,
    int PersonnelReports,
    int SettledPayments);

internal sealed class OperationalRangeSeeder
{
    private static readonly TimeZoneInfo VietnamTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");

    private readonly ApplicationDbContext _context;
    private readonly PurchasePlanService _purchasePlanService;
    private readonly PaymentService _paymentService;

    public OperationalRangeSeeder(
        ApplicationDbContext context,
        PurchasePlanService purchasePlanService,
        PaymentService paymentService)
    {
        _context = context;
        _purchasePlanService = purchasePlanService;
        _paymentService = paymentService;
    }

    public async Task<SeedResult> SeedAsync(DateOnly fromDate, DateOnly toDate)
    {
        if ((toDate.DayNumber - fromDate.DayNumber) > 62)
        {
            throw new ArgumentOutOfRangeException(
                nameof(toDate),
                "Công cụ chỉ nhận khoảng dữ liệu tối đa 63 ngày.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var users = await _context.Users
            .AsNoTracking()
            .Where(x => x.Email != null)
            .ToDictionaryAsync(x => x.Email!, x => x.Id);
        var bepUserId = users["bep@qlba.local"];
        var reporterByUnit = await BuildReporterMapAsync(users);
        var people = await _context.QuanNhans
            .Include(x => x.TieuChuanAn)
            .Include(x => x.DonVi)
            .OrderBy(x => x.DonViId)
            .ThenBy(x => x.MaQuanNhan)
            .ToListAsync();
        var ingredients = await _context.NguyenLieus
            .Include(x => x.DonViTinh)
            .Where(x => x.IsActive)
            .OrderBy(x => x.Id)
            .ToDictionaryAsync(x => x.MaNguyenLieu);

        await ReverseGeneratedInventoryAsync(fromDate, toDate, ingredients.Values);
        await RemoveGeneratedDocumentsAsync(fromDate, toDate);
        await EnsureMarketPriceDocumentsAsync(ingredients.Values);

        var attendance = await SeedAttendanceAsync(
            fromDate,
            toDate,
            people,
            reporterByUnit);
        var weeks = await SeedWeeklyMenusAsync(fromDate, toDate, bepUserId);
        await _context.SaveChangesAsync();

        await SeedPurchasePlansAsync(weeks, bepUserId);

        var inventory = await SeedInventoryDocumentsAsync(
            fromDate,
            toDate,
            weeks,
            bepUserId);
        var personnelReports = await SeedPersonnelReportsAsync(
            fromDate,
            toDate,
            people,
            reporterByUnit);
        var stockCounts = await SeedStockCountsAsync(
            fromDate,
            toDate,
            bepUserId,
            ingredients.Values);
        var settledPayments = await SettlePreviousMonthAsync(2026, 11, bepUserId);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new SeedResult(
            attendance.Rows,
            attendance.AbsentMeals,
            weeks.Count,
            weeks.Count,
            inventory.ImportDocuments,
            inventory.IssueDocuments,
            stockCounts,
            personnelReports.Count,
            settledPayments);
    }

    private async Task<AttendanceSeedResult> SeedAttendanceAsync(
        DateOnly fromDate,
        DateOnly toDate,
        IReadOnlyList<QuanNhan> people,
        IReadOnlyDictionary<int, ReporterSnapshot> reporterByUnit)
    {
        var monthIds = await _context.KyChamComs
            .ToDictionaryAsync(x => (x.Nam, x.Thang), x => x.Id);
        var rows = await _context.ChamComs
            .Where(x => x.Ngay >= fromDate && x.Ngay <= toDate)
            .ToListAsync();
        var byKey = rows.ToDictionary(x => (x.QuanNhanId, x.Ngay, x.Buoi));
        var personByCode = people.ToDictionary(x => x.MaQuanNhan);
        var absenceRules = BuildAbsenceRules();
        var absentKeys = absenceRules
            .Select(x => (personByCode[x.PersonCode].Id, x.Date, x.Meal))
            .ToHashSet();

        foreach (var person in people)
        {
            var standard = person.TieuChuanAn
                ?? throw new InvalidOperationException(
                    $"Quân nhân {person.MaQuanNhan} chưa có tiêu chuẩn ăn.");
            for (var date = fromDate; date <= toDate; date = date.AddDays(1))
            {
                if (!monthIds.TryGetValue((date.Year, date.Month), out var monthId))
                {
                    throw new InvalidOperationException(
                        $"Chưa có kỳ chấm cơm {date:MM/yyyy}.");
                }

                foreach (var amount in MealAmountCalculator.Calculate(standard.MucTienNgay))
                {
                    var key = (person.Id, date, amount.Key);
                    if (!byKey.TryGetValue(key, out var row))
                    {
                        row = new ChamCom
                        {
                            KyChamComId = monthId,
                            QuanNhanId = person.Id,
                            Ngay = date,
                            Buoi = amount.Key,
                            TienAnApDung = amount.Value
                        };
                        _context.ChamComs.Add(row);
                        byKey[key] = row;
                        rows.Add(row);
                    }

                    row.CoAn = true;
                    row.LyDo = null;
                    row.NguoiCapNhat = null;
                    row.NguoiBaoCaoHoTen = null;
                    row.NguoiBaoCaoCapBac = null;
                    row.NguoiBaoCaoChucVu = null;
                    row.NguoiBaoCaoDonVi = null;
                    row.CapNhatLuc = null;
                }
            }
        }

        foreach (var rule in absenceRules)
        {
            var person = personByCode[rule.PersonCode];
            var row = byKey[(person.Id, rule.Date, rule.Meal)];
            var reporter = reporterByUnit[person.DonViId];
            row.CoAn = false;
            row.LyDo = rule.Reason;
            row.NguoiCapNhat = reporter.HoTen;
            row.NguoiBaoCaoHoTen = reporter.HoTen;
            row.NguoiBaoCaoCapBac = reporter.CapBac;
            row.NguoiBaoCaoChucVu = reporter.ChucVu;
            row.NguoiBaoCaoDonVi = reporter.DonVi;
            row.CapNhatLuc = ToUtc(rule.Date.ToDateTime(GetUpdateTime(rule.Meal)));
        }

        return new AttendanceSeedResult(rows.Count, absentKeys.Count);
    }

    private async Task<IReadOnlyList<ThucDonTuan>> SeedWeeklyMenusAsync(
        DateOnly fromDate,
        DateOnly toDate,
        string bepUserId)
    {
        var firstMonday = fromDate.AddDays(-(((int)fromDate.DayOfWeek + 6) % 7));
        var lastMonday = toDate.AddDays(-(((int)toDate.DayOfWeek + 6) % 7));
        var catalogDishCodes = OperationalMealCatalog.Dishes
            .Select(x => x.Code)
            .ToHashSet(StringComparer.Ordinal);
        var dishes = await _context.MonAns
            .Where(x => catalogDishCodes.Contains(x.MaMon))
            .ToDictionaryAsync(x => x.MaMon);
        var attendanceByMeal = await _context.ChamComs
            .AsNoTracking()
            .Where(x => x.Ngay >= fromDate && x.Ngay <= toDate && x.CoAn)
            .GroupBy(x => new { x.Ngay, x.Buoi })
            .Select(x => new { x.Key.Ngay, x.Key.Buoi, Count = x.Count() })
            .ToDictionaryAsync(x => (x.Ngay, x.Buoi), x => (decimal)x.Count);
        var weeks = new List<ThucDonTuan>();

        for (var weekStart = firstMonday;
             weekStart <= lastMonday;
             weekStart = weekStart.AddDays(7))
        {
            var week = await _context.ThucDonTuans
                .Include(x => x.Ngays)
                    .ThenInclude(x => x.Buois)
                        .ThenInclude(x => x.MonAns)
                .SingleOrDefaultAsync(x => x.TuNgay == weekStart);
            if (week is null)
            {
                week = new ThucDonTuan
                {
                    TuNgay = weekStart,
                    DenNgay = weekStart.AddDays(6),
                    NguoiLapId = bepUserId,
                    CreatedAt = ToUtc(weekStart.AddDays(-3).ToDateTime(new TimeOnly(15, 0)))
                };
                _context.ThucDonTuans.Add(week);
            }

            week.DenNgay = weekStart.AddDays(6);
            week.TenTuan = $"Thực đơn tuần {weekStart:dd/MM} - {week.DenNgay:dd/MM/yyyy}";
            week.NguoiLapId = bepUserId;
            if (weekStart < fromDate)
            {
                week.TrangThai = TrangThaiThucDon.DaKhoa;
                week.LockedAt = ToUtc(week.DenNgay.ToDateTime(new TimeOnly(18, 0)));
            }
            else if (weekStart == firstMonday)
            {
                week.TrangThai = TrangThaiThucDon.DaKhoa;
                week.LockedAt = ToUtc(week.DenNgay.ToDateTime(new TimeOnly(18, 0)));
            }
            else
            {
                week.TrangThai = TrangThaiThucDon.Nhap;
                week.LockedAt = null;
            }

            foreach (var catalogDay in OperationalMealCatalog.WeekDays)
            {
                var date = weekStart.AddDays(((int)catalogDay.Day + 6) % 7);
                var day = week.Ngays.SingleOrDefault(x => x.Ngay == date);
                if (day is null)
                {
                    day = new ThucDonNgay { Ngay = date };
                    week.Ngays.Add(day);
                }

                foreach (var catalogMeal in catalogDay.Meals)
                {
                    var meal = day.Buois.SingleOrDefault(x => x.Buoi == catalogMeal.Meal);
                    if (meal is null)
                    {
                        meal = new ThucDonBuoi { Buoi = catalogMeal.Meal };
                        day.Buois.Add(meal);
                    }

                    meal.SoSuatDuKien = attendanceByMeal.GetValueOrDefault(
                        (date, catalogMeal.Meal),
                        0m);
                    _context.MonAnTrongBuois.RemoveRange(meal.MonAns);
                    meal.MonAns.Clear();
                    var order = 0;
                    foreach (var dishCode in catalogMeal.DishCodes)
                    {
                        meal.MonAns.Add(new MonAnTrongBuoi
                        {
                            MonAnId = dishes[dishCode].Id,
                            ThuTu = order++
                        });
                    }
                }
            }

            var invalidDays = week.Ngays
                .Where(x => x.Ngay < weekStart || x.Ngay > week.DenNgay)
                .ToList();
            _context.ThucDonNgays.RemoveRange(invalidDays);
            weeks.Add(week);
        }

        await _context.SaveChangesAsync();
        return weeks;
    }

    private async Task SeedPurchasePlansAsync(
        IReadOnlyList<ThucDonTuan> weeks,
        string bepUserId)
    {
        foreach (var week in weeks)
        {
            var plan = await _purchasePlanService.GenerateAsync(week.Id, bepUserId);
            plan.CreatedAt = ToUtc(week.TuNgay.AddDays(-1).ToDateTime(new TimeOnly(14, 30)));
            if (week.TrangThai == TrangThaiThucDon.DaKhoa)
            {
                plan.TrangThai = TrangThaiDuChi.DaKhoa;
                plan.LockedAt = ToUtc(week.TuNgay.ToDateTime(new TimeOnly(7, 15)));
            }
            else
            {
                plan.TrangThai = TrangThaiDuChi.Nhap;
                plan.LockedAt = null;
            }
        }

        await _context.SaveChangesAsync();
    }

    private async Task<InventorySeedResult> SeedInventoryDocumentsAsync(
        DateOnly fromDate,
        DateOnly toDate,
        IReadOnlyList<ThucDonTuan> weeks,
        string bepUserId)
    {
        var suppliers = await _context.NhaCungCaps
            .Where(x => x.IsActive)
            .OrderBy(x => x.MaNhaCungCap)
            .ToListAsync();
        var warehouses = await _context.Khos.Where(x => x.IsActive).ToListAsync();
        if (warehouses.Count != 1)
        {
            throw new InvalidOperationException("Phải có đúng một kho đang hoạt động.");
        }

        var warehouse = warehouses[0];
        var ingredients = await _context.NguyenLieus
            .Where(x => x.IsActive)
            .ToDictionaryAsync(x => x.Id);
        var menuDays = await _context.ThucDonNgays
            .Include(x => x.Buois)
                .ThenInclude(x => x.MonAns)
                    .ThenInclude(x => x.MonAn)
                        .ThenInclude(x => x!.NguyenLieuMonAns)
            .Include(x => x.ThucDonTuan)
            .Where(x => x.Ngay >= fromDate && x.Ngay <= toDate)
            .OrderBy(x => x.Ngay)
            .ToDictionaryAsync(x => x.Ngay);
        var eaten = await _context.ChamComs
            .AsNoTracking()
            .Where(x => x.Ngay >= fromDate && x.Ngay <= toDate && x.CoAn)
            .GroupBy(x => new { x.Ngay, x.Buoi })
            .Select(x => new { x.Key.Ngay, x.Key.Buoi, Count = x.Count() })
            .ToDictionaryAsync(x => (x.Ngay, x.Buoi), x => (decimal)x.Count);
        var requirementsByDate = menuDays.ToDictionary(
            pair => pair.Key,
            pair => CalculateRequirements(pair.Value, eaten));
        var documentCountByDate = new Dictionary<(string Prefix, DateOnly Date), int>();

        foreach (var week in weeks)
        {
            var weekDates = requirementsByDate.Keys
                .Where(x => x >= week.TuNgay && x <= week.DenNgay)
                .OrderBy(x => x)
                .ToList();
            if (weekDates.Count == 0)
            {
                continue;
            }

            var weeklyNeed = weekDates
                .SelectMany(x => requirementsByDate[x])
                .GroupBy(x => x.Key)
                .ToDictionary(x => x.Key, x => x.Sum(y => y.Value));
            var purchaseLines = weeklyNeed
                .Select(pair =>
                {
                    var ingredient = ingredients[pair.Key];
                    var target = pair.Value * 1.12m + ingredient.MucTonToiThieu;
                    var quantity = RoundStock(Math.Max(0m, target - ingredient.SoLuongTon));
                    return (ingredient, quantity);
                })
                .Where(x => x.quantity > 0m)
                .ToList();
            await CreateImportDocumentsAsync(
                week.TuNgay,
                purchaseLines,
                suppliers,
                warehouse,
                bepUserId,
                "Nhập nguyên liệu đầu tuần",
                documentCountByDate);

            foreach (var date in weekDates)
            {
                var requirements = requirementsByDate[date];
                if (requirements.Count == 0)
                {
                    continue;
                }

                foreach (var requirement in requirements)
                {
                    var ingredient = ingredients[requirement.Key];
                    if (ingredient.SoLuongTon < requirement.Value)
                    {
                        var shortage = RoundStock(
                            requirement.Value - ingredient.SoLuongTon
                            + ingredient.MucTonToiThieu);
                        await CreateImportDocumentsAsync(
                            date,
                            [(ingredient, shortage)],
                            suppliers,
                            warehouse,
                            bepUserId,
                            "Bổ sung nguyên liệu phục vụ trong ngày",
                            documentCountByDate);
                    }
                }

                CreateIssueDocument(
                    date,
                    requirements,
                    ingredients,
                    warehouse,
                    bepUserId,
                    documentCountByDate);
            }
        }

        await CreateSpiceReplenishmentAsync(
            new DateOnly(2026, 12, 1),
            ingredients,
            suppliers,
            warehouse,
            bepUserId,
            documentCountByDate);
        await CreateDraftImportAsync(
            toDate,
            ingredients,
            suppliers[0],
            warehouse,
            bepUserId,
            documentCountByDate);

        await _context.SaveChangesAsync();
        var importDocuments = await _context.PhieuNhapKhos
            .CountAsync(x => x.NgayNhap >= fromDate && x.NgayNhap <= toDate);
        var issueDocuments = await _context.PhieuXuatKhos
            .CountAsync(x => x.NgayXuat >= fromDate && x.NgayXuat <= toDate);
        return new InventorySeedResult(importDocuments, issueDocuments);
    }

    private async Task<IReadOnlyList<BaoCaoQuanSo>> SeedPersonnelReportsAsync(
        DateOnly fromDate,
        DateOnly toDate,
        IReadOnlyList<QuanNhan> people,
        IReadOnlyDictionary<int, ReporterSnapshot> reporterByUnit)
    {
        var units = await _context.DonVis.AsNoTracking().OrderBy(x => x.ThuTu).ToListAsync();
        var attendance = await _context.ChamComs
            .AsNoTracking()
            .Where(x => x.Ngay >= fromDate && x.Ngay <= toDate && x.CoAn)
            .ToListAsync();
        var existing = await _context.BaoCaoQuanSos
            .Where(x => x.Ngay >= fromDate
                && x.Ngay <= toDate
                && x.LoaiBaoCao == LoaiBaoCaoQuanSo.ThuongXuyen)
            .ToListAsync();
        var byKey = existing.ToDictionary(x => (x.DonViId, x.Ngay));
        var results = new List<BaoCaoQuanSo>();

        foreach (var date in EachDate(fromDate, toDate))
        {
            foreach (var unit in units)
            {
                var unitPeople = people.Where(x => x.DonViId == unit.Id).ToList();
                var reporter = reporterByUnit[unit.Id];
                if (!byKey.TryGetValue((unit.Id, date), out var report))
                {
                    report = new BaoCaoQuanSo
                    {
                        DonViId = unit.Id,
                        Ngay = date,
                        LoaiBaoCao = LoaiBaoCaoQuanSo.ThuongXuyen
                    };
                    _context.BaoCaoQuanSos.Add(report);
                    byKey[(unit.Id, date)] = report;
                }

                var unitAttendance = attendance.Where(x =>
                    x.Ngay == date && unitPeople.Any(p => p.Id == x.QuanNhanId)).ToList();
                report.TongQuanSo = unitPeople.Count;
                report.SoHaSiQuan = unitPeople.Count(x => x.LoaiDoiTuong == LoaiDoiTuongAn.HaSiQuan);
                report.SoHocVienSiQuan =
                    unitPeople.Count(x => x.LoaiDoiTuong == LoaiDoiTuongAn.HocVienSiQuan);
                report.SoSiQuan = unitPeople.Count(x => x.LoaiDoiTuong == LoaiDoiTuongAn.SiQuan);
                report.SoQuanNhanChuyenNghiep =
                    unitPeople.Count(x => x.LoaiDoiTuong == LoaiDoiTuongAn.QuanNhanChuyenNghiep);
                report.SoKhac = unitPeople.Count(x => x.LoaiDoiTuong == LoaiDoiTuongAn.Khac);
                report.SoSuatSang =
                    unitAttendance.Count(x => x.Buoi == BuoiAn.Sang);
                report.SoSuatTrua =
                    unitAttendance.Count(x => x.Buoi == BuoiAn.Trua);
                report.SoSuatChieu =
                    unitAttendance.Count(x => x.Buoi == BuoiAn.Chieu);
                report.NguoiBaoCao = reporter.HoTen;
                report.CapBac = reporter.CapBac;
                report.ChucVu = reporter.ChucVu;
                report.TenDonViSnapshot = unit.TenDonVi;
                report.NguoiTaoId = reporter.UserId;
                report.GhiChu = null;
                report.CreatedAt = ToUtc(date.ToDateTime(new TimeOnly(18, 30)));
                results.Add(report);
            }
        }

        await _context.SaveChangesAsync();
        return results;
    }

    private async Task<int> SeedStockCountsAsync(
        DateOnly fromDate,
        DateOnly toDate,
        string bepUserId,
        IEnumerable<NguyenLieu> ingredientSource)
    {
        var ingredients = ingredientSource.OrderBy(x => x.Id).ToList();
        var warehouse = await _context.Khos.SingleAsync(x => x.IsActive);
        var draftDate = toDate.AddDays(-1);
        var draft = new PhieuKiemKe
        {
            SoPhieu = $"KK-{draftDate:yyyyMMdd}-001",
            NgayKiemKe = draftDate,
            KhoId = warehouse.Id,
            NguoiKiem = "Đỗ Quang Huy",
            GhiChu = "Kiểm tra nhanh nhóm lương thực và gia vị trước chốt tuần",
            TrangThai = TrangThaiKiemKe.Nhap,
            CreatedByUserId = bepUserId,
            CreatedAt = ToUtc(draftDate.ToDateTime(new TimeOnly(16, 30)))
        };
        foreach (var ingredient in ingredients.Where(x =>
                     x.NhomNguyenLieu == "Lương thực"
                     || x.NhomNguyenLieu?.StartsWith("Gia vị", StringComparison.Ordinal) == true))
        {
            draft.ChiTiets.Add(new ChiTietKiemKe
            {
                NguyenLieuId = ingredient.Id,
                SoLuongSoSach = ingredient.SoLuongTon,
                SoLuongThucTe = ingredient.SoLuongTon,
                GiaBinhQuanSnapshot = ingredient.GiaBinhQuan
            });
        }

        _context.PhieuKiemKes.Add(draft);

        var count = new PhieuKiemKe
        {
            SoPhieu = $"KK-{toDate:yyyyMMdd}-001",
            NgayKiemKe = toDate,
            KhoId = warehouse.Id,
            NguoiKiem = "Nguyễn Văn Hùng",
            GhiChu = "Kiểm kê chốt số liệu tuần",
            TrangThai = TrangThaiKiemKe.DaXacNhan,
            CreatedByUserId = bepUserId,
            UpdatedByUserId = bepUserId,
            UpdatedAt = ToUtc(toDate.ToDateTime(new TimeOnly(19, 5))),
            ConfirmedByUserId = bepUserId,
            ConfirmedAt = ToUtc(toDate.ToDateTime(new TimeOnly(19, 25))),
            CreatedAt = ToUtc(toDate.ToDateTime(new TimeOnly(18, 30)))
        };

        for (var index = 0; index < ingredients.Count; index++)
        {
            var ingredient = ingredients[index];
            var difference = GetInventoryDifference(ingredient, index);
            var actual = RoundStock(Math.Max(0m, ingredient.SoLuongTon - difference));
            count.ChiTiets.Add(new ChiTietKiemKe
            {
                NguyenLieuId = ingredient.Id,
                SoLuongSoSach = ingredient.SoLuongTon,
                SoLuongThucTe = actual,
                GiaBinhQuanSnapshot = ingredient.GiaBinhQuan
            });
            ingredient.SoLuongTon = actual;
        }

        _context.PhieuKiemKes.Add(count);
        await _context.SaveChangesAsync();
        return 2;
    }

    private async Task<int> SettlePreviousMonthAsync(
        int year,
        int month,
        string managerUserId)
    {
        var payments = await _context.ThanhToanTienAns
            .Where(x => x.Nam == year && x.Thang == month)
            .ToListAsync();
        if (payments.Count == 0)
        {
            return 0;
        }

        var settledDate = new DateOnly(year, month, 1).AddMonths(1);
        foreach (var payment in payments)
        {
            var refund = await _paymentService.CalculateRefundAsync(
                payment.QuanNhanId,
                year,
                month);
            payment.DaKetSo = true;
            payment.NgayKetSo = settledDate;
            payment.SoTienHoan = refund.TotalAmount;
            payment.NguoiKetSoId = managerUserId;
            payment.GhiChu = "Kết sổ sau khi kết thúc tháng";
        }

        await _context.SaveChangesAsync();
        return payments.Count;
    }

    private async Task ReverseGeneratedInventoryAsync(
        DateOnly fromDate,
        DateOnly toDate,
        IEnumerable<NguyenLieu> ingredientSource)
    {
        var ingredients = ingredientSource.ToDictionary(x => x.Id);
        var counts = await _context.PhieuKiemKes
            .Include(x => x.ChiTiets)
            .Where(x => x.NgayKiemKe >= fromDate
                && x.NgayKiemKe <= toDate
                && x.TrangThai == TrangThaiKiemKe.DaXacNhan)
            .OrderByDescending(x => x.NgayKiemKe)
            .ToListAsync();
        foreach (var detail in counts.SelectMany(x => x.ChiTiets))
        {
            if (ingredients.TryGetValue(detail.NguyenLieuId, out var ingredient))
            {
                ingredient.SoLuongTon = detail.SoLuongSoSach;
            }
        }

        var imports = await _context.PhieuNhapKhos
            .Include(x => x.ChiTiets)
            .Where(x => x.NgayNhap >= fromDate
                && x.NgayNhap <= toDate
                && x.TrangThai == TrangThaiChungTu.DaKhoa)
            .ToListAsync();
        foreach (var detail in imports.SelectMany(x => x.ChiTiets))
        {
            if (ingredients.TryGetValue(detail.NguyenLieuId, out var ingredient))
            {
                ingredient.SoLuongTon = Math.Max(
                    0m,
                    ingredient.SoLuongTon - detail.SoLuong);
            }
        }

        var issues = await _context.PhieuXuatKhos
            .Include(x => x.ChiTiets)
            .Where(x => x.NgayXuat >= fromDate
                && x.NgayXuat <= toDate
                && x.TrangThai == TrangThaiChungTu.DaKhoa)
            .ToListAsync();
        foreach (var detail in issues.SelectMany(x => x.ChiTiets))
        {
            if (ingredients.TryGetValue(detail.NguyenLieuId, out var ingredient))
            {
                ingredient.SoLuongTon += detail.SoLuong;
            }
        }

        foreach (var ingredient in ingredients.Values)
        {
            ingredient.SoLuongTon = Math.Max(
                ingredient.SoLuongTon,
                ingredient.MucTonToiThieu);
        }
    }

    private async Task RemoveGeneratedDocumentsAsync(DateOnly fromDate, DateOnly toDate)
    {
        var weekStarts = new HashSet<DateOnly>();
        for (var date = fromDate; date <= toDate; date = date.AddDays(1))
        {
            weekStarts.Add(date.AddDays(-(((int)date.DayOfWeek + 6) % 7)));
        }

        var plans = await _context.DuChiMuaHangs
            .Include(x => x.ChiTiets)
            .Where(x => x.ThucDonTuan != null && weekStarts.Contains(x.ThucDonTuan.TuNgay))
            .ToListAsync();
        _context.ChiTietDuChis.RemoveRange(plans.SelectMany(x => x.ChiTiets));
        _context.DuChiMuaHangs.RemoveRange(plans);

        var counts = await _context.PhieuKiemKes
            .Include(x => x.ChiTiets)
            .Where(x => x.NgayKiemKe >= fromDate && x.NgayKiemKe <= toDate)
            .ToListAsync();
        _context.ChiTietKiemKes.RemoveRange(counts.SelectMany(x => x.ChiTiets));
        _context.PhieuKiemKes.RemoveRange(counts);

        var imports = await _context.PhieuNhapKhos
            .Include(x => x.ChiTiets)
            .Where(x => x.NgayNhap >= fromDate && x.NgayNhap <= toDate)
            .ToListAsync();
        _context.ChiTietNhapKhos.RemoveRange(imports.SelectMany(x => x.ChiTiets));
        _context.PhieuNhapKhos.RemoveRange(imports);

        var issues = await _context.PhieuXuatKhos
            .Include(x => x.ChiTiets)
            .Where(x => x.NgayXuat >= fromDate && x.NgayXuat <= toDate)
            .ToListAsync();
        _context.ChiTietXuatKhos.RemoveRange(issues.SelectMany(x => x.ChiTiets));
        _context.PhieuXuatKhos.RemoveRange(issues);

        await _context.SaveChangesAsync();
    }

    private async Task EnsureMarketPriceDocumentsAsync(IEnumerable<NguyenLieu> ingredients)
    {
        var ingredientByCode = ingredients.ToDictionary(x => x.MaNguyenLieu);
        await UpsertPriceDocumentAsync(
            "GIA-TT48-2026-T11",
            new DateOnly(2026, 11, 23),
            0.97m,
            "Bảng giá khảo sát tuần 23/11/2026",
            ingredientByCode);
        await UpsertPriceDocumentAsync(
            OperationalMealCatalog.MarketPriceDocumentNumber,
            OperationalMealCatalog.EffectiveDate,
            1m,
            "Bảng giá thị trường tham khảo phục vụ xây dựng thực đơn",
            ingredientByCode);
    }

    private async Task UpsertPriceDocumentAsync(
        string documentNumber,
        DateOnly effectiveDate,
        decimal factor,
        string title,
        IReadOnlyDictionary<string, NguyenLieu> ingredients)
    {
        var document = await _context.VanBanGias
            .Include(x => x.GiaChiTiets)
            .SingleOrDefaultAsync(x => x.SoVanBan == documentNumber);
        if (document is null)
        {
            document = new VanBanGia { SoVanBan = documentNumber };
            _context.VanBanGias.Add(document);
        }
        else
        {
            _context.GiaHoiDongs.RemoveRange(document.GiaChiTiets);
            document.GiaChiTiets.Clear();
        }

        document.CoQuanBanHanh = "Hội đồng giá Trung tâm huấn luyện 125";
        document.NgayBanHanh = effectiveDate.AddDays(-1);
        document.NgayHieuLuc = effectiveDate;
        document.TieuDe = title;
        document.GhiChu = factor == 1m
            ? "Giá dùng để đối chiếu và tính dự chi trong giai đoạn 30/11 - 06/12/2026."
            : "Giá khảo sát áp dụng trong tuần 23 - 29/11/2026.";
        document.IsActive = true;

        foreach (var definition in OperationalMealCatalog.Ingredients)
        {
            if (!ingredients.TryGetValue(definition.Code, out var ingredient))
            {
                continue;
            }

            document.GiaChiTiets.Add(new GiaHoiDong
            {
                NguyenLieuId = ingredient.Id,
                DonGia = RoundPrice(definition.MarketPrice * factor)
            });
        }
    }

    private async Task<int> CreateImportDocumentsAsync(
        DateOnly date,
        IReadOnlyCollection<(NguyenLieu ingredient, decimal quantity)> lines,
        IReadOnlyList<NhaCungCap> suppliers,
        Kho warehouse,
        string bepUserId,
        string note,
        IDictionary<(string Prefix, DateOnly Date), int> documentCountByDate)
    {
        var created = 0;
        foreach (var group in lines.GroupBy(x => GetSupplierIndex(x.ingredient)))
        {
            var supplier = suppliers[group.Key % suppliers.Count];
            var document = new PhieuNhapKho
            {
                NgayNhap = date,
                NhaCungCapId = supplier.Id,
                KhoId = warehouse.Id,
                NguoiGiao = supplier.NguoiLienHe,
                NguoiNhan = "Quản lý bếp",
                TrangThai = TrangThaiChungTu.DaKhoa,
                CreatedByUserId = bepUserId,
                CreatedAt = ToUtc(date.ToDateTime(new TimeOnly(5, 35))),
                LockedAt = ToUtc(date.ToDateTime(new TimeOnly(5, 55)))
            };
            document.SoPhieu = NextDocumentNumber(
                "PN",
                date,
                documentCountByDate);

            foreach (var (ingredient, quantity) in group)
            {
                if (quantity <= 0m)
                {
                    continue;
                }

                var unitPrice = GetMarketPrice(ingredient);
                var oldQuantity = ingredient.SoLuongTon;
                var oldValue = oldQuantity * ingredient.GiaBinhQuan;
                ingredient.SoLuongTon += quantity;
                ingredient.GiaBinhQuan = (oldValue + quantity * unitPrice)
                    / ingredient.SoLuongTon;
                document.ChiTiets.Add(new ChiTietNhapKho
                {
                    NguyenLieuId = ingredient.Id,
                    SoLuong = quantity,
                    DonGia = unitPrice,
                    HanSuDung = GetExpiryDate(ingredient, date)
                });
            }

            if (document.ChiTiets.Count > 0)
            {
                _context.PhieuNhapKhos.Add(document);
                created++;
            }
        }

        await _context.SaveChangesAsync();
        return created;
    }

    private async Task CreateSpiceReplenishmentAsync(
        DateOnly date,
        IReadOnlyDictionary<int, NguyenLieu> ingredients,
        IReadOnlyList<NhaCungCap> suppliers,
        Kho warehouse,
        string bepUserId,
        IDictionary<(string Prefix, DateOnly Date), int> documentCountByDate)
    {
        var existing = ingredients.Values
            .Where(x => x.NhomNguyenLieu?.StartsWith("Gia vị", StringComparison.Ordinal) == true)
            .Select(x =>
            {
                var quota = x.DinhMucThang ?? x.MucTonToiThieu * 2m;
                var target = quota * 0.35m + x.MucTonToiThieu;
                return (ingredient: x, quantity: RoundStock(Math.Max(0m, target - x.SoLuongTon)));
            })
            .Where(x => x.quantity > 0m)
            .ToList();
        if (existing.Count == 0)
        {
            return;
        }

        await CreateImportDocumentsAsync(
            date,
            existing,
            suppliers,
            warehouse,
            bepUserId,
            "Bổ sung gia vị đầu tháng",
            documentCountByDate);
    }

    private async Task CreateDraftImportAsync(
        DateOnly date,
        IReadOnlyDictionary<int, NguyenLieu> ingredients,
        NhaCungCap supplier,
        Kho warehouse,
        string bepUserId,
        IDictionary<(string Prefix, DateOnly Date), int> documentCountByDate)
    {
        var document = new PhieuNhapKho
        {
            SoPhieu = NextDocumentNumber("PN", date, documentCountByDate),
            NgayNhap = date,
            NhaCungCapId = supplier.Id,
            KhoId = warehouse.Id,
            NguoiGiao = supplier.NguoiLienHe,
            NguoiNhan = "Quản lý bếp",
            TrangThai = TrangThaiChungTu.Nhap,
            CreatedByUserId = bepUserId,
            CreatedAt = ToUtc(date.ToDateTime(new TimeOnly(16, 10)))
        };

        foreach (var ingredient in ingredients.Values
                     .Where(x => x.NhomNguyenLieu == "Lương thực")
                     .OrderBy(x => x.Id)
                     .Take(4))
        {
            var quantity = Math.Max(
                ingredient.MucTonToiThieu * 0.5m,
                (ingredient.DinhMucThang ?? ingredient.MucTonToiThieu) * 0.2m);
            document.ChiTiets.Add(new ChiTietNhapKho
            {
                NguyenLieuId = ingredient.Id,
                SoLuong = RoundStock(quantity),
                DonGia = GetMarketPrice(ingredient),
                HanSuDung = GetExpiryDate(ingredient, date)
            });
        }

        _context.PhieuNhapKhos.Add(document);
        await _context.SaveChangesAsync();
    }

    private void CreateIssueDocument(
        DateOnly date,
        IReadOnlyDictionary<int, decimal> requirements,
        IReadOnlyDictionary<int, NguyenLieu> ingredients,
        Kho warehouse,
        string bepUserId,
        IDictionary<(string Prefix, DateOnly Date), int> documentCountByDate)
    {
        var document = new PhieuXuatKho
        {
            SoPhieu = NextDocumentNumber("PX", date, documentCountByDate),
            NgayXuat = date,
            KhoId = warehouse.Id,
            NguoiNhan = "Tổ cấp dưỡng",
            MucDich = $"Xuất nguyên liệu ngày {date:dd/MM/yyyy} theo thực đơn và quân số",
            TrangThai = TrangThaiChungTu.DaKhoa,
            CreatedByUserId = bepUserId,
            CreatedAt = ToUtc(date.ToDateTime(new TimeOnly(5, 10))),
            LockedAt = ToUtc(date.ToDateTime(new TimeOnly(18, 20)))
        };

        foreach (var requirement in requirements.OrderBy(x => x.Key))
        {
            var ingredient = ingredients[requirement.Key];
            if (requirement.Value <= 0m)
            {
                continue;
            }

            if (ingredient.SoLuongTon < requirement.Value)
            {
                throw new InvalidOperationException(
                    $"Không đủ tồn {ingredient.TenNguyenLieu} ngày {date:dd/MM/yyyy}.");
            }

            ingredient.SoLuongTon -= requirement.Value;
            document.ChiTiets.Add(new ChiTietXuatKho
            {
                NguyenLieuId = ingredient.Id,
                SoLuong = requirement.Value,
                DonGiaVon = ingredient.GiaBinhQuan
            });
        }

        if (document.ChiTiets.Count == 0)
        {
            return;
        }

        _context.PhieuXuatKhos.Add(document);
    }

    private async Task<IReadOnlyDictionary<int, ReporterSnapshot>> BuildReporterMapAsync(
        IReadOnlyDictionary<string, string> users)
    {
        var units = await _context.DonVis.AsNoTracking().ToListAsync();
        var map = new Dictionary<int, ReporterSnapshot>();
        var emailByCode = new Dictionary<string, string>
        {
            ["TT"] = "trucban.trungtam@qlba.local",
            ["DBVB"] = "trucban.vebinh@qlba.local",
            ["H1"] = "trucban.he1@qlba.local",
            ["TB1"] = "trucban.tb1@qlba.local"
        };

        foreach (var unit in units)
        {
            var email = emailByCode[unit.MaDonVi];
            var user = await _context.Users
                .AsNoTracking()
                .SingleAsync(x => x.Email == email);
            map[unit.Id] = new ReporterSnapshot(
                user.HoTen,
                user.CapBac ?? string.Empty,
                user.ChucVu ?? string.Empty,
                unit.TenDonVi)
            {
                UserId = users[email]
            };
        }

        return map;
    }

    private static Dictionary<int, decimal> CalculateRequirements(
        ThucDonNgay day,
        IReadOnlyDictionary<(DateOnly, BuoiAn), decimal> eaten)
    {
        var requirements = new Dictionary<int, decimal>();
        foreach (var meal in day.Buois)
        {
            var servings = eaten.GetValueOrDefault((day.Ngay, meal.Buoi));
            if (servings <= 0m)
            {
                continue;
            }

            foreach (var line in meal.MonAns
                         .Where(x => x.MonAn is not null)
                         .SelectMany(x => x.MonAn!.NguyenLieuMonAns))
            {
                requirements[line.NguyenLieuId] =
                    requirements.GetValueOrDefault(line.NguyenLieuId)
                    + line.DinhLuongMotSuat * servings;
            }
        }

        return requirements
            .ToDictionary(x => x.Key, x => RoundStock(x.Value));
    }

    private static IReadOnlyList<AbsenceRule> BuildAbsenceRules() =>
    [
        A("TĐ-002", new DateOnly(2026, 11, 23), BuoiAn.Sang, "Dự giao ban đầu tuần"),
        A("TT-002", new DateOnly(2026, 11, 24), BuoiAn.Sang, "Đi công tác"),
        A("TT-002", new DateOnly(2026, 11, 24), BuoiAn.Trua, "Đi công tác"),
        A("TT-002", new DateOnly(2026, 11, 24), BuoiAn.Chieu, "Đi công tác"),
        A("ĐĐVB-002", new DateOnly(2026, 11, 24), BuoiAn.Chieu, "Trực ban đơn vị"),
        A("H1-001", new DateOnly(2026, 11, 25), BuoiAn.Sang, "Trực ban đêm"),
        A("TT-001", new DateOnly(2026, 11, 25), BuoiAn.Trua, "Khám bệnh tại bệnh viện"),
        A("ĐĐVB-001", new DateOnly(2026, 11, 26), BuoiAn.Sang, "Họp giao ban"),
        A("TĐ-001", new DateOnly(2026, 11, 26), BuoiAn.Chieu, "Tham gia huấn luyện ngoài đơn vị"),
        A("ĐĐVB-002", new DateOnly(2026, 11, 27), BuoiAn.Sang, "Nghỉ phép"),
        A("ĐĐVB-002", new DateOnly(2026, 11, 27), BuoiAn.Trua, "Nghỉ phép"),
        A("ĐĐVB-002", new DateOnly(2026, 11, 27), BuoiAn.Chieu, "Nghỉ phép"),
        A("TT-002", new DateOnly(2026, 11, 27), BuoiAn.Chieu, "Tiếp đoàn công tác"),
        A("ĐĐVB-002", new DateOnly(2026, 11, 28), BuoiAn.Sang, "Nghỉ phép"),
        A("ĐĐVB-002", new DateOnly(2026, 11, 28), BuoiAn.Trua, "Nghỉ phép"),
        A("ĐĐVB-002", new DateOnly(2026, 11, 28), BuoiAn.Chieu, "Nghỉ phép"),
        A("H1-002", new DateOnly(2026, 11, 28), BuoiAn.Trua, "Họp hội đồng thi đua"),
        A("TĐ-001", new DateOnly(2026, 11, 29), BuoiAn.Sang, "Về địa phương giải quyết việc gia đình"),
        A("TĐ-001", new DateOnly(2026, 11, 29), BuoiAn.Trua, "Về địa phương giải quyết việc gia đình"),
        A("TĐ-001", new DateOnly(2026, 11, 29), BuoiAn.Chieu, "Về địa phương giải quyết việc gia đình"),
        A("H1-001", new DateOnly(2026, 11, 29), BuoiAn.Chieu, "Trực ban cuối tuần"),
        A("H1-002", new DateOnly(2026, 11, 30), BuoiAn.Sang, "Khám sức khỏe định kỳ"),
        A("TĐ-002", new DateOnly(2026, 11, 30), BuoiAn.Trua, "Họp triển khai nhiệm vụ tháng 12"),
        A("TT-001", new DateOnly(2026, 12, 1), BuoiAn.Sang, "Bàn giao trực ban"),
        A("H1-001", new DateOnly(2026, 12, 1), BuoiAn.Trua, "Họp đơn vị"),
        A("TT-002", new DateOnly(2026, 12, 2), BuoiAn.Sang, "Đi công tác"),
        A("TT-002", new DateOnly(2026, 12, 2), BuoiAn.Trua, "Đi công tác"),
        A("TT-002", new DateOnly(2026, 12, 2), BuoiAn.Chieu, "Đi công tác"),
        A("ĐĐVB-002", new DateOnly(2026, 12, 2), BuoiAn.Chieu, "Trực ban đơn vị"),
        A("ĐĐVB-001", new DateOnly(2026, 12, 3), BuoiAn.Trua, "Họp chi bộ"),
        A("H1-002", new DateOnly(2026, 12, 3), BuoiAn.Chieu, "Nghỉ phép"),
        A("TĐ-001", new DateOnly(2026, 12, 4), BuoiAn.Sang, "Tham gia kiểm tra thể lực"),
        A("TT-001", new DateOnly(2026, 12, 4), BuoiAn.Chieu, "Tiếp đoàn công tác"),
        A("H1-001", new DateOnly(2026, 12, 5), BuoiAn.Sang, "Về quê giải quyết việc gia đình"),
        A("H1-001", new DateOnly(2026, 12, 5), BuoiAn.Trua, "Về quê giải quyết việc gia đình"),
        A("H1-001", new DateOnly(2026, 12, 5), BuoiAn.Chieu, "Về quê giải quyết việc gia đình"),
        A("ĐĐVB-001", new DateOnly(2026, 12, 5), BuoiAn.Chieu, "Trực ban đơn vị"),
        A("TĐ-002", new DateOnly(2026, 12, 6), BuoiAn.Sang, "Dự lễ chào cờ tại đơn vị kết nghĩa"),
        A("H1-002", new DateOnly(2026, 12, 6), BuoiAn.Chieu, "Nghỉ phép")
    ];

    private static AbsenceRule A(
        string personCode,
        DateOnly date,
        BuoiAn meal,
        string reason) =>
        new(personCode, date, meal, reason);

    private static decimal GetInventoryDifference(NguyenLieu ingredient, int index)
    {
        if ((index + ingredient.Id) % 4 == 0)
        {
            return 0m;
        }

        var group = ingredient.NhomNguyenLieu ?? string.Empty;
        if (group == "Thực phẩm tươi")
        {
            return 0.1m + ((index + ingredient.Id) % 4) * 0.1m;
        }

        if (group == "Rau củ")
        {
            return 0.2m + (index % 3) * 0.15m;
        }

        if (group.StartsWith("Gia vị", StringComparison.Ordinal))
        {
            return 0.02m + (index % 3) * 0.03m;
        }

        return (index % 2) * 0.25m;
    }

    private static DateOnly? GetExpiryDate(NguyenLieu ingredient, DateOnly importDate)
    {
        var group = ingredient.NhomNguyenLieu ?? string.Empty;
        var days = group switch
        {
            "Thực phẩm tươi" => 3,
            "Thực phẩm chế biến" => 7,
            "Rau củ" => 5,
            "Trái cây" => 4,
            "Gia vị tươi" => 7,
            "Lương thực" => 180,
            "Gia vị khô" => 240,
            "Đồ uống" => 120,
            _ => 60
        };
        return importDate.AddDays(days);
    }

    private static int GetSupplierIndex(NguyenLieu ingredient)
    {
        var group = ingredient.NhomNguyenLieu ?? string.Empty;
        return group is "Lương thực" or "Gia vị khô" ? 0 : 1;
    }

    private static decimal GetMarketPrice(NguyenLieu ingredient)
    {
        var definition = OperationalMealCatalog.Ingredients
            .FirstOrDefault(x => x.Code == ingredient.MaNguyenLieu);
        return definition?.MarketPrice ?? Math.Max(ingredient.GiaBinhQuan, 0m);
    }

    private static string NextDocumentNumber(
        string prefix,
        DateOnly date,
        IDictionary<(string Prefix, DateOnly Date), int> countByDate)
    {
        var key = (prefix, date);
        var count = countByDate.TryGetValue(key, out var current) ? current + 1 : 1;
        countByDate[key] = count;
        return $"{prefix}-{date:yyyyMMdd}-{count:000}";
    }

    private static TimeOnly GetUpdateTime(BuoiAn meal) => meal switch
    {
        BuoiAn.Sang => new TimeOnly(5, 15),
        BuoiAn.Trua => new TimeOnly(10, 15),
        BuoiAn.Chieu => new TimeOnly(16, 30),
        _ => new TimeOnly(5, 15)
    };

    private static DateTime ToUtc(DateTime localTime) =>
        TimeZoneInfo.ConvertTimeToUtc(
            DateTime.SpecifyKind(localTime, DateTimeKind.Unspecified),
            VietnamTimeZone);

    private static decimal RoundStock(decimal value) =>
        Math.Round(value, 3, MidpointRounding.AwayFromZero);

    private static decimal RoundPrice(decimal value) =>
        Math.Round(value / 500m, 0, MidpointRounding.AwayFromZero) * 500m;

    private static IEnumerable<DateOnly> EachDate(DateOnly fromDate, DateOnly toDate)
    {
        for (var date = fromDate; date <= toDate; date = date.AddDays(1))
        {
            yield return date;
        }
    }

    private sealed record AttendanceSeedResult(int Rows, int AbsentMeals);

    private sealed record InventorySeedResult(int ImportDocuments, int IssueDocuments);

    private sealed record AbsenceRule(
        string PersonCode,
        DateOnly Date,
        BuoiAn Meal,
        string Reason);
}

internal sealed class ReporterSnapshot
{
    public ReporterSnapshot(string hoTen, string capBac, string chucVu, string donVi)
    {
        HoTen = hoTen;
        CapBac = capBac;
        ChucVu = chucVu;
        DonVi = donVi;
    }

    public string HoTen { get; }
    public string CapBac { get; }
    public string ChucVu { get; }
    public string DonVi { get; }
    public string UserId { get; set; } = string.Empty;
}
