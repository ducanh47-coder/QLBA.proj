using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class PhieuXuatKho
{
    public int Id { get; set; }

    [Required]
    [StringLength(40)]
    public string SoPhieu { get; set; } = string.Empty;

    public DateOnly NgayXuat { get; set; }

    public int KhoId { get; set; }

    public Kho? Kho { get; set; }

    [StringLength(100)]
    public string? NguoiNhan { get; set; }

    [StringLength(300)]
    public string? MucDich { get; set; }

    public TrangThaiChungTu TrangThai { get; set; }

    [StringLength(450)]
    public string CreatedByUserId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? LockedAt { get; set; }

    public ICollection<ChiTietXuatKho> ChiTiets { get; set; } = new List<ChiTietXuatKho>();

    public decimal TongTien => ChiTiets.Sum(x => x.ThanhTien);
}
