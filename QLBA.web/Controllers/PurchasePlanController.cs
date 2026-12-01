using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPermissions.PurchasePlanManage)]
public class PurchasePlanController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly PurchasePlanService _service;
    private readonly StockPurchaseRecommendationService _recommendationService;

    public PurchasePlanController(
        ApplicationDbContext context,
        PurchasePlanService service,
        StockPurchaseRecommendationService recommendationService)
    {
        _context = context;
        _service = service;
        _recommendationService = recommendationService;
    }

    public async Task<IActionResult> Index()
    {
        var weeks = await _context.ThucDonTuans
            .AsNoTracking()
            .Include(x => x.DuChiMuaHangs)
                .ThenInclude(x => x.ChiTiets)
            .OrderByDescending(x => x.TuNgay)
            .ToListAsync();

        return View(new PurchasePlanIndexViewModel
        {
            Weeks = weeks.Select(week =>
            {
                var plan = week.DuChiMuaHangs.FirstOrDefault();
                return new PurchasePlanWeekViewModel
                {
                    WeekId = week.Id,
                    TuNgay = week.TuNgay,
                    DenNgay = week.DenNgay,
                    MenuStatus = week.TrangThai,
                    PlanId = plan?.Id,
                    PlanStatus = plan?.TrangThai,
                    TotalAmount = plan?.TongTien ?? 0m,
                    MissingPrice = plan?.ThieuGia ?? false
                };
            }).ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(int weekId)
    {
        try
        {
            var plan = await _service.GenerateAsync(
                weekId,
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system");
            TempData["SuccessMessage"] = "Đã tổng hợp bảng kê mua hàng.";
            return RedirectToAction(nameof(Details), new { id = plan.Id });
        }
        catch (InvalidOperationException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    public async Task<IActionResult> Details(int id)
    {
        var model = await LoadDetailsAsync(id);
        return model is null ? NotFound() : View(model);
    }

    public async Task<IActionResult> Print(int id)
    {
        var model = await LoadDetailsAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Lock(int id)
    {
        try
        {
            await _service.LockAsync(
                id,
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system");
            TempData["SuccessMessage"] = "Đã khóa bảng kê mua hàng.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<PurchasePlanDetailsViewModel?> LoadDetailsAsync(int id)
    {
        var plan = await LoadPlanAsync(id);
        if (plan is null)
        {
            return null;
        }

        var ingredientIds = plan.ChiTiets
            .Select(x => x.NguyenLieuId)
            .Distinct()
            .ToArray();
        var stock = await _context.NguyenLieus
            .AsNoTracking()
            .Where(x => ingredientIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.SoLuongTon);
        var recommendations = _recommendationService.Calculate(
            plan.ChiTiets.Select(x => new PurchaseRequirement(
                x.NguyenLieuId,
                x.SoLuongCanMua)),
            stock);
        var recommendationMap = recommendations.ToDictionary(x => x.IngredientId);

        return new PurchasePlanDetailsViewModel
        {
            Plan = plan,
            Lines = plan.ChiTiets
                .OrderBy(x => x.NguyenLieu?.TenNguyenLieu)
                .Select(x => new PurchasePlanRecommendationRowViewModel
                {
                    Detail = x,
                    Recommendation = recommendationMap[x.NguyenLieuId]
                })
                .ToList()
        };
    }

    private Task<DuChiMuaHang?> LoadPlanAsync(int id)
    {
        return _context.DuChiMuaHangs
            .AsNoTracking()
            .Include(x => x.ThucDonTuan)
            .Include(x => x.ChiTiets)
                .ThenInclude(x => x.NguyenLieu)
                    .ThenInclude(x => x!.DonViTinh)
            .SingleOrDefaultAsync(x => x.Id == id);
    }
}
