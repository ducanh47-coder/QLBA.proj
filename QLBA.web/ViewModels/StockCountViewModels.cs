using System.ComponentModel.DataAnnotations;

namespace QLBA.web.ViewModels;

public sealed class StockCountCreateViewModel
{
    [Required]
    [Display(Name = "Ngày kiểm kê")]
    public DateOnly NgayKiemKe { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [StringLength(100)]
    [Display(Name = "Người kiểm kê")]
    public string? NguoiKiem { get; set; }

    [StringLength(300)]
    [Display(Name = "Ghi chú")]
    public string? GhiChu { get; set; }

    public List<StockCountLineInputViewModel> Lines { get; set; } = [];
}

public sealed class StockCountEditViewModel
{
    public int Id { get; set; }
    public string SoPhieu { get; set; } = string.Empty;
    public DateOnly NgayKiemKe { get; set; }
    public string? NguoiKiem { get; set; }
    public string? GhiChu { get; set; }
    public bool IsConfirmed { get; set; }
    public List<StockCountLineInputViewModel> Lines { get; set; } = [];
}

public sealed class StockCountLineInputViewModel
{
    [Range(1, int.MaxValue)]
    public int NguyenLieuId { get; set; }

    public string MaNguyenLieu { get; set; } = string.Empty;
    public string TenNguyenLieu { get; set; } = string.Empty;
    public string TenDonViTinh { get; set; } = string.Empty;
    public decimal SoLuongSoSach { get; set; }

    [Range(0, 999_999_999)]
    [Display(Name = "Số lượng thực tế")]
    public decimal SoLuongThucTe { get; set; }

    public decimal ChenhLech => SoLuongThucTe - SoLuongSoSach;
}
