using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class PersonnelCodeServiceTests
{
    [Fact]
    public async Task GenerateAsync_UsesTDForBattalionAndUsesNextSequence()
    {
        await using var context = CreateContext();
        var unit = new DonVi
        {
            MaDonVi = "TB1",
            TenDonVi = "Tiểu đoàn 1",
            CapDonVi = "Tiểu đoàn"
        };
        var standard = new TieuChuanAn
        {
            MaTieuChuan = "TC-01",
            TenTieuChuan = "Cơ bản",
            HieuLucTu = new DateOnly(2026, 1, 1)
        };
        context.QuanNhans.Add(new QuanNhan
        {
            MaQuanNhan = "TĐ-001",
            HoTen = "Người cũ",
            DonVi = unit,
            TieuChuanAn = standard
        });
        await context.SaveChangesAsync();
        var service = new PersonnelCodeService(context);

        var code = await service.GenerateAsync(unit.Id);

        Assert.Equal("TĐ-002", code);
        Assert.Matches("^TĐ-\\d{3}$", code);
    }

    [Fact]
    public async Task GenerateAsync_UsesUnitCodeAndNextSequence()
    {
        await using var context = CreateContext();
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
            HieuLucTu = new DateOnly(2026, 1, 1)
        };
        context.QuanNhans.Add(new QuanNhan
        {
            MaQuanNhan = "LEGACY-H1-07",
            HoTen = "Người cũ",
            DonVi = unit,
            TieuChuanAn = standard
        });
        await context.SaveChangesAsync();
        var service = new PersonnelCodeService(context);

        var code = await service.GenerateAsync(unit.Id);

        Assert.Equal("H1-001", code);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}")
            .Options;
        return new ApplicationDbContext(options);
    }
}
