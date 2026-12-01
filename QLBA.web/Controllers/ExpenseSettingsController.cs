using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPermissions.ExpenseSettingsView)]
public class ExpenseSettingsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ExpenseSettingsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var config = await GetConfigAsync();
        return View(ToViewModel(config));
    }

    [Authorize(Policy = AppPermissions.ExpenseSettingsManage)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ExpenseSettingsViewModel model)
    {
        if (model.TyLeChatDot + model.TyLeGiaVi + model.TyLeVeSinh > 100m)
        {
            ModelState.AddModelError(string.Empty, "Tổng các tỷ lệ không được vượt quá 100%.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var config = await GetConfigAsync();
        config.TyLeChatDot = model.TyLeChatDot;
        config.TyLeGiaVi = model.TyLeGiaVi;
        config.TyLeVeSinh = model.TyLeVeSinh;
        config.UpdatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        config.UpdatedByName = User.Identity?.Name;
        config.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Đã cập nhật tỷ lệ chi phí bếp.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<CauHinhChiPhiBep> GetConfigAsync()
    {
        var config = await _context.CauHinhChiPhiBeps.FirstOrDefaultAsync();
        if (config is not null)
        {
            return config;
        }

        config = new CauHinhChiPhiBep
        {
            TyLeChatDot = 5m,
            TyLeGiaVi = 3m,
            TyLeVeSinh = 0.35m
        };
        _context.CauHinhChiPhiBeps.Add(config);
        await _context.SaveChangesAsync();
        return config;
    }

    private static ExpenseSettingsViewModel ToViewModel(CauHinhChiPhiBep config) =>
        new()
        {
            TyLeChatDot = config.TyLeChatDot,
            TyLeGiaVi = config.TyLeGiaVi,
            TyLeVeSinh = config.TyLeVeSinh,
            UpdatedByName = config.UpdatedByName,
            UpdatedAt = config.UpdatedAt
        };
}
