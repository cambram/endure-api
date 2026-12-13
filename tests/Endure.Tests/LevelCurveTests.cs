using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Xp.Entities;
using Endure.Infrastructure.Persistence.Configuration.Xp;

namespace Endure.Tests;

public sealed class LevelCurveTests
{
    private readonly XpConfig _xpConfig = XpConfigConfiguration.CreateDefault();

    [Theory]
    [InlineData(1, 100)]
    [InlineData(2, 283)]
    [InlineData(3, 520)]
    [InlineData(4, 800)]
    [InlineData(5, 1118)]
    [InlineData(10, 3162)]
    [InlineData(20, 8944)]
    public void XpForNextLevelFollowsTheSpecTable(int level, int expectedXpForNextLevel)
    {
        var levelProgress = LevelCurve.LevelFor(TotalXpToReach(level), _xpConfig);

        Assert.Equal(level, levelProgress.Level);
        Assert.Equal(0, levelProgress.XpIntoLevel);
        Assert.Equal(expectedXpForNextLevel, levelProgress.XpForNextLevel);
    }

    [Fact]
    public void NoXpIsLevelOne()
    {
        var levelProgress = LevelCurve.LevelFor(0, _xpConfig);

        Assert.Equal(1, levelProgress.Level);
        Assert.Equal(0, levelProgress.XpIntoLevel);
        Assert.Equal(100, levelProgress.XpForNextLevel);
    }

    [Fact]
    public void TotalOnAThresholdReachesTheNextLevel()
    {
        var justBelow = LevelCurve.LevelFor(382, _xpConfig);
        var onThreshold = LevelCurve.LevelFor(383, _xpConfig);

        Assert.Equal(2, justBelow.Level);
        Assert.Equal(282, justBelow.XpIntoLevel);
        Assert.Equal(3, onThreshold.Level);
        Assert.Equal(0, onThreshold.XpIntoLevel);
        Assert.Equal(520, onThreshold.XpForNextLevel);
    }

    [Fact]
    public void XpAboveAThresholdCarriesOver()
    {
        var levelProgress = LevelCurve.LevelFor(150, _xpConfig);

        Assert.Equal(2, levelProgress.Level);
        Assert.Equal(50, levelProgress.XpIntoLevel);
        Assert.Equal(283, levelProgress.XpForNextLevel);
    }

    private int TotalXpToReach(int level)
    {
        var totalXp = 0;

        for (var reached = 1; reached < level; reached++)
        {
            totalXp += LevelCurve.LevelFor(totalXp, _xpConfig).XpForNextLevel;
        }

        return totalXp;
    }
}
