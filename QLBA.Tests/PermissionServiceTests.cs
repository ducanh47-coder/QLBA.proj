using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class PermissionServiceTests
{
    [Fact]
    public async Task GetPermissionsForRolesAsync_SeparatesSystemAdministrationFromBusinessData()
    {
        await using var context = CreateContext();
        var service = new PermissionService(context);

        var admin = await service.GetPermissionsForRolesAsync([AppRoles.QuanTri]);
        var manager = await service.GetPermissionsForRolesAsync([AppRoles.QuanLyBep]);

        Assert.Contains(AppPermissions.SystemManage, admin);
        Assert.DoesNotContain(AppPermissions.AttendanceEdit, admin);
        Assert.DoesNotContain(AppPermissions.SystemManage, manager);
        Assert.Contains(AppPermissions.AttendanceEdit, manager);
        Assert.Contains(AppPermissions.InventoryManage, manager);
    }

    [Fact]
    public async Task GetPermissionsForRolesAsync_GivesDutyOfficerScopedOperationsAndCommanderReadOnlyReports()
    {
        await using var context = CreateContext();
        var service = new PermissionService(context);

        var duty = await service.GetPermissionsForRolesAsync([AppRoles.TrucBanDonVi]);
        var commander = await service.GetPermissionsForRolesAsync([AppRoles.ChiHuy]);

        Assert.Contains(AppPermissions.AttendanceEdit, duty);
        Assert.Contains(AppPermissions.ReportsSubmit, duty);
        Assert.DoesNotContain(AppPermissions.PaymentManage, duty);
        Assert.Contains(AppPermissions.ReportsView, commander);
        Assert.DoesNotContain(AppPermissions.AttendanceEdit, commander);
    }

    [Fact]
    public async Task SetRolePermissionAsync_OverridesDefaultAndRejectsSystemPermissionForBusinessRole()
    {
        await using var context = CreateContext();
        var service = new PermissionService(context);

        await service.SetRolePermissionAsync(
            AppRoles.ChiHuy,
            AppPermissions.PaymentView,
            true);
        var permissions = await service.GetPermissionsForRolesAsync([AppRoles.ChiHuy]);

        Assert.Contains(AppPermissions.PaymentView, permissions);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SetRolePermissionAsync(
                AppRoles.QuanLyBep,
                AppPermissions.SystemManage,
                true));
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"QLBA-{Guid.NewGuid():N}")
            .Options;
        return new ApplicationDbContext(options);
    }
}
