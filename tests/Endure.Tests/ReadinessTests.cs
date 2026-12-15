using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.ContentPacks.Packs;
using Endure.Domain.Modules.Activities.Entities;

namespace Endure.Tests;

public sealed class ReadinessTests
{
    private static readonly IReadOnlyList<CampaignTargetDto> HundredKmTargets =
    [
        new CampaignTargetDto { Key = "Distance", Label = "Longest run", Unit = "km", Value = 45m },
        new CampaignTargetDto { Key = "Climb", Label = "Biggest climb day", Unit = "m", Value = 2700m }
    ];

    [Fact]
    public void HalfTheTargetsAndHalfTheWeeksGiveFifty()
    {
        var activities = new List<StravaActivity>
        {
            Run(1, 22500m, 1350m),
            Run(2, 5000m, 350m)
        };
        var weeks = Weeks(true, false, true, false);

        var score = Readiness.Calculate(activities, weeks, [], 0, TrailRunningPack.Pack, HundredKmTargets);

        Assert.Equal(0.5m, Part(score, "Distance"));
        Assert.Equal(0.5m, Part(score, "Climb"));
        Assert.Equal(0.5m, Part(score, "Consistency"));
        Assert.Equal(50, score.Score);
    }

    [Fact]
    public void ClimbSumsRunsOnTheSameDayAndIgnoresOtherSports()
    {
        var activities = new List<StravaActivity>
        {
            Run(1, 5000m, 600m),
            Run(1, 5000m, 750m),
            Ride(1, 90000m, 3000m)
        };

        var score = Readiness.Calculate(activities, Weeks(), [], 0, TrailRunningPack.Pack, HundredKmTargets);

        Assert.Equal(0.5m, Part(score, "Climb"));
        Assert.Equal(5m / 45m, Part(score, "Distance"));
    }

    [Fact]
    public void ConsistencyIsZeroInWeekOne()
    {
        var score = Readiness.Calculate([Run(1, 45000m, 2700m)], Weeks(), [], 0, TrailRunningPack.Pack, HundredKmTargets);

        Assert.Equal(0m, Part(score, "Consistency"));
        Assert.Equal(67, score.Score);
    }

    [Fact]
    public void ConsistencyDividesByCompletedWeeksBeforeFourAndUsesTheLastFour()
    {
        var beforeFour = Readiness.Calculate([], Weeks(true, false), [], 0, TrailRunningPack.Pack, HundredKmTargets);
        var afterSix = Readiness.Calculate([], Weeks(false, false, true, true, true, false), [], 0, TrailRunningPack.Pack, HundredKmTargets);

        Assert.Equal(0.5m, Part(beforeFour, "Consistency"));
        Assert.Equal(0.75m, Part(afterSix, "Consistency"));
    }

    [Fact]
    public void TheBuffIsAddedAndTheScoreCapsAtOneHundred()
    {
        var activities = new List<StravaActivity> { Run(1, 50000m, 3000m) };
        var weeks = Weeks(true, true, true, true);

        var withBuff = Readiness.Calculate(activities, weeks, [], 10, TrailRunningPack.Pack, HundredKmTargets);
        var lowWithBuff = Readiness.Calculate([], Weeks(false), [], 5, TrailRunningPack.Pack, HundredKmTargets);

        Assert.Equal(100, withBuff.Score);
        Assert.Equal(1m, Part(withBuff, "Distance"));
        Assert.Equal(5, lowWithBuff.Score);
    }

