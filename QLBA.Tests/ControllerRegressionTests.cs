using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Controllers;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;
using QLBA.web.ViewModels;

namespace QLBA.Tests;

public class ControllerRegressionTests
{
    [Fact]
    public void UpdateCell_RequiresEditPermission()
    {
        var method = typeof(MealAttendanceController).GetMethod(nameof(MealAttendanceController.UpdateCell))!;
        Assert.Contains(method.GetCustomAttributes<AuthorizeAttribute>(),
            attribute => attribute.Policy == AppPermissions.AttendanceEdit);
    }

    [Fact]
    public async Task UpdateCell_RejectsUserWithoutDataScope()
    {
        await using var context = CreateContext();
        var controller = CreateAttendanceController(context, scoped: false);

        var result = await controller.UpdateCell(1, 1, new DateOnly(2027, 1, 1), BuoiAn.Sang, true, null);

        Assert.IsType<ForbidResult>(result);
        Assert.Empty(await context.ChamComs.ToListAsync());
    }

    [Fact]
    public async Task UpdateCell_UnknownMonthReturnsNotFound()
    {
        await using var context = CreateContext();
        var controller = CreateAttendanceController(context, scoped: true);

        var result = await controller.UpdateCell(999, 1, new DateOnly(2027, 1, 1), BuoiAn.Sang, true, null);

        Assert.IsType<NotFoundResult>(result);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StockPrint_ExplicitlyRendersExistingDetailsView(bool import)
    {
        await using var context = CreateContext();
        var warehouse = new Kho { MaKho = "KHO-TEST", TenKho = "Kho" };
        IActionResult result;
        if (import)
        {
            var document = new PhieuNhapKho
            {
                SoPhieu = "PN-TEST", Kho = warehouse,
                NhaCungCap = new NhaCungCap { MaNhaCungCap = "NCC-TEST", TenNhaCungCap = "Nhà cung cấp" }
            };
            context.PhieuNhapKhos.Add(document);
            await context.SaveChangesAsync();
            result = await new StockImportController(context, null!, null!).Print(document.Id);
        }
        else
        {
            var document = new PhieuXuatKho { SoPhieu = "PX-TEST", Kho = warehouse };
            context.PhieuXuatKhos.Add(document);
            await context.SaveChangesAsync();
            result = await new StockIssueController(context, null!, null!).Print(document.Id);
        }

        Assert.Equal("Details", Assert.IsType<ViewResult>(result).ViewName);
    }

    [Theory]
    [InlineData(typeof(IngredientController), AppPermissions.IngredientView, AppPermissions.IngredientManage)]
    [InlineData(typeof(SupplierController), AppPermissions.SupplierView, AppPermissions.SupplierManage)]
    [InlineData(typeof(CouncilPriceController), AppPermissions.CouncilPriceView, AppPermissions.CouncilPriceManage)]
    [InlineData(typeof(DishController), AppPermissions.DishView, AppPermissions.DishManage)]
    [InlineData(typeof(DishTypeController), AppPermissions.DishView, AppPermissions.DishManage)]
    [InlineData(typeof(ExpenseSettingsController), AppPermissions.ExpenseSettingsView, AppPermissions.ExpenseSettingsManage)]
    public void Catalogs_AllowViewingButProtectEveryEditAction(Type controller, string view, string manage)
    {
        Assert.Equal(view, Assert.Single(controller.GetCustomAttributes<AuthorizeAttribute>()).Policy);
        foreach (var method in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            var mutates = method.Name is "Edit" or "Copy"
                || method.GetCustomAttribute<HttpPostAttribute>() is not null;
            if (mutates)
            {
                Assert.Contains(method.GetCustomAttributes<AuthorizeAttribute>(), attribute => attribute.Policy == manage);
            }
        }
    }

    [Fact]
    public async Task PaymentIndex_UsesRecordedAmountsAfterStandardChanges()
    {
        await using var context = CreateContext();
        var person = new QuanNhan
        {
            MaQuanNhan = "TEST-01", HoTen = "Người đóng tiền", DangDongTien = true, IsActive = true,
            DonVi = new DonVi { MaDonVi = "TEST", TenDonVi = "Đơn vị" },
            TieuChuanAn = new TieuChuanAn
            {
                MaTieuChuan = "TC-TEST", TenTieuChuan = "Tiêu chuẩn mới", MucDongCoBanNgay = 100_000m
            }
        };
        context.ThanhToanTienAns.Add(new ThanhToanTienAn
        {
            QuanNhan = person, Nam = 2026, Thang = 11, SoNgayTinhPhi = 15,
            MucDongNgay = 72_000m, SoTienPhaiDong = 1_080_000m, SoTienDaDong = 1_080_000m,
            DaKetSo = true, SoTienHoan = 144_000m
        });
        await context.SaveChangesAsync();
        var controller = new PaymentController(context, new PaymentService(context), TimeProvider.System)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(AppClaimTypes.Permission, AppPermissions.ReportsView)], "Test"))
                }
            }
        };

        var result = Assert.IsType<ViewResult>(await controller.Index(2026, 11));
        var row = Assert.Single(Assert.IsType<PaymentIndexViewModel>(result.Model).Rows);

        Assert.Equal(1_080_000m, row.RequiredAmount);
        Assert.Equal(144_000m, row.RefundAmount);
        Assert.Equal("Đã kết sổ", row.Status);
    }

    [Theory]
    [InlineData(0, 11)]
    [InlineData(2026, 13)]
    public async Task MonthPages_RejectInvalidDates(int year, int month)
    {
        await using var context = CreateContext();
        Assert.IsType<BadRequestResult>(await CreateAttendanceController(context, true).Index(year, month));
        var payment = new PaymentController(context, new PaymentService(context), TimeProvider.System);
        Assert.IsType<BadRequestResult>(await payment.Index(year, month));
        Assert.IsType<BadRequestResult>(await payment.Create(1, year, month));
    }

    private static MealAttendanceController CreateAttendanceController(ApplicationDbContext context, bool scoped)
    {
        var claims = new List<Claim> { new(AppClaimTypes.Permission, AppPermissions.AttendanceEdit) };
        if (scoped)
        {
            claims.Add(new Claim(AppClaimTypes.DonViId, "1"));
        }

        return new MealAttendanceController(context,
            new MealAttendanceService(context, TimeProvider.System), TimeProvider.System)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
                }
            }
        };
    }

    private static ApplicationDbContext CreateContext() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}").Options);
}
