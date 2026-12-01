using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPermissions.StockImportManage)]
public class StockImportController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly InventoryService _inventoryService;
    private readonly StockSuggestionService _suggestionService;

    public StockImportController(
        ApplicationDbContext context,
        InventoryService inventoryService,
        StockSuggestionService suggestionService)
    {
        _context = context;
        _inventoryService = inventoryService;
        _suggestionService = suggestionService;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _context.PhieuNhapKhos
            .AsNoTracking()
            .Include(x => x.NhaCungCap)
            .Include(x => x.ChiTiets)
            .OrderByDescending(x => x.NgayNhap)
            .ThenByDescending(x => x.Id)
            .ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new StockImportCreateViewModel();
        await PopulateOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StockImportCreateViewModel model)
    {
        var lines = model.Lines
            .Where(x => x.NguyenLieuId > 0 || x.SoLuong > 0m)
            .ToList();
        if (lines.Count == 0)
        {
            ModelState.AddModelError(nameof(model.Lines), "Phải nhập ít nhất một nguyên liệu.");
        }

        if (lines.Any(x => x.NguyenLieuId == 0 || x.SoLuong <= 0m))
        {
            ModelState.AddModelError(
                nameof(model.Lines),
                "Mỗi dòng phải chọn nguyên liệu và số lượng lớn hơn 0.");
        }

        if (!ModelState.IsValid)
        {
            model.Lines = lines;
            await PopulateOptionsAsync(model);
            return View(model);
        }

        try
        {
            var document = await _inventoryService.CreateImportDraftAsync(
                new NhapKhoRequest(
                    model.NgayNhap,
                    model.NhaCungCapId,
                    model.NguoiGiao,
                    model.NguoiNhan,
                    lines
                        .Select(x => new NhapKhoLineRequest(
                            x.NguyenLieuId,
                            x.SoLuong,
                            x.HanSuDung))
                        .ToList()),
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system");

            TempData["SuccessMessage"] = $"Đã lưu nháp phiếu nhập {document.SoPhieu}.";
            return RedirectToAction(nameof(Details), new { id = document.Id });
        }
        catch (Exception exception) when (
            exception is ArgumentException or InvalidOperationException)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            model.Lines = lines;
            await PopulateOptionsAsync(model);
            return View(model);
        }
    }

    public async Task<IActionResult> Details(int id)
    {
        var document = await _context.PhieuNhapKhos
            .AsNoTracking()
            .Include(x => x.NhaCungCap)
            .Include(x => x.Kho)
            .Include(x => x.ChiTiets)
                .ThenInclude(x => x.NguyenLieu)
                    .ThenInclude(x => x!.DonViTinh)
            .SingleOrDefaultAsync(x => x.Id == id);

        return document is null ? NotFound() : View(nameof(Details), document);
    }

    public async Task<IActionResult> Print(int id) => await Details(id);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(int id)
    {
        try
        {
            await _inventoryService.ConfirmImportAsync(id);
            TempData["SuccessMessage"] = "Đã xác nhận nhập kho và cập nhật tồn.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Lock(int id)
    {
        try
        {
            await _inventoryService.ConfirmImportAsync(id);
            TempData["SuccessMessage"] = "Đã xác nhận nhập kho.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task PopulateOptionsAsync(StockImportCreateViewModel model)
    {
        model.SupplierOptions = await _context.NhaCungCaps
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.TenNhaCungCap)
            .Select(x => new SelectListItem(x.TenNhaCungCap, x.Id.ToString()))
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
        model.Suggestions = await _suggestionService.GetImportSuggestionsAsync(
            model.NgayNhap);

        if (model.Lines.Count == 0)
        {
            model.Lines = model.Suggestions.Count > 0
                ? model.Suggestions.Select(x => new StockImportLineViewModel
                {
                    NguyenLieuId = x.IngredientId,
                    SoLuong = x.Quantity
                }).ToList()
                : Enumerable.Range(0, 2)
                    .Select(_ => new StockImportLineViewModel())
                    .ToList();
        }
    }
}
