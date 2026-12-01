namespace QLBA.web.Models;

public class ChiTietKiemKe
{
    public int Id { get; set; }

    public int PhieuKiemKeId { get; set; }

    public PhieuKiemKe? PhieuKiemKe { get; set; }

    public int NguyenLieuId { get; set; }

    public NguyenLieu? NguyenLieu { get; set; }

    public decimal SoLuongSoSach { get; set; }

    public decimal SoLuongThucTe { get; set; }

    public decimal GiaBinhQuanSnapshot { get; set; }

    public decimal ChenhLech => SoLuongThucTe - SoLuongSoSach;

    public decimal GiaTriChenhLech => ChenhLech * GiaBinhQuanSnapshot;
}
