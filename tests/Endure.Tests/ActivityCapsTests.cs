using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.ContentPacks.Packs;
using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Campaigns.Entities;
using CapRule = Endure.Application.Modules.ContentPacks.ActivityCap;

namespace Endure.Tests;

public sealed class ActivityCapsTests
{
    private readonly ContentPack _trailRunning = TrailRunningPack.Pack;

    [Fact]
    public void AUtctSizedRaceHasA278MinuteEnduranceCap()
    {
        var campaign = Campaign(56.45m, 2767m);

        Assert.Equal(278m, ActivityCaps.Resolve(_trailRunning.EndActivityCap!, campaign, _trailRunning));
    }

    [Fact]
    public void AFiveKilometreTrailRaceHasThe90MinuteFloor()
    {
        var campaign = Campaign(5m, 200m);

        Assert.Equal(90m, ActivityCaps.Resolve(_trailRunning.EndActivityCap!, campaign, _trailRunning));
    }

    [Fact]
    public void AVeryLongRaceHasTheCeiling()
    {
        var campaign = Campaign(200m, 10000m);

        Assert.Equal(360m, ActivityCaps.Resolve(_trailRunning.EndActivityCap!, campaign, _trailRunning));
    }

    [Fact]
    public void TheVerticalCapIsTheClimbTarget()
    {
        var campaign = Campaign(50m, 3000m);
        var verticalCap = _trailRunning.XpRules.Single().ActivityCap!;

        Assert.Equal(1800m, ActivityCaps.Resolve(verticalCap, campaign, _trailRunning));
    }

    [Fact]
    public void AFlatRaceStillGetsAPositiveVerticalCap()
    {
        var campaign = Campaign(10m, 0m);
        var verticalCap = _trailRunning.XpRules.Single().ActivityCap!;

        Assert.Equal(1m, ActivityCaps.Resolve(verticalCap, campaign, _trailRunning));
    }

    [Fact]
    public void ACapThatResolvesToZeroThrowsInsteadOfTurningOff()
    {
        Assert.Throws<InvalidOperationException>(ResolveAZeroCap);
    }

    private void ResolveAZeroCap()
    {
        var zeroCap = new CapRule { Source = "ElevationGainM", TailShare = 0.25m };

        ActivityCaps.Resolve(zeroCap, Campaign(10m, 0m), _trailRunning);
    }

    [Fact]
    public void EveryPackCapResolvesAboveZeroForTheSmallestRace()
    {
        var campaign = Campaign(0.01m, 0m);
        var caps = _trailRunning.XpRules.Select(r => r.ActivityCap).Append(_trailRunning.EndActivityCap).Append(CoreStats.StrActivityCap);

        foreach (var cap in caps)
        {
            Assert.NotNull(cap);
            Assert.True(ActivityCaps.Resolve(cap, campaign, _trailRunning) > 0);
        }
    }

    private static Campaign Campaign(decimal distanceKm, decimal elevationGainM)
    {
        var campaign = new Campaign
        {
            RaceDemands = new Dictionary<string, decimal> { ["DistanceKm"] = distanceKm, ["ElevationGainM"] = elevationGainM }
        };

        return campaign;
    }
}
