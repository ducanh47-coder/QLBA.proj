namespace QLBA.web.Models;

public class ChiTietNhapKho
{
    public int Id { get; set; }

    public int PhieuNhapKhoId { get; set; }

    public PhieuNhapKho? PhieuNhapKho { get; set; }

    public int NguyenLieuId { get; set; }

    public NguyenLieu? NguyenLieu { get; set; }

    public decimal SoLuong { get; set; }

    public decimal DonGia { get; set; }

    public DateOnly? HanSuDung { get; set; }

    public decimal ThanhTien => SoLuong * DonGia;
}
