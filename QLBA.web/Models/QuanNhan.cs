using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class QuanNhan
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string MaQuanNhan { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string HoTen { get; set; } = string.Empty;

    [StringLength(50)]
    public string? CapBac { get; set; }

    [StringLength(100)]
    public string? ChucVu { get; set; }

    public int DonViId { get; set; }

    public DonVi? DonVi { get; set; }

    public LoaiDoiTuongAn LoaiDoiTuong { get; set; }

    public int TieuChuanAnId { get; set; }

    public TieuChuanAn? TieuChuanAn { get; set; }

    public bool DangDongTien { get; set; }

    public bool IsActive { get; set; } = true;

    public DateOnly? NgayVaoDonVi { get; set; }

    public DateOnly? NgayRaDonVi { get; set; }

    [StringLength(300)]
    public string? GhiChu { get; set; }

    public ICollection<ChamCom> ChamComs { get; set; } = new List<ChamCom>();

    public ICollection<LichSuQuanNhanDonVi> LichSuDonVis { get; set; } =
        new List<LichSuQuanNhanDonVi>();

    public ICollection<ThanhToanTienAn> ThanhToanTienAns { get; set; } = new List<ThanhToanTienAn>();
}
