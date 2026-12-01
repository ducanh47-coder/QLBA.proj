using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize(Policy = AppPermissions.PersonnelView)]
public class PersonnelController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly PersonnelCodeService _personnelCodeService;
    private readonly MealAttendanceService _attendanceService;
    private readonly TimeProvider _timeProvider;

    public PersonnelController(
        ApplicationDbContext context,
        PersonnelCodeService personnelCodeService,
        MealAttendanceService attendanceService,
        TimeProvider timeProvider)
    {
        _context = context;
        _personnelCodeService = personnelCodeService;
        _attendanceService = attendanceService;
        _timeProvider = timeProvider;
    }

    public async Task<IActionResult> Index(string? search, bool includeInactive = false)
    {
        var query = _context.QuanNhans
            .AsNoTracking()
            .Include(x => x.DonVi)
            .Include(x => x.TieuChuanAn)
            .AsQueryable();

        if (!User.CanViewAllData())
        {
            var donViId = User.GetDonViId();
            if (!donViId.HasValue)
            {
                return Forbid();
            }

            query = query.Where(x => x.DonViId == donViId.Value);
        }

        if (!includeInactive)
        {
            query = query.Where(x => x.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim();
            query = query.Where(x =>
                x.HoTen.Contains(keyword) || x.MaQuanNhan.Contains(keyword));
        }

        var model = new PersonnelIndexViewModel
        {
            Search = search,
            IncludeInactive = includeInactive,
            CanManage = User.CanManageAllData(),
            Items = await query
                .OrderBy(x => x.DonVi!.ThuTu)
                .ThenBy(x => x.HoTen)
                .ToListAsync()
        };

        return View(model);
    }

    [Authorize(Policy = AppPermissions.PersonnelManage)]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new PersonnelEditViewModel
        {
            MaQuanNhan = "Tự sinh khi lưu",
            IsActive = true,
            NgayVaoDonVi = DateOnly.FromDateTime(DateTime.Today)
        };
        await PopulateOptionsAsync(model);
        return View("Edit", model);
    }

    [Authorize(Policy = AppPermissions.PersonnelManage)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _context.QuanNhans
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id);

        if (item is null)
        {
            return NotFound();
        }

        var model = new PersonnelEditViewModel
        {
            Id = item.Id,
            MaQuanNhan = item.MaQuanNhan,
            HoTen = item.HoTen,
            CapBac = item.CapBac,
            ChucVu = item.ChucVu,
            DonViId = item.DonViId,
            LoaiDoiTuong = item.LoaiDoiTuong,
            TieuChuanAnId = item.TieuChuanAnId,
            DangDongTien = item.DangDongTien,
            IsActive = item.IsActive,
            NgayVaoDonVi = item.NgayVaoDonVi,
            NgayRaDonVi = item.NgayRaDonVi,
            GhiChu = item.GhiChu
        };

        await PopulateOptionsAsync(model);
        return View(model);
    }

    [Authorize(Policy = AppPermissions.PersonnelManage)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PersonnelEditViewModel model)
    {
        if (!model.Id.HasValue && model.DonViId > 0)
        {
            model.MaQuanNhan = await _personnelCodeService.GenerateAsync(model.DonViId);
            ModelState.Remove(nameof(model.MaQuanNhan));
        }

        if (model.NgayRaDonVi.HasValue
            && model.NgayVaoDonVi.HasValue
            && model.NgayRaDonVi < model.NgayVaoDonVi)
        {
            ModelState.AddModelError(
                nameof(model.NgayRaDonVi),
                "Ngày ra đơn vị không được trước ngày vào đơn vị.");
        }

        var duplicateCode = await _context.QuanNhans.AnyAsync(x =>
            x.MaQuanNhan == model.MaQuanNhan.Trim()
            && (!model.Id.HasValue || x.Id != model.Id.Value));

        if (duplicateCode)
        {
            ModelState.AddModelError(nameof(model.MaQuanNhan), "Mã quân nhân đã tồn tại.");
        }

        if (!await _context.DonVis.AnyAsync(x => x.Id == model.DonViId && x.IsActive))
        {
            ModelState.AddModelError(nameof(model.DonViId), "Đơn vị không hợp lệ.");
        }

        if (!await _context.TieuChuanAns.AnyAsync(x => x.Id == model.TieuChuanAnId))
        {
            ModelState.AddModelError(nameof(model.TieuChuanAnId), "Tiêu chuẩn ăn không hợp lệ.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model);
            return View(model);
        }

        QuanNhan item;
        var effectiveAt = _timeProvider.GetLocalNow().DateTime;
        int? oldDonViId = null;
        bool wasActive;

        if (model.Id.HasValue)
        {
            item = await _context.QuanNhans
                .Include(x => x.LichSuDonVis)
                .SingleOrDefaultAsync(x => x.Id == model.Id.Value)
                ?? throw new InvalidOperationException("Không tìm thấy quân nhân.");
            oldDonViId = item.DonViId;
            wasActive = item.IsActive;
        }
        else
        {
            item = new QuanNhan();
            wasActive = false;
            _context.QuanNhans.Add(item);
        }

        item.MaQuanNhan = model.MaQuanNhan.Trim();
        item.HoTen = model.HoTen.Trim();
        item.CapBac = NullIfWhiteSpace(model.CapBac);
        item.ChucVu = NullIfWhiteSpace(model.ChucVu);
        item.DonViId = model.DonViId;
        item.LoaiDoiTuong = model.LoaiDoiTuong;
        item.TieuChuanAnId = model.TieuChuanAnId;
        item.DangDongTien = model.DangDongTien;
        item.IsActive = model.IsActive;
        item.NgayVaoDonVi = model.NgayVaoDonVi;
        item.NgayRaDonVi = model.NgayRaDonVi;
        item.GhiChu = NullIfWhiteSpace(model.GhiChu);

        await _context.SaveChangesAsync();
        var unitChanged = oldDonViId.HasValue && oldDonViId.Value != item.DonViId;
        var activationChanged = !wasActive && item.IsActive;

        if (unitChanged || activationChanged)
        {
            foreach (var history in item.LichSuDonVis.Where(x => !x.DenThoiDiem.HasValue))
            {
                history.DenThoiDiem = effectiveAt;
            }
        }

        if ((!model.Id.HasValue
                || unitChanged
                || activationChanged
                || item.LichSuDonVis.Count == 0)
            && item.IsActive)
        {
            _context.LichSuQuanNhanDonVis.Add(new LichSuQuanNhanDonVi
            {
                QuanNhanId = item.Id,
                DonViId = item.DonViId,
                TuThoiDiem = effectiveAt,
                LyDo = !model.Id.HasValue
                    ? "Thêm mới quân nhân"
                    : unitChanged
                        ? "Điều chuyển đơn vị"
                        : "Cập nhật danh sách"
            });
        }

        await _context.SaveChangesAsync();
        if (model.Id.HasValue && !item.IsActive)
        {
            var donViName = await _context.DonVis
                .Where(x => x.Id == item.DonViId)
                .Select(x => x.TenDonVi)
                .SingleOrDefaultAsync() ?? "Toàn hệ thống";
            await _attendanceService.StopPersonFromAsync(
                item.Id,
                effectiveAt,
                "Quân nhân rời danh sách chấm cơm",
                new ReporterSnapshot(
                    User.GetDisplayName(),
                    User.FindFirst(AppClaimTypes.CapBac)?.Value ?? "Chưa cập nhật",
                    User.FindFirst(AppClaimTypes.ChucVu)?.Value ?? "Chưa cập nhật",
                    donViName));
        }

        await _attendanceService.SyncPersonForOpenMonthsAsync(item.Id, effectiveAt);
        TempData["SuccessMessage"] = "Đã lưu thông tin quân nhân.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateOptionsAsync(PersonnelEditViewModel model)
    {
        model.UnitOptions = await _context.DonVis
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.ThuTu)
            .Select(x => new SelectListItem(x.TenDonVi, x.Id.ToString()))
            .ToListAsync();

        model.StandardOptions = await _context.TieuChuanAns
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.MucTienNgay)
            .Select(x => new SelectListItem(
                x.TenTieuChuan,
                x.Id.ToString()))
            .ToListAsync();
    }

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
