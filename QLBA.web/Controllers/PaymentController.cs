using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPolicies.CanViewReports)]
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

        if (selectedMonth is < 1 or > 12)
        {
            return BadRequest();
        }

        var query = _context.QuanNhans
            .AsNoTracking()
            .Include(x => x.DonVi)
            .Include(x => x.TieuChuanAn)
            .Where(x => x.IsActive && x.DangDongTien);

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

        var daysInMonth = DateTime.DaysInMonth(selectedYear, selectedMonth);
        var rows = new List<PaymentRowViewModel>();

        foreach (var person in personnel)
        {
            var payment = payments.GetValueOrDefault(person.Id);
            var requiredAmount =
                daysInMonth * (person.TieuChuanAn?.MucDongCoBanNgay ?? 72_000m);
            var refundAmount = 0m;
            var status = payment is null ? "Chưa đóng" : "Đã đóng";

            try
            {
                refundAmount = (await _paymentService.CalculateRefundAsync(
                    person.Id,
                    selectedYear,
                    selectedMonth)).TotalAmount;
            }
            catch (InvalidOperationException)
            {
                status = payment is null ? "Chưa chấm cơm" : "Đã đóng · Chưa chấm cơm";
            }

            rows.Add(new PaymentRowViewModel
            {
                Person = person,
                RequiredAmount = requiredAmount,
                PaidAmount = payment?.SoTienDaDong,
                RefundAmount = refundAmount,
                Status = status
            });
        }

        return View(new PaymentIndexViewModel
        {
            Year = selectedYear,
            Month = selectedMonth,
            CanManage = User.CanManageAllData(),
            Rows = rows
        });
    }

    [Authorize(Policy = AppPolicies.CanManageData)]
    [HttpGet]
    public async Task<IActionResult> Create(int personId, int year, int month)
    {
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

    [Authorize(Policy = AppPolicies.CanManageData)]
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
