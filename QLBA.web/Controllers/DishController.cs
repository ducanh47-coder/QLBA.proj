using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPermissions.DishView)]
public class DishController : Controller
{
    private readonly ApplicationDbContext _context;

    public DishController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _context.MonAns
            .AsNoTracking()
            .Include(x => x.LoaiMonAn)
            .Include(x => x.NguyenLieuMonAns)
                .ThenInclude(x => x.NguyenLieu)
                    .ThenInclude(x => x!.DonViTinh)
            .OrderBy(x => x.LoaiMonAn!.ThuTu)
            .ThenBy(x => x.TenMonAn)
            .ToListAsync());
    }

    [Authorize(Policy = AppPermissions.DishManage)]
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        var model = new DishEditViewModel();
        if (id.HasValue)
        {
            var entity = await _context.MonAns
                .AsNoTracking()
                .Include(x => x.NguyenLieuMonAns)
                .SingleOrDefaultAsync(x => x.Id == id.Value);
            if (entity is null)
            {
                return NotFound();
            }

            model = new DishEditViewModel
            {
                Id = entity.Id,
                MaMon = entity.MaMon,
                TenMonAn = entity.TenMonAn,
                LoaiMonAnId = entity.LoaiMonAnId,
                GhiChu = entity.GhiChu,
                IsActive = entity.IsActive,
                Recipes = entity.NguyenLieuMonAns
                    .Select(x => new DishRecipeLineViewModel
                    {
                        NguyenLieuId = x.NguyenLieuId,
                        DinhLuongMotSuat = x.DinhLuongMotSuat
                    })
                    .ToList()
            };
        }

        await PopulateOptionsAsync(model);
        return View(model);
    }

    [Authorize(Policy = AppPermissions.DishManage)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(DishEditViewModel model)
    {
        var recipes = model.Recipes
            .Where(x => x.NguyenLieuId > 0 && x.DinhLuongMotSuat > 0m)
            .GroupBy(x => x.NguyenLieuId)
            .Select(group => group.Last())
            .ToList();

        if (recipes.Count == 0)
        {
            ModelState.AddModelError(
                nameof(model.Recipes),
                "Món ăn phải có ít nhất một nguyên liệu và định lượng lớn hơn 0.");
        }

        if (await _context.MonAns.AnyAsync(x =>
                x.MaMon == model.MaMon.Trim()
                && x.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.MaMon), "Mã món đã tồn tại.");
        }

        if (!await _context.LoaiMonAns.AnyAsync(x =>
                x.Id == model.LoaiMonAnId && x.IsActive))
        {
            ModelState.AddModelError(nameof(model.LoaiMonAnId), "Loại món không hợp lệ.");
        }

        var recipeIds = recipes.Select(x => x.NguyenLieuId).ToArray();
        if (await _context.NguyenLieus.CountAsync(x =>
                recipeIds.Contains(x.Id) && x.IsActive) != recipeIds.Length)
        {
            ModelState.AddModelError(
                nameof(model.Recipes),
                "Có nguyên liệu không tồn tại hoặc đã ngừng sử dụng.");
        }

        if (!ModelState.IsValid)
        {
            model.Recipes = recipes;
            await PopulateOptionsAsync(model);
            return View(model);
        }

        var entity = model.Id == 0
            ? new MonAn()
            : await _context.MonAns
                .Include(x => x.NguyenLieuMonAns)
                .SingleOrDefaultAsync(x => x.Id == model.Id);
        if (entity is null)
        {
            return NotFound();
        }

        entity.MaMon = model.MaMon.Trim();
        entity.TenMonAn = model.TenMonAn.Trim();
        entity.LoaiMonAnId = model.LoaiMonAnId;
        entity.GhiChu = string.IsNullOrWhiteSpace(model.GhiChu) ? null : model.GhiChu.Trim();
        entity.IsActive = model.IsActive;
        entity.NguyenLieuMonAns.Clear();
        foreach (var recipe in recipes)
        {
            entity.NguyenLieuMonAns.Add(new NguyenLieuMonAn
            {
                NguyenLieuId = recipe.NguyenLieuId,
                DinhLuongMotSuat = recipe.DinhLuongMotSuat
            });
        }

        if (model.Id == 0)
        {
            _context.MonAns.Add(entity);
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã lưu món ăn và công thức.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateOptionsAsync(DishEditViewModel model)
    {
        model.TypeOptions = await _context.LoaiMonAns
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.ThuTu)
            .Select(x => new SelectListItem(x.TenLoaiMon, x.Id.ToString()))
            .ToListAsync();
        model.IngredientOptions = await _context.NguyenLieus
            .AsNoTracking()
            .Include(x => x.DonViTinh)
            .Where(x => x.IsActive)
            .OrderBy(x => x.TenNguyenLieu)
            .Select(x => new SelectListItem(
                $"{x.TenNguyenLieu} ({x.DonViTinh!.TenDonViTinh})",
                x.Id.ToString()))
            .ToListAsync();
        if (model.Recipes.Count == 0)
        {
            model.Recipes = Enumerable.Range(0, 2)
                .Select(_ => new DishRecipeLineViewModel())
                .ToList();
        }
    }
}
