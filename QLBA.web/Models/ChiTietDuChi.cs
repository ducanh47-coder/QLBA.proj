namespace QLBA.web.Models;

public class ChiTietDuChi
{
    public int Id { get; set; }

    public int DuChiMuaHangId { get; set; }

    public DuChiMuaHang? DuChiMuaHang { get; set; }

    public int NguyenLieuId { get; set; }

    public NguyenLieu? NguyenLieu { get; set; }

    public decimal SoLuongCanMua { get; set; }

    public decimal DonGiaDuKien { get; set; }

    public bool ThieuGia { get; set; }

    public decimal ThanhTien => SoLuongCanMua * DonGiaDuKien;
}
