using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.ContentPacks.Packs;
using Endure.Domain.Modules.Xp.Entities;
using Endure.Infrastructure.Persistence.Configuration.Xp;
using Registry = Endure.Application.Modules.ContentPacks.ContentPacks;

namespace Endure.Tests;

public sealed class ContentPackTests
{
    private static readonly string[] CoreStatKeys = ["End", "Str", "Con", "Wis"];

    private readonly XpConfig _xpConfig = XpConfigConfiguration.CreateDefault();
    private readonly ContentPack _trailRunning = TrailRunningPack.Pack;

    [Fact]
    public void RegistryFindsThePackById()
    {
        Assert.Same(_trailRunning, Registry.Get("trail-running"));
        Assert.Contains(_trailRunning, Registry.All);
    }

    [Fact]
    public void TrailRunningValuesMatchTheSpec()
    {
        Assert.Equal(_xpConfig.EndXpPerMinute, _trailRunning.EndXpPerMinute);
        Assert.Equal(_xpConfig.ClassBonus, _trailRunning.ClassBonus);

        var vrtRule = Assert.Single(_trailRunning.XpRules);
        Assert.Equal("Vrt", vrtRule.Stat);
        Assert.Equal(Measure.ElevationM, vrtRule.Measure);
        Assert.Equal(_xpConfig.VrtXpPerMetre, vrtRule.Rate);
        Assert.Equal(["Run", "TrailRun", "VirtualRun"], vrtRule.SportTypes);

        var bonusByClass = _trailRunning.Classes.ToDictionary(c => c.Key, c => c.BonusStat);
        Assert.Equal(3, bonusByClass.Count);
        Assert.Equal("Vrt", bonusByClass["MountainGoat"]);
        Assert.Equal("End", bonusByClass["UltraNomad"]);
        Assert.Equal("Str", bonusByClass["IronWarden"]);

        var suggestion = _trailRunning.ClassSuggestion!;
        Assert.Equal("ElevationGainM", suggestion.Numerator);
        Assert.Equal("DistanceKm", suggestion.Denominator);
        Assert.Equal(_xpConfig.MountainGoatThresholdMPerKm, suggestion.Threshold);
        Assert.Equal("MountainGoat", suggestion.ClassAtOrAbove);
        Assert.Equal("UltraNomad", suggestion.ClassBelow);
    }

    [Fact]
    public void TrailRunningBracketsMatchTheSeededConfig()
    {
        var table = Assert.Single(_trailRunning.TargetBrackets);
        Assert.Equal(_xpConfig.ReadinessBrackets.Count, table.Brackets.Count);

        for (var i = 0; i < table.Brackets.Count; i++)
        {
            Assert.Equal(_xpConfig.ReadinessBrackets[i].OverKm, table.Brackets[i].OverValue);
            Assert.Equal(_xpConfig.ReadinessBrackets[i].TargetShare, table.Brackets[i].TargetShare);
        }
    }

    [Fact]
    public void TrailRunningHasTheThreeReadinessParts()
    {
        var kinds = _trailRunning.ReadinessParts.Select(p => p.Kind).ToList();

        Assert.Equal([ReadinessPartKind.LongestSingle, ReadinessPartKind.BiggestDay, ReadinessPartKind.Consistency], kinds);
    }

    [Fact]
    public void EveryNamedStatIsACoreStatOrAPackStat()
    {
        foreach (var contentPack in Registry.All)
        {
            var known = CoreStatKeys.Concat(contentPack.PackStats.Select(s => s.Key)).ToHashSet();
            var named = contentPack.XpRules.Select(r => r.Stat)
                .Concat(contentPack.Classes.Select(c => c.BonusStat))
                .Concat(contentPack.LevelWeights.Keys)
                .ToList();

            foreach (var key in named)
            {
                Assert.Contains(key, known);
            }
        }
    }

    [Fact]
    public void EveryDemandNamedByARuleIsADemandOfThePack()
    {
        foreach (var contentPack in Registry.All)
        {
            var demandKeys = contentPack.RaceDemands.Select(d => d.Key).ToHashSet();
            var named = contentPack.ReadinessParts.Select(p => p.TargetSource)
                .Concat(contentPack.TargetBrackets.SelectMany(t => t.AppliesTo.Append(t.Demand)))
                .Concat([contentPack.ClassSuggestion?.Numerator, contentPack.ClassSuggestion?.Denominator])
                .Where(k => k is not null)
                .ToList();

            foreach (var key in named)
            {
                Assert.Contains(key!, demandKeys);
            }
        }
    }
}
