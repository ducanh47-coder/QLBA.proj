using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPermissions.IngredientView)]
public class IngredientController : Controller
{
    private readonly ApplicationDbContext _context;

    public IngredientController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _context.NguyenLieus
            .AsNoTracking()
            .Include(x => x.DonViTinh)
            .OrderBy(x => x.TenNguyenLieu)
            .ToListAsync());
    }

    [Authorize(Policy = AppPermissions.IngredientManage)]
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        var model = new IngredientEditViewModel();
        if (id.HasValue)
        {
            var ingredient = await _context.NguyenLieus
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == id.Value);
            if (ingredient is null)
            {
                return NotFound();
            }

            model = new IngredientEditViewModel
            {
                Id = ingredient.Id,
                MaNguyenLieu = ingredient.MaNguyenLieu,
                TenNguyenLieu = ingredient.TenNguyenLieu,
                NhomNguyenLieu = ingredient.NhomNguyenLieu,
                DonViTinhId = ingredient.DonViTinhId,
                MucTonToiThieu = ingredient.MucTonToiThieu,
                DinhMucThang = ingredient.DinhMucThang,
                IsActive = ingredient.IsActive
            };
        }

        await PopulateUnitsAsync(model);
        return View(model);
    }

    [Authorize(Policy = AppPermissions.IngredientManage)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(IngredientEditViewModel model)
    {
        if (await _context.NguyenLieus.AnyAsync(x =>
                x.MaNguyenLieu == model.MaNguyenLieu.Trim()
                && x.Id != model.Id))
        {
            ModelState.AddModelError(
                nameof(model.MaNguyenLieu),
                "Mã nguyên liệu đã tồn tại.");
        }

        if (!await _context.DonViTinhs.AnyAsync(x =>
                x.Id == model.DonViTinhId && x.IsActive))
        {
            ModelState.AddModelError(nameof(model.DonViTinhId), "Đơn vị tính không hợp lệ.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateUnitsAsync(model);
            return View(model);
        }

        var ingredient = model.Id == 0
            ? new NguyenLieu()
            : await _context.NguyenLieus.SingleOrDefaultAsync(x => x.Id == model.Id);

        if (ingredient is null)
        {
            return NotFound();
        }

        ingredient.MaNguyenLieu = model.MaNguyenLieu.Trim();
        ingredient.TenNguyenLieu = model.TenNguyenLieu.Trim();
        ingredient.NhomNguyenLieu = string.IsNullOrWhiteSpace(model.NhomNguyenLieu)
            ? null
            : model.NhomNguyenLieu.Trim();
        ingredient.DonViTinhId = model.DonViTinhId;
        ingredient.MucTonToiThieu = model.MucTonToiThieu;
        ingredient.DinhMucThang = model.DinhMucThang;
        ingredient.IsActive = model.IsActive;

        if (model.Id == 0)
        {
            _context.NguyenLieus.Add(ingredient);
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã lưu nguyên liệu.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateUnitsAsync(IngredientEditViewModel model)
    {
        model.UnitOptions = await _context.DonViTinhs
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.TenDonViTinh)
            .Select(x => new SelectListItem(x.TenDonViTinh, x.Id.ToString()))
            .ToListAsync();
    }
}
