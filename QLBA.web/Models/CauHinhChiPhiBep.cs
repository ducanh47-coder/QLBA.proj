using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class CauHinhChiPhiBep
{
    public int Id { get; set; }

    public decimal TyLeChatDot { get; set; } = 5m;

    public decimal TyLeGiaVi { get; set; } = 3m;

    public decimal TyLeVeSinh { get; set; } = 0.35m;

    [StringLength(450)]
    public string? UpdatedByUserId { get; set; }

    [StringLength(100)]
    public string? UpdatedByName { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
