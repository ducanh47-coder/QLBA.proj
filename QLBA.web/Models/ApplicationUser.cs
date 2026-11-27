using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace QLBA.web.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(100)]
    public string HoTen { get; set; } = string.Empty;

    [StringLength(50)]
    public string? CapBac { get; set; }

    [StringLength(100)]
    public string? ChucVu { get; set; }

    public int? DonViId { get; set; }

    public DonVi? DonVi { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
