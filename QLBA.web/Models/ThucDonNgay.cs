using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class ThucDonNgay
{
    public int Id { get; set; }

    public int ThucDonTuanId { get; set; }

    public ThucDonTuan? ThucDonTuan { get; set; }

    public DateOnly Ngay { get; set; }

    public bool LaNgayLe { get; set; }

    [StringLength(150)]
    public string? TenNgayLe { get; set; }

    public decimal? MucTienNgay { get; set; }

    public ICollection<ThucDonBuoi> Buois { get; set; } = new List<ThucDonBuoi>();
}
