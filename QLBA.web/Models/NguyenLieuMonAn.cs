namespace QLBA.web.Models;

public class NguyenLieuMonAn
{
    public int Id { get; set; }

    public int MonAnId { get; set; }

    public MonAn? MonAn { get; set; }

    public int NguyenLieuId { get; set; }

    public NguyenLieu? NguyenLieu { get; set; }

    public decimal DinhLuongMotSuat { get; set; }
}
