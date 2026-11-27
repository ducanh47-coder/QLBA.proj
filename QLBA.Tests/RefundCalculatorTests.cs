using QLBA.web.Services;

namespace QLBA.Tests;

public class RefundCalculatorTests
{
    private const decimal BaseContribution = 72_000m;
    private const decimal EntitledAmount = 101_000m;

    [Fact]
    public void Calculate_Returns_Entitled_Amount_For_Continuous_Cut_Under_Seven_Days()
    {
        var days = CreateDays(new DateOnly(2026, 11, 2), 5, fullCut: _ => true);

        var result = RefundCalculator.Calculate(days, BaseContribution);

        Assert.Equal(5 * EntitledAmount, result.TotalAmount);
        Assert.Single(result.Segments);
        Assert.Equal(5, result.Segments[0].DayCount);
    }

    [Fact]
    public void Calculate_Returns_Base_Contribution_For_Continuous_Cut_From_Seven_Days()
    {
        var days = CreateDays(new DateOnly(2026, 11, 2), 9, fullCut: _ => true);

        var result = RefundCalculator.Calculate(days, BaseContribution);

        Assert.Equal(9 * BaseContribution, result.TotalAmount);
        Assert.Single(result.Segments);
        Assert.Equal(RefundRule.LongFullDay, result.Segments[0].Rule);
    }

    [Fact]
    public void Calculate_Separates_Disconnected_Cut_Periods()
    {
        var days = new List<DailyMealStatus>();
        days.AddRange(CreateDays(new DateOnly(2026, 11, 2), 4, fullCut: _ => true));
        days.AddRange(CreateDays(new DateOnly(2026, 11, 6), 2, fullCut: _ => false));
        days.AddRange(CreateDays(new DateOnly(2026, 11, 8), 5, fullCut: _ => true));

        var result = RefundCalculator.Calculate(days, BaseContribution);

        Assert.Equal(9 * EntitledAmount, result.TotalAmount);
        Assert.Equal(2, result.Segments.Count);
        Assert.All(result.Segments, segment => Assert.Equal(RefundRule.ShortFullDay, segment.Rule));
    }

    [Fact]
    public void Calculate_Uses_Meal_Ratio_For_Partial_Day()
    {
        var day = new DailyMealStatus(
            new DateOnly(2026, 11, 2),
            Breakfast: true,
            Lunch: false,
            Dinner: true,
            EntitledDailyAmount: 100_000m);

        var result = RefundCalculator.Calculate([day], BaseContribution);

        Assert.Equal(40_000m, result.TotalAmount);
        Assert.Single(result.Segments);
        Assert.Equal(RefundRule.PartialMeal, result.Segments[0].Rule);
    }

    [Fact]
    public void Calculate_Uses_Holiday_Amount_For_Short_Cut()
    {
        var day = new DailyMealStatus(
            new DateOnly(2026, 9, 2),
            Breakfast: false,
            Lunch: false,
            Dinner: false,
            EntitledDailyAmount: 150_000m);

        var result = RefundCalculator.Calculate([day], BaseContribution);

        Assert.Equal(150_000m, result.TotalAmount);
    }

    [Fact]
    public void Calculate_Uses_Base_Contribution_For_Long_Cut_Containing_Holiday()
    {
        var days = CreateDays(
            new DateOnly(2026, 8, 28),
            8,
            fullCut: _ => true,
            amount: date => date == new DateOnly(2026, 9, 2) ? 150_000m : EntitledAmount);

        var result = RefundCalculator.Calculate(days, BaseContribution);

        Assert.Equal(8 * BaseContribution, result.TotalAmount);
    }

    private static List<DailyMealStatus> CreateDays(
        DateOnly start,
        int count,
        Func<DateOnly, bool> fullCut,
        Func<DateOnly, decimal>? amount = null)
    {
        return Enumerable.Range(0, count)
            .Select(offset =>
            {
                var date = start.AddDays(offset);
                var isFullCut = fullCut(date);
                return new DailyMealStatus(
                    date,
                    Breakfast: !isFullCut,
                    Lunch: !isFullCut,
                    Dinner: !isFullCut,
                    EntitledDailyAmount: amount?.Invoke(date) ?? EntitledAmount);
            })
            .ToList();
    }
}
