using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.ContentPacks.Packs;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Infrastructure.Persistence.Configuration.Xp;

namespace Endure.Tests;

public sealed class LongRunSpikeTests
{
    private static readonly DateOnly Start = new(2026, 1, 5);
    private static readonly DateOnly End = new(2026, 3, 1);
    private static readonly DateOnly Today = new(2026, 6, 1);

    [Fact]
    public void A145PercentRunAdds30()
    {
        var days = Walk(Measure.DistanceKm, Run(Start, 20m, 120), Run(Start.AddDays(10), 29m, 150));

        var spike = days.Single(d => d.Date == Start.AddDays(10)).LongRunSpike!;

        Assert.Equal(30, spike.CorruptionGained);
        Assert.Equal(1.45m, spike.Ratio);
        Assert.Equal(Measure.DistanceKm, spike.Measure);
        Assert.Equal(30, days.Single(d => d.Date == Start.AddDays(10)).EndMeter);
    }

    [Fact]
    public void A110PercentRunAddsNothing()
    {
        var days = Walk(Measure.DistanceKm, Run(Start, 20m, 120), Run(Start.AddDays(10), 22m, 130));

        Assert.All(days, d => Assert.Null(d.LongRunSpike));
        Assert.Equal(0, days[^1].EndMeter);
    }

    [Fact]
    public void TheFirstLongRunWithNoHistoryAddsNothing()
    {
        var days = Walk(Measure.DistanceKm, Run(Start.AddDays(10), 40m, 300));

        Assert.All(days, d => Assert.Null(d.LongRunSpike));
    }

    [Fact]
    public void RaceDayAddsNothing()
    {
        var days = Walk(Measure.DistanceKm, Run(Start, 20m, 120), Run(End, 50m, 400));

        Assert.Null(days.Single(d => d.Date == End).LongRunSpike);
    }

    [Fact]
    public void OnMovingMinutesTheSameDistanceWith157PercentOfTheTimeAdds42()
    {
        var days = Walk(Measure.MovingMinutes, Run(Start, 20m, 100), Run(Start.AddDays(10), 20m, 157));

        var spike = days.Single(d => d.Date == Start.AddDays(10)).LongRunSpike!;

        Assert.Equal(42, spike.CorruptionGained);
        Assert.Equal(Measure.MovingMinutes, spike.Measure);
    }

    [Fact]
    public void TheTrailRunningPackAdds42ForARunThatIs157PercentLongerInTime()
    {
        var days = WalkPack(TrailRunningPack.Pack, [], Run(Start, 20m, 100), Run(Start.AddDays(10), 20m, 157));

        var spike = days.Single(d => d.Date == Start.AddDays(10)).LongRunSpike!;

        Assert.Equal(42, spike.CorruptionGained);
        Assert.Equal(Measure.MovingMinutes, spike.Measure);
    }

    [Fact]
    public void ALeadInRunCountsAsHistory()
    {
        var leadIn = Run(Start.AddDays(-10), 20m, 120);
        var inCampaign = Run(Start.AddDays(5), 29m, 150);

        var days = Walk(Measure.DistanceKm, [leadIn], inCampaign);

        Assert.Equal(30, days.Single(d => d.Date == Start.AddDays(5)).LongRunSpike!.CorruptionGained);
    }

    [Fact]
    public void AnOlderRunThanThirtyDaysIsNotHistory()
    {
        var days = Walk(Measure.DistanceKm, Run(Start, 20m, 120), Run(Start.AddDays(31), 29m, 150));

        Assert.Null(days.Single(d => d.Date == Start.AddDays(31)).LongRunSpike);
    }

    [Fact]
    public void ARunExactlyThirtyDaysEarlierIsHistory()
    {
        var days = Walk(Measure.DistanceKm, Run(Start, 20m, 120), Run(Start.AddDays(30), 29m, 150));

        Assert.Equal(30, days.Single(d => d.Date == Start.AddDays(30)).LongRunSpike!.CorruptionGained);
    }

    [Fact]
    public void ExactlyA115PercentRunAddsNothing()
    {
        var days = Walk(Measure.DistanceKm, Run(Start, 20m, 120), Run(Start.AddDays(10), 23m, 130));

        Assert.All(days, d => Assert.Null(d.LongRunSpike));
    }

    [Fact]
    public void TheMeterCapsAtTheThreshold()
    {
        var days = Walk(Measure.DistanceKm, Run(Start, 20m, 120), Run(Start.AddDays(10), 60m, 400));

        Assert.Equal(XpConfigConfiguration.CreateDefault().CorruptedThreshold, days.Single(d => d.Date == Start.AddDays(10)).EndMeter);
    }

    private static List<CorruptionDay> Walk(Measure measure, params (DateOnly Day, StravaActivity Activity)[] runs)
    {
        return Walk(measure, [], runs);
    }

    private static List<CorruptionDay> Walk(Measure measure, (DateOnly Day, StravaActivity Activity)[] leadIn, params (DateOnly Day, StravaActivity Activity)[] runs)
    {
        var rule = new CorruptionRule
        {
            Kind = CorruptionRuleKind.LongRunSpike,
            SportTypes = ["Run", "TrailRun"],
            Measure = measure,
            MaxGrowth = 0.15m,
            LookbackDays = 30
        };
        var pack = TrailRunningPack.Pack with { CorruptionRules = [rule] };

        return WalkPack(pack, leadIn, runs);
    }

    private static List<CorruptionDay> WalkPack(ContentPack pack, (DateOnly Day, StravaActivity Activity)[] leadIn, params (DateOnly Day, StravaActivity Activity)[] runs)
    {
        var weeks = CampaignCalendar.Weeks(Start, End);
        var activitiesByDay = runs.ToLookup(r => r.Day, r => r.Activity);
        var lookbackByDay = leadIn.Concat(runs).ToLookup(r => r.Day, r => r.Activity);

        var walk = CorruptionMeter.Walk(weeks, Start, End, Today, End, lookbackByDay, activitiesByDay, new HashSet<DateOnly>(), XpConfigConfiguration.CreateDefault(), pack, new Dictionary<long, bool>());

        return walk.Days.ToList();
    }

    private static (DateOnly Day, StravaActivity Activity) Run(DateOnly day, decimal km, int minutes)
    {
        var activity = new StravaActivity { Name = "Long", SportType = "Run", Distance = km * 1000m, MovingTime = minutes * 60 };

        return (day, activity);
    }
}
