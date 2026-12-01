using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class NgayLe
{
    public int Id { get; set; }

    public DateOnly Ngay { get; set; }

    [Required]
    [StringLength(150)]
    public string TenNgayLe { get; set; } = string.Empty;

    [Range(0, 10_000_000)]
    public decimal MucTienNgay { get; set; }

    public bool IsActive { get; set; } = true;
}
