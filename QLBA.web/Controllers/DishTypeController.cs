using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPermissions.DishView)]
public class DishTypeController : Controller
{
    private readonly ApplicationDbContext _context;

    public DishTypeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _context.LoaiMonAns
            .AsNoTracking()
            .Include(x => x.MonAns)
            .OrderBy(x => x.ThuTu)
            .ThenBy(x => x.TenLoaiMon)
            .ToListAsync());
    }

    [Authorize(Policy = AppPermissions.DishManage)]
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (!id.HasValue)
        {
            return View(new DishTypeEditViewModel { ThuTu = 10 });
        }

        var entity = await _context.LoaiMonAns.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id.Value);
        if (entity is null)
        {
            return NotFound();
        }

        return View(new DishTypeEditViewModel
        {
            Id = entity.Id,
            MaLoaiMon = entity.MaLoaiMon,
            TenLoaiMon = entity.TenLoaiMon,
            ThuTu = entity.ThuTu,
            NhomMon = entity.NhomMon,
            IsActive = entity.IsActive
        });
    }

    [Authorize(Policy = AppPermissions.DishManage)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(DishTypeEditViewModel model)
    {
        if (await _context.LoaiMonAns.AnyAsync(x =>
                x.MaLoaiMon == model.MaLoaiMon.Trim()
                && x.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.MaLoaiMon), "Mã loại món đã tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var entity = model.Id == 0
            ? new LoaiMonAn()
            : await _context.LoaiMonAns.SingleOrDefaultAsync(x => x.Id == model.Id);
        if (entity is null)
        {
            return NotFound();
        }

        entity.MaLoaiMon = model.MaLoaiMon.Trim();
        entity.TenLoaiMon = model.TenLoaiMon.Trim();
        entity.ThuTu = model.ThuTu;
        entity.NhomMon = model.NhomMon.Trim();
        entity.IsActive = model.IsActive;
        if (model.Id == 0)
        {
            _context.LoaiMonAns.Add(entity);
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã lưu loại món.";
        return RedirectToAction(nameof(Index));
    }
}
