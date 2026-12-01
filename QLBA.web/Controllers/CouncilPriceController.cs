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

[Authorize(Policy = AppPermissions.CouncilPriceView)]
public class CouncilPriceController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly CouncilPriceCopyService _copyService;
    private readonly PriceResolutionService _priceService;
    private readonly TimeProvider _timeProvider;

    public CouncilPriceController(
        ApplicationDbContext context,
        CouncilPriceCopyService copyService,
        PriceResolutionService priceService,
        TimeProvider timeProvider)
    {
        _context = context;
        _copyService = copyService;
        _priceService = priceService;
        _timeProvider = timeProvider;
    }

    [Authorize(Policy = AppPermissions.CouncilPriceManage)]
    [HttpGet]
    public async Task<IActionResult> Copy(int id)
    {
        try
        {
            var today = DateOnly.FromDateTime(
                _timeProvider.GetLocalNow().DateTime);
            var draft = await _copyService.BuildDraftAsync(id, today);
            var model = new CouncilPriceEditViewModel
            {
                SourceDocumentId = draft.SourceDocumentId,
                SoVanBan = draft.SoVanBan,
                CoQuanBanHanh = draft.CoQuanBanHanh,
                NgayBanHanh = draft.NgayBanHanh,
                NgayHieuLuc = draft.NgayHieuLuc,
                TieuDe = draft.TieuDe,
                GhiChu = draft.GhiChu,
                IsActive = true,
                Lines = draft.Lines.Select(x => new CouncilPriceLineViewModel
                {
                    NguyenLieuId = x.NguyenLieuId,
                    TenNguyenLieu = x.TenNguyenLieu,
                    TenDonViTinh = x.TenDonViTinh,
                    DonGia = x.DonGia
                }).ToList()
            };
            await PopulateIngredientsAsync(model);
            return View(nameof(Edit), model);
        }
        catch (InvalidOperationException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    public async Task<IActionResult> Index()
    {
        var documents = await _context.VanBanGias
            .AsNoTracking()
            .Include(x => x.GiaChiTiets)
            .OrderByDescending(x => x.NgayHieuLuc)
            .ToListAsync();
        var ingredients = await _context.NguyenLieus
            .AsNoTracking()
            .Include(x => x.DonViTinh)
            .Where(x => x.IsActive)
            .OrderBy(x => x.TenNguyenLieu)
            .ToListAsync();
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var prices = await _priceService.GetPricesAsync(
            ingredients.Select(x => x.Id),
            today);

        return View(new CouncilPriceIndexViewModel
        {
            Documents = documents,
            CurrentPrices = ingredients.Select(x => new CouncilPriceIngredientViewModel
            {
                MaNguyenLieu = x.MaNguyenLieu,
                TenNguyenLieu = x.TenNguyenLieu,
                DonViTinh = x.DonViTinh?.TenDonViTinh ?? string.Empty,
                DonGia = prices.GetValueOrDefault(x.Id)
            }).ToList()
        });
    }

    [Authorize(Policy = AppPermissions.CouncilPriceManage)]
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        var model = new CouncilPriceEditViewModel();
        if (id.HasValue)
        {
            var document = await _context.VanBanGias
                .AsNoTracking()
                .Include(x => x.GiaChiTiets)
                    .ThenInclude(x => x.NguyenLieu)
                        .ThenInclude(x => x!.DonViTinh)
                .SingleOrDefaultAsync(x => x.Id == id.Value);

            if (document is null)
            {
                return NotFound();
            }

            model = new CouncilPriceEditViewModel
            {
                Id = document.Id,
                SoVanBan = document.SoVanBan,
                CoQuanBanHanh = document.CoQuanBanHanh,
                NgayBanHanh = document.NgayBanHanh,
                NgayHieuLuc = document.NgayHieuLuc,
                TieuDe = document.TieuDe,
                GhiChu = document.GhiChu,
                IsActive = document.IsActive,
                Lines = document.GiaChiTiets
                    .OrderBy(x => x.NguyenLieu!.TenNguyenLieu)
                    .Select(x => new CouncilPriceLineViewModel
                    {
                        NguyenLieuId = x.NguyenLieuId,
                        TenNguyenLieu = x.NguyenLieu?.TenNguyenLieu ?? string.Empty,
                        TenDonViTinh = x.NguyenLieu?.DonViTinh?.TenDonViTinh ?? string.Empty,
                        DonGia = x.DonGia
                    })
                    .ToList()
            };
        }

        await PopulateIngredientsAsync(model);
        return View(model);
    }

    [Authorize(Policy = AppPermissions.CouncilPriceManage)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CouncilPriceEditViewModel model)
    {
        var validLines = model.Lines
            .Where(x => x.NguyenLieuId > 0)
            .GroupBy(x => x.NguyenLieuId)
            .Select(group => group.Last())
            .ToList();

        if (validLines.Count == 0)
        {
            ModelState.AddModelError(
                nameof(model.Lines),
                "Phải nhập giá cho ít nhất một nguyên liệu.");
        }

        if (validLines.Any(x => x.DonGia <= 0m))
        {
            ModelState.AddModelError(
                nameof(model.Lines),
                "Đơn giá phải lớn hơn 0.");
        }

        if (model.NgayHieuLuc < model.NgayBanHanh)
        {
            ModelState.AddModelError(
                nameof(model.NgayHieuLuc),
                "Ngày hiệu lực không được trước ngày ban hành.");
        }

        if (await _context.VanBanGias.AnyAsync(x =>
                x.SoVanBan == model.SoVanBan.Trim()
                && x.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.SoVanBan), "Số văn bản đã tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            model.Lines = validLines;
            await PopulateIngredientsAsync(model);
            return View(model);
        }

        var document = model.Id == 0
            ? new VanBanGia()
            : await _context.VanBanGias
                .Include(x => x.GiaChiTiets)
                .SingleOrDefaultAsync(x => x.Id == model.Id);

        if (document is null)
        {
            return NotFound();
        }

        document.SoVanBan = model.SoVanBan.Trim();
        document.CoQuanBanHanh = model.CoQuanBanHanh.Trim();
        document.NgayBanHanh = model.NgayBanHanh;
        document.NgayHieuLuc = model.NgayHieuLuc;
        document.TieuDe = model.TieuDe.Trim();
        document.GhiChu = string.IsNullOrWhiteSpace(model.GhiChu) ? null : model.GhiChu.Trim();
        document.IsActive = model.IsActive;
        document.GiaChiTiets.Clear();
        foreach (var line in validLines)
        {
            document.GiaChiTiets.Add(new GiaHoiDong
            {
                NguyenLieuId = line.NguyenLieuId,
                DonGia = line.DonGia
            });
        }

        if (model.Id == 0)
        {
            _context.VanBanGias.Add(document);
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã lưu văn bản giá hội đồng.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateIngredientsAsync(CouncilPriceEditViewModel model)
    {
        var ingredients = await _context.NguyenLieus
            .AsNoTracking()
            .Include(x => x.DonViTinh)
            .Where(x => x.IsActive)
            .OrderBy(x => x.TenNguyenLieu)
            .ToListAsync();

        model.IngredientOptions = ingredients
            .Select(x => new SelectListItem(
                $"{x.TenNguyenLieu} ({x.DonViTinh!.TenDonViTinh})",
                x.Id.ToString()))
            .ToList();

        if (model.Lines.Count == 0)
        {
            model.Lines = ingredients.Select(x => new CouncilPriceLineViewModel
            {
                NguyenLieuId = x.Id,
                TenNguyenLieu = x.TenNguyenLieu,
                TenDonViTinh = x.DonViTinh!.TenDonViTinh
            }).ToList();
        }
    }
}
