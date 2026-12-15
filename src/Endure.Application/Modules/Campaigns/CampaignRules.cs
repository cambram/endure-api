using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.ContentPacks;
using Endure.Domain.Modules.Campaigns.Entities;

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
        // ASSUMPTION(M9-7): a pack with no elevation demand reports a race climb of 0 on the campaign DTO. Review: confirm, or drop the climb fields from the DTO once the web stops reading them.
        if (!campaign.RaceDemands.TryGetValue(ElevationGainMKey, out var elevationGainM))
        {
            return 0;
        }

        return (int)elevationGainM;
    }

    internal static IReadOnlyList<BossDemandDto> Demands(IReadOnlyDictionary<string, decimal> raceDemands, ContentPack contentPack)
    {
        var demands = new List<BossDemandDto>();

        foreach (var demand in contentPack.RaceDemands.Where(d => raceDemands.ContainsKey(d.Key)))
        {
            var demandDto = new BossDemandDto
            {
                Key = demand.Key,
                Label = demand.Label,
                Unit = demand.Unit,
                Value = raceDemands[demand.Key]
            };

            demands.Add(demandDto);
        }

        return demands;
    }

    internal static string? SuggestClass(IReadOnlyDictionary<string, decimal> raceDemands, ContentPack contentPack)
    {
        var rule = contentPack.ClassSuggestion;

        if (rule is null)
        {
            return null;
        }

        var denominator = 1m;

        if (rule.Denominator is not null)
        {
            denominator = raceDemands[rule.Denominator];
        }

        if (raceDemands[rule.Numerator] >= rule.Threshold * denominator)
        {
            return rule.ClassAtOrAbove;
        }

        return rule.ClassBelow;
    }

    internal static IReadOnlyList<CampaignTargetDto> TrainingTargets(IReadOnlyDictionary<string, decimal> raceDemands, ContentPack contentPack)
    {
        var targets = new List<CampaignTargetDto>();

        foreach (var part in contentPack.ReadinessParts.Where(p => p.TargetSource is not null))
        {
            var demand = contentPack.RaceDemands.Single(d => d.Key == part.TargetSource);
            var table = contentPack.TargetBrackets.FirstOrDefault(t => t.AppliesTo.Contains(demand.Key));

            var targetShare = 1m;

            if (table is not null)
            {
                targetShare = table.Brackets
                    .Where(b => raceDemands[table.Demand] > b.OverValue)
                    .MaxBy(b => b.OverValue)!
                    .TargetShare;
            }

            var targetDto = new CampaignTargetDto
            {
                Key = part.Key,
                Label = part.Label,
                Unit = demand.Unit,
                Value = Math.Round(raceDemands[demand.Key] * targetShare * part.TargetMultiplier, demand.Decimals, MidpointRounding.AwayFromZero)
            };

            targets.Add(targetDto);
        }

        return targets;
    }
}
