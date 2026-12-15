using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.ContentPacks.Packs;
using Endure.Domain.Modules.Activities.Entities;

namespace Endure.Tests;

public sealed class WeeklyIndicatorTests
{
    internal static readonly WeeklyIndicator LongRunShare = new()
    {
        Kind = WeeklyIndicatorKind.LongSessionShare,
        SportTypes = ["Run", "TrailRun"],
        Measure = Measure.DistanceKm,
        MinSessions = 3,
        BandLow = 0.30m,
        BandHigh = 0.50m
    };

    private static readonly WeeklyIndicator BackToBack = LongRunShare with { Kind = WeeklyIndicatorKind.BackToBackShare, MinSessions = 2, BandLow = 0.60m, BandHigh = 0.95m };

    private static readonly CampaignWeek Week = new() { Number = 1, StartDate = new DateOnly(2026, 3, 2), EndDate = new DateOnly(2026, 3, 8) };

    [Fact]
    public void AFortyPercentWeekIsBalanced()
    {
        var indicator = Build(LongRunShare, Run(2, 20), Run(4, 15), Run(6, 15));

        Assert.Equal(0.4m, indicator.Share);
        Assert.True(indicator.Balanced);
    }

    [Fact]
    public void AFiftyFivePercentWeekIsNotBalanced()
    {
        var indicator = Build(LongRunShare, Run(2, 22), Run(4, 9), Run(6, 9));

        Assert.Equal(0.55m, indicator.Share);
        Assert.False(indicator.Balanced);
    }

    [Fact]
    public void ATwoRunWeekHasNoShare()
    {
        var indicator = Build(LongRunShare, Run(2, 30), Run(4, 10));

        Assert.Null(indicator.Share);
        Assert.False(indicator.Balanced);
        Assert.Equal(2, indicator.Sessions);
    }

    [Fact]
    public void OtherSportsAreLeftOut()
    {
        var ride = new StravaActivity { SportType = "Ride", Distance = 90000m, StartDateLocal = new DateTime(2026, 3, 3, 8, 0, 0) };

        var indicator = Build(LongRunShare, Run(2, 20), Run(4, 15), Run(6, 15), ride);

        Assert.Equal(0.4m, indicator.Share);
    }

    [Fact]
    public void BackToBackAddsTwoConsecutiveDays()
    {
        var indicator = Build(BackToBack, Run(2, 10), Run(3, 30), Run(4, 30), Run(7, 30));

        Assert.Equal(0.6m, indicator.Share);
        Assert.True(indicator.Balanced);
    }

    [Fact]
    public void BackToBackDoesNotAddTwoDaysApart()
    {
        var indicator = Build(BackToBack, Run(2, 40), Run(4, 40), Run(6, 20));

        Assert.Equal(0.4m, indicator.Share);
        Assert.False(indicator.Balanced);
    }

    [Fact]
    public void ThePackWithoutIndicatorsReturnsNone()
    {
        var indicators = WeeklyIndicators.Build(Week, Array.Empty<StravaActivity>().ToLookup(a => DateOnly.FromDateTime(a.StartDateLocal)), TrailRunningPack.Pack with { WeeklyIndicators = [] });

        Assert.Empty(indicators);
    }

    private static Endure.Application.Modules.Campaigns.Dtos.WeekIndicatorDto Build(WeeklyIndicator indicator, params StravaActivity[] activities)
    {
        var byDay = activities.ToLookup(a => DateOnly.FromDateTime(a.StartDateLocal));
        var pack = TrailRunningPack.Pack with { WeeklyIndicators = [indicator] };

        return WeeklyIndicators.Build(Week, byDay, pack).Single();
    }

    private static StravaActivity Run(int day, decimal km)
    {
        return new StravaActivity { SportType = "Run", Distance = km * 1000m, StartDateLocal = new DateTime(2026, 3, day, 8, 0, 0) };
    }
}
