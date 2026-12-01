using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPermissions.PaymentView)]
public class PaymentController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly PaymentService _paymentService;
    private readonly TimeProvider _timeProvider;

    public PaymentController(
        ApplicationDbContext context,
        PaymentService paymentService,
        TimeProvider timeProvider)
    {
        _context = context;
        _paymentService = paymentService;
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

        if (User.HasPermission(AppPermissions.PaymentManage))
        {
            try
            {
                await _paymentService.EnsureMonthlyPaymentsAsync(
                    selectedYear,
                    selectedMonth);
            }
            catch (InvalidOperationException)
            {
                // Tháng chấm cơm chưa được tạo thì chưa thể tự sinh thanh toán.
            }
        }

        var query = _context.QuanNhans
            .AsNoTracking()
            .Include(x => x.DonVi)
            .Include(x => x.TieuChuanAn)
            .Where(x => x.DangDongTien);

        if (!User.CanViewAllData())
        {
            var donViId = User.GetDonViId();
            if (!donViId.HasValue)
            {
                return Forbid();
            }

            query = query.Where(x => x.DonViId == donViId.Value);
        }

        var personnel = await query
            .OrderBy(x => x.DonVi!.ThuTu)
            .ThenBy(x => x.HoTen)
            .ToListAsync();

        var payments = await _context.ThanhToanTienAns
            .AsNoTracking()
            .Where(x => x.Nam == selectedYear && x.Thang == selectedMonth)
            .ToDictionaryAsync(x => x.QuanNhanId);
        personnel = personnel
            .Where(x => x.IsActive || payments.ContainsKey(x.Id))
            .ToList();

        var daysInMonth = DateTime.DaysInMonth(selectedYear, selectedMonth);
        var monthEnd = new DateOnly(selectedYear, selectedMonth, daysInMonth);
        var todayDate = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var rows = new List<PaymentRowViewModel>();

        foreach (var person in personnel)
        {
            var payment = payments.GetValueOrDefault(person.Id);
            var requiredAmount = payment?.SoTienPhaiDong
                ?? daysInMonth * (person.TieuChuanAn?.MucDongCoBanNgay ?? 72_000m);
            var refundAmount = payment is { DaKetSo: true } ? payment.SoTienHoan : 0m;
            var status = payment is null
                ? "Chưa đóng"
                : payment.DaKetSo
                    ? "Đã kết sổ"
                    : "Đã đóng";

            try
            {
                if (payment is not { DaKetSo: true })
                {
                    refundAmount = (await _paymentService.CalculateRefundAsync(
                        person.Id,
                        selectedYear,
                        selectedMonth)).TotalAmount;
                }
            }
            catch (InvalidOperationException)
            {
                status = payment is null ? "Chưa chấm cơm" : "Đã đóng · Chưa chấm cơm";
            }

            rows.Add(new PaymentRowViewModel
            {
                Person = person,
                PaymentId = payment?.Id,
                RequiredAmount = requiredAmount,
                PaidAmount = payment?.SoTienDaDong,
                RefundAmount = refundAmount,
                DaKetSo = payment?.DaKetSo ?? false,
                NgayKetSo = payment?.NgayKetSo,
                CanSettle = payment is { DaKetSo: false }
                    && (todayDate > monthEnd
                        || !person.IsActive
                        || person.NgayRaDonVi.HasValue
                            && person.NgayRaDonVi.Value <= todayDate),
                Status = status
            });
        }

        return View(new PaymentIndexViewModel
        {
            Year = selectedYear,
            Month = selectedMonth,
            CanManage = User.HasPermission(AppPermissions.PaymentManage),
            Rows = rows
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = AppPermissions.PaymentManage)]
    public async Task<IActionResult> Settle(int id, int year, int month)
    {
        try
        {
            var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
            var payment = await _paymentService.SettleAsync(
                id,
                today,
                User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                    ?? "system");
            TempData["SuccessMessage"] =
                $"Đã kết sổ, hoàn trả {payment.SoTienHoan:N0} VNĐ.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }

        return RedirectToAction(nameof(Index), new { year, month });
    }

    [Authorize(Policy = AppPermissions.PaymentManage)]
    [HttpGet]
    public async Task<IActionResult> Create(int personId, int year, int month)
    {
        if (year is < 2000 or > 2200 || month is < 1 or > 12)
        {
            return BadRequest();
        }

        var person = await _context.QuanNhans
            .AsNoTracking()
            .Include(x => x.TieuChuanAn)
            .SingleOrDefaultAsync(x => x.Id == personId);

        if (person is null)
        {
            return NotFound();
        }

        if (await _context.ThanhToanTienAns.AnyAsync(x =>
                x.QuanNhanId == personId && x.Nam == year && x.Thang == month))
        {
            TempData["ErrorMessage"] = "Tháng này đã được ghi nhận thanh toán.";
            return RedirectToAction(nameof(Index), new { year, month });
        }

        var requiredAmount =
            DateTime.DaysInMonth(year, month)
            * (person.TieuChuanAn?.MucDongCoBanNgay ?? 72_000m);

        return View(new PaymentCreateViewModel
        {
            PersonId = person.Id,
            PersonName = person.HoTen,
            Year = year,
            Month = month,
            RequiredAmount = requiredAmount,
            AmountPaid = requiredAmount,
            PaymentDate = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime)
        });
    }

    [Authorize(Policy = AppPermissions.PaymentManage)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PaymentCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _paymentService.CreateMonthlyPaymentAsync(
                model.PersonId,
                model.Year,
                model.Month,
                model.PaymentDate,
                model.AmountPaid,
                model.Note);

            TempData["SuccessMessage"] = "Đã ghi nhận tiền ăn đầu tháng.";
            return RedirectToAction(nameof(Index), new { model.Year, model.Month });
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View(model);
        }
    }

    public async Task<IActionResult> RefundDetails(int personId, int year, int month)
    {
        var person = await _context.QuanNhans
            .AsNoTracking()
            .Include(x => x.DonVi)
            .SingleOrDefaultAsync(x => x.Id == personId);

        if (person is null)
        {
            return NotFound();
        }

        if (!User.CanViewAllData() && person.DonViId != User.GetDonViId())
        {
            return Forbid();
        }

        try
        {
            var result = await _paymentService.CalculateRefundAsync(personId, year, month);
            return View(new RefundDetailsViewModel
            {
                Person = person,
                Year = year,
                Month = month,
                Result = result
            });
        }
        catch (InvalidOperationException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
            return RedirectToAction(nameof(Index), new { year, month });
        }
    }
}
