using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class InventoryCostServiceTests
{
    [Fact]
    public void Calculate_AddsConfiguredKitchenExpenses()
    {
        var config = new CauHinhChiPhiBep
        {
            TyLeChatDot = 5m,
            TyLeGiaVi = 3m,
            TyLeVeSinh = 0.35m
        };
        var service = new InventoryCostService();

        var result = service.Calculate(10_000_000m, config);

        Assert.Equal(500_000m, result.FuelCost);
        Assert.Equal(300_000m, result.SpiceCost);
        Assert.Equal(35_000m, result.HygieneCost);
        Assert.Equal(10_835_000m, result.TotalCost);
    }

    [Fact]
    public void Calculate_RejectsNegativeIssueValue()
    {
        var service = new InventoryCostService();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            service.Calculate(-1m, new CauHinhChiPhiBep()));
    }
}
