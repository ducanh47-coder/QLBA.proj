using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class CouncilPriceCopyServiceTests
{
    [Fact]
    public async Task BuildDraftAsync_CopiesPricesWithoutCreatingSourceDuplicate()
    {
        await using var context = CreateContext();
        var unit = new DonViTinh
        {
            MaDonViTinh = "KG",
            TenDonViTinh = "kg"
        };
        var ingredient = new NguyenLieu
        {
            MaNguyenLieu = "GAO",
            TenNguyenLieu = "Gạo",
            DonViTinh = unit,
            IsActive = true
        };
        var source = new VanBanGia
        {
            SoVanBan = "VB-11",
            CoQuanBanHanh = "Hội đồng giá",
            NgayBanHanh = new DateOnly(2026, 11, 1),
            NgayHieuLuc = new DateOnly(2026, 11, 1),
            TieuDe = "Giá tháng 11",
            IsActive = true,
            GiaChiTiets =
            [
                new GiaHoiDong
                {
                    NguyenLieu = ingredient,
                    DonGia = 20_000m
                }
            ]
        };
        context.VanBanGias.Add(source);
        await context.SaveChangesAsync();
        var service = new CouncilPriceCopyService(context);

        var draft = await service.BuildDraftAsync(
            source.Id,
            new DateOnly(2026, 11, 27));

        Assert.Equal(source.Id, draft.SourceDocumentId);
        Assert.Equal("VB-11-COPY", draft.SoVanBan);
        Assert.Equal("Gạo", Assert.Single(draft.Lines).TenNguyenLieu);
        Assert.Equal(20_000m, draft.Lines.Single().DonGia);
        Assert.Single(context.VanBanGias);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}")
            .Options;
        return new ApplicationDbContext(options);
    }
}
