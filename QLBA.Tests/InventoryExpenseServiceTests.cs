using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class InventoryExpenseServiceTests
{
    [Fact]
    public async Task GetMonthlyAsync_ReturnsIssueAndConfiguredOverheadCosts()
    {
        await using var context = CreateContext();
        var unit = new DonViTinh
        {
            MaDonViTinh = "KG",
            TenDonViTinh = "Ki-lô-gam"
        };
        var ingredient = new NguyenLieu
        {
            MaNguyenLieu = "NL-01",
            TenNguyenLieu = "Thịt lợn",
            DonViTinh = unit,
            IsActive = true
        };
        var warehouse = new Kho
        {
            MaKho = "K1",
            TenKho = "Kho 1",
            IsActive = true
        };
        context.PhieuXuatKhos.Add(new PhieuXuatKho
        {
            SoPhieu = "PX-01",
            NgayXuat = new DateOnly(2026, 12, 15),
            Kho = warehouse,
            TrangThai = TrangThaiChungTu.DaKhoa,
            CreatedByUserId = "user",
            ChiTiets =
            [
                new ChiTietXuatKho
                {
                    NguyenLieu = ingredient,
                    SoLuong = 10m,
                    DonGiaVon = 100_000m
                }
            ]
        });
        context.CauHinhChiPhiBeps.Add(new CauHinhChiPhiBep
        {
            TyLeChatDot = 5m,
            TyLeGiaVi = 3m,
            TyLeVeSinh = 0.35m
        });
        await context.SaveChangesAsync();
        var service = new InventoryExpenseService(context, new InventoryCostService());

        var result = await service.GetMonthlyAsync(2026, 12);

        Assert.Equal(1_000_000m, result.IssueValue);
        Assert.Equal(1_083_500m, result.TotalCost);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}")
            .Options;
        return new ApplicationDbContext(options);
    }
}
