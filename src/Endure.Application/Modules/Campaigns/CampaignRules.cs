using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Campaigns;

internal static class CampaignRules
{
    internal const string DistanceKmKey = "DistanceKm";
    internal const string ElevationGainMKey = "ElevationGainM";

    internal static decimal DistanceKm(Campaign campaign)
    {
        return campaign.RaceDemands[DistanceKmKey];
    }

    internal static int ElevationGainM(Campaign campaign)
    {
        return (int)campaign.RaceDemands[ElevationGainMKey];
    }

    internal static string SuggestClass(decimal distanceKm, int elevationGainM, XpConfig xpConfig)
    {
        if (elevationGainM >= xpConfig.MountainGoatThresholdMPerKm * distanceKm)
        {
            return "MountainGoat";
        }

        return "UltraNomad";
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
}
