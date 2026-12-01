using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using QLBA.web.Models;

namespace QLBA.web.ViewModels;

public class SystemAdminViewModel
{
    public IReadOnlyList<SystemUserRowViewModel> Users { get; set; } = [];
    public IReadOnlyList<DonVi> Units { get; set; } = [];
    public IReadOnlyList<string> Roles { get; set; } = [];
    public IReadOnlyList<PermissionDefinition> Permissions { get; set; } = [];
    public IReadOnlyDictionary<string, IReadOnlySet<string>> EnabledPermissions { get; set; } =
        new Dictionary<string, IReadOnlySet<string>>();
}

public class SystemUserRowViewModel
{
    public ApplicationUser User { get; set; } = new();
    public IReadOnlyList<string> Roles { get; set; } = [];
}

public class CreateSystemUserViewModel
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    [Display(Name = "Tên đăng nhập")]
    public string UserName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "Họ và tên")]
    public string HoTen { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [Display(Name = "Cấp bậc")]
    public string CapBac { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "Chức vụ")]
    public string ChucVu { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu ban đầu")]
    public string Password { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Nhóm tài khoản")]
    public string RoleName { get; set; } = AppRoles.QuanLyBep;

    [Display(Name = "Đơn vị")]
    public int? DonViId { get; set; }

    public IReadOnlyList<SelectListItem> RoleOptions { get; set; } = [];
    public IReadOnlyList<SelectListItem> UnitOptions { get; set; } = [];
}

public class CreateDonViViewModel
{
    [Required]
    [StringLength(30)]
    [Display(Name = "Mã đơn vị")]
    public string MaDonVi { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    [Display(Name = "Tên đơn vị")]
    public string TenDonVi { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [Display(Name = "Cấp đơn vị")]
    public string CapDonVi { get; set; } = string.Empty;

    [Range(0, 9999)]
    [Display(Name = "Thứ tự")]
    public int ThuTu { get; set; } = 100;

    [Display(Name = "Đang hoạt động")]
    public bool IsActive { get; set; } = true;
}
