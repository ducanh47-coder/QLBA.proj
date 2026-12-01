using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class DashboardReportServiceTests
{
    [Fact]
    public async Task GetSevenDayTrendAsync_FillsMissingDaysWithZero()
    {
        await using var context = CreateContext();
        context.BaoCaoQuanSos.Add(new BaoCaoQuanSo
        {
            Ngay = new DateOnly(2026, 11, 27),
            LoaiBaoCao = LoaiBaoCaoQuanSo.ThuongXuyen,
            TongQuanSo = 120,
            SoSuatSang = 100,
            SoSuatTrua = 120,
            SoSuatChieu = 90,
            NguoiBaoCao = "Trực ban",
            TenDonViSnapshot = "Trung tâm",
            NguoiTaoId = "user"
        });
        await context.SaveChangesAsync();
        var service = new DashboardReportService(context);

        var result = await service.GetSevenDayTrendAsync(
            new DateOnly(2026, 11, 27),
            donViId: null);

        Assert.Equal(7, result.Count);
        Assert.Equal(new DateOnly(2026, 11, 21), result[0].Date);
        Assert.Equal(new DateOnly(2026, 11, 27), result[^1].Date);
        Assert.Equal(120, result[^1].PersonnelCount);
        Assert.Equal(120, result[^1].LunchServings);
        Assert.Equal(0, result[^2].PersonnelCount);
    }

    [Fact]
    public async Task GetSevenDayTrendAsync_FiltersByUnit()
    {
        await using var context = CreateContext();
        context.BaoCaoQuanSos.AddRange(
            CreateReport(new DateOnly(2026, 11, 27), donViId: 1, personnel: 80),
            CreateReport(new DateOnly(2026, 11, 27), donViId: 2, personnel: 35));
        await context.SaveChangesAsync();
        var service = new DashboardReportService(context);

        var result = await service.GetSevenDayTrendAsync(
            new DateOnly(2026, 11, 27),
            donViId: 2);

        Assert.Equal(35, result[^1].PersonnelCount);
    }

    [Fact]
    public async Task GetSevenDayTrendAsync_CalculatesChangeFromPreviousDay()
    {
        await using var context = CreateContext();
        context.BaoCaoQuanSos.AddRange(
            CreateReport(new DateOnly(2026, 11, 26), donViId: 1, personnel: 100),
            CreateReport(new DateOnly(2026, 11, 27), donViId: 1, personnel: 108));
        await context.SaveChangesAsync();
        var service = new DashboardReportService(context);

        var result = await service.GetSevenDayTrendAsync(
            new DateOnly(2026, 11, 27),
            donViId: null);

        Assert.Equal(8, result[^1].ChangeFromPreviousDay);
    }

    private static BaoCaoQuanSo CreateReport(
        DateOnly date,
        int donViId,
        int personnel)
    {
        return new BaoCaoQuanSo
        {
            DonViId = donViId,
            Ngay = date,
            LoaiBaoCao = LoaiBaoCaoQuanSo.ThuongXuyen,
            TongQuanSo = personnel,
            SoSuatSang = personnel,
            SoSuatTrua = personnel,
            SoSuatChieu = personnel,
            NguoiBaoCao = "Trực ban",
            TenDonViSnapshot = $"Đơn vị {donViId}",
            NguoiTaoId = "user"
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
