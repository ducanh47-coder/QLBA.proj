namespace QLBA.web.ViewModels;

public sealed class InventoryGroupReportViewModel
{
    public string? SelectedGroup { get; set; }
    public bool LowStockOnly { get; set; }
    public int IngredientCount { get; set; }
    public int LowStockCount { get; set; }
    public decimal TotalValue { get; set; }
    public IReadOnlyList<string> GroupOptions { get; set; } = [];
    public IReadOnlyList<InventoryGroupRowViewModel> Groups { get; set; } = [];
}

public sealed class InventoryGroupRowViewModel
{
    public string Name { get; set; } = string.Empty;
    public int IngredientCount { get; set; }
    public int LowStockCount { get; set; }
    public decimal TotalValue { get; set; }
    public IReadOnlyList<InventoryIngredientRowViewModel> Ingredients { get; set; } = [];
}

public sealed class InventoryIngredientRowViewModel
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal MinimumQuantity { get; set; }
    public decimal AveragePrice { get; set; }
    public decimal StockValue { get; set; }
    public bool IsLowStock { get; set; }
}
