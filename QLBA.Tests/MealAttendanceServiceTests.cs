using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class MealAttendanceServiceTests
{
    [Fact]
    public async Task InitializeMonth_Creates_Three_Meals_For_Each_Active_Person()
    {
        await using var context = CreateContext();
        var unit = AddUnit(context, "H1");
        var standard = AddStandard(context);
        AddPerson(context, unit, standard, "HSQ-01", isActive: true);
        AddPerson(context, unit, standard, "HSQ-02", isActive: false);
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var month = await service.InitializeMonthAsync(2026, 9, "admin");

        Assert.Equal(30 * 3, await context.ChamComs.CountAsync(x => x.KyChamComId == month.Id));
        Assert.All(await context.ChamComs.ToListAsync(), item => Assert.True(item.CoAn));
    }

    [Fact]
    public async Task InitializeMonth_Applies_Unit_Scope()
    {
        await using var context = CreateContext();
        var unitA = AddUnit(context, "H1");
        var unitB = AddUnit(context, "TB1");
        var standard = AddStandard(context);
        AddPerson(context, unitA, standard, "H1-01", isActive: true);
        AddPerson(context, unitB, standard, "TB1-01", isActive: true);
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var month = await service.InitializeMonthAsync(2026, 9, "trucban", unitA.Id);
        var personIds = await context.ChamComs
            .Where(x => x.KyChamComId == month.Id)
            .Select(x => x.QuanNhanId)
            .Distinct()
            .ToListAsync();

        Assert.Single(personIds);
        Assert.Equal("H1-01", await context.QuanNhans
            .Where(x => x.Id == personIds[0])
            .Select(x => x.MaQuanNhan)
            .SingleAsync());
    }

    [Fact]
    public async Task QuickMark_Updates_Only_Selected_Meals_And_Range()
    {
        await using var context = CreateContext();
        var unit = AddUnit(context, "H1");
        var standard = AddStandard(context);
        var person = AddPerson(context, unit, standard, "HSQ-01", isActive: true);
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var month = await service.InitializeMonthAsync(2026, 9, "admin");

        var affected = await service.QuickMarkAsync(
            new QuickMarkMealRequest(
                month.Id,
                person.Id,
                new DateOnly(2026, 9, 1),
                new DateOnly(2026, 9, 5),
                Breakfast: false,
                Lunch: true,
                Dinner: true,
                CoAn: false,
                Reason: "Đi công tác",
                Reporter: new ReporterSnapshot(
                    "Nguyễn Văn A",
                    "Thượng úy",
                    "Trực ban",
                    "Hệ 1")),
            scopedDonViId: null);

        Assert.Equal(10, affected);
        Assert.Equal(
            10,
            await context.ChamComs.CountAsync(x =>
                x.QuanNhanId == person.Id
                && !x.CoAn
                && x.LyDo == "Đi công tác"
                && x.NguoiBaoCaoCapBac == "Thượng úy"
                && x.NguoiBaoCaoChucVu == "Trực ban"
                && x.Ngay >= new DateOnly(2026, 9, 1)
                && x.Ngay <= new DateOnly(2026, 9, 5)));
        Assert.True(await context.ChamComs.AnyAsync(x =>
            x.QuanNhanId == person.Id
            && x.Ngay == new DateOnly(2026, 9, 6)
            && x.Buoi == BuoiAn.Trua
            && x.CoAn));
    }

    [Fact]
    public async Task QuickMark_Rejects_Person_Outside_Scoped_Unit()
    {
        await using var context = CreateContext();
        var unitA = AddUnit(context, "H1");
        var unitB = AddUnit(context, "TB1");
        var standard = AddStandard(context);
        var person = AddPerson(context, unitB, standard, "TB1-01", isActive: true);
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var month = await service.InitializeMonthAsync(2026, 9, "admin");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.QuickMarkAsync(
                new QuickMarkMealRequest(
                    month.Id,
                    person.Id,
                    new DateOnly(2026, 9, 1),
                    new DateOnly(2026, 9, 2),
                    Breakfast: true,
                    Lunch: true,
                    Dinner: false,
                    CoAn: false,
                    Reason: "Về đơn vị",
                    Reporter: new ReporterSnapshot(
                        "Nguyễn Văn A",
                        "Thượng úy",
                        "Trực ban",
                        "Hệ 1")),
                scopedDonViId: unitA.Id));
    }

    [Fact]
    public async Task QuickMark_Rejects_Breakfast_Change_For_Today_Before_Noon()
    {
        await using var context = CreateContext();
        var unit = AddUnit(context, "H1");
        var standard = AddStandard(context);
        var person = AddPerson(context, unit, standard, "HSQ-01", isActive: true);
        await context.SaveChangesAsync();

        var timeProvider = new FixedTimeProvider(
            new DateTimeOffset(2026, 11, 27, 5, 0, 0, TimeSpan.Zero));
        var service = new MealAttendanceService(context, timeProvider);
        var month = await service.InitializeMonthAsync(2026, 11, "admin");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.QuickMarkAsync(
                new QuickMarkMealRequest(
                    month.Id,
                    person.Id,
                    new DateOnly(2026, 11, 27),
                    new DateOnly(2026, 11, 27),
                    Breakfast: true,
                    Lunch: false,
                    Dinner: false,
                    CoAn: false,
                    Reason: "Không ăn sáng",
                    Reporter: new ReporterSnapshot(
                        "Nguyễn Văn A",
                        "Thượng úy",
                        "Trực ban",
                        "Hệ 1")),
                scopedDonViId: null));

        Assert.Contains("bữa trưa", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(options);
    }

    private static MealAttendanceService CreateService(ApplicationDbContext context)
    {
        return new MealAttendanceService(
            context,
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 27, 12, 0, 0, TimeSpan.Zero)));
    }

    private static DonVi AddUnit(ApplicationDbContext context, string code)
    {
        var unit = new DonVi
        {
            MaDonVi = code,
            TenDonVi = code,
            CapDonVi = "Đơn vị"
        };
        context.DonVis.Add(unit);
        return unit;
    }

    private static TieuChuanAn AddStandard(ApplicationDbContext context)
    {
        var standard = new TieuChuanAn
        {
            MaTieuChuan = $"TC-{Guid.NewGuid():N}",
            TenTieuChuan = "Học viên",
            MucTienNgay = 101_000m,
            MucDongCoBanNgay = 72_000m,
            HieuLucTu = new DateOnly(2026, 1, 1)
        };
        context.TieuChuanAns.Add(standard);
        return standard;
    }

    private static QuanNhan AddPerson(
        ApplicationDbContext context,
        DonVi unit,
        TieuChuanAn standard,
        string code,
        bool isActive)
    {
        var person = new QuanNhan
        {
            MaQuanNhan = code,
            HoTen = code,
            DonVi = unit,
            DonViId = unit.Id,
            LoaiDoiTuong = LoaiDoiTuongAn.HocVienSiQuan,
            TieuChuanAn = standard,
            TieuChuanAnId = standard.Id,
            IsActive = isActive,
            NgayVaoDonVi = new DateOnly(2026, 1, 1)
        };
        context.QuanNhans.Add(person);
        return person;
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
