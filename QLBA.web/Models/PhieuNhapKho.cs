using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class PhieuNhapKho
{
    public int Id { get; set; }

    [Required]
    [StringLength(40)]
    public string SoPhieu { get; set; } = string.Empty;

    public DateOnly NgayNhap { get; set; }

    public int NhaCungCapId { get; set; }

    public NhaCungCap? NhaCungCap { get; set; }

    public int KhoId { get; set; }

    public Kho? Kho { get; set; }

    [StringLength(100)]
    public string? NguoiGiao { get; set; }

    [StringLength(100)]
    public string? NguoiNhan { get; set; }

    public TrangThaiChungTu TrangThai { get; set; }

    [StringLength(450)]
    public string CreatedByUserId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? LockedAt { get; set; }

    public ICollection<ChiTietNhapKho> ChiTiets { get; set; } = new List<ChiTietNhapKho>();

    public decimal TongTien => ChiTiets.Sum(x => x.ThanhTien);
}
