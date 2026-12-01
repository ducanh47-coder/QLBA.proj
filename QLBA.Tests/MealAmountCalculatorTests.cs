using QLBA.web.Models;
using QLBA.web.Services;

namespace QLBA.Tests;

public class MealAmountCalculatorTests
{
    [Fact]
    public void Calculate_Uses_Twenty_Forty_Forty_Ratio()
    {
        var result = MealAmountCalculator.Calculate(100_000m);

        Assert.Equal(20_000m, result[BuoiAn.Sang]);
        Assert.Equal(40_000m, result[BuoiAn.Trua]);
        Assert.Equal(40_000m, result[BuoiAn.Chieu]);
        Assert.Equal(100_000m, result.Values.Sum());
    }

    [Fact]
    public void Calculate_Does_Not_Round_To_Whole_Dong()
    {
        var result = MealAmountCalculator.Calculate(101_001m);

        Assert.Equal(20_200.2m, result[BuoiAn.Sang]);
        Assert.Equal(40_400.4m, result[BuoiAn.Trua]);
        Assert.Equal(40_400.4m, result[BuoiAn.Chieu]);
    }
}
