using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class ChamCom
{
    public long Id { get; set; }

    public int KyChamComId { get; set; }

    public KyChamCom? KyChamCom { get; set; }

    public int QuanNhanId { get; set; }

    public QuanNhan? QuanNhan { get; set; }

    public DateOnly Ngay { get; set; }

    public BuoiAn Buoi { get; set; }

    public bool CoAn { get; set; } = true;

    public decimal TienAnApDung { get; set; }

    [StringLength(300)]
    public string? LyDo { get; set; }

    [StringLength(150)]
    public string? NguoiCapNhat { get; set; }

    public DateTime? CapNhatLuc { get; set; }
}
