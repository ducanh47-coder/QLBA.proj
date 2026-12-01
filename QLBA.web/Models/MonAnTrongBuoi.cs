namespace QLBA.web.Models;

public class MonAnTrongBuoi
{
    public int Id { get; set; }

    public int ThucDonBuoiId { get; set; }

    public ThucDonBuoi? ThucDonBuoi { get; set; }

    public int MonAnId { get; set; }

    public MonAn? MonAn { get; set; }

    public int ThuTu { get; set; }
}
