using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPermissions.SupplierView)]
public class SupplierController : Controller
{
    private readonly ApplicationDbContext _context;

    public SupplierController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _context.NhaCungCaps
            .AsNoTracking()
            .OrderByDescending(x => x.IsActive)
            .ThenBy(x => x.TenNhaCungCap)
            .ToListAsync());
    }

    [Authorize(Policy = AppPermissions.SupplierManage)]
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (!id.HasValue)
        {
            return View(new SupplierEditViewModel());
        }

        var supplier = await _context.NhaCungCaps
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id.Value);

        return supplier is null
            ? NotFound()
            : View(new SupplierEditViewModel
            {
                Id = supplier.Id,
                MaNhaCungCap = supplier.MaNhaCungCap,
                TenNhaCungCap = supplier.TenNhaCungCap,
                NguoiLienHe = supplier.NguoiLienHe,
                DienThoai = supplier.DienThoai,
                DiaChi = supplier.DiaChi,
                IsActive = supplier.IsActive
            });
    }

    [Authorize(Policy = AppPermissions.SupplierManage)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(SupplierEditViewModel model)
    {
        if (await _context.NhaCungCaps.AnyAsync(x =>
                x.MaNhaCungCap == model.MaNhaCungCap.Trim()
                && x.Id != model.Id))
        {
            ModelState.AddModelError(
                nameof(model.MaNhaCungCap),
                "Mã nhà cung cấp đã tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var supplier = model.Id == 0
            ? new NhaCungCap()
            : await _context.NhaCungCaps.SingleOrDefaultAsync(x => x.Id == model.Id);

        if (supplier is null)
        {
            return NotFound();
        }

        supplier.MaNhaCungCap = model.MaNhaCungCap.Trim();
        supplier.TenNhaCungCap = model.TenNhaCungCap.Trim();
        supplier.NguoiLienHe = Normalize(model.NguoiLienHe);
        supplier.DienThoai = Normalize(model.DienThoai);
        supplier.DiaChi = Normalize(model.DiaChi);
        supplier.IsActive = model.IsActive;

        if (model.Id == 0)
        {
            _context.NhaCungCaps.Add(supplier);
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã lưu nhà cung cấp.";
        return RedirectToAction(nameof(Index));
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
