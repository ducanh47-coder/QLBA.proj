using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPermissions.SystemManage)]
public class SystemController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly PermissionService _permissionService;

    public SystemController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        PermissionService permissionService)
    {
        _context = context;
        _userManager = userManager;
        _permissionService = permissionService;
    }

    public async Task<IActionResult> Index()
    {
        var users = await _context.Users
            .AsNoTracking()
            .Include(x => x.DonVi)
            .OrderBy(x => x.HoTen)
            .ToListAsync();
        var userRows = new List<SystemUserRowViewModel>();

        foreach (var user in users)
        {
            userRows.Add(new SystemUserRowViewModel
            {
                User = user,
                Roles = (await _userManager.GetRolesAsync(user)).ToList()
            });
        }

        var permissionRows = await _context.QuyenVaiTros
            .AsNoTracking()
            .ToListAsync();
        var enabled = new Dictionary<string, IReadOnlySet<string>>();
        foreach (var role in AppRoles.All)
        {
            enabled[role] = permissionRows.Any(x => x.RoleName == role)
                ? permissionRows
                    .Where(x => x.RoleName == role && x.IsEnabled)
                    .Select(x => x.PermissionCode)
                    .ToHashSet(StringComparer.Ordinal)
                : AppPermissions.DefaultsByRole.GetValueOrDefault(role)
                    ?? new HashSet<string>();
        }

        return View(new SystemAdminViewModel
        {
            Users = userRows,
            Units = await _context.DonVis
                .AsNoTracking()
                .OrderBy(x => x.ThuTu)
                .ToListAsync(),
            Roles = AppRoles.All,
            Permissions = AppPermissions.Definitions,
            EnabledPermissions = enabled
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePermissions(List<string>? enabledPermissions)
    {
        var selected = (enabledPermissions ?? [])
            .Select(x => x.Split('|', 2))
            .Where(x => x.Length == 2)
            .Select(x => (Role: x[0], Permission: x[1]))
            .ToHashSet();
        var changedRoles = new HashSet<string>(StringComparer.Ordinal);

        try
        {
            foreach (var role in AppRoles.All)
            {
                foreach (var permission in AppPermissions.Definitions)
                {
                    var enabled = selected.Contains((role, permission.Code));
                    var current = await _context.QuyenVaiTros
                        .AsNoTracking()
                        .Where(x => x.RoleName == role
                            && x.PermissionCode == permission.Code)
                        .Select(x => (bool?)x.IsEnabled)
                        .SingleOrDefaultAsync();
                    var effectiveCurrent = current
                        ?? (AppPermissions.DefaultsByRole.GetValueOrDefault(role)
                            ?? new HashSet<string>()).Contains(permission.Code);

                    if (effectiveCurrent == enabled)
                    {
                        continue;
                    }

                    await _permissionService.SetRolePermissionAsync(
                        role,
                        permission.Code,
                        enabled,
                        _userManager.GetUserId(User));
                    changedRoles.Add(role);
                }
            }

            foreach (var role in changedRoles)
            {
                foreach (var user in await _userManager.GetUsersInRoleAsync(role))
                {
                    await _userManager.UpdateSecurityStampAsync(user);
                }
            }

            TempData["SuccessMessage"] =
                "Đã cập nhật quyền chức năng. Người dùng cần tải lại phiên đăng nhập.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(CreateSystemUserViewModel model)
    {
        if (!AppRoles.All.Contains(model.RoleName, StringComparer.Ordinal))
        {
            ModelState.AddModelError(nameof(model.RoleName), "Nhóm tài khoản không hợp lệ.");
        }

        if (model.DonViId.HasValue
            && !await _context.DonVis.AnyAsync(x => x.Id == model.DonViId.Value && x.IsActive))
        {
            ModelState.AddModelError(nameof(model.DonViId), "Đơn vị không hợp lệ.");
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ReadErrors();
            return RedirectToAction(nameof(Index));
        }

        var user = new ApplicationUser
        {
            UserName = model.UserName.Trim(),
            Email = model.UserName.Trim(),
            EmailConfirmed = true,
            HoTen = model.HoTen.Trim(),
            CapBac = model.CapBac.Trim(),
            ChucVu = model.ChucVu.Trim(),
            DonViId = model.DonViId,
            IsActive = true
        };
        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = string.Join(
                "; ",
                result.Errors.Select(x => x.Description));
            return RedirectToAction(nameof(Index));
        }

        result = await _userManager.AddToRoleAsync(user, model.RoleName);
        if (!result.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            TempData["ErrorMessage"] = string.Join(
                "; ",
                result.Errors.Select(x => x.Description));
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = $"Đã tạo tài khoản {user.UserName}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUnit(CreateDonViViewModel model)
    {
        if (await _context.DonVis.AnyAsync(x => x.MaDonVi == model.MaDonVi.Trim()))
        {
            ModelState.AddModelError(nameof(model.MaDonVi), "Mã đơn vị đã tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ReadErrors();
            return RedirectToAction(nameof(Index));
        }

        _context.DonVis.Add(new DonVi
        {
            MaDonVi = model.MaDonVi.Trim().ToUpperInvariant(),
            TenDonVi = model.TenDonVi.Trim(),
            CapDonVi = model.CapDonVi.Trim(),
            ThuTu = model.ThuTu,
            IsActive = model.IsActive
        });
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã tạo đơn vị mới.";
        return RedirectToAction(nameof(Index));
    }

    private string ReadErrors() =>
        string.Join(
            " ",
            ModelState.Values
                .SelectMany(x => x.Errors)
                .Select(x => x.ErrorMessage)
                .Where(x => !string.IsNullOrWhiteSpace(x)));
}
