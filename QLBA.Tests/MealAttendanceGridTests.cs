using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class MealAttendanceGridTests
{
    [Fact]
    public async Task GetMonthGridAsync_ReturnsMealColumnsDailyAndPersonalTotals()
    {
        await using var context = CreateContext();
        var person = await SeedPersonAsync(context);
        var service = CreateService(
            context,
            new DateTimeOffset(2026, 11, 20, 12, 0, 0, TimeSpan.Zero));
        var month = await service.InitializeMonthAsync(2026, 11, "admin");
        var firstDayRows = await context.ChamComs
            .Where(x => x.KyChamComId == month.Id
                && x.QuanNhanId == person.Id
                && x.Ngay == new DateOnly(2026, 11, 1))
            .ToListAsync();
        firstDayRows.Single(x => x.Buoi == BuoiAn.Sang).CoAn = false;
        await context.SaveChangesAsync();

        var grid = await service.GetMonthGridAsync(2026, 11, donViId: null);

        Assert.Equal(30, grid.Days.Count);
        var day = grid.Days.Single(x => x.Date == new DateOnly(2026, 11, 1));
        Assert.Equal(2, day.TotalServings);
        Assert.Equal(3, day.Meals.Count);
        var row = Assert.Single(grid.Persons);
        Assert.Equal(29, row.BreakfastTotal);
        Assert.Equal(30, row.LunchTotal);
        Assert.Equal(30, row.DinnerTotal);
    }

    [Fact]
    public void GetMealDeadline_UsesSixElevenAndSeventeenThirty()
    {
        var date = new DateOnly(2026, 11, 30);

        Assert.Equal(
            new DateTime(2026, 11, 30, 6, 0, 0),
            MealSchedule.GetMealDeadline(date, BuoiAn.Sang));
        Assert.Equal(
            new DateTime(2026, 11, 30, 11, 0, 0),
            MealSchedule.GetMealDeadline(date, BuoiAn.Trua));
        Assert.Equal(
            new DateTime(2026, 11, 30, 17, 30, 0),
            MealSchedule.GetMealDeadline(date, BuoiAn.Chieu));
    }

    [Fact]
    public async Task UpdateMealAsync_RequiresReasonWhenCuttingAndLocksPastMeal()
    {
        await using var context = CreateContext();
        var person = await SeedPersonAsync(context);
        var service = CreateService(
            context,
            new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.Zero));
        var month = await service.InitializeMonthAsync(2026, 11, "admin");
        var reporter = new ReporterSnapshot("Trực ban", "Thượng úy", "Trực ban", "Hệ 1");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.UpdateMealAsync(
                new UpdateMealAttendanceRequest(
                    month.Id,
                    person.Id,
                    new DateOnly(2026, 11, 2),
                    BuoiAn.Chieu,
                    CoAn: false,
                    Reason: " ",
                    reporter),
                scopedDonViId: null));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.UpdateMealAsync(
                new UpdateMealAttendanceRequest(
                    month.Id,
                    person.Id,
                    new DateOnly(2026, 11, 1),
                    BuoiAn.Trua,
                    CoAn: false,
                    Reason: "Vắng",
                    reporter),
                scopedDonViId: null));
    }

    [Fact]
    public void GetNextMealStart_UpdatesBeforeMealCanStartAtThatMeal()
    {
        Assert.Equal(
            new DateTime(2026, 11, 30, 11, 0, 0),
            MealSchedule.GetNextMealStart(new DateTime(2026, 11, 30, 7, 0, 0)));
        Assert.Equal(
            new DateTime(2026, 12, 1, 6, 0, 0),
            MealSchedule.GetNextMealStart(new DateTime(2026, 11, 30, 18, 0, 0)));
    }

    [Fact]
    public async Task GetMonthGridAsync_HidesMealsAfterPersonLeavesUnitHistory()
    {
        await using var context = CreateContext();
        var person = await SeedPersonAsync(context);
        context.LichSuQuanNhanDonVis.Add(new LichSuQuanNhanDonVi
        {
            QuanNhanId = person.Id,
            DonViId = person.DonViId,
            TuThoiDiem = new DateTime(2026, 1, 1, 0, 0, 0),
            DenThoiDiem = new DateTime(2026, 11, 2, 7, 0, 0)
        });
        await context.SaveChangesAsync();
        var service = CreateService(
            context,
            new DateTimeOffset(2026, 11, 20, 12, 0, 0, TimeSpan.Zero));
        await service.InitializeMonthAsync(2026, 11, "admin");

        var grid = await service.GetMonthGridAsync(2026, 11, donViId: null);

        var row = Assert.Single(grid.Persons);
        Assert.True(row.Cells.ContainsKey((new DateOnly(2026, 11, 2), BuoiAn.Sang)));
        Assert.False(row.Cells.ContainsKey((new DateOnly(2026, 11, 2), BuoiAn.Trua)));
        Assert.False(row.Cells.ContainsKey((new DateOnly(2026, 11, 3), BuoiAn.Sang)));
    }

    [Fact]
    public async Task SyncPersonForOpenMonthsAsync_StartsNewPersonAtNextMeal()
    {
        await using var context = CreateContext();
        var first = await SeedPersonAsync(context);
        var service = CreateService(
            context,
            new DateTimeOffset(2026, 11, 30, 7, 0, 0, TimeSpan.Zero));
        var month = await service.InitializeMonthAsync(2026, 11, "admin");
        var unit = await context.DonVis.SingleAsync();
        var standard = await context.TieuChuanAns.SingleAsync();
        var newcomer = new QuanNhan
        {
            MaQuanNhan = "H1-002",
            HoTen = "Trần Văn Bình",
            DonViId = unit.Id,
            TieuChuanAnId = standard.Id,
            DangDongTien = false,
            IsActive = true,
            NgayVaoDonVi = new DateOnly(2026, 11, 30)
        };
        context.QuanNhans.Add(newcomer);
        await context.SaveChangesAsync();

        await service.SyncPersonForOpenMonthsAsync(
            newcomer.Id,
            new DateTime(2026, 11, 30, 7, 0, 0));

        var rows = await context.ChamComs
            .Where(x => x.KyChamComId == month.Id && x.QuanNhanId == newcomer.Id)
            .ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.DoesNotContain(rows, x => x.Buoi == BuoiAn.Sang);
        Assert.Equal(new DateOnly(2026, 11, 30), rows.Min(x => x.Ngay));
        Assert.DoesNotContain(rows, x => x.QuanNhanId == first.Id && x.Ngay == new DateOnly(2026, 11, 30) && x.Buoi == BuoiAn.Sang && !x.CoAn);
    }

    [Fact]
    public async Task StopPersonFromAsync_CutsOnlyMealsAtOrAfterNextMeal()
    {
        await using var context = CreateContext();
        var person = await SeedPersonAsync(context);
        var service = CreateService(
            context,
            new DateTimeOffset(2026, 11, 2, 7, 0, 0, TimeSpan.Zero));
        var month = await service.InitializeMonthAsync(2026, 11, "admin");

        await service.StopPersonFromAsync(
            person.Id,
            new DateTime(2026, 11, 2, 7, 0, 0),
            "Rời danh sách",
            new ReporterSnapshot("Quản lý", "Đại úy", "Quản lý bếp", "Trung tâm"));

        var day = await context.ChamComs
            .Where(x => x.KyChamComId == month.Id
                && x.QuanNhanId == person.Id
                && x.Ngay == new DateOnly(2026, 11, 2))
            .OrderBy(x => x.Buoi)
            .ToListAsync();
        Assert.True(day.Single(x => x.Buoi == BuoiAn.Sang).CoAn);
        Assert.False(day.Single(x => x.Buoi == BuoiAn.Trua).CoAn);
        Assert.False(day.Single(x => x.Buoi == BuoiAn.Chieu).CoAn);
        Assert.DoesNotContain(await context.ChamComs
            .Where(x => x.KyChamComId == month.Id
                && x.QuanNhanId == person.Id
                && x.Ngay > new DateOnly(2026, 11, 2))
            .ToListAsync(), x => x.CoAn);
    }

    [Fact]
    public async Task GetMonthGridAsync_UsesCurrentUnitWhenPersonHasNoHistory()
    {
        await using var context = CreateContext();
        var person = await SeedPersonAsync(context);
        var service = CreateService(context,
            new DateTimeOffset(2026, 10, 31, 0, 0, 0, TimeSpan.Zero));
        await service.InitializeMonthAsync(2026, 11, "admin");

        var grid = await service.GetMonthGridAsync(2026, 11, person.DonViId);

        var row = Assert.Single(grid.Persons);
        Assert.Equal(90, row.Cells.Count);
        Assert.All(row.Cells.Values, cell => Assert.True(cell.CanEdit));
        Assert.Empty((await service.GetMonthGridAsync(2026, 11, person.DonViId + 1)).Persons);
    }

    private static MealAttendanceService CreateService(
        ApplicationDbContext context,
        DateTimeOffset localNow)
    {
        return new MealAttendanceService(
            context,
            new FixedTimeProvider(localNow, TimeZoneInfo.CreateCustomTimeZone(
                "QLBA-Test",
                TimeSpan.Zero,
                "QLBA-Test",
                "QLBA-Test")));
    }

    private static async Task<QuanNhan> SeedPersonAsync(ApplicationDbContext context)
    {
        var unit = new DonVi
        {
            MaDonVi = "H1",
            TenDonVi = "Hệ 1",
            CapDonVi = "Hệ"
        };
        var standard = new TieuChuanAn
        {
            MaTieuChuan = "TC-01",
            TenTieuChuan = "Cơ bản",
            MucTienNgay = 100_000m,
            MucDongCoBanNgay = 72_000m,
            HieuLucTu = new DateOnly(2026, 1, 1),
            IsActive = true
        };
        var person = new QuanNhan
        {
            MaQuanNhan = "H1-001",
            HoTen = "Nguyễn Văn An",
            DonVi = unit,
            TieuChuanAn = standard,
            DangDongTien = true,
            IsActive = true,
            NgayVaoDonVi = new DateOnly(2026, 1, 1)
        };
        context.QuanNhans.Add(person);
        await context.SaveChangesAsync();
        return person;
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}")
            .Options;
        return new ApplicationDbContext(options);
    }

    private sealed class FixedTimeProvider(
        DateTimeOffset utcNow,
        TimeZoneInfo localTimeZone) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;

        public override TimeZoneInfo LocalTimeZone => localTimeZone;
    }
}
