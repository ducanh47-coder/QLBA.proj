using System.ComponentModel.DataAnnotations;

namespace QLBA.web.Models;

public class QuyenVaiTro
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string RoleName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string PermissionCode { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [StringLength(450)]
    public string? UpdatedByUserId { get; set; }
}
