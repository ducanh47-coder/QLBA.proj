using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class DuChiMuaHang
{
    public int Id { get; set; }

    public int ThucDonTuanId { get; set; }

    public ThucDonTuan? ThucDonTuan { get; set; }

    public TrangThaiDuChi TrangThai { get; set; }

    [StringLength(450)]
    public string NguoiLapId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? LockedAt { get; set; }

    public ICollection<ChiTietDuChi> ChiTiets { get; set; } = new List<ChiTietDuChi>();

    public decimal TongTien => ChiTiets.Sum(x => x.ThanhTien);

    public bool ThieuGia => ChiTiets.Any(x => x.ThieuGia);
}
