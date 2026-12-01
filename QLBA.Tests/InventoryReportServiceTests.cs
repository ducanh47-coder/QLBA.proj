using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class InventoryReportServiceTests
{
    [Fact]
    public async Task GetAsync_GroupsBlankCategoryAndSumsStockValue()
    {
        await using var context = CreateContext();
        context.NguyenLieus.AddRange(
            CreateIngredient("A", "Gạo", null, 10m, 20_000m),
            CreateIngredient("B", "Muối", "", 2m, 5_000m));
        await context.SaveChangesAsync();
        var service = new InventoryReportService(context);

        var result = await service.GetAsync(groupName: null, lowStockOnly: false);

        var group = Assert.Single(result.Groups);
        Assert.Equal("Chưa phân nhóm", group.Name);
        Assert.Equal(2, group.IngredientCount);
        Assert.Equal(210_000m, group.TotalValue);
        Assert.Equal(210_000m, result.TotalValue);
    }

    [Fact]
    public async Task GetAsync_LowStockOnlyKeepsOnlyLowStockIngredients()
    {
        await using var context = CreateContext();
        context.NguyenLieus.AddRange(
            CreateIngredient("A", "Gạo", "Lương thực", 10m, 20_000m, minimum: 5m),
            CreateIngredient("B", "Muối", "Gia vị", 2m, 5_000m, minimum: 3m));
        await context.SaveChangesAsync();
        var service = new InventoryReportService(context);

        var result = await service.GetAsync(groupName: null, lowStockOnly: true);

        var item = Assert.Single(result.Groups.SelectMany(x => x.Ingredients));
        Assert.Equal("Muối", item.Name);
        Assert.True(item.IsLowStock);
        Assert.Equal(1, result.LowStockCount);
    }

    [Fact]
    public async Task GetAsync_FiltersByNormalizedGroupName()
    {
        await using var context = CreateContext();
        context.NguyenLieus.AddRange(
            CreateIngredient("A", "Gạo", "Lương thực", 10m, 20_000m),
            CreateIngredient("B", "Muối", "Gia vị", 2m, 5_000m));
        await context.SaveChangesAsync();
        var service = new InventoryReportService(context);

        var result = await service.GetAsync(groupName: "  Gia vị  ", lowStockOnly: false);

        var group = Assert.Single(result.Groups);
        Assert.Equal("Gia vị", group.Name);
        Assert.Single(group.Ingredients);
    }

    private static NguyenLieu CreateIngredient(
        string code,
        string name,
        string? group,
        decimal quantity,
        decimal averagePrice,
        decimal minimum = 0m)
    {
        return new NguyenLieu
        {
            MaNguyenLieu = code,
            TenNguyenLieu = name,
            NhomNguyenLieu = group,
            DonViTinh = new DonViTinh
            {
                MaDonViTinh = $"U-{code}",
                TenDonViTinh = "kg"
            },
            SoLuongTon = quantity,
            MucTonToiThieu = minimum,
            GiaBinhQuan = averagePrice,
            IsActive = true
        };
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}")
            .Options;
        return new ApplicationDbContext(options);
    }
}
