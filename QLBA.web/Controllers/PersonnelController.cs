using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.Models;
using QLBA.web.Services;
using QLBA.web.ViewModels;

namespace QLBA.web.Controllers;

[Authorize]
public class PersonnelController : Controller
{
    private readonly ApplicationDbContext _context;

    public PersonnelController(ApplicationDbContext context)
    {
        _context = context;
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

    [Authorize(Policy = AppPolicies.CanManageData)]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new PersonnelEditViewModel
        {
            IsActive = true,
            NgayVaoDonVi = DateOnly.FromDateTime(DateTime.Today)
        };
        await PopulateOptionsAsync(model);
        return View("Edit", model);
    }

    [Authorize(Policy = AppPolicies.CanManageData)]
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

    [Authorize(Policy = AppPolicies.CanManageData)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PersonnelEditViewModel model)
    {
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

        if (model.Id.HasValue)
        {
            item = await _context.QuanNhans.SingleOrDefaultAsync(x => x.Id == model.Id.Value)
                ?? throw new InvalidOperationException("Không tìm thấy quân nhân.");
        }
        else
        {
            item = new QuanNhan();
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
