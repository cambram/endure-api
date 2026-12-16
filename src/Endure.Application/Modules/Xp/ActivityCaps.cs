using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.ContentPacks;
using Endure.Domain.Modules.Campaigns.Entities;
using CapRule = Endure.Application.Modules.ContentPacks.ActivityCap;

namespace Endure.Application.Modules.Xp;

internal static class ActivityCaps
{
    internal static decimal CappedBaseXp(StatEarning earning, Campaign campaign, ContentPack contentPack, bool isRaceDay)
    {
        if (earning.Cap is null || isRaceDay)
        {
            return earning.BaseXp;
        }

        var cap = Resolve(earning.Cap, campaign, contentPack);
        var tail = cap * earning.Cap.TailShare;
        var cappedQuantity = (decimal)ActivityCap.Capped((double)earning.Quantity, (double)cap, (double)tail);

        return cappedQuantity * earning.Rate;
    }

    internal static int? UncappedXp(int storedXp, StatEarning earning, Campaign campaign, ContentPack contentPack, bool isRaceDay)
    {
        var cappedBaseXp = CappedBaseXp(earning, campaign, contentPack, isRaceDay);

        if (cappedBaseXp <= 0 || earning.BaseXp - cappedBaseXp < 0.5m)
        {
            return null;
        }

        var uncappedXp = (int)Math.Round(storedXp * earning.BaseXp / cappedBaseXp, MidpointRounding.AwayFromZero);

        if (uncappedXp <= storedXp)
        {
            return null;
        }

        return uncappedXp;
    }

    internal static decimal Resolve(CapRule capRule, Campaign campaign, ContentPack contentPack)
    {
        var value = capRule.Fixed ?? SourceValue(capRule.Source!, campaign, contentPack) * (capRule.Factor ?? 1m);

        if (capRule.AlternativeSource is not null)
        {
            var alternative = SourceValue(capRule.AlternativeSource, campaign, contentPack) * (capRule.AlternativeFactor ?? 1m);
            value = Math.Max(value, alternative);
        }

        value = Math.Round(value, capRule.Decimals, MidpointRounding.AwayFromZero);

        if (capRule.Floor is { } floor && value < floor)
        {
            value = floor;
        }

        if (capRule.Ceiling is { } ceiling && value > ceiling)
        {
            value = ceiling;
        }

        if (value <= 0)
        {
            throw new InvalidOperationException("An activity cap must be above zero.");
        }

        return value;
    }

    private static decimal SourceValue(string source, Campaign campaign, ContentPack contentPack)
    {
        var derivedMeasure = contentPack.DerivedMeasures.FirstOrDefault(m => m.Key == source);

        if (derivedMeasure is not null)
        {
            return CampaignRules.DerivedValue(derivedMeasure, campaign.RaceDemands);
        }

        var target = CampaignRules.TrainingTargets(campaign.RaceDemands, contentPack).FirstOrDefault(t => t.Key == source);

        if (target is not null)
        {
            return target.Value;
        }

        return campaign.RaceDemands[source];
    }
}
