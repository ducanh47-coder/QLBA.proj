using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.web.ViewModels;

public class StockImportCreateViewModel
{
    [Required]
    [Display(Name = "Ngày nhập")]
    public DateOnly NgayNhap { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Range(1, int.MaxValue)]
    [Display(Name = "Nhà cung cấp")]
    public int NhaCungCapId { get; set; }

    [StringLength(100)]
    [Display(Name = "Người giao hàng")]
    public string? NguoiGiao { get; set; }

    [StringLength(100)]
    [Display(Name = "Người nhận hàng")]
    public string? NguoiNhan { get; set; }

    public List<StockImportLineViewModel> Lines { get; set; } = [];

    public IReadOnlyList<SelectListItem> SupplierOptions { get; set; } = [];

    public IReadOnlyList<SelectListItem> IngredientOptions { get; set; } = [];

    public IReadOnlyList<StockSuggestion> Suggestions { get; set; } = [];
}

public class StockImportLineViewModel
{
    [Range(0, int.MaxValue)]
    public int NguyenLieuId { get; set; }

    [Range(0, 999_999_999)]
    public decimal SoLuong { get; set; }

    public DateOnly? HanSuDung { get; set; }
}

public class StockIssueCreateViewModel
{
    [Required]
    [Display(Name = "Ngày xuất")]
    public DateOnly NgayXuat { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [StringLength(100)]
    [Display(Name = "Người nhận")]
    public string? NguoiNhan { get; set; }

    [StringLength(300)]
    [Display(Name = "Mục đích sử dụng")]
    public string? MucDich { get; set; }

    public List<StockIssueLineViewModel> Lines { get; set; } = [];

    public IReadOnlyList<SelectListItem> IngredientOptions { get; set; } = [];

    public IReadOnlyList<StockSuggestion> Suggestions { get; set; } = [];
}

public class StockIssueLineViewModel
{
    [Range(0, int.MaxValue)]
    public int NguyenLieuId { get; set; }

    [Range(0, 999_999_999)]
    public decimal SoLuong { get; set; }
}

public class InventoryDashboardViewModel
{
    public decimal TotalStockValue { get; set; }

    public int IngredientCount { get; set; }

    public int LowStockCount { get; set; }

    public decimal MonthlyIssueValue { get; set; }

    public InventoryCostResultViewModel MonthlyCost { get; set; } = new();

    public IReadOnlyList<NguyenLieu> Ingredients { get; set; } = [];

    public IReadOnlyList<ExpiringStockViewModel> ExpiringImports { get; set; } = [];
}

public class InventoryCostResultViewModel
{
    public decimal FuelCost { get; set; }
    public decimal SpiceCost { get; set; }
    public decimal HygieneCost { get; set; }
    public decimal TotalCost { get; set; }
}

public class ExpiringStockViewModel
{
    public string SoPhieu { get; set; } = string.Empty;
    public string TenNguyenLieu { get; set; } = string.Empty;
    public decimal SoLuong { get; set; }
    public DateOnly HanSuDung { get; set; }
    public int DaysRemaining { get; set; }
}

public class StockDocumentDetailsViewModel
{
    public PhieuNhapKho? Import { get; set; }
    public PhieuXuatKho? Issue { get; set; }
}
