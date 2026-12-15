using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Xp;

internal static class LevelCurve
{
    internal static LevelProgress LevelFor(int totalXp, XpConfig xpConfig)
    {
        var level = 1;
        var cumulativeXp = 0.0;
        var levelStartXp = 0;
        var nextLevelStartXp = RoundXp(cumulativeXp + XpRequired(level, xpConfig));

        while (totalXp >= nextLevelStartXp)
        {
            cumulativeXp += XpRequired(level, xpConfig);
            levelStartXp = nextLevelStartXp;
            level++;
            nextLevelStartXp = RoundXp(cumulativeXp + XpRequired(level, xpConfig));
        }

        var levelProgress = new LevelProgress
        {
            Level = level,
            XpIntoLevel = totalXp - levelStartXp,
            XpForNextLevel = nextLevelStartXp - levelStartXp
        };

        return levelProgress;
    }

    private static double XpRequired(int level, XpConfig xpConfig)
    {
        var xpRequired = (double)xpConfig.LevelCostBase
            + (double)xpConfig.LevelCostGrowth * Math.Pow(level, (double)xpConfig.LevelCostExponent);

        if (level >= xpConfig.LevelSoftCap)
        {
            xpRequired *= (double)xpConfig.SoftCapMultiplier;
        }

        return xpRequired;
    }

    private static int RoundXp(double xp)
    {
        return (int)Math.Round(xp, MidpointRounding.AwayFromZero);
    }
}
