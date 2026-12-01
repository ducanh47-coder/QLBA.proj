using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class VanBanGia
{
    public int Id { get; set; }

    [Required]
    [StringLength(60)]
    public string SoVanBan { get; set; } = string.Empty;

    [Required]
    [StringLength(180)]
    public string CoQuanBanHanh { get; set; } = string.Empty;

    public DateOnly NgayBanHanh { get; set; }

    public DateOnly NgayHieuLuc { get; set; }

    [Required]
    [StringLength(250)]
    public string TieuDe { get; set; } = string.Empty;

    [StringLength(500)]
    public string? GhiChu { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<GiaHoiDong> GiaChiTiets { get; set; } = new List<GiaHoiDong>();
}
