using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class BaoCaoQuanSo
{
    public long Id { get; set; }

    public int DonViId { get; set; }

    public DonVi? DonVi { get; set; }

    public DateOnly Ngay { get; set; }

    public LoaiBaoCaoQuanSo LoaiBaoCao { get; set; }

    public int TongQuanSo { get; set; }

    public int SoHaSiQuan { get; set; }

    public int SoHocVienSiQuan { get; set; }

    public int SoSiQuan { get; set; }

    public int SoQuanNhanChuyenNghiep { get; set; }

    public int SoKhac { get; set; }

    public int SoSuatSang { get; set; }

    public int SoSuatTrua { get; set; }

    public int SoSuatChieu { get; set; }

    [Required]
    [StringLength(100)]
    public string NguoiBaoCao { get; set; } = string.Empty;

    [StringLength(50)]
    public string? CapBac { get; set; }

    [StringLength(100)]
    public string? ChucVu { get; set; }

    [Required]
    [StringLength(150)]
    public string TenDonViSnapshot { get; set; } = string.Empty;

    [Required]
    [StringLength(450)]
    public string NguoiTaoId { get; set; } = string.Empty;

    [StringLength(300)]
    public string? GhiChu { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
