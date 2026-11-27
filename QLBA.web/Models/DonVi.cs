using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class DonVi
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string MaDonVi { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string TenDonVi { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string CapDonVi { get; set; } = string.Empty;

    public int ThuTu { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<ApplicationUser> NguoiDungs { get; set; } = new List<ApplicationUser>();

    public ICollection<QuanNhan> QuanNhans { get; set; } = new List<QuanNhan>();

    public ICollection<BaoCaoQuanSo> BaoCaoQuanSos { get; set; } = new List<BaoCaoQuanSo>();
}
