using Microsoft.EntityFrameworkCore;
using QLBA.web.Data;
using QLBA.web.ViewModels;

namespace QLBA.web.Services;

public sealed class InventoryReportService
{
    public const string UngroupedName = "Chưa phân nhóm";

    private readonly ApplicationDbContext _context;

    public InventoryReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<InventoryGroupReportViewModel> GetAsync(
        string? groupName,
        bool lowStockOnly,
        CancellationToken cancellationToken = default)
    {
        var ingredients = await _context.NguyenLieus
            .AsNoTracking()
            .Include(x => x.DonViTinh)
            .Where(x => x.IsActive)
            .OrderBy(x => x.NhomNguyenLieu)
            .ThenBy(x => x.TenNguyenLieu)
            .ToListAsync(cancellationToken);

        var normalizedGroup = string.IsNullOrWhiteSpace(groupName)
            ? null
            : groupName.Trim();
        var groupOptions = ingredients
            .Select(x => NormalizeGroup(x.NhomNguyenLieu))
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var rows = ingredients
            .Select(x => new InventoryIngredientRowViewModel
            {
                Id = x.Id,
                Code = x.MaNguyenLieu,
                Name = x.TenNguyenLieu,
                GroupName = NormalizeGroup(x.NhomNguyenLieu),
                UnitName = x.DonViTinh?.TenDonViTinh ?? string.Empty,
                Quantity = x.SoLuongTon,
                MinimumQuantity = x.MucTonToiThieu,
                AveragePrice = x.GiaBinhQuan,
                StockValue = x.SoLuongTon * x.GiaBinhQuan,
                IsLowStock = x.SoLuongTon <= x.MucTonToiThieu
            })
            .Where(x => normalizedGroup is null
                || string.Equals(
                    x.GroupName,
                    normalizedGroup,
                    StringComparison.CurrentCultureIgnoreCase))
            .Where(x => !lowStockOnly || x.IsLowStock)
            .ToList();
        var groups = rows
            .GroupBy(x => x.GroupName)
            .Select(group => new InventoryGroupRowViewModel
            {
                Name = group.Key,
                IngredientCount = group.Count(),
                LowStockCount = group.Count(x => x.IsLowStock),
                TotalValue = group.Sum(x => x.StockValue),
                Ingredients = group
                    .OrderBy(x => x.Name)
                    .ToList()
            })
            .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return new InventoryGroupReportViewModel
        {
            SelectedGroup = normalizedGroup,
            LowStockOnly = lowStockOnly,
            IngredientCount = rows.Count,
            LowStockCount = rows.Count(x => x.IsLowStock),
            TotalValue = rows.Sum(x => x.StockValue),
            GroupOptions = groupOptions,
            Groups = groups
        };
    }

    private static string NormalizeGroup(string? groupName) =>
        string.IsNullOrWhiteSpace(groupName)
            ? UngroupedName
            : groupName.Trim();
}
