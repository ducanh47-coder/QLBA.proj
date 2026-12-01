using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Controllers;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;
using QLBA.web.ViewModels;

namespace QLBA.Tests;

public class MealStandardControllerTests
{
    [Fact]
    public async Task Edit_CreatesNewMealStandardWhenIdIsMissing()
    {
        await using var context = CreateContext();
        var controller = new MealStandardController(context);
        controller.TempData = new TempDataDictionary(
            new Microsoft.AspNetCore.Http.DefaultHttpContext(),
            new MemoryTempDataProvider());

        var result = await controller.Edit(new MealStandardEditViewModel
        {
            MaTieuChuan = "TC-MOI",
            TenTieuChuan = "Tiêu chuẩn mới",
            MucTienNgay = 72_000m,
            MucDongCoBanNgay = 72_000m,
            HieuLucTu = new DateOnly(2026, 12, 1),
            IsActive = true
        });

        Assert.IsType<RedirectToActionResult>(result);
        var item = await context.TieuChuanAns.SingleAsync();
        Assert.Equal("TC-MOI", item.MaTieuChuan);
        Assert.Equal(72_000m, item.MucTienNgay);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}")
            .Options;
        return new ApplicationDbContext(options);
    }

    private sealed class MemoryTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) =>
            new Dictionary<string, object>();

        public void SaveTempData(
            HttpContext context,
            IDictionary<string, object> values)
        {
        }
    }
}
