using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPermissions.InventoryView)]
public class InventoryController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly InventoryCostService _costService;
    private readonly TimeProvider _timeProvider;

    public InventoryController(
        ApplicationDbContext context,
        InventoryCostService costService,
        TimeProvider timeProvider)
    {
        _context = context;
        _costService = costService;
        _timeProvider = timeProvider;
    }

    public async Task<IActionResult> Index()
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var firstDate = new DateOnly(today.Year, today.Month, 1);
        var nextMonth = firstDate.AddMonths(1);
        var ingredients = await _context.NguyenLieus
            .AsNoTracking()
            .Include(x => x.DonViTinh)
            .OrderBy(x => x.TenNguyenLieu)
            .ToListAsync();
        var config = await _context.CauHinhChiPhiBeps.AsNoTracking().FirstOrDefaultAsync()
            ?? new CauHinhChiPhiBep();
        var issueValue = await _context.ChiTietXuatKhos
            .AsNoTracking()
            .Where(x => x.PhieuXuatKho!.NgayXuat >= firstDate
                        && x.PhieuXuatKho.NgayXuat < nextMonth
                        && x.PhieuXuatKho.TrangThai == TrangThaiChungTu.DaKhoa)
            .SumAsync(x => (decimal?)(x.SoLuong * x.DonGiaVon)) ?? 0m;
        var cost = _costService.Calculate(issueValue, config);
        var expiryLimit = today.AddDays(30);
        var expiringImports = await _context.ChiTietNhapKhos
            .AsNoTracking()
            .Include(x => x.NguyenLieu)
            .Where(x => x.HanSuDung.HasValue
                        && x.HanSuDung >= today
                        && x.HanSuDung <= expiryLimit)
            .OrderBy(x => x.HanSuDung)
            .Take(20)
            .Select(x => new ExpiringStockViewModel
            {
                SoPhieu = x.PhieuNhapKho!.SoPhieu,
                TenNguyenLieu = x.NguyenLieu!.TenNguyenLieu,
                SoLuong = x.SoLuong,
                HanSuDung = x.HanSuDung!.Value,
                DaysRemaining = x.HanSuDung.Value.DayNumber - today.DayNumber
            })
            .ToListAsync();

        return View(new InventoryDashboardViewModel
        {
            TotalStockValue = ingredients.Sum(x => x.SoLuongTon * x.GiaBinhQuan),
            IngredientCount = ingredients.Count,
            LowStockCount = ingredients.Count(x => x.SoLuongTon <= x.MucTonToiThieu),
            MonthlyIssueValue = issueValue,
            MonthlyCost = new InventoryCostResultViewModel
            {
                FuelCost = cost.FuelCost,
                SpiceCost = cost.SpiceCost,
                HygieneCost = cost.HygieneCost,
                TotalCost = cost.TotalCost
            },
            Ingredients = ingredients,
            ExpiringImports = expiringImports
        });
    }
}
