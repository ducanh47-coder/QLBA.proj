namespace QLBA.web.Models;

public class ThucDonBuoi
{
    public int Id { get; set; }

    public int ThucDonNgayId { get; set; }

    public ThucDonNgay? ThucDonNgay { get; set; }

    public BuoiAn Buoi { get; set; }

    public decimal SoSuatDuKien { get; set; }

    public ICollection<MonAnTrongBuoi> MonAns { get; set; } = new List<MonAnTrongBuoi>();
}