    [Fact]
    public void ABiggestWeekSpreadOverFourRunsBeatsOneLongRunInAnotherWeek()
    {
        var pack = TrailRunningPack.Pack with { ReadinessParts = [BiggestWeekPart] };
        var weeks = new List<CampaignWeek>
        {
            new() { Number = 1, StartDate = new DateOnly(2026, 3, 2), EndDate = new DateOnly(2026, 3, 8) },
            new() { Number = 2, StartDate = new DateOnly(2026, 3, 9), EndDate = new DateOnly(2026, 3, 15) }
        };
        var spread = new List<StravaActivity> { Run(2, 10000m, 0m), Run(4, 10000m, 0m), Run(6, 10000m, 0m), Run(8, 10000m, 0m), Run(10, 25000m, 0m), Ride(11, 90000m, 0m) };
        var oneLong = new List<StravaActivity> { Run(2, 25000m, 0m), Run(10, 25000m, 0m) };

        var spreadScore = Readiness.Calculate(spread, [], weeks, 0, pack, WeekTargets);
        var longScore = Readiness.Calculate(oneLong, [], weeks, 0, pack, WeekTargets);

        Assert.Equal(40m, spreadScore.Parts.Single().Best);
        Assert.Equal(0.8m, Part(spreadScore, "Week"));
        Assert.Equal(25m, longScore.Parts.Single().Best);
        Assert.Equal(0.5m, Part(longScore, "Week"));
    }

    [Fact]
    public void TheReadinessScoreIsTheSameWithAndWithoutAWeeklyIndicator()
    {
        var withIndicator = TrailRunningPack.Pack with { WeeklyIndicators = [WeeklyIndicatorTests.LongRunShare] };
        var activities = new List<StravaActivity> { Run(1, 22500m, 1350m), Run(3, 5000m, 350m), Run(5, 5000m, 100m) };

        var without = Readiness.Calculate(activities, Weeks(true), Weeks(true).Select(s => s.Week).ToList(), 0, TrailRunningPack.Pack, HundredKmTargets);
        var with = Readiness.Calculate(activities, Weeks(true), Weeks(true).Select(s => s.Week).ToList(), 0, withIndicator, HundredKmTargets);

        Assert.Equal(without.Score, with.Score);
        Assert.Equal(without.Parts.Select(p => p.Value), with.Parts.Select(p => p.Value));
    }

    private static readonly ReadinessPart BiggestWeekPart = new()
    {
        Key = "Week",
        Label = "Biggest week",
        Description = "Biggest week.",
        Kind = ReadinessPartKind.BiggestWeek,
        SportTypes = ["Run", "TrailRun"],
        Measure = Measure.DistanceKm,
        TargetSource = "DistanceKm",
        TargetMultiplier = 2.5m
    };

    private static readonly IReadOnlyList<CampaignTargetDto> WeekTargets =
    [
        new CampaignTargetDto { Key = "Week", Label = "Biggest week", Unit = "km", Value = 50m }
    ];

    private static decimal Part(ReadinessScore score, string key)
    {
        return score.Parts.Single(p => p.Key == key).Value;
    }

    private static StravaActivity Run(int day, decimal distanceM, decimal climbM)
    {
        return Activity("Run", day, distanceM, climbM);
    }

    private static StravaActivity Ride(int day, decimal distanceM, decimal climbM)
    {
        return Activity("Ride", day, distanceM, climbM);
    }

    private static StravaActivity Activity(string sportType, int day, decimal distanceM, decimal climbM)
    {
        var activity = new StravaActivity
        {
            SportType = sportType,
            Distance = distanceM,
            TotalElevationGain = climbM,
            StartDateLocal = new DateTime(2026, 3, day, 8, 0, 0)
        };

        return activity;
    }

    private static List<WeekSummary> Weeks(params bool[] qualifies)
    {
        var summaries = new List<WeekSummary>();
        var start = new DateOnly(2026, 1, 5);

        for (var i = 0; i < qualifies.Length; i++)
        {
            var week = new CampaignWeek { Number = i + 1, StartDate = start.AddDays(7 * i), EndDate = start.AddDays(7 * i + 6) };
            var summary = new WeekSummary
            {
                Week = week,
                Sessions = 0,
                TrainingLoadSeconds = 0,
                RestDays = [],
                Qualifies = qualifies[i]
            };
            summaries.Add(summary);
        }

        return summaries;
    }
}
