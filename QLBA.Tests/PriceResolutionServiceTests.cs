using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class PriceResolutionServiceTests
{
    [Fact]
    public async Task GetPriceAsync_UsesLatestDocumentEffectiveOnDate()
    {
        await using var context = CreateContext();
        var ingredient = AddIngredient(context);
        AddPrice(context, ingredient, new DateOnly(2026, 11, 1), 100_000m);
        AddPrice(context, ingredient, new DateOnly(2026, 12, 1), 125_000m);
        await context.SaveChangesAsync();

        var service = new PriceResolutionService(context);

        var price = await service.GetPriceAsync(
            ingredient.Id,
            new DateOnly(2026, 12, 15));

        Assert.Equal(125_000m, price);
    }

    [Fact]
    public async Task GetPriceAsync_RejectsIngredientWithoutEffectivePrice()
    {
        await using var context = CreateContext();
        var ingredient = AddIngredient(context);
        AddPrice(context, ingredient, new DateOnly(2026, 12, 1), 125_000m);
        await context.SaveChangesAsync();

        var service = new PriceResolutionService(context);

        var action = () => service.GetPriceAsync(
            ingredient.Id,
            new DateOnly(2026, 11, 30));

        await Assert.ThrowsAsync<InvalidOperationException>(action);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(options);
    }

    private static NguyenLieu AddIngredient(ApplicationDbContext context)
    {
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
        context.NguyenLieus.Add(ingredient);
        return ingredient;
    }

    private static void AddPrice(
        ApplicationDbContext context,
        NguyenLieu ingredient,
        DateOnly effectiveDate,
        decimal price)
    {
        var document = new VanBanGia
        {
            SoVanBan = $"VB-{effectiveDate:yyyyMMdd}",
            CoQuanBanHanh = "Hội đồng giá",
            NgayBanHanh = effectiveDate.AddDays(-2),
            NgayHieuLuc = effectiveDate,
            TieuDe = "Bảng giá thử nghiệm",
            IsActive = true
        };
        context.GiaHoiDongs.Add(new GiaHoiDong
        {
            VanBanGia = document,
            NguyenLieu = ingredient,
            DonGia = price
        });
    }
}
