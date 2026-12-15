using Endure.Application.Modules.Xp;

namespace Endure.Tests;

public sealed class ActivityCapTests
{
    [Theory]
    [InlineData(120, 120)]
    [InlineData(180, 180)]
    [InlineData(300, 222)]
    [InlineData(600, 225)]
    public void MinutesAboveTheCapEarnLessAndNeverPassTheTail(double minutes, double expected)
    {
        var capped = ActivityCap.Capped(minutes, 180, 45);

        Assert.Equal(expected, Math.Round(capped, MidpointRounding.AwayFromZero));
    }

    [Fact]
    public void TwoRunsOnOneDayAreEachCappedOnTheirOwn()
    {
        var first = ActivityCap.Capped(150, 180, 45);
        var second = ActivityCap.Capped(150, 180, 45);

        Assert.Equal(150, first);
        Assert.Equal(150, second);
    }

    [Fact]
    public void EdgeValuesAreHandledWithoutFailing()
    {
        Assert.Equal(0, ActivityCap.Capped(0, 180, 45));
        Assert.Equal(0, ActivityCap.Capped(-5, 180, 45));
        Assert.Equal(300, ActivityCap.Capped(300, 0, 45));
        Assert.Equal(180, ActivityCap.Capped(300, 180, 0));
    }
}
