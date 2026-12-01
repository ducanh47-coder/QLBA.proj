using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPermissions.AttendanceView)]
public class MealAttendanceController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly MealAttendanceService _attendanceService;
    private readonly TimeProvider _timeProvider;

    public MealAttendanceController(
        ApplicationDbContext context,
        MealAttendanceService attendanceService,
        TimeProvider timeProvider)
    {
        _context = context;
        _attendanceService = attendanceService;
        _timeProvider = timeProvider;
    }

    public async Task<IActionResult> Index(int? year, int? month)
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var selectedYear = year ?? today.Year;
        var selectedMonth = month ?? today.Month;

        if (selectedYear is < 2000 or > 2200 || selectedMonth is < 1 or > 12)
        {
            return BadRequest();
        }

        var attendanceMonth = await _context.KyChamComs
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Nam == selectedYear && x.Thang == selectedMonth);

        var units = new List<AttendanceUnitSummaryViewModel>();

        if (attendanceMonth is not null)
        {
            var query = _context.ChamComs
                .AsNoTracking()
                .Where(x => x.KyChamComId == attendanceMonth.Id);

            if (!User.CanViewAllData())
            {
                var donViId = User.GetDonViId();
                if (!donViId.HasValue)
                {
                    return Forbid();
                }

                query = query.Where(x => x.QuanNhan!.DonViId == donViId.Value);
            }

            var rows = await query
                .Select(x => new
                {
                    x.QuanNhanId,
                    x.QuanNhan!.DonViId,
                    TenDonVi = x.QuanNhan.DonVi!.TenDonVi,
                    x.Buoi,
                    x.CoAn
                })
                .ToListAsync();

            units = rows
                .GroupBy(x => new { x.DonViId, x.TenDonVi })
                .Select(group => new AttendanceUnitSummaryViewModel
                {
                    DonViId = group.Key.DonViId,
                    TenDonVi = group.Key.TenDonVi,
                    PersonCount = group.Select(x => x.QuanNhanId).Distinct().Count(),
                    BreakfastCount = group.Count(x => x.Buoi == BuoiAn.Sang && x.CoAn),
                    LunchCount = group.Count(x => x.Buoi == BuoiAn.Trua && x.CoAn),
                    DinnerCount = group.Count(x => x.Buoi == BuoiAn.Chieu && x.CoAn)
                })
                .OrderBy(x => x.TenDonVi)
                .ToList();
        }

        var grid = attendanceMonth is null
            ? null
            : await _attendanceService.GetMonthGridAsync(
                selectedYear,
                selectedMonth,
                User.CanViewAllData() ? null : User.GetDonViId(),
                User.HasPermission(AppPermissions.AttendanceEdit));

        return View(new MealAttendanceIndexViewModel
        {
            Year = selectedYear,
            Month = selectedMonth,
            AttendanceMonth = attendanceMonth,
            CanInitialize = User.HasPermission(AppPermissions.AttendanceInitialize),
            Units = units,
            Grid = grid
        });
    }

    [Authorize(Policy = AppPermissions.AttendanceInitialize)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Initialize(int year, int month)
    {
        try
        {
            await _attendanceService.InitializeMonthAsync(
                year,
                month,
                User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "system");

            TempData["SuccessMessage"] =
                $"Đã khởi tạo tháng {month:00}/{year}; toàn bộ quân nhân mặc định ăn đủ ba bữa.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Index), new { year, month });
    }

    [Authorize(Policy = AppPermissions.AttendanceEdit)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateCell(
        int kyChamComId,
        int quanNhanId,
        DateOnly ngay,
        BuoiAn buoi,
        bool coAn,
        string? reason)
    {
        if (!User.CanManageAllData() && !User.GetDonViId().HasValue)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var month = await _context.KyChamComs
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == kyChamComId);
        if (month is null)
        {
            return NotFound();
        }

        try
        {
            await _attendanceService.UpdateMealAsync(
                new UpdateMealAttendanceRequest(
                    kyChamComId,
                    quanNhanId,
                    ngay,
                    buoi,
                    coAn,
                    reason,
                    await BuildReporterSnapshotAsync()),
                User.CanManageAllData() ? null : User.GetDonViId());
            TempData["SuccessMessage"] = coAn
                ? "Đã tích chấm ăn."
                : "Đã ghi nhận không ăn và lý do.";
        }
        catch (Exception exception) when (
            exception is ArgumentException
            or InvalidOperationException
            or UnauthorizedAccessException)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Index), new
        {
            year = month.Nam,
            month = month.Thang
        });
    }

    [Authorize(Policy = AppPermissions.AttendanceEdit)]
    [HttpGet]
    public async Task<IActionResult> QuickMark(int id)
    {
        var month = await _context.KyChamComs
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id);

        if (month is null)
        {
            return NotFound();
        }

        if (month.TrangThai == TrangThaiKyChamCom.DaKhoa)
        {
            TempData["ErrorMessage"] = "Kỳ chấm cơm đã khóa.";
            return RedirectToAction(nameof(Index), new { year = month.Nam, month = month.Thang });
        }

        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var suggestedDate = today >= month.TuNgay && today <= month.DenNgay
            ? today
            : month.TuNgay;

        var model = new QuickMarkViewModel
        {
            KyChamComId = month.Id,
            FromDate = suggestedDate,
            ToDate = suggestedDate,
            MinDate = month.TuNgay,
            MaxDate = month.DenNgay,
            ReporterHoTen = User.GetDisplayName(),
            ReporterCapBac = User.FindFirst(AppClaimTypes.CapBac)?.Value ?? string.Empty,
            ReporterChucVu = User.FindFirst(AppClaimTypes.ChucVu)?.Value ?? string.Empty
        };

        await PopulateQuickMarkOptionsAsync(model);
        return View(model);
    }

    [Authorize(Policy = AppPermissions.AttendanceEdit)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickMark(QuickMarkViewModel model)
    {
        var month = await _context.KyChamComs
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == model.KyChamComId);

        if (month is null)
        {
            return NotFound();
        }

        if (!model.Breakfast && !model.Lunch && !model.Dinner)
        {
            ModelState.AddModelError(string.Empty, "Phải chọn ít nhất một bữa ăn.");
        }

        if (!model.CoAn && string.IsNullOrWhiteSpace(model.Reason))
        {
            ModelState.AddModelError(nameof(model.Reason), "Cắt cơm phải có lý do.");
        }

        if (!User.CanManageAllData() && !User.GetDonViId().HasValue)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            await PopulateQuickMarkOptionsAsync(model);
            return View(model);
        }

        try
        {
            var affected = await _attendanceService.QuickMarkAsync(
                new QuickMarkMealRequest(
                    model.KyChamComId,
                    model.QuanNhanId,
                    model.FromDate,
                    model.ToDate,
                    model.Breakfast,
                    model.Lunch,
                    model.Dinner,
                    model.CoAn,
                    model.Reason,
                    new ReporterSnapshot(
                        model.ReporterHoTen,
                        model.ReporterCapBac,
                        model.ReporterChucVu,
                        model.ReporterDonVi)),
                User.CanManageAllData() ? null : User.GetDonViId());

            TempData["SuccessMessage"] = $"Đã cập nhật {affected} lượt bữa ăn.";
            return RedirectToAction(nameof(Index), new { year = month.Nam, month = month.Thang });
        }
        catch (Exception exception) when (
            exception is ArgumentException
            or InvalidOperationException
            or UnauthorizedAccessException)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            await PopulateQuickMarkOptionsAsync(model);
            return View(model);
        }
    }

    public async Task<IActionResult> Day(int id, DateOnly date)
    {
        var month = await _context.KyChamComs
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id);

        if (month is null || date < month.TuNgay || date > month.DenNgay)
        {
            return NotFound();
        }

        var query = _context.ChamComs
            .AsNoTracking()
            .Include(x => x.QuanNhan)
                .ThenInclude(x => x!.DonVi)
            .Where(x => x.KyChamComId == id && x.Ngay == date);

        if (!User.CanViewAllData())
        {
            var donViId = User.GetDonViId();
            if (!donViId.HasValue)
            {
                return Forbid();
            }

            query = query.Where(x => x.QuanNhan!.DonViId == donViId.Value);
        }

        var rows = await query.ToListAsync();
        var viewModel = new DayAttendanceViewModel
        {
            Month = month,
            Date = date,
            Rows = rows
                .GroupBy(x => x.QuanNhanId)
                .Select(group =>
                {
                    var first = group.First();
                    var reporter = group
                        .Where(x => !string.IsNullOrWhiteSpace(x.NguoiBaoCaoHoTen))
                        .OrderByDescending(x => x.CapNhatLuc)
                        .FirstOrDefault();

                    return new DayAttendanceRowViewModel
                    {
                        MaQuanNhan = first.QuanNhan!.MaQuanNhan,
                        HoTen = first.QuanNhan.HoTen,
                        TenDonVi = first.QuanNhan.DonVi?.TenDonVi ?? string.Empty,
                        Breakfast = group.Any(x => x.Buoi == BuoiAn.Sang && x.CoAn),
                        Lunch = group.Any(x => x.Buoi == BuoiAn.Trua && x.CoAn),
                        Dinner = group.Any(x => x.Buoi == BuoiAn.Chieu && x.CoAn),
                        Reason = group
                            .Select(x => x.LyDo)
                            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)),
                        Reporter = reporter is null
                            ? null
                            : $"{reporter.NguoiBaoCaoHoTen} - {reporter.NguoiBaoCaoCapBac}, {reporter.NguoiBaoCaoChucVu}"
                    };
                })
                .OrderBy(x => x.TenDonVi)
                .ThenBy(x => x.HoTen)
                .ToList()
        };

        return View(viewModel);
    }

    private async Task PopulateQuickMarkOptionsAsync(QuickMarkViewModel model)
    {
        var month = await _context.KyChamComs
            .AsNoTracking()
            .SingleAsync(x => x.Id == model.KyChamComId);

        var query = _context.QuanNhans
            .AsNoTracking()
            .Include(x => x.DonVi)
            .Where(x => x.IsActive);

        if (!User.CanManageAllData())
        {
            var donViId = User.GetDonViId();
            query = query.Where(x => x.DonViId == donViId);
        }

        var personnel = await query
            .OrderBy(x => x.HoTen)
            .ToListAsync();

        model.PersonnelOptions = personnel
            .Select(x => new SelectListItem(
                $"{x.MaQuanNhan} - {x.HoTen} ({x.DonVi!.TenDonVi})",
                x.Id.ToString()))
            .ToList();

        model.MinDate = month.TuNgay;
        model.MaxDate = month.DenNgay;

        var donViIdClaim = User.GetDonViId();
        if (donViIdClaim.HasValue && string.IsNullOrWhiteSpace(model.ReporterDonVi))
        {
            model.ReporterDonVi = await _context.DonVis
                .Where(x => x.Id == donViIdClaim.Value)
                .Select(x => x.TenDonVi)
                .SingleOrDefaultAsync() ?? string.Empty;
        }
    }

    private async Task<ReporterSnapshot> BuildReporterSnapshotAsync()
    {
        var donViId = User.GetDonViId();
        var unitName = donViId.HasValue
            ? await _context.DonVis
                .Where(x => x.Id == donViId.Value)
                .Select(x => x.TenDonVi)
                .SingleOrDefaultAsync()
            : null;

        return new ReporterSnapshot(
            User.GetDisplayName(),
            User.FindFirst(AppClaimTypes.CapBac)?.Value ?? "Chưa cập nhật",
            User.FindFirst(AppClaimTypes.ChucVu)?.Value ?? "Chưa cập nhật",
            unitName ?? "Toàn hệ thống");
    }
}
