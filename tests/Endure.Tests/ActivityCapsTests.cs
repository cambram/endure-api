using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.ContentPacks.Packs;
using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Xp.Entities;
using CapRule = Endure.Application.Modules.ContentPacks.ActivityCap;

namespace Endure.Tests;

public sealed class ActivityCapsTests
{
    private readonly ContentPack _trailRunning = TrailRunningPack.Pack;

    [Fact]
    public void AUtctSizedRaceHasA278MinuteEnduranceCap()
    {
        var campaign = Campaign(56.45m, 2767m, 505m);

        Assert.Equal(278m, ActivityCaps.Resolve(_trailRunning.EndActivityCap!, campaign, _trailRunning));
    }

    [Fact]
    public void ARaceWithA550MinutePredictionHasA284MinuteEnduranceCap()
    {
        var campaign = Campaign(56.45m, 2767m, 550m);
        var estimate = CampaignRules.DerivedValue(_trailRunning.DerivedMeasures.Single(), campaign.RaceDemands);

        Assert.Equal(516m, Math.Round(estimate));
        Assert.Equal(284m, ActivityCaps.Resolve(_trailRunning.EndActivityCap!, campaign, _trailRunning));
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

    [Fact]
    public void ARunAboveTheCapReportsItsUncappedXp()
    {
        var campaign = Campaign(56.45m, 2767m);
        var earning = EndEarning(600m);
        var cappedXp = (int)Math.Round(ActivityCaps.CappedBaseXp(earning, campaign, _trailRunning, false), MidpointRounding.AwayFromZero);

        var uncappedXp = ActivityCaps.UncappedXp(cappedXp, earning, campaign, _trailRunning, false);

        Assert.InRange(uncappedXp!.Value, (int)earning.BaseXp - 1, (int)earning.BaseXp + 1);
    }

    [Fact]
    public void ARunUnderTheCapIsNotMarkedCapped()
    {
        var campaign = Campaign(56.45m, 2767m);
        var earning = EndEarning(120m);

        Assert.Null(ActivityCaps.UncappedXp((int)earning.BaseXp, earning, campaign, _trailRunning, false));
    }

    [Fact]
    public void ARaceDayRunIsNeverMarkedCapped()
    {
        var campaign = Campaign(56.45m, 2767m);
        var earning = EndEarning(600m);

        Assert.Null(ActivityCaps.UncappedXp((int)earning.BaseXp, earning, campaign, _trailRunning, true));
    }

    private StatEarning EndEarning(decimal minutes)
    {
        var earning = new StatEarning { Stat = StatKey.End, Quantity = minutes, Rate = _trailRunning.EndXpPerMinute, Cap = _trailRunning.EndActivityCap };

        return earning;
    }

    private static Campaign Campaign(decimal distanceKm, decimal elevationGainM, decimal? predictedMinutes = null)
    {
        var campaign = new Campaign
        {
            RaceDemands = new Dictionary<string, decimal> { ["DistanceKm"] = distanceKm, ["ElevationGainM"] = elevationGainM, ["PredictedRaceTimeMin"] = predictedMinutes ?? Math.Round(6m * (distanceKm + elevationGainM / 100m)) }
        };

        return campaign;
    }
}
