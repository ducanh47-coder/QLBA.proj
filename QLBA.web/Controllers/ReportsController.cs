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

[Authorize(Policy = AppPermissions.ReportsView)]
public class ReportsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly PaymentService _paymentService;
    private readonly InventoryExpenseService _inventoryExpenseService;
    private readonly TimeProvider _timeProvider;

    public ReportsController(
        ApplicationDbContext context,
        PaymentService paymentService,
        InventoryExpenseService inventoryExpenseService,
        TimeProvider timeProvider)
    {
        _context = context;
        _paymentService = paymentService;
        _inventoryExpenseService = inventoryExpenseService;
        _timeProvider = timeProvider;
    }

    public IActionResult Index() => RedirectToAction(nameof(Personnel));

    public async Task<IActionResult> Personnel(DateOnly? fromDate, DateOnly? toDate, int? donViId)
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var firstDate = new DateOnly(today.Year, today.Month, 1);
        var selectedFromDate = fromDate ?? firstDate;
        var selectedToDate = toDate ?? firstDate.AddMonths(1).AddDays(-1);

        if (selectedToDate < selectedFromDate
            || selectedToDate.DayNumber - selectedFromDate.DayNumber > 366)
        {
            ModelState.AddModelError(string.Empty, "Khoảng ngày báo cáo không hợp lệ.");
        }

        var viewAll = User.CanViewAllData();
        var scopedDonViId = viewAll ? donViId : User.GetDonViId();

        if (!viewAll && !scopedDonViId.HasValue)
        {
            return Forbid();
        }

        var reportQuery = _context.BaoCaoQuanSos
            .AsNoTracking()
            .Include(x => x.DonVi)
            .Where(x =>
                x.LoaiBaoCao == LoaiBaoCaoQuanSo.ThuongXuyen
                && x.Ngay >= selectedFromDate
                && x.Ngay <= selectedToDate);

        if (scopedDonViId.HasValue)
        {
            reportQuery = reportQuery.Where(x => x.DonViId == scopedDonViId.Value);
        }

        var reports = await reportQuery.ToListAsync();
        var rows = reports
            .GroupBy(x => new { x.DonViId, TenDonVi = x.DonVi?.TenDonVi ?? string.Empty })
            .Select(group => new PersonnelReportRowViewModel
            {
                TenDonVi = group.Key.TenDonVi,
                TongQuanSo = group.Sum(x => x.TongQuanSo),
                HaSiQuan = group.Sum(x => x.SoHaSiQuan),
                HocVienSiQuan = group.Sum(x => x.SoHocVienSiQuan),
                SiQuan = group.Sum(x => x.SoSiQuan),
                QuanNhanChuyenNghiep = group.Sum(x => x.SoQuanNhanChuyenNghiep),
                Khac = group.Sum(x => x.SoKhac),
                SuatSang = group.Sum(x => x.SoSuatSang),
                SuatTrua = group.Sum(x => x.SoSuatTrua),
                SuatChieu = group.Sum(x => x.SoSuatChieu),
                CapNhatLuc = group.Max(x => x.CreatedAt)
            })
            .OrderBy(x => x.TenDonVi)
            .ToList();

        var unitQuery = _context.DonVis.AsNoTracking().Where(x => x.IsActive);
        if (!viewAll)
        {
            unitQuery = unitQuery.Where(x => x.Id == scopedDonViId);
        }

        return View(new PersonnelReportViewModel
        {
            FromDate = selectedFromDate,
            ToDate = selectedToDate,
            DonViId = donViId,
            UnitOptions = await unitQuery
                .OrderBy(x => x.ThuTu)
                .Select(x => new SelectListItem(x.TenDonVi, x.Id.ToString()))
                .ToListAsync(),
            Rows = rows,
            TotalPersonnel = rows.Sum(x => x.TongQuanSo),
            TotalBreakfast = rows.Sum(x => x.SuatSang),
            TotalLunch = rows.Sum(x => x.SuatTrua),
            TotalDinner = rows.Sum(x => x.SuatChieu)
        });
    }

    [Authorize(Policy = AppPermissions.ReportsSubmit)]
    [HttpGet]
    public async Task<IActionResult> SubmitPersonnel(DateOnly? date)
    {
        var selectedDate = date ?? DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var model = new SubmitPersonnelReportViewModel
        {
            Date = selectedDate,
            ReportType = LoaiBaoCaoQuanSo.ThuongXuyen,
            ReporterHoTen = User.GetDisplayName(),
            ReporterCapBac = User.FindFirst(AppClaimTypes.CapBac)?.Value ?? string.Empty,
            ReporterChucVu = User.FindFirst(AppClaimTypes.ChucVu)?.Value ?? string.Empty
        };

        await PopulateSubmitOptionsAsync(model);
        return View(model);
    }

    [Authorize(Policy = AppPermissions.ReportsSubmit)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitPersonnel(SubmitPersonnelReportViewModel model)
    {
        var componentTotal =
            model.SoHaSiQuan
            + model.SoHocVienSiQuan
            + model.SoSiQuan
            + model.SoQuanNhanChuyenNghiep
            + model.SoKhac;

        if (componentTotal != model.TongQuanSo)
        {
            ModelState.AddModelError(
                nameof(model.TongQuanSo),
                "Tổng quân số phải bằng tổng các thành phần.");
        }

        if (!User.CanManageAllData())
        {
            var donViId = User.GetDonViId();
            if (!donViId.HasValue || model.DonViId != donViId.Value)
            {
                return Forbid();
            }
        }

        if (!await _context.DonVis.AnyAsync(x => x.Id == model.DonViId && x.IsActive))
        {
            ModelState.AddModelError(nameof(model.DonViId), "Đơn vị không hợp lệ.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateSubmitOptionsAsync(model);
            return View(model);
        }

        var unitName = await _context.DonVis
            .Where(x => x.Id == model.DonViId)
            .Select(x => x.TenDonVi)
            .SingleAsync();

        var report = await _context.BaoCaoQuanSos.SingleOrDefaultAsync(x =>
            x.DonViId == model.DonViId
            && x.Ngay == model.Date
            && x.LoaiBaoCao == model.ReportType);

        if (report is null)
        {
            report = new BaoCaoQuanSo();
            _context.BaoCaoQuanSos.Add(report);
        }

        report.DonViId = model.DonViId;
        report.Ngay = model.Date;
        report.LoaiBaoCao = model.ReportType;
        report.TongQuanSo = model.TongQuanSo;
        report.SoHaSiQuan = model.SoHaSiQuan;
        report.SoHocVienSiQuan = model.SoHocVienSiQuan;
        report.SoSiQuan = model.SoSiQuan;
        report.SoQuanNhanChuyenNghiep = model.SoQuanNhanChuyenNghiep;
        report.SoKhac = model.SoKhac;
        report.SoSuatSang = model.SoSuatSang;
        report.SoSuatTrua = model.SoSuatTrua;
        report.SoSuatChieu = model.SoSuatChieu;
        report.NguoiBaoCao = model.ReporterHoTen.Trim();
        report.CapBac = model.ReporterCapBac.Trim();
        report.ChucVu = model.ReporterChucVu.Trim();
        report.TenDonViSnapshot = unitName;
        report.NguoiTaoId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
        report.GhiChu = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim();
        report.CreatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Đã gửi báo cáo quân số.";
        return RedirectToAction(nameof(Personnel), new
        {
            fromDate = model.Date,
            toDate = model.Date
        });
    }

    public async Task<IActionResult> Finance(int? year, int? month)
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var selectedYear = year ?? today.Year;
        var selectedMonth = month ?? today.Month;

        var paymentQuery = _context.ThanhToanTienAns
            .AsNoTracking()
            .Where(x => x.Nam == selectedYear && x.Thang == selectedMonth);

        var personQuery = _context.QuanNhans
            .AsNoTracking()
            .Where(x => x.IsActive && x.DangDongTien);

        if (!User.CanViewAllData())
        {
            var donViId = User.GetDonViId();
            if (!donViId.HasValue)
            {
                return Forbid();
            }

            paymentQuery = paymentQuery.Where(x => x.QuanNhan!.DonViId == donViId.Value);
            personQuery = personQuery.Where(x => x.DonViId == donViId.Value);
        }

        var paidRevenue = await paymentQuery.SumAsync(x => (decimal?)x.SoTienDaDong) ?? 0m;
        var payerIds = await personQuery.Select(x => x.Id).ToListAsync();
        var refundTotal = 0m;

        foreach (var personId in payerIds)
        {
            try
            {
                refundTotal += (await _paymentService.CalculateRefundAsync(
                    personId,
                    selectedYear,
                    selectedMonth)).TotalAmount;
            }
            catch (InvalidOperationException)
            {
                // Khoản hoàn tiền chỉ xuất hiện sau khi kỳ chấm cơm được tạo.
            }
        }

        var inventoryExpense = await _inventoryExpenseService.GetMonthlyAsync(
            selectedYear,
            selectedMonth);
        var pendingExpenseTotal = inventoryExpense.TotalCost;

        return View(new FinanceReportViewModel
        {
            Year = selectedYear,
            Month = selectedMonth,
            PaidRevenue = paidRevenue,
            RefundTotal = refundTotal,
            PendingExpenseTotal = pendingExpenseTotal,
            Difference = paidRevenue - refundTotal - pendingExpenseTotal
        });
    }

    private async Task PopulateSubmitOptionsAsync(SubmitPersonnelReportViewModel model)
    {
        var query = _context.DonVis
            .AsNoTracking()
            .Where(x => x.IsActive);

        if (!User.CanManageAllData())
        {
            var donViId = User.GetDonViId();
            query = query.Where(x => x.Id == donViId);

            if (model.DonViId <= 0)
            {
                model.DonViId = donViId ?? 0;
            }
        }

        model.UnitOptions = await query
            .OrderBy(x => x.ThuTu)
            .Select(x => new SelectListItem(x.TenDonVi, x.Id.ToString()))
            .ToListAsync();

        var selectedUnitName = model.UnitOptions
            .FirstOrDefault(x => x.Value == model.DonViId.ToString())?.Text;
        if (string.IsNullOrWhiteSpace(model.ReporterDonVi))
        {
            model.ReporterDonVi = selectedUnitName ?? string.Empty;
        }
    }
}
