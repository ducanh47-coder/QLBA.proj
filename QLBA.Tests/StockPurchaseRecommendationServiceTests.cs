using QLBA.web.Services;

namespace QLBA.Tests;

public class StockPurchaseRecommendationServiceTests
{
    [Fact]
    public void Calculate_SubtractsStockAndNeverReturnsNegative()
    {
        var service = new StockPurchaseRecommendationService();
        var result = service.Calculate(
            [
                new PurchaseRequirement(1, 10m),
                new PurchaseRequirement(2, 2m)
            ],
            new Dictionary<int, decimal>
            {
                [1] = 3m,
                [2] = 5m
            });

        Assert.Equal(7m, result.Single(x => x.IngredientId == 1).RecommendedQuantity);
        Assert.Equal(0m, result.Single(x => x.IngredientId == 2).RecommendedQuantity);
    }

    [Fact]
    public void Calculate_AggregatesDuplicateRequirements()
    {
        var service = new StockPurchaseRecommendationService();
        var result = service.Calculate(
            [
                new PurchaseRequirement(1, 4m),
                new PurchaseRequirement(1, 6m)
            ],
            new Dictionary<int, decimal>());

        Assert.Equal(10m, Assert.Single(result).RequiredQuantity);
        Assert.Equal(10m, result.Single().RecommendedQuantity);
    }

    [Fact]
    public void Calculate_RejectsNegativeStock()
    {
        var service = new StockPurchaseRecommendationService();

        var action = () => service.Calculate(
            [new PurchaseRequirement(1, 4m)],
            new Dictionary<int, decimal> { [1] = -1m });

        Assert.Throws<ArgumentOutOfRangeException>(action);
    }
}
