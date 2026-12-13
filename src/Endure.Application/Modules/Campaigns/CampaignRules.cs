using Endure.Domain.Modules.Campaigns.Entities;

namespace Endure.Application.Modules.Campaigns;

internal static class CampaignRules
{
    private const decimal MountainGoatThresholdMPerKm = 30m;

    internal static CharacterClass SuggestClass(decimal distanceKm, int elevationGainM)
    {
        if (elevationGainM >= MountainGoatThresholdMPerKm * distanceKm)
        {
            return CharacterClass.MountainGoat;
        }

        return CharacterClass.UltraNomad;
    }

    internal static RaceTargets TrainingTargets(decimal distanceKm, int elevationGainM)
    {
        var targetShare = GetTargetShare(distanceKm);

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

    private static decimal GetTargetShare(decimal distanceKm)
    {
        if (distanceKm <= 21m)
        {
            return 1.00m;
        }

        if (distanceKm <= 42.2m)
        {
            return 0.75m;
        }

        if (distanceKm <= 60m)
        {
            return 0.60m;
        }

        if (distanceKm <= 100m)
        {
            return 0.45m;
        }

        return 0.35m;
    }
}
