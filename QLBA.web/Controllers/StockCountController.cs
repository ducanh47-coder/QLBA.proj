using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPermissions.StockCountManage)]
public class StockCountController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly StockCountService _service;

    public StockCountController(
        ApplicationDbContext context,
        StockCountService service)
    {
        _context = context;
        _service = service;
    }

    public async Task<IActionResult> Index()
    {
        var documents = await _context.PhieuKiemKes
            .AsNoTracking()
            .Include(x => x.ChiTiets)
            .Include(x => x.Kho)
            .OrderByDescending(x => x.NgayKiemKe)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        return View(documents);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new StockCountCreateViewModel();
        await PopulateDraftLinesAsync(model.Lines);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StockCountCreateViewModel model)
    {
        var lines = model.Lines
            .Where(x => x.NguyenLieuId > 0)
            .ToList();
        if (lines.Count == 0)
        {
            ModelState.AddModelError(
                nameof(model.Lines),
                "Chưa có nguyên liệu để kiểm kê.");
        }

        if (!ModelState.IsValid)
        {
            model.Lines = lines;
            if (model.Lines.Count == 0)
            {
                await PopulateDraftLinesAsync(model.Lines);
            }

            return View(model);
        }

        try
        {
            var document = await _service.CreateDraftAsync(
                new CreateStockCountRequest(
                    model.NgayKiemKe,
                    model.NguoiKiem,
                    model.GhiChu,
                    lines.Select(x => new StockCountLineRequest(
                        x.NguyenLieuId,
                        x.SoLuongThucTe)).ToList()),
                CurrentUserId);
            TempData["SuccessMessage"] = "Đã lưu phiếu kiểm kê ở trạng thái nháp.";
            return RedirectToAction(nameof(Details), new { id = document.Id });
        }
        catch (Exception exception) when (
            exception is ArgumentException or InvalidOperationException)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            model.Lines = lines;
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await LoadEditModelAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(StockCountEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _service.UpdateDraftAsync(
                model.Id,
                model.Lines
                    .Where(x => x.NguyenLieuId > 0)
                    .Select(x => new StockCountLineRequest(
                        x.NguyenLieuId,
                        x.SoLuongThucTe))
                    .ToList(),
                CurrentUserId);
            TempData["SuccessMessage"] = "Đã cập nhật phiếu kiểm kê.";
            return RedirectToAction(nameof(Edit), new { id = model.Id });
        }
        catch (Exception exception) when (
            exception is ArgumentException or InvalidOperationException)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View(model);
        }
    }

    public async Task<IActionResult> Details(int id)
    {
        var document = await _context.PhieuKiemKes
            .AsNoTracking()
            .Include(x => x.Kho)
            .Include(x => x.ChiTiets)
                .ThenInclude(x => x.NguyenLieu)
                    .ThenInclude(x => x!.DonViTinh)
            .SingleOrDefaultAsync(x => x.Id == id);

        return document is null ? NotFound() : View(document);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(int id)
    {
        try
        {
            await _service.ConfirmAsync(id, CurrentUserId);
            TempData["SuccessMessage"] = "Đã xác nhận và điều chỉnh tồn kho.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";

    private async Task<StockCountEditViewModel?> LoadEditModelAsync(int id)
    {
        var document = await _context.PhieuKiemKes
            .AsNoTracking()
            .Include(x => x.ChiTiets)
                .ThenInclude(x => x.NguyenLieu)
                    .ThenInclude(x => x!.DonViTinh)
            .SingleOrDefaultAsync(x => x.Id == id);

        if (document is null)
        {
            return null;
        }

        return new StockCountEditViewModel
        {
            Id = document.Id,
            SoPhieu = document.SoPhieu,
            NgayKiemKe = document.NgayKiemKe,
            NguoiKiem = document.NguoiKiem,
            GhiChu = document.GhiChu,
            IsConfirmed = document.TrangThai == TrangThaiKiemKe.DaXacNhan,
            Lines = document.ChiTiets
                .OrderBy(x => x.NguyenLieu!.TenNguyenLieu)
                .Select(x => new StockCountLineInputViewModel
                {
                    NguyenLieuId = x.NguyenLieuId,
                    MaNguyenLieu = x.NguyenLieu?.MaNguyenLieu ?? string.Empty,
                    TenNguyenLieu = x.NguyenLieu?.TenNguyenLieu ?? string.Empty,
                    TenDonViTinh = x.NguyenLieu?.DonViTinh?.TenDonViTinh ?? string.Empty,
                    SoLuongSoSach = x.SoLuongSoSach,
                    SoLuongThucTe = x.SoLuongThucTe
                })
                .ToList()
        };
    }

    private async Task PopulateDraftLinesAsync(
        List<StockCountLineInputViewModel> target)
    {
        target.Clear();
        var ingredients = await _context.NguyenLieus
            .AsNoTracking()
            .Include(x => x.DonViTinh)
            .Where(x => x.IsActive)
            .OrderBy(x => x.NhomNguyenLieu)
            .ThenBy(x => x.TenNguyenLieu)
            .ToListAsync();

        target.AddRange(ingredients.Select(x => new StockCountLineInputViewModel
        {
            NguyenLieuId = x.Id,
            MaNguyenLieu = x.MaNguyenLieu,
            TenNguyenLieu = x.TenNguyenLieu,
            TenDonViTinh = x.DonViTinh?.TenDonViTinh ?? string.Empty,
            SoLuongSoSach = x.SoLuongTon,
            SoLuongThucTe = x.SoLuongTon
        }));
    }
}
