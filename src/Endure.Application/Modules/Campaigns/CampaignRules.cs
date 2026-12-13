using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Campaigns;

internal static class CampaignRules
{
    internal static CharacterClass SuggestClass(decimal distanceKm, int elevationGainM, XpConfig xpConfig)
    {
        if (elevationGainM >= xpConfig.MountainGoatThresholdMPerKm * distanceKm)
        {
            return CharacterClass.MountainGoat;
        }

        return CharacterClass.UltraNomad;
    }

    internal static RaceTargets TrainingTargets(decimal distanceKm, int elevationGainM, XpConfig xpConfig)
    {
        var targetShare = xpConfig.ReadinessBrackets
            .Where(b => distanceKm > b.OverKm)
            .MaxBy(b => b.OverKm)!
            .TargetShare;

        var raceTargets = new RaceTargets
        {
            LongRunKm = Math.Round(distanceKm * targetShare, 2, MidpointRounding.AwayFromZero),
            ClimbM = (int)Math.Round(elevationGainM * targetShare, MidpointRounding.AwayFromZero)
        };

        return raceTargets;
    }

    internal static int CampaignWeek(DateOnly startDate, DateOnly day)
    {
        return (day.DayNumber - startDate.DayNumber) / 7 + 1;
    }

    internal static int? CurrentWeek(DateOnly startDate, DateOnly endDate, DateOnly today)
    {
        if (today < startDate || today > endDate)
        {
            return null;
        }

        return CampaignWeek(startDate, today);
    }
}
