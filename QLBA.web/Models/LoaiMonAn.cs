using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class LoaiMonAn
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string MaLoaiMon { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string TenLoaiMon { get; set; } = string.Empty;

    public int ThuTu { get; set; }

    [StringLength(30)]
    public string NhomMon { get; set; } = "Cả ngày";

    public bool IsActive { get; set; } = true;

    public ICollection<MonAn> MonAns { get; set; } = new List<MonAn>();
}
