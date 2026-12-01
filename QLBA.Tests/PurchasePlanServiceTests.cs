using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class PurchasePlanServiceTests
{
    [Fact]
    public async Task GenerateAsync_AggregatesRecipeQuantitiesAndFlagsMissingPrice()
    {
        await using var context = CreateContext();
        var unit = new DonViTinh
        {
            MaDonViTinh = "KG",
            TenDonViTinh = "Ki-lô-gam",
            ChoPhepSoLe = true
        };
        var ingredient = new NguyenLieu
        {
            MaNguyenLieu = "NL-01",
            TenNguyenLieu = "Thịt lợn",
            DonViTinh = unit,
            IsActive = true
        };
        var dish = new MonAn
        {
            MaMon = "MA-01",
            TenMonAn = "Thịt kho",
            IsActive = true,
            NguyenLieuMonAns =
            [
                new NguyenLieuMonAn
                {
                    NguyenLieu = ingredient,
                    DinhLuongMotSuat = 0.2m
                }
            ]
        };
        var week = new ThucDonTuan
        {
            TuNgay = new DateOnly(2026, 11, 30),
            DenNgay = new DateOnly(2026, 12, 6),
            NguoiLapId = "user",
            CreatedAt = DateTime.UtcNow
        };
        week.Ngays.Add(new ThucDonNgay
        {
            Ngay = week.TuNgay,
            Buois =
            [
                new ThucDonBuoi
                {
                    Buoi = BuoiAn.Trua,
                    SoSuatDuKien = 50m,
                    MonAns =
                    [
                        new MonAnTrongBuoi { MonAn = dish }
                    ]
                }
            ]
        });
        context.ThucDonTuans.Add(week);
        await context.SaveChangesAsync();

        var service = new PurchasePlanService(
            context,
            new PurchasePlanCalculator(),
            new PriceResolutionService(context));

        var plan = await service.GenerateAsync(week.Id, "user");

        var line = Assert.Single(plan.ChiTiets);
        Assert.Equal(10m, line.SoLuongCanMua);
        Assert.True(line.ThieuGia);
        Assert.Equal(0m, line.DonGiaDuKien);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(options);
    }
}
