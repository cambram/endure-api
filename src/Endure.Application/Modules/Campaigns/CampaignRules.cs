using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.ContentPacks;
using Endure.Domain.Modules.Campaigns.Entities;

namespace Endure.Application.Modules.Campaigns;

internal static class CampaignRules
{
    internal const string DistanceKmKey = "DistanceKm";
    internal const string ElevationGainMKey = "ElevationGainM";

    internal const string StagesKey = "Stages";

    internal static DateOnly FirstRaceDay(Campaign campaign)
    {
        var stages = 1;

        if (campaign.RaceDemands.TryGetValue(StagesKey, out var stagesValue))
        {
            stages = (int)stagesValue;
        }

        return campaign.EndDate.AddDays(1 - stages);
    }

    internal static bool IsRaceDay(DateOnly day, Campaign campaign)
    {
        return day >= FirstRaceDay(campaign) && day <= campaign.EndDate;
    }

    internal static decimal DistanceKm(Campaign campaign, ContentPack contentPack)
    {
        return contentPack.DistanceDemandKeys.Sum(k => campaign.RaceDemands[k]);
    }

    internal static int ElevationGainM(Campaign campaign)
    {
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
            denominator = DemandValue(raceDemands, rule.Denominator);
        }

        if (DemandValue(raceDemands, rule.Numerator) >= rule.Threshold * denominator)
        {
            return rule.ClassAtOrAbove;
        }

        return rule.ClassBelow;
    }

    private static decimal DemandValue(IReadOnlyDictionary<string, decimal> raceDemands, string key)
    {
        raceDemands.TryGetValue(key, out var value);

        return value;
    }

    internal static decimal DerivedValue(DerivedRaceMeasure measure, IReadOnlyDictionary<string, decimal> raceDemands)
    {
        return measure.Terms.Sum(t => DemandValue(raceDemands, t.Demand) * t.PerUnit);
    }

    internal static IReadOnlyList<CampaignTargetDto> TrainingTargets(IReadOnlyDictionary<string, decimal> raceDemands, ContentPack contentPack)
    {
        var targets = new List<CampaignTargetDto>();

        foreach (var part in contentPack.ReadinessParts.Where(p => p.TargetSource is not null))
        {
            var sourceValue = 0m;
            var unit = string.Empty;
            var decimals = 0;

            var derived = contentPack.DerivedMeasures.FirstOrDefault(m => m.Key == part.TargetSource);

            if (derived is not null)
            {
                sourceValue = DerivedValue(derived, raceDemands);
                unit = derived.Unit;
                decimals = derived.Decimals;
            }

            if (derived is null)
            {
                var demand = contentPack.RaceDemands.Single(d => d.Key == part.TargetSource);
                sourceValue = DemandValue(raceDemands, demand.Key);
                unit = demand.Unit;
                decimals = demand.Decimals;
            }

            var table = contentPack.TargetBrackets.FirstOrDefault(t => t.AppliesTo.Contains(part.TargetSource!));

            var targetShare = 1m;

            if (table is not null)
            {
                var tableValue = DemandValue(raceDemands, table.Demand);
                var bracket = table.Brackets
                    .Where(b => tableValue > b.OverValue)
                    .MaxBy(b => b.OverValue);

                if (bracket is not null)
                {
                    targetShare = bracket.TargetShare;
                }
            }

            var targetDto = new CampaignTargetDto
            {
                Key = part.Key,
                Label = part.Label,
                Unit = unit,
                Value = Math.Round(sourceValue * targetShare * part.TargetMultiplier, decimals, MidpointRounding.AwayFromZero)
            };

            targets.Add(targetDto);
        }

        return targets;
    }
}
