using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace QLBA.web.ViewModels;

public class DishTypeEditViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    [Display(Name = "Mã loại món")]
    public string MaLoaiMon { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "Tên loại món")]
    public string TenLoaiMon { get; set; } = string.Empty;

    [Range(0, 999)]
    public int ThuTu { get; set; }

    [Required]
    [StringLength(30)]
    [Display(Name = "Nhóm món")]
    public string NhomMon { get; set; } = "Cả ngày";

    public bool IsActive { get; set; } = true;
}

public class DishEditViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    [Display(Name = "Mã món")]
    public string MaMon { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    [Display(Name = "Tên món ăn")]
    public string TenMonAn { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    [Display(Name = "Loại món")]
    public int LoaiMonAnId { get; set; }

    [StringLength(300)]
    [Display(Name = "Ghi chú")]
    public string? GhiChu { get; set; }

    public bool IsActive { get; set; } = true;

    public List<DishRecipeLineViewModel> Recipes { get; set; } = [];

    public IReadOnlyList<SelectListItem> TypeOptions { get; set; } = [];

    public IReadOnlyList<SelectListItem> IngredientOptions { get; set; } = [];
}

public class DishRecipeLineViewModel
{
    [Range(0, int.MaxValue)]
    public int NguyenLieuId { get; set; }

    [Range(0, 999_999)]
    public decimal DinhLuongMotSuat { get; set; }
}
