using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class StockSuggestionServiceTests
{
    [Fact]
    public async Task GetImportSuggestionsAsync_SuggestsSpiceUpToMonthlyQuota()
    {
        await using var context = CreateContext();
        var unit = new DonViTinh { MaDonViTinh = "KG", TenDonViTinh = "Kg" };
        var spice = new NguyenLieu
        {
            MaNguyenLieu = "GIA-VI",
            TenNguyenLieu = "Gia vị tổng hợp",
            NhomNguyenLieu = "Gia vị",
            DonViTinh = unit,
            DonViTinhId = unit.Id,
            SoLuongTon = 2m,
            MucTonToiThieu = 1m,
            DinhMucThang = 10m,
            IsActive = true
        };
        context.NguyenLieus.Add(spice);
        await context.SaveChangesAsync();
        var service = new StockSuggestionService(context);

        var suggestions = await service.GetImportSuggestionsAsync(
            new DateOnly(2026, 12, 1));

        var row = Assert.Single(suggestions);
        Assert.Equal(spice.Id, row.IngredientId);
        Assert.Equal(8m, row.Quantity);
        Assert.Contains("tháng", row.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetIssueSuggestionsAsync_UsesMenuRecipesAndEatenServings()
    {
        await using var context = CreateContext();
        var date = new DateOnly(2026, 11, 30);
        var unit = new DonViTinh { MaDonViTinh = "KG", TenDonViTinh = "Kg" };
        var ingredient = new NguyenLieu
        {
            MaNguyenLieu = "GAO",
            TenNguyenLieu = "Gạo",
            DonViTinh = unit,
            SoLuongTon = 20m,
            GiaBinhQuan = 18_000m,
            IsActive = true
        };
        var dish = new MonAn
        {
            MaMon = "COM",
            TenMonAn = "Cơm",
            IsActive = true,
            NguyenLieuMonAns =
            [
                new NguyenLieuMonAn { NguyenLieu = ingredient, DinhLuongMotSuat = 0.15m }
            ]
        };
        var unitDonVi = new DonVi { MaDonVi = "H1", TenDonVi = "Hệ 1", CapDonVi = "Hệ" };
        var standard = new TieuChuanAn
        {
            MaTieuChuan = "TC",
            TenTieuChuan = "Cơ bản",
            HieuLucTu = new DateOnly(2026, 1, 1)
        };
        var person = new QuanNhan
        {
            MaQuanNhan = "H1-001",
            HoTen = "Nguyễn Văn A",
            DonVi = unitDonVi,
            TieuChuanAn = standard
        };
        var month = new KyChamCom
        {
            Nam = 2026,
            Thang = 11,
            TuNgay = new DateOnly(2026, 11, 1),
            DenNgay = new DateOnly(2026, 11, 30)
        };
        context.ThucDonTuans.Add(new ThucDonTuan
        {
            TuNgay = date,
            DenNgay = date.AddDays(6),
            NguoiLapId = "user",
            Ngays =
            [
                new ThucDonNgay
                {
                    Ngay = date,
                    Buois =
                    [
                        new ThucDonBuoi
                        {
                            Buoi = BuoiAn.Trua,
                            SoSuatDuKien = 10m,
                            MonAns = [new MonAnTrongBuoi { MonAn = dish }]
                        }
                    ]
                }
            ]
        });
        context.ChamComs.Add(new ChamCom
        {
            KyChamCom = month,
            QuanNhan = person,
            Ngay = date,
            Buoi = BuoiAn.Trua,
            CoAn = true
        });
        await context.SaveChangesAsync();
        var service = new StockSuggestionService(context, new PurchasePlanCalculator());

        var suggestions = await service.GetIssueSuggestionsAsync(date);

        var row = Assert.Single(suggestions);
        Assert.Equal(0.15m, row.Quantity);
        Assert.Equal(18_000m, row.UnitPrice);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}")
            .Options;
        return new ApplicationDbContext(options);
    }
}
