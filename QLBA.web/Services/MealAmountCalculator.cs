using QLBA.web.Models;

namespace QLBA.web.Services;

public static class MealAmountCalculator
{
    public static IReadOnlyDictionary<BuoiAn, decimal> Calculate(decimal dailyAmount)
    {
        if (dailyAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dailyAmount));
        }

        return new Dictionary<BuoiAn, decimal>
        {
            [BuoiAn.Sang] = dailyAmount * 0.20m,
            [BuoiAn.Trua] = dailyAmount * 0.40m,
            [BuoiAn.Chieu] = dailyAmount * 0.40m
        };
    }
}
