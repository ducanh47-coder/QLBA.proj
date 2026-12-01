using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class InventoryServiceTests
{
    [Fact]
    public async Task CreateImportAsync_RecomputesWeightedAveragePrice()
    {
        await using var context = CreateContext();
        var stock = await SeedStockAsync(context, quantity: 10m, averagePrice: 100_000m);
        var service = CreateService(context);

        await service.CreateImportAsync(
            new NhapKhoRequest(
                new DateOnly(2026, 12, 15),
                stock.SupplierId,
                "Người giao",
                "Quản lý bếp",
                [new NhapKhoLineRequest(stock.IngredientId, 10m, null)]));

        var ingredient = await context.NguyenLieus.SingleAsync(x => x.Id == stock.IngredientId);
        Assert.Equal(20m, ingredient.SoLuongTon);
        Assert.Equal(150_000m, ingredient.GiaBinhQuan);
    }

    [Fact]
    public async Task CreateIssueAsync_RejectsQuantityAboveStock()
    {
        await using var context = CreateContext();
        var stock = await SeedStockAsync(context, quantity: 2m, averagePrice: 100_000m);
        var service = CreateService(context);

        var action = () => service.CreateIssueAsync(
            new XuatKhoRequest(
                new DateOnly(2026, 12, 15),
                "Nhà bếp",
                "Chế biến bữa trưa",
                [new XuatKhoLineRequest(stock.IngredientId, 3m)]));

        await Assert.ThrowsAsync<InvalidOperationException>(action);
    }

    [Fact]
    public async Task LockIssueAsync_MarksDocumentAsLocked()
    {
        await using var context = CreateContext();
        var stock = await SeedStockAsync(context, quantity: 5m, averagePrice: 100_000m);
        var service = CreateService(context);
        var document = await service.CreateIssueAsync(
            new XuatKhoRequest(
                new DateOnly(2026, 12, 15),
                "Nhà bếp",
                "Chế biến",
                [new XuatKhoLineRequest(stock.IngredientId, 1m)]));

        await service.LockIssueAsync(document.Id);

        var saved = await context.PhieuXuatKhos.SingleAsync(x => x.Id == document.Id);
        Assert.Equal(TrangThaiChungTu.DaKhoa, saved.TrangThai);
        Assert.NotNull(saved.LockedAt);
    }

    [Fact]
    public async Task CreateImportDraftAsync_DoesNotChangeStockUntilConfirmed()
    {
        await using var context = CreateContext();
        var stock = await SeedStockAsync(context, quantity: 10m, averagePrice: 100_000m);
        var service = CreateService(context);

        var draft = await service.CreateImportDraftAsync(
            new NhapKhoRequest(
                new DateOnly(2026, 12, 15),
                stock.SupplierId,
                "Người giao",
                "Quản lý bếp",
                [new NhapKhoLineRequest(stock.IngredientId, 10m, null)]));

        Assert.Equal(10m, (await context.NguyenLieus.SingleAsync()).SoLuongTon);
        Assert.Equal(TrangThaiChungTu.Nhap, draft.TrangThai);

        await service.ConfirmImportAsync(draft.Id);

        var ingredient = await context.NguyenLieus.SingleAsync();
        Assert.Equal(20m, ingredient.SoLuongTon);
        Assert.Equal(150_000m, ingredient.GiaBinhQuan);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ConfirmImportAsync(draft.Id));
    }

    [Fact]
    public async Task CreateIssueDraftAsync_DoesNotChangeStockUntilConfirmed()
    {
        await using var context = CreateContext();
        var stock = await SeedStockAsync(context, quantity: 10m, averagePrice: 100_000m);
        var service = CreateService(context);

        var draft = await service.CreateIssueDraftAsync(
            new XuatKhoRequest(
                new DateOnly(2026, 12, 15),
                "Nhà bếp",
                "Chế biến",
                [new XuatKhoLineRequest(stock.IngredientId, 4m)]));

        Assert.Equal(10m, (await context.NguyenLieus.SingleAsync()).SoLuongTon);
        await service.ConfirmIssueAsync(draft.Id);
        Assert.Equal(6m, (await context.NguyenLieus.SingleAsync()).SoLuongTon);
    }

    [Fact]
    public async Task ConfirmIssueAsync_UsesAverageCostAtConfirmation()
    {
        await using var context = CreateContext();
        var stock = await SeedStockAsync(context, 10m, 100_000m);
        var service = CreateService(context);
        var draft = await service.CreateIssueDraftAsync(new XuatKhoRequest(
            new DateOnly(2026, 12, 15), null, null,
            [new XuatKhoLineRequest(stock.IngredientId, 2m)]));
        await service.CreateImportAsync(new NhapKhoRequest(
            new DateOnly(2026, 12, 15), stock.SupplierId, null, null,
            [new NhapKhoLineRequest(stock.IngredientId, 10m, null)]));

        await service.ConfirmIssueAsync(draft.Id);
        context.ChangeTracker.Clear();

        Assert.Equal(150_000m, (await context.ChiTietXuatKhos.SingleAsync()).DonGiaVon);
        Assert.Equal(18m, (await context.NguyenLieus.SingleAsync()).SoLuongTon);
    }

    [Fact]
    public async Task ConfirmIssueAsync_FailedValidationDoesNotLeavePartialStockChanges()
    {
        await using var context = CreateContext();
        var stock = await SeedStockAsync(context, 10m, 100_000m);
        var first = await context.NguyenLieus.SingleAsync();
        var second = new NguyenLieu
        {
            MaNguyenLieu = "NL-02", TenNguyenLieu = "Gạo", DonViTinhId = first.DonViTinhId,
            SoLuongTon = 5m, GiaBinhQuan = 20_000m, IsActive = true
        };
        context.NguyenLieus.Add(second);
        await context.SaveChangesAsync();
        var service = CreateService(context);
        var draft = await service.CreateIssueDraftAsync(new XuatKhoRequest(
            new DateOnly(2026, 12, 15), null, null,
            [new XuatKhoLineRequest(first.Id, 2m), new XuatKhoLineRequest(second.Id, 4m)]));
        second.SoLuongTon = 1m;
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ConfirmIssueAsync(draft.Id));
        // An unrelated save in the same request must not persist a partial issue.
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        Assert.Equal(10m, (await context.NguyenLieus.SingleAsync(x => x.Id == stock.IngredientId)).SoLuongTon);
        Assert.Equal(TrangThaiChungTu.Nhap, (await context.PhieuXuatKhos.SingleAsync()).TrangThai);
    }

    [Fact]
    public async Task ImmediateDocuments_CannotApplyStockAgainThroughConfirmation()
    {
        await using var context = CreateContext();
        var stock = await SeedStockAsync(context, 10m, 100_000m);
        var service = CreateService(context);
        var import = await service.CreateImportAsync(new NhapKhoRequest(
            new DateOnly(2026, 12, 15), stock.SupplierId, null, null,
            [new NhapKhoLineRequest(stock.IngredientId, 5m, null)]));
        var issue = await service.CreateIssueAsync(new XuatKhoRequest(
            new DateOnly(2026, 12, 15), null, null,
            [new XuatKhoLineRequest(stock.IngredientId, 2m)]));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ConfirmImportAsync(import.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ConfirmIssueAsync(issue.Id));
        Assert.Equal(13m, (await context.NguyenLieus.SingleAsync()).SoLuongTon);
    }

    [Fact]
    public async Task LockDrafts_AppliesStockExactlyOnce()
    {
        await using var context = CreateContext();
        var stock = await SeedStockAsync(context, 10m, 100_000m);
        var service = CreateService(context);
        var import = await service.CreateImportDraftAsync(new NhapKhoRequest(
            new DateOnly(2026, 12, 15), stock.SupplierId, null, null,
            [new NhapKhoLineRequest(stock.IngredientId, 5m, null)]));
        var issue = await service.CreateIssueDraftAsync(new XuatKhoRequest(
            new DateOnly(2026, 12, 15), null, null,
            [new XuatKhoLineRequest(stock.IngredientId, 2m)]));

        await service.LockImportAsync(import.Id);
        await service.LockIssueAsync(issue.Id);
        await service.LockImportAsync(import.Id);
        await service.LockIssueAsync(issue.Id);
        Assert.Equal(13m, (await context.NguyenLieus.SingleAsync()).SoLuongTon);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(options);
    }

    private static InventoryService CreateService(ApplicationDbContext context)
    {
        return new InventoryService(context, new PriceResolutionService(context));
    }

    private static async Task<SeedStockResult> SeedStockAsync(
        ApplicationDbContext context,
        decimal quantity,
        decimal averagePrice)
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
            SoLuongTon = quantity,
            GiaBinhQuan = averagePrice,
            IsActive = true
        };
        var supplier = new NhaCungCap
        {
            MaNhaCungCap = "NCC-01",
            TenNhaCungCap = "Nhà cung cấp thử nghiệm",
            IsActive = true
        };
        var warehouse = new Kho
        {
            MaKho = "KHO-01",
            TenKho = "Kho trung tâm",
            IsActive = true
        };
        context.NguyenLieus.Add(ingredient);
        context.NhaCungCaps.Add(supplier);
        context.Khos.Add(warehouse);
        context.VanBanGias.Add(new VanBanGia
        {
            SoVanBan = "VB-2026-12",
            CoQuanBanHanh = "Hội đồng giá",
            NgayBanHanh = new DateOnly(2026, 11, 25),
            NgayHieuLuc = new DateOnly(2026, 12, 1),
            TieuDe = "Giá tháng 12",
            IsActive = true,
            GiaChiTiets =
            [
                new GiaHoiDong
                {
                    NguyenLieu = ingredient,
                    DonGia = 200_000m
                }
            ]
        });
        await context.SaveChangesAsync();

        return new SeedStockResult(ingredient.Id, supplier.Id);
    }

    private sealed record SeedStockResult(int IngredientId, int SupplierId);
}
