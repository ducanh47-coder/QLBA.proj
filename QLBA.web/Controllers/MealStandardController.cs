using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPolicies.CanViewReports)]
public class MealStandardController : Controller
{
    private readonly ApplicationDbContext _context;

    public MealStandardController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _context.TieuChuanAns
            .AsNoTracking()
            .OrderByDescending(x => x.IsActive)
            .ThenBy(x => x.MucTienNgay)
            .ToListAsync();

        return View(items);
    }

    [Authorize(Policy = AppPolicies.CanManageData)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _context.TieuChuanAns
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id);

        return item is null
            ? NotFound()
            : View(MealStandardEditViewModel.FromEntity(item));
    }

    [Authorize(Policy = AppPolicies.CanManageData)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(MealStandardEditViewModel model)
    {
        if (!model.Id.HasValue)
        {
            return BadRequest();
        }

        if (model.CaloToiDa.HasValue && model.CaloToiDa < model.CaloToiThieu)
        {
            ModelState.AddModelError(
                nameof(model.CaloToiDa),
                "Năng lượng tối đa không được nhỏ hơn mức tối thiểu.");
        }

        if (model.HieuLucDen.HasValue && model.HieuLucDen < model.HieuLucTu)
        {
            ModelState.AddModelError(
                nameof(model.HieuLucDen),
                "Ngày hết hiệu lực không được trước ngày bắt đầu.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var item = await _context.TieuChuanAns
            .SingleOrDefaultAsync(x => x.Id == model.Id.Value);

        if (item is null)
        {
            return NotFound();
        }

        item.TenTieuChuan = model.TenTieuChuan.Trim();
        item.MucTienNgay = model.MucTienNgay;
        item.MucDongCoBanNgay = model.MucDongCoBanNgay;
        item.CaloToiThieu = model.CaloToiThieu;
        item.CaloToiDa = model.CaloToiDa;
        item.HieuLucTu = model.HieuLucTu;
        item.HieuLucDen = model.HieuLucDen;
        item.CanCuPhapLy = string.IsNullOrWhiteSpace(model.CanCuPhapLy)
            ? null
            : model.CanCuPhapLy.Trim();
        item.IsActive = model.IsActive;

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã cập nhật tiêu chuẩn ăn.";
        return RedirectToAction(nameof(Index));
    }
}
