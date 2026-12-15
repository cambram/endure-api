using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Xp.Entities;
using Endure.Infrastructure.Persistence.Configuration.Xp;

namespace Endure.Tests;

public sealed class LevelCurveTests
{
    private readonly XpConfig _xpConfig = XpConfigConfiguration.CreateDefault();

    [Theory]
    [InlineData(2, 5)]
    [InlineData(10, 54)]
    [InlineData(20, 169)]
    [InlineData(40, 811)]
    [InlineData(60, 2401)]
    [InlineData(70, 3702)]
    [InlineData(85, 6453)]
    [InlineData(100, 10345)]
    [InlineData(101, 16446)]
    public void TotalXpToReachALevelFollowsTheSpecTable(int level, int totalXp)
    {
        var onThreshold = LevelCurve.LevelFor(totalXp, _xpConfig);
        var justBelow = LevelCurve.LevelFor(totalXp - 1, _xpConfig);

        Assert.Equal(level, onThreshold.Level);
        Assert.Equal(0, onThreshold.XpIntoLevel);
        Assert.Equal(level - 1, justBelow.Level);
    }

    [Fact]
    public void NoXpIsLevelOne()
    {
        var levelProgress = LevelCurve.LevelFor(0, _xpConfig);

        Assert.Equal(1, levelProgress.Level);
        Assert.Equal(0, levelProgress.XpIntoLevel);
        Assert.Equal(5, levelProgress.XpForNextLevel);
    }

    [Fact]
    public void XpAboveAThresholdCarriesOver()
    {
        var levelProgress = LevelCurve.LevelFor(60, _xpConfig);

        Assert.Equal(10, levelProgress.Level);
        Assert.Equal(6, levelProgress.XpIntoLevel);
        Assert.Equal(8, levelProgress.XpForNextLevel);
    }

    [Fact]
    public void LevelsFromTheSoftCapCostTwentyTimesMore()
    {
        var levelProgress = LevelCurve.LevelFor(10345, _xpConfig);

        Assert.Equal(100, levelProgress.Level);
        Assert.Equal(6101, levelProgress.XpForNextLevel);
    }
}
