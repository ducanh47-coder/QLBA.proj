using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class NguyenLieu
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string MaNguyenLieu { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string TenNguyenLieu { get; set; } = string.Empty;

    [StringLength(80)]
    public string? NhomNguyenLieu { get; set; }

    public int DonViTinhId { get; set; }

    public DonViTinh? DonViTinh { get; set; }

    public decimal SoLuongTon { get; set; }

    public decimal MucTonToiThieu { get; set; }

    public decimal? DinhMucThang { get; set; }

    public decimal GiaBinhQuan { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<GiaHoiDong> GiaHoiDongs { get; set; } = new List<GiaHoiDong>();

    public ICollection<ChiTietNhapKho> ChiTietNhapKhos { get; set; } = new List<ChiTietNhapKho>();

    public ICollection<ChiTietXuatKho> ChiTietXuatKhos { get; set; } = new List<ChiTietXuatKho>();

    public ICollection<NguyenLieuMonAn> NguyenLieuMonAns { get; set; } = new List<NguyenLieuMonAn>();

    public ICollection<ChiTietDuChi> ChiTietDuChis { get; set; } = new List<ChiTietDuChi>();
}
