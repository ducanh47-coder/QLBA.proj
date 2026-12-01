using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class ThanhToanTienAn
{
    public int Id { get; set; }

    public int QuanNhanId { get; set; }

    public QuanNhan? QuanNhan { get; set; }

    [Range(2000, 2200)]
    public int Nam { get; set; }

    [Range(1, 12)]
    public int Thang { get; set; }

    public int SoNgayTinhPhi { get; set; }

    public decimal MucDongNgay { get; set; }

    public decimal SoTienPhaiDong { get; set; }

    public decimal SoTienDaDong { get; set; }

    public DateOnly NgayDong { get; set; }

    public bool DaKetSo { get; set; }

    public DateOnly? NgayKetSo { get; set; }

    public decimal SoTienHoan { get; set; }

    [StringLength(450)]
    public string? NguoiKetSoId { get; set; }

    [StringLength(300)]
    public string? GhiChu { get; set; }
}
