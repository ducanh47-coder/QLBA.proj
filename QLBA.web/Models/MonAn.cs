using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class MonAn
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string MaMon { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string TenMonAn { get; set; } = string.Empty;

    public int LoaiMonAnId { get; set; }

    public LoaiMonAn? LoaiMonAn { get; set; }

    [StringLength(300)]
    public string? GhiChu { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<NguyenLieuMonAn> NguyenLieuMonAns { get; set; } = new List<NguyenLieuMonAn>();

    public ICollection<MonAnTrongBuoi> MonAnTrongBuois { get; set; } = new List<MonAnTrongBuoi>();
}
