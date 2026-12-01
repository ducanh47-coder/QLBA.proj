using QLBA.web.Services;

namespace QLBA.Tests;

public class PurchasePlanCalculatorTests
{
    [Fact]
    public void Calculate_AggregatesIngredientsAcrossMeals()
    {
        var meals = new[]
        {
            new MenuMealInput(10m, [new RecipeLineInput(1, 0.2m)]),
            new MenuMealInput(20m, [new RecipeLineInput(1, 0.1m)])
        };
        var calculator = new PurchasePlanCalculator();

        var result = calculator.Calculate(meals);

        Assert.Equal(4m, result.Single(x => x.IngredientId == 1).Quantity);
    }

    [Fact]
    public void Calculate_IgnoresZeroServingMeal()
    {
        var meals = new[]
        {
            new MenuMealInput(0m, [new RecipeLineInput(1, 0.2m)])
        };
        var calculator = new PurchasePlanCalculator();

        var result = calculator.Calculate(meals);

        Assert.Empty(result);
    }

    [Fact]
    public void Calculate_RejectsNegativeServing()
    {
        var calculator = new PurchasePlanCalculator();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            calculator.Calculate([new MenuMealInput(-1m, [])]));
    }
}
