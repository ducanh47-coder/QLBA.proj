using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using QLBA.web.Models;

namespace QLBA.web.ViewModels;

public class PersonnelIndexViewModel
{
    public string? Search { get; set; }
    public bool IncludeInactive { get; set; }
    public bool CanManage { get; set; }
    public IReadOnlyList<QuanNhan> Items { get; set; } = [];
}

public class PersonnelEditViewModel
{
    public int? Id { get; set; }

    [Required]
    [StringLength(30)]
    [Display(Name = "Mã quân nhân")]
    public string MaQuanNhan { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "Họ và tên")]
    public string HoTen { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Cấp bậc")]
    public string? CapBac { get; set; }

    [StringLength(100)]
    [Display(Name = "Chức vụ")]
    public string? ChucVu { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Chọn đơn vị.")]
    [Display(Name = "Đơn vị")]
    public int DonViId { get; set; }

    [Display(Name = "Đối tượng ăn")]
    public LoaiDoiTuongAn LoaiDoiTuong { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Chọn tiêu chuẩn ăn.")]
    [Display(Name = "Tiêu chuẩn ăn")]
    public int TieuChuanAnId { get; set; }

    [Display(Name = "Đối tượng đóng tiền ăn")]
    public bool DangDongTien { get; set; }

    [Display(Name = "Đang hoạt động")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Ngày vào đơn vị")]
    public DateOnly? NgayVaoDonVi { get; set; }

    [Display(Name = "Ngày ra đơn vị")]
    public DateOnly? NgayRaDonVi { get; set; }

    [StringLength(300)]
    [Display(Name = "Ghi chú")]
    public string? GhiChu { get; set; }

    public IReadOnlyList<SelectListItem> UnitOptions { get; set; } = [];
    public IReadOnlyList<SelectListItem> StandardOptions { get; set; } = [];
}
