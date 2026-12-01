namespace QLBA.web.Services;

public sealed record RecipeLineInput(
    int IngredientId,
    decimal QuantityPerServing);

public sealed record MenuMealInput(
    decimal Servings,
    IReadOnlyCollection<RecipeLineInput> Dishes);

public sealed record PurchaseRequirement(
    int IngredientId,
    decimal Quantity);

public sealed class PurchasePlanCalculator
{
    public IReadOnlyList<PurchaseRequirement> Calculate(
        IEnumerable<MenuMealInput> meals)
    {
        ArgumentNullException.ThrowIfNull(meals);

        var requirements = new Dictionary<int, decimal>();
        foreach (var meal in meals)
        {
            if (meal.Servings < 0m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(meals),
                    "Số suất dự kiến không được âm.");
            }

            foreach (var line in meal.Dishes)
            {
                if (line.QuantityPerServing < 0m)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(meals),
                        "Định lượng nguyên liệu không được âm.");
                }

                var quantity = meal.Servings * line.QuantityPerServing;
                requirements[line.IngredientId] =
                    requirements.GetValueOrDefault(line.IngredientId) + quantity;
            }
        }

        return requirements
            .Where(x => x.Value > 0m)
            .OrderBy(x => x.Key)
            .Select(x => new PurchaseRequirement(x.Key, x.Value))
            .ToList();
    }
}
