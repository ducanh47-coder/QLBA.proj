using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class TieuChuanAn
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string MaTieuChuan { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string TenTieuChuan { get; set; } = string.Empty;

    [Range(0, 10_000_000)]
    public decimal MucTienNgay { get; set; }

    [Range(0, 10_000_000)]
    public decimal MucDongCoBanNgay { get; set; }

    [Range(0, 20_000)]
    public int CaloToiThieu { get; set; }

    [Range(0, 20_000)]
    public int? CaloToiDa { get; set; }

    public DateOnly HieuLucTu { get; set; }

    public DateOnly? HieuLucDen { get; set; }

    [StringLength(200)]
    public string? CanCuPhapLy { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<QuanNhan> QuanNhans { get; set; } = new List<QuanNhan>();
}
