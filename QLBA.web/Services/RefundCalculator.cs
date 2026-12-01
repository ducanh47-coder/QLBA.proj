namespace QLBA.web.Services;

public enum RefundRule
{
    ShortFullDay,
    LongFullDay,
    PartialMeal
}

public sealed record DailyMealStatus(
    DateOnly Date,
    bool Breakfast,
    bool Lunch,
    bool Dinner,
    decimal EntitledDailyAmount)
{
    public bool IsFullCut => !Breakfast && !Lunch && !Dinner;

    public decimal PartialRefundAmount()
    {
        var amount = 0m;

        if (!Breakfast)
        {
            amount += EntitledDailyAmount * 0.20m;
        }

        if (!Lunch)
        {
            amount += EntitledDailyAmount * 0.40m;
        }

        if (!Dinner)
        {
            amount += EntitledDailyAmount * 0.40m;
        }

        return amount;
    }
}

public sealed record RefundSegment(
    DateOnly StartDate,
    DateOnly EndDate,
    int DayCount,
    decimal Amount,
    RefundRule Rule);

public sealed record RefundResult(decimal TotalAmount, IReadOnlyList<RefundSegment> Segments);

public static class RefundCalculator
{
    public static RefundResult Calculate(
        IEnumerable<DailyMealStatus> dailyStatuses,
        decimal baseContributionAmount)
    {
        ArgumentNullException.ThrowIfNull(dailyStatuses);

        if (baseContributionAmount < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(baseContributionAmount),
                "Mức đóng cơ bản không được âm.");
        }

        var orderedDays = dailyStatuses.OrderBy(x => x.Date).ToArray();

        if (orderedDays.Select(x => x.Date).Distinct().Count() != orderedDays.Length)
        {
            throw new ArgumentException("Dữ liệu chấm cơm có ngày bị lặp.", nameof(dailyStatuses));
        }

        var segments = new List<RefundSegment>();
        var index = 0;

        while (index < orderedDays.Length)
        {
            var day = orderedDays[index];

            if (!day.IsFullCut)
            {
                if (day.Breakfast && day.Lunch && day.Dinner)
                {
                    index++;
                    continue;
                }

                segments.Add(new RefundSegment(
                    day.Date,
                    day.Date,
                    1,
                    day.PartialRefundAmount(),
                    RefundRule.PartialMeal));
                index++;
                continue;
            }

            var startIndex = index;
            var endDate = day.Date;

            while (index + 1 < orderedDays.Length
                   && orderedDays[index + 1].IsFullCut
                   && orderedDays[index + 1].Date == endDate.AddDays(1))
            {
                index++;
                endDate = orderedDays[index].Date;
            }

            var periodDays = orderedDays[startIndex..(index + 1)];
            var rule = periodDays.Length >= 7
                ? RefundRule.LongFullDay
                : RefundRule.ShortFullDay;

            var amount = rule == RefundRule.LongFullDay
                ? periodDays.Length * baseContributionAmount
                : periodDays.Sum(x => x.EntitledDailyAmount);

            segments.Add(new RefundSegment(
                periodDays[0].Date,
                endDate,
                periodDays.Length,
                amount,
                rule));

            index++;
        }

        return new RefundResult(segments.Sum(x => x.Amount), segments);
    }
}
