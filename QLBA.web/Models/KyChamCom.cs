using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class KyChamCom
{
    public int Id { get; set; }

    [Range(2000, 2200)]
    public int Nam { get; set; }

    [Range(1, 12)]
    public int Thang { get; set; }

    public DateOnly TuNgay { get; set; }

    public DateOnly DenNgay { get; set; }

    public decimal MucDongCoBanNgay { get; set; }

    public TrangThaiKyChamCom TrangThai { get; set; } = TrangThaiKyChamCom.DangMo;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? LockedAt { get; set; }

    [StringLength(450)]
    public string? LockedByUserId { get; set; }

    public ICollection<ChamCom> ChamComs { get; set; } = new List<ChamCom>();
}
