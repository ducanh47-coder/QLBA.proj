using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using QLBA.web.Models;

namespace QLBA.web.ViewModels;

public class IngredientEditViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    [Display(Name = "Mã nguyên liệu")]
    public string MaNguyenLieu { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    [Display(Name = "Tên nguyên liệu")]
    public string TenNguyenLieu { get; set; } = string.Empty;

    [StringLength(80)]
    [Display(Name = "Nhóm nguyên liệu")]
    public string? NhomNguyenLieu { get; set; }

    [Range(1, int.MaxValue)]
    [Display(Name = "Đơn vị tính")]
    public int DonViTinhId { get; set; }

    [Range(0, 999_999_999)]
    [Display(Name = "Mức tồn tối thiểu")]
    public decimal MucTonToiThieu { get; set; }

    [Range(0, 999_999_999)]
    [Display(Name = "Định mức tháng")]
    public decimal? DinhMucThang { get; set; }

    public bool IsActive { get; set; } = true;

    public IReadOnlyList<SelectListItem> UnitOptions { get; set; } = [];
}

public class SupplierEditViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    [Display(Name = "Mã nhà cung cấp")]
    public string MaNhaCungCap { get; set; } = string.Empty;

    [Required]
    [StringLength(180)]
    [Display(Name = "Tên nhà cung cấp")]
    public string TenNhaCungCap { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Người liên hệ")]
    public string? NguoiLienHe { get; set; }

    [StringLength(30)]
    [Display(Name = "Điện thoại")]
    public string? DienThoai { get; set; }

    [StringLength(250)]
    [Display(Name = "Địa chỉ")]
    public string? DiaChi { get; set; }

    public bool IsActive { get; set; } = true;
}

public class CouncilPriceEditViewModel
{
    public int Id { get; set; }

    public int SourceDocumentId { get; set; }

    [Required]
    [StringLength(60)]
    [Display(Name = "Số văn bản")]
    public string SoVanBan { get; set; } = string.Empty;

    [Required]
    [StringLength(180)]
    [Display(Name = "Cơ quan ban hành")]
    public string CoQuanBanHanh { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Ngày ban hành")]
    public DateOnly NgayBanHanh { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required]
    [Display(Name = "Ngày hiệu lực")]
    public DateOnly NgayHieuLuc { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required]
    [StringLength(250)]
    [Display(Name = "Tiêu đề")]
    public string TieuDe { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Ghi chú")]
    public string? GhiChu { get; set; }

    public bool IsActive { get; set; } = true;

    public List<CouncilPriceLineViewModel> Lines { get; set; } = [];

    public IReadOnlyList<SelectListItem> IngredientOptions { get; set; } = [];
}

public class CouncilPriceIndexViewModel
{
    public IReadOnlyList<VanBanGia> Documents { get; set; } = [];
    public IReadOnlyList<CouncilPriceIngredientViewModel> CurrentPrices { get; set; } = [];
}

public class CouncilPriceIngredientViewModel
{
    public string MaNguyenLieu { get; set; } = string.Empty;
    public string TenNguyenLieu { get; set; } = string.Empty;
    public string DonViTinh { get; set; } = string.Empty;
    public decimal? DonGia { get; set; }
}

public class CouncilPriceLineViewModel
{
    [Range(0, int.MaxValue)]
    public int NguyenLieuId { get; set; }

    [Range(0, 999_999_999)]
    public decimal DonGia { get; set; }

    public string TenNguyenLieu { get; set; } = string.Empty;

    public string TenDonViTinh { get; set; } = string.Empty;
}

public class ExpenseSettingsViewModel
{
    [Range(0, 100)]
    [Display(Name = "Chất đốt (%)")]
    public decimal TyLeChatDot { get; set; }

    [Range(0, 100)]
    [Display(Name = "Gia vị (%)")]
    public decimal TyLeGiaVi { get; set; }

    [Range(0, 100)]
    [Display(Name = "Vệ sinh và dụng cụ (%)")]
    public decimal TyLeVeSinh { get; set; }

    public string? UpdatedByName { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
