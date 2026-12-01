using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class PhieuKiemKe
{
    public int Id { get; set; }

    [Required]
    [StringLength(40)]
    public string SoPhieu { get; set; } = string.Empty;

    public DateOnly NgayKiemKe { get; set; }

    public int KhoId { get; set; }

    public Kho? Kho { get; set; }

    [StringLength(100)]
    public string? NguoiKiem { get; set; }

    [StringLength(300)]
    public string? GhiChu { get; set; }

    public TrangThaiKiemKe TrangThai { get; set; }

    [StringLength(450)]
    public string CreatedByUserId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    [StringLength(450)]
    public string? UpdatedByUserId { get; set; }

    public DateTime? UpdatedAt { get; set; }

    [StringLength(450)]
    public string? ConfirmedByUserId { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    public ICollection<ChiTietKiemKe> ChiTiets { get; set; } = new List<ChiTietKiemKe>();

    public decimal TongChenhLechTang =>
        ChiTiets.Where(x => x.ChenhLech > 0m).Sum(x => x.ChenhLech);

    public decimal TongChenhLechGiam =>
        ChiTiets.Where(x => x.ChenhLech < 0m).Sum(x => Math.Abs(x.ChenhLech));
}
