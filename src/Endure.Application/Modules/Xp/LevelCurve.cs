using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Xp;

internal static class LevelCurve
{
    internal static LevelProgress LevelFor(int totalXp, XpConfig xpConfig)
    {
        var level = 1;
        var xpIntoLevel = totalXp;
        var xpForNextLevel = XpRequired(level, xpConfig);

        while (xpIntoLevel >= xpForNextLevel)
        {
            xpIntoLevel -= xpForNextLevel;
            level++;
            xpForNextLevel = XpRequired(level, xpConfig);
        }

        var levelProgress = new LevelProgress
        {
            Level = level,
            XpIntoLevel = xpIntoLevel,
            XpForNextLevel = xpForNextLevel
        };

        return levelProgress;
    }

    private static int XpRequired(int level, XpConfig xpConfig)
    {
        var xpRequired = (double)xpConfig.BaseMultiplier * Math.Pow(level, (double)xpConfig.GrowthExponent);

        return (int)Math.Round(xpRequired, MidpointRounding.AwayFromZero);
    }
}
