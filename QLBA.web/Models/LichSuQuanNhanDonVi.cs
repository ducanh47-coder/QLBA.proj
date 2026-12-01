using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class LichSuQuanNhanDonVi
{
    public long Id { get; set; }

    public int QuanNhanId { get; set; }

    public QuanNhan? QuanNhan { get; set; }

    public int DonViId { get; set; }

    public DonVi? DonVi { get; set; }

    public DateTime TuThoiDiem { get; set; }

    public DateTime? DenThoiDiem { get; set; }

    [StringLength(300)]
    public string? LyDo { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
