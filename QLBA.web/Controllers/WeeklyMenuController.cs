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

[Authorize(Policy = AppPermissions.WeeklyMenuManage)]
public class WeeklyMenuController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly WeeklyMenuService _service;
    private readonly TimeProvider _timeProvider;

    public WeeklyMenuController(
        ApplicationDbContext context,
        WeeklyMenuService service,
        TimeProvider timeProvider)
    {
        _context = context;
        _service = service;
        _timeProvider = timeProvider;
    }

    public async Task<IActionResult> Index(int? year, int? month)
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var selectedYear = year ?? today.Year;
        var selectedMonth = month ?? today.Month;

        return View(new WeeklyMenuIndexViewModel
        {
            Year = selectedYear,
            Month = selectedMonth,
            Weeks = await _service.GetWeeksAsync(selectedYear, selectedMonth)
        });
    }

    [HttpGet]
    public IActionResult Create() => View(new WeeklyMenuCreateViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(WeeklyMenuCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var week = await _service.CreateWeekAsync(
                model.TuNgay,
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system");
            TempData["SuccessMessage"] = "Đã tạo thực đơn tuần.";
            return RedirectToAction(nameof(Edit), new { id = week.Id });
        }
        catch (Exception exception) when (
            exception is ArgumentException or InvalidOperationException)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var week = await _context.ThucDonTuans
            .AsNoTracking()
            .Include(x => x.Ngays)
                .ThenInclude(x => x.Buois)
                    .ThenInclude(x => x.MonAns)
            .SingleOrDefaultAsync(x => x.Id == id);
        if (week is null)
        {
            return NotFound();
        }

        var model = new WeeklyMenuEditViewModel
        {
            Id = week.Id,
            TuNgay = week.TuNgay,
            DenNgay = week.DenNgay,
            TrangThai = week.TrangThai,
            Days = week.Ngays
                .OrderBy(x => x.Ngay)
                .Select(day => new WeeklyMenuDayViewModel
                {
                    Ngay = day.Ngay,
                    Thu = GetDayName(day.Ngay.DayOfWeek),
                    LaNgayLe = day.LaNgayLe,
                    TenNgayLe = day.TenNgayLe,
                    MucTienNgay = day.MucTienNgay,
                    Meals = day.Buois
                        .OrderBy(x => x.Buoi)
                        .Select(meal => new WeeklyMenuMealViewModel
                        {
                            Buoi = meal.Buoi,
                            TenBuoi = GetMealName(meal.Buoi),
                            SoSuatDuKien = meal.SoSuatDuKien,
                            SelectedDishIds = meal.MonAns
                                .OrderBy(x => x.ThuTu)
                                .Select(x => x.MonAnId)
                                .ToList()
                        })
                        .ToList()
                })
                .ToList()
        };
        await PopulateDishOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(WeeklyMenuEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateDishOptionsAsync(model);
            return View(model);
        }

        try
        {
            await _service.UpdateWeekAsync(
                new UpdateWeeklyMenuRequest(
                    model.Id,
                    model.Days.Select(day => new UpdateMenuDayRequest(
                        day.Ngay,
                        day.LaNgayLe,
                        day.TenNgayLe,
                        day.MucTienNgay,
                        day.Meals.Select(meal => new UpdateMenuMealRequest(
                            meal.Buoi,
                            meal.SoSuatDuKien,
                            meal.SelectedDishIds.Where(x => x > 0).ToList()))
                    .ToList())).ToList()),
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system");
            TempData["SuccessMessage"] = "Đã lưu thực đơn tuần.";
            return RedirectToAction(nameof(Edit), new { id = model.Id });
        }
        catch (Exception exception) when (
            exception is ArgumentException or InvalidOperationException)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            await PopulateDishOptionsAsync(model);
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Lock(int id)
    {
        try
        {
            await _service.LockWeekAsync(
                id,
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system");
            TempData["SuccessMessage"] = "Đã khóa thực đơn tuần.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Edit), new { id });
    }

    public async Task<IActionResult> Print(int id)
    {
        var week = await _context.ThucDonTuans
            .AsNoTracking()
            .Include(x => x.Ngays)
                .ThenInclude(x => x.Buois)
                    .ThenInclude(x => x.MonAns)
                        .ThenInclude(x => x.MonAn)
            .SingleOrDefaultAsync(x => x.Id == id);
        return week is null ? NotFound() : View(week);
    }

    private async Task PopulateDishOptionsAsync(WeeklyMenuEditViewModel model)
    {
        model.DishOptions = await _context.MonAns
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.LoaiMonAn!.ThuTu)
            .ThenBy(x => x.TenMonAn)
            .Select(x => new SelectListItem(
                $"{x.TenMonAn} · {x.LoaiMonAn!.TenLoaiMon}",
                x.Id.ToString()))
            .ToListAsync();
    }

    private static string GetMealName(BuoiAn meal) => meal switch
    {
        BuoiAn.Sang => "Buổi sáng",
        BuoiAn.Trua => "Buổi trưa",
        BuoiAn.Chieu => "Buổi chiều",
        _ => meal.ToString()
    };

    private static string GetDayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Thứ Hai",
        DayOfWeek.Tuesday => "Thứ Ba",
        DayOfWeek.Wednesday => "Thứ Tư",
        DayOfWeek.Thursday => "Thứ Năm",
        DayOfWeek.Friday => "Thứ Sáu",
        DayOfWeek.Saturday => "Thứ Bảy",
        _ => "Chủ nhật"
    };
}
