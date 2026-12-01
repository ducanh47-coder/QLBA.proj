namespace QLBA.web.Models;

public class GiaHoiDong
{
    public int Id { get; set; }

    public int VanBanGiaId { get; set; }

    public VanBanGia? VanBanGia { get; set; }

    public int NguyenLieuId { get; set; }

    public NguyenLieu? NguyenLieu { get; set; }

    public decimal DonGia { get; set; }
}
