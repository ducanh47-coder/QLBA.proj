using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class WeeklyMenuServiceTests
{
    [Fact]
    public async Task CreateWeekAsync_CreatesSevenDaysAndThreeMeals()
    {
        await using var context = CreateContext();
        var service = new WeeklyMenuService(context);

        var week = await service.CreateWeekAsync(new DateOnly(2026, 11, 30), "user");

        Assert.Equal(new DateOnly(2026, 11, 30), week.TuNgay);
        Assert.Equal(new DateOnly(2026, 12, 6), week.DenNgay);
        Assert.Equal(7, week.Ngays.Count);
        Assert.All(week.Ngays, day => Assert.Equal(3, day.Buois.Count));
    }

    [Fact]
    public async Task CreateWeekAsync_RejectsDateThatIsNotMonday()
    {
        await using var context = CreateContext();
        var service = new WeeklyMenuService(context);

        var action = () => service.CreateWeekAsync(new DateOnly(2026, 12, 1), "user");

        var exception = await Assert.ThrowsAsync<ArgumentException>(action);
        Assert.Contains("thứ Hai", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UpdateWeekAsync_RejectsLockedMenu()
    {
        await using var context = CreateContext();
        var week = new ThucDonTuan
        {
            TuNgay = new DateOnly(2026, 11, 30),
            DenNgay = new DateOnly(2026, 12, 6),
            TrangThai = TrangThaiThucDon.DaKhoa,
            NguoiLapId = "user",
            CreatedAt = DateTime.UtcNow
        };
        context.ThucDonTuans.Add(week);
        await context.SaveChangesAsync();
        var service = new WeeklyMenuService(context);

        var action = () => service.UpdateWeekAsync(
            new UpdateWeeklyMenuRequest(week.Id, []),
            "user");

        await Assert.ThrowsAsync<InvalidOperationException>(action);
    }

    [Fact]
    public async Task CreateWeekAsync_SuggestsRiceAndRequiredDishCountsForEachMeal()
    {
        await using var context = CreateContext();
        var category = new LoaiMonAn
        {
            MaLoaiMon = "MON-CHINH",
            TenLoaiMon = "Cơm",
            ThuTu = 1
        };
        var meat = new LoaiMonAn { MaLoaiMon = "MON-MAN", TenLoaiMon = "Món mặn", ThuTu = 2 };
        var vegetable = new LoaiMonAn { MaLoaiMon = "RAU", TenLoaiMon = "Món rau", ThuTu = 3 };
        var soup = new LoaiMonAn { MaLoaiMon = "CANH", TenLoaiMon = "Món canh", ThuTu = 4 };
        var dessert = new LoaiMonAn
        {
            MaLoaiMon = "TRANG-MIENG",
            TenLoaiMon = "Tráng miệng",
            ThuTu = 5
        };
        context.LoaiMonAns.AddRange(category, meat, vegetable, soup, dessert);
        context.MonAns.Add(new MonAn { MaMon = "COM", TenMonAn = "Cơm tẻ", LoaiMonAn = category });
        for (var index = 1; index <= 3; index++)
        {
            context.MonAns.Add(new MonAn
            {
                MaMon = $"MAN-{index}",
                TenMonAn = $"Món mặn {index}",
                LoaiMonAn = meat
            });
        }
        for (var index = 1; index <= 2; index++)
        {
            context.MonAns.Add(new MonAn
            {
                MaMon = $"RAU-{index}",
                TenMonAn = $"Món rau {index}",
                LoaiMonAn = vegetable
            });
        }
        context.MonAns.Add(new MonAn { MaMon = "CANH", TenMonAn = "Canh", LoaiMonAn = soup });
        context.MonAns.Add(new MonAn { MaMon = "TRANG", TenMonAn = "Tráng miệng", LoaiMonAn = dessert });
        await context.SaveChangesAsync();
        var service = new WeeklyMenuService(context);

        var week = await service.CreateWeekAsync(new DateOnly(2026, 11, 30), "user");

        Assert.All(week.Ngays, day =>
        {
            Assert.Equal(4, day.Buois.Single(x => x.Buoi == BuoiAn.Sang).MonAns.Count);
            Assert.Equal(8, day.Buois.Single(x => x.Buoi == BuoiAn.Trua).MonAns.Count);
            Assert.Equal(8, day.Buois.Single(x => x.Buoi == BuoiAn.Chieu).MonAns.Count);
            Assert.All(day.Buois, meal => Assert.Contains(
                meal.MonAns,
                item => item.MonAn?.MaMon == "COM"));
        });
    }

    [Fact]
    public async Task GetWeeksAsync_FiltersByMonthAndYear()
    {
        await using var context = CreateContext();
        context.ThucDonTuans.AddRange(
            new ThucDonTuan
            {
                TuNgay = new DateOnly(2026, 11, 30),
                DenNgay = new DateOnly(2026, 12, 6),
                NguoiLapId = "user",
                CreatedAt = DateTime.UtcNow
            },
            new ThucDonTuan
            {
                TuNgay = new DateOnly(2026, 12, 7),
                DenNgay = new DateOnly(2026, 12, 13),
                NguoiLapId = "user",
                CreatedAt = DateTime.UtcNow
            });
        await context.SaveChangesAsync();
        var service = new WeeklyMenuService(context);

        var weeks = await service.GetWeeksAsync(2026, 12);

        Assert.Equal(2, weeks.Count);
    }

    [Fact]
    public async Task UpdateWeekAsync_PreservesDishRowOrder()
    {
        await using var context = CreateContext();
        var category = new LoaiMonAn
        {
            MaLoaiMon = "MON-MAN",
            TenLoaiMon = "Món mặn"
        };
        var firstDish = new MonAn { MaMon = "A", TenMonAn = "Món A", LoaiMonAn = category };
        var secondDish = new MonAn { MaMon = "B", TenMonAn = "Món B", LoaiMonAn = category };
        var week = new ThucDonTuan
        {
            TuNgay = new DateOnly(2026, 11, 30),
            DenNgay = new DateOnly(2026, 12, 6),
            NguoiLapId = "user",
            CreatedAt = DateTime.UtcNow,
            Ngays =
            [
                new ThucDonNgay
                {
                    Ngay = new DateOnly(2026, 11, 30),
                    Buois =
                    [
                        new ThucDonBuoi
                        {
                            Buoi = BuoiAn.Trua,
                            MonAns =
                            [
                                new MonAnTrongBuoi { MonAn = firstDish },
                                new MonAnTrongBuoi { MonAn = secondDish }
                            ]
                        }
                    ]
                }
            ]
        };
        context.ThucDonTuans.Add(week);
        await context.SaveChangesAsync();
        var service = new WeeklyMenuService(context);

        await service.UpdateWeekAsync(
            new UpdateWeeklyMenuRequest(
                week.Id,
                [
                    new UpdateMenuDayRequest(
                        new DateOnly(2026, 11, 30),
                        false,
                        null,
                        null,
                        [
                            new UpdateMenuMealRequest(
                                BuoiAn.Trua,
                                100m,
                                [secondDish.Id, firstDish.Id])
                        ])
                ]),
            "user");

        var saved = await context.MonAnTrongBuois
            .Where(x => x.ThucDonBuoi!.ThucDonNgay!.ThucDonTuanId == week.Id)
            .OrderBy(x => x.ThuTu)
            .Select(x => x.MonAn!.MaMon)
            .ToListAsync();
        Assert.Equal(["B", "A"], saved);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(options);
    }
}
