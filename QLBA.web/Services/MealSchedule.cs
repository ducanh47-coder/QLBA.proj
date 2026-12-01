using QLBA.web.Models;

namespace QLBA.web.Services;

public static class MealSchedule
{
    public static DateTime GetMealDeadline(DateOnly date, BuoiAn meal) =>
        meal switch
        {
            BuoiAn.Sang => date.ToDateTime(new TimeOnly(6, 0)),
            BuoiAn.Trua => date.ToDateTime(new TimeOnly(11, 0)),
            BuoiAn.Chieu => date.ToDateTime(new TimeOnly(17, 30)),
            _ => throw new ArgumentOutOfRangeException(nameof(meal))
        };

    public static bool IsLocked(DateOnly date, BuoiAn meal, DateTime localNow) =>
        localNow >= GetMealDeadline(date, meal);

    public static DateTime GetNextMealStart(DateTime localNow)
    {
        var date = DateOnly.FromDateTime(localNow);
        var meals = new[] { BuoiAn.Sang, BuoiAn.Trua, BuoiAn.Chieu };

        foreach (var meal in meals)
        {
            var deadline = GetMealDeadline(date, meal);
            if (localNow < deadline)
            {
                return deadline;
            }
        }

        return GetMealDeadline(date.AddDays(1), BuoiAn.Sang);
    }
}
