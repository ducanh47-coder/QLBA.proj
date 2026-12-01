using System.ComponentModel.DataAnnotations;
using QLBA.web.Models;

namespace QLBA.web.ViewModels;

public class MealStandardEditViewModel
{
    public int? Id { get; set; }

    [Required]
    [StringLength(30)]
    [Display(Name = "Mã tiêu chuẩn")]
    public string MaTieuChuan { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    [Display(Name = "Tên tiêu chuẩn")]
    public string TenTieuChuan { get; set; } = string.Empty;

    [Range(0, 10_000_000)]
    [Display(Name = "Mức hưởng/ngày")]
    public decimal MucTienNgay { get; set; }

    [Range(0, 10_000_000)]
    [Display(Name = "Mức đóng cơ bản/ngày")]
    public decimal MucDongCoBanNgay { get; set; }

    [Range(0, 20_000)]
    [Display(Name = "Năng lượng tối thiểu (kcal)")]
    public int CaloToiThieu { get; set; }

    [Range(0, 20_000)]
    [Display(Name = "Năng lượng tối đa (kcal)")]
    public int? CaloToiDa { get; set; }

    [Display(Name = "Hiệu lực từ")]
    public DateOnly HieuLucTu { get; set; }

    [Display(Name = "Hiệu lực đến")]
    public DateOnly? HieuLucDen { get; set; }

    [StringLength(200)]
    [Display(Name = "Căn cứ pháp lý")]
    public string? CanCuPhapLy { get; set; }

    [Display(Name = "Đang áp dụng")]
    public bool IsActive { get; set; } = true;

    public static MealStandardEditViewModel FromEntity(TieuChuanAn item) => new()
    {
        Id = item.Id,
        MaTieuChuan = item.MaTieuChuan,
        TenTieuChuan = item.TenTieuChuan,
        MucTienNgay = item.MucTienNgay,
        MucDongCoBanNgay = item.MucDongCoBanNgay,
        CaloToiThieu = item.CaloToiThieu,
        CaloToiDa = item.CaloToiDa,
        HieuLucTu = item.HieuLucTu,
        HieuLucDen = item.HieuLucDen,
        CanCuPhapLy = item.CanCuPhapLy,
        IsActive = item.IsActive
    };
}
