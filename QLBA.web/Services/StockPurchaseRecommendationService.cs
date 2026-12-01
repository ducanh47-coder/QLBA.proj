namespace QLBA.web.Services;

public sealed record StockPurchaseRecommendation(
    int IngredientId,
    decimal RequiredQuantity,
    decimal CurrentStock,
    decimal RecommendedQuantity);

public sealed class StockPurchaseRecommendationService
{
    public IReadOnlyList<StockPurchaseRecommendation> Calculate(
        IEnumerable<PurchaseRequirement> requirements,
        IReadOnlyDictionary<int, decimal> currentStock)
    {
        ArgumentNullException.ThrowIfNull(requirements);
        ArgumentNullException.ThrowIfNull(currentStock);

        var result = new List<StockPurchaseRecommendation>();
        foreach (var group in requirements.GroupBy(x => x.IngredientId))
        {
            var required = group.Sum(x => x.Quantity);
            if (required < 0m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(requirements),
                    "Nhu cầu nguyên liệu không được âm.");
            }

            var stock = currentStock.GetValueOrDefault(group.Key);
            if (stock < 0m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(currentStock),
                    "Tồn kho không được âm.");
            }

            result.Add(new StockPurchaseRecommendation(
                group.Key,
                required,
                stock,
                Math.Max(0m, required - stock)));
        }

        return result
            .OrderBy(x => x.IngredientId)
            .ToList();
    }
}
