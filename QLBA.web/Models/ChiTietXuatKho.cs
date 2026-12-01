namespace QLBA.web.Models;

public class ChiTietXuatKho
{
    public int Id { get; set; }

    public int PhieuXuatKhoId { get; set; }

    public PhieuXuatKho? PhieuXuatKho { get; set; }

    public int NguyenLieuId { get; set; }

    public NguyenLieu? NguyenLieu { get; set; }

    public decimal SoLuong { get; set; }

    public decimal DonGiaVon { get; set; }

    public decimal ThanhTien => SoLuong * DonGiaVon;
}
