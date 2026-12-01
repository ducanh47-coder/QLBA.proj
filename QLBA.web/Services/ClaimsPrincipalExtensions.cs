using System.Globalization;
using System.Security.Claims;
using QLBA.web.Models;

namespace QLBA.web.Services;

public static class ClaimsPrincipalExtensions
{
    public static int? GetDonViId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(AppClaimTypes.DonViId);

        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
            ? id
            : null;
    }

    public static bool CanManageAllData(this ClaimsPrincipal user) =>
        !user.GetDonViId().HasValue
        && (user.HasPermission(AppPermissions.PersonnelManage)
            || user.HasPermission(AppPermissions.InventoryManage));

    public static bool CanViewAllData(this ClaimsPrincipal user) =>
        !user.GetDonViId().HasValue
        && (user.HasPermission(AppPermissions.PersonnelManage)
            || user.HasPermission(AppPermissions.ReportsView)
            || user.HasPermission(AppPermissions.InventoryView));

    public static bool HasPermission(this ClaimsPrincipal user, string permission) =>
        user.HasClaim(AppClaimTypes.Permission, permission);

    public static string GetDisplayName(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.GivenName)
        ?? user.Identity?.Name
        ?? "Người dùng";
}
