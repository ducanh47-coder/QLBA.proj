using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPermissions.MealStandardView)]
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

    [Authorize(Policy = AppPermissions.MealStandardManage)]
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

    [Authorize(Policy = AppPermissions.MealStandardManage)]
    [HttpGet]
    public IActionResult Create()
    {
        return View(nameof(Edit), new MealStandardEditViewModel
        {
            HieuLucTu = DateOnly.FromDateTime(DateTime.Today),
            IsActive = true
        });
    }

    [Authorize(Policy = AppPermissions.MealStandardManage)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(MealStandardEditViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.MaTieuChuan)
            && await _context.TieuChuanAns.AnyAsync(x =>
                x.MaTieuChuan == model.MaTieuChuan.Trim()
                && (!model.Id.HasValue || x.Id != model.Id.Value)))
        {
            ModelState.AddModelError(nameof(model.MaTieuChuan), "Mã tiêu chuẩn đã tồn tại.");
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

        var item = model.Id.HasValue
            ? await _context.TieuChuanAns
                .SingleOrDefaultAsync(x => x.Id == model.Id.Value)
            : new TieuChuanAn();

        if (item is null)
        {
            return NotFound();
        }

        item.MaTieuChuan = model.MaTieuChuan.Trim();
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

        if (!model.Id.HasValue)
        {
            _context.TieuChuanAns.Add(item);
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = model.Id.HasValue
            ? "Đã cập nhật tiêu chuẩn ăn."
            : "Đã tạo tiêu chuẩn ăn.";
        return RedirectToAction(nameof(Index));
    }
}
