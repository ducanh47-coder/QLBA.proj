using QLBA.web.Models;

namespace QLBA.web.Services;

public sealed record InventoryCostResult(
    decimal IssueValue,
    decimal FuelCost,
    decimal SpiceCost,
    decimal HygieneCost,
    decimal TotalCost);

public sealed class InventoryCostService
{
    public InventoryCostResult Calculate(
        decimal issueValue,
        CauHinhChiPhiBep config)
    {
        ArgumentNullException.ThrowIfNull(config);

        if (issueValue < 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(issueValue),
                "Giá trị xuất kho không được âm.");
        }

        var fuelCost = issueValue * config.TyLeChatDot / 100m;
        var spiceCost = issueValue * config.TyLeGiaVi / 100m;
        var hygieneCost = issueValue * config.TyLeVeSinh / 100m;

        return new InventoryCostResult(
            issueValue,
            fuelCost,
            spiceCost,
            hygieneCost,
            issueValue + fuelCost + spiceCost + hygieneCost);
    }
}
