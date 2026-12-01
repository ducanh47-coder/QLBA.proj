using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class ThucDonTuan
{
    public int Id { get; set; }

    public DateOnly TuNgay { get; set; }

    public DateOnly DenNgay { get; set; }

    [StringLength(150)]
    public string? TenTuan { get; set; }

    public TrangThaiThucDon TrangThai { get; set; }

    [StringLength(450)]
    public string NguoiLapId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? LockedAt { get; set; }

    public ICollection<ThucDonNgay> Ngays { get; set; } = new List<ThucDonNgay>();

    public ICollection<DuChiMuaHang> DuChiMuaHangs { get; set; } = new List<DuChiMuaHang>();
}
