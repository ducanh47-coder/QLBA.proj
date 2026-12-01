using QLBA.web.Data;

namespace QLBA.Tests;

public class OperationalMealCatalogTests
{
    [Fact]
    public void Catalog_ContainsSevenDaysWithRiceInEveryMeal()
    {
        Assert.Equal(7, OperationalMealCatalog.WeekDays.Count);
        Assert.All(OperationalMealCatalog.WeekDays, day =>
        {
            Assert.Equal(3, day.Meals.Count);
            Assert.All(day.Meals, meal =>
                Assert.Contains(OperationalMealCatalog.RiceDishCode, meal.DishCodes));
        });
    }

    [Fact]
    public void EveryMenuDishAndRecipeUsesKnownIngredient()
    {
        var ingredientCodes = OperationalMealCatalog.Ingredients
            .Select(x => x.Code)
            .ToHashSet(StringComparer.Ordinal);
        var dishCodes = OperationalMealCatalog.Dishes
            .Select(x => x.Code)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(dishCodes.Count, OperationalMealCatalog.Dishes.Count);
        Assert.All(OperationalMealCatalog.WeekDays.SelectMany(x => x.Meals), meal =>
            Assert.All(meal.DishCodes, code => Assert.Contains(code, dishCodes)));
        Assert.All(OperationalMealCatalog.Dishes.SelectMany(x => x.Recipe), recipe =>
            Assert.Contains(recipe.IngredientCode, ingredientCodes));
    }

    [Fact]
    public void Catalog_ContainsMarketPricesAndTt48ReferenceStandards()
    {
        Assert.All(OperationalMealCatalog.Ingredients, item => Assert.True(item.MarketPrice > 0));
        Assert.Contains(
            OperationalMealCatalog.MealStandards,
            item => item.Calories == 4_630);
        Assert.Contains(
            OperationalMealCatalog.MealStandards,
            item => item.Calories == 4_860);
        Assert.All(
            OperationalMealCatalog.MealStandards,
            item => Assert.True(item.DailyAmount > 0m));
    }
}
