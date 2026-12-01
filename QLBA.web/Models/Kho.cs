using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class Kho
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string MaKho { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string TenKho { get; set; } = string.Empty;

    [StringLength(250)]
    public string? DiaDiem { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<PhieuNhapKho> PhieuNhapKhos { get; set; } = new List<PhieuNhapKho>();

    public ICollection<PhieuXuatKho> PhieuXuatKhos { get; set; } = new List<PhieuXuatKho>();
}
