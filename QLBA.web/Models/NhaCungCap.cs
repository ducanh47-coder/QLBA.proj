using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class NhaCungCap
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string MaNhaCungCap { get; set; } = string.Empty;

    [Required]
    [StringLength(180)]
    public string TenNhaCungCap { get; set; } = string.Empty;

    [StringLength(100)]
    public string? NguoiLienHe { get; set; }

    [StringLength(30)]
    public string? DienThoai { get; set; }

    [StringLength(250)]
    public string? DiaChi { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<PhieuNhapKho> PhieuNhapKhos { get; set; } = new List<PhieuNhapKho>();
}
