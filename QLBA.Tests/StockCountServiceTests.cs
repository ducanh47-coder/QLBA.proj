using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class StockCountServiceTests
{
    [Fact]
    public async Task CreateDraftAsync_DoesNotChangeCurrentStock()
    {
        await using var context = await SeedAsync(quantity: 10m);
        var ingredient = await context.NguyenLieus.SingleAsync();
        var service = new StockCountService(context);

        var document = await service.CreateDraftAsync(
            new CreateStockCountRequest(
                new DateOnly(2026, 11, 27),
                "Thủ kho",
                "Kiểm kê cuối ngày",
                [new StockCountLineRequest(ingredient.Id, 8m)]),
            "user");

        var savedIngredient = await context.NguyenLieus.SingleAsync();
        Assert.Equal(10m, savedIngredient.SoLuongTon);
        Assert.Equal(TrangThaiKiemKe.Nhap, document.TrangThai);
        Assert.Equal(-2m, Assert.Single(document.ChiTiets).ChenhLech);
    }

    [Fact]
    public async Task UpdateDraftAsync_ChangesActualCountButNotStock()
    {
        await using var context = await SeedAsync(quantity: 10m);
        var ingredient = await context.NguyenLieus.SingleAsync();
        var service = new StockCountService(context);
        var document = await service.CreateDraftAsync(
            new CreateStockCountRequest(
                new DateOnly(2026, 11, 27),
                "Thủ kho",
                null,
                [new StockCountLineRequest(ingredient.Id, 8m)]),
            "user");

        await service.UpdateDraftAsync(
            document.Id,
            [new StockCountLineRequest(ingredient.Id, 6m)],
            "user");

        var saved = await context.PhieuKiemKes
            .Include(x => x.ChiTiets)
            .SingleAsync(x => x.Id == document.Id);
        Assert.Equal(6m, saved.ChiTiets.Single().SoLuongThucTe);
        Assert.Equal(-4m, saved.ChiTiets.Single().ChenhLech);
        Assert.Equal(10m, (await context.NguyenLieus.SingleAsync()).SoLuongTon);
    }

    [Fact]
    public async Task ConfirmAsync_UpdatesStockAndAuditFields()
    {
        await using var context = await SeedAsync(quantity: 10m);
        var ingredient = await context.NguyenLieus.SingleAsync();
        var service = new StockCountService(context);
        var document = await service.CreateDraftAsync(
            new CreateStockCountRequest(
                new DateOnly(2026, 11, 27),
                "Thủ kho",
                null,
                [new StockCountLineRequest(ingredient.Id, 8m)]),
            "user");

        await service.ConfirmAsync(document.Id, "manager");

        var savedIngredient = await context.NguyenLieus.SingleAsync();
        var savedDocument = await context.PhieuKiemKes.SingleAsync();
        Assert.Equal(8m, savedIngredient.SoLuongTon);
        Assert.Equal(TrangThaiKiemKe.DaXacNhan, savedDocument.TrangThai);
        Assert.Equal("manager", savedDocument.ConfirmedByUserId);
        Assert.NotNull(savedDocument.ConfirmedAt);
    }

    [Fact]
    public async Task ConfirmAsync_RejectsSecondConfirmation()
    {
        await using var context = await SeedAsync(quantity: 10m);
        var ingredient = await context.NguyenLieus.SingleAsync();
        var service = new StockCountService(context);
        var document = await service.CreateDraftAsync(
            new CreateStockCountRequest(
                new DateOnly(2026, 11, 27),
                "Thủ kho",
                null,
                [new StockCountLineRequest(ingredient.Id, 8m)]),
            "user");
        await service.ConfirmAsync(document.Id, "manager");

        var action = () => service.ConfirmAsync(document.Id, "manager");

        await Assert.ThrowsAsync<InvalidOperationException>(action);
    }

    private static async Task<ApplicationDbContext> SeedAsync(decimal quantity)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}")
            .Options;
        var context = new ApplicationDbContext(options);
        var unit = new DonViTinh
        {
            MaDonViTinh = "KG",
            TenDonViTinh = "kg"
        };
        context.Khos.Add(new Kho
        {
            MaKho = "KHO-01",
            TenKho = "Kho trung tâm",
            IsActive = true
        });
        context.NguyenLieus.Add(new NguyenLieu
        {
            MaNguyenLieu = "NL-01",
            TenNguyenLieu = "Gạo",
            DonViTinh = unit,
            SoLuongTon = quantity,
            GiaBinhQuan = 20_000m,
            IsActive = true
        });
        await context.SaveChangesAsync();
        return context;
    }
}
