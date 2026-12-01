using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class DonViTinh
{
    public int Id { get; set; }

    [Required]
    [StringLength(20)]
    public string MaDonViTinh { get; set; } = string.Empty;

    [Required]
    [StringLength(80)]
    public string TenDonViTinh { get; set; } = string.Empty;

    public bool ChoPhepSoLe { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<NguyenLieu> NguyenLieus { get; set; } = new List<NguyenLieu>();
}
