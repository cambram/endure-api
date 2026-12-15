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

        var score = Readiness.Calculate(activities, weeks, 0, TrailRunningPack.Pack, HundredKmTargets);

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

        var score = Readiness.Calculate(activities, Weeks(), 0, TrailRunningPack.Pack, HundredKmTargets);

        Assert.Equal(0.5m, Part(score, "Climb"));
        Assert.Equal(5m / 45m, Part(score, "Distance"));
    }

    [Fact]
    public void ConsistencyIsZeroInWeekOne()
    {
        var score = Readiness.Calculate([Run(1, 45000m, 2700m)], Weeks(), 0, TrailRunningPack.Pack, HundredKmTargets);

        Assert.Equal(0m, Part(score, "Consistency"));
        Assert.Equal(67, score.Score);
    }

    [Fact]
    public void ConsistencyDividesByCompletedWeeksBeforeFourAndUsesTheLastFour()
    {
        var beforeFour = Readiness.Calculate([], Weeks(true, false), 0, TrailRunningPack.Pack, HundredKmTargets);
        var afterSix = Readiness.Calculate([], Weeks(false, false, true, true, true, false), 0, TrailRunningPack.Pack, HundredKmTargets);

        Assert.Equal(0.5m, Part(beforeFour, "Consistency"));
        Assert.Equal(0.75m, Part(afterSix, "Consistency"));
    }

    [Fact]
    public void TheBuffIsAddedAndTheScoreCapsAtOneHundred()
    {
        var activities = new List<StravaActivity> { Run(1, 50000m, 3000m) };
        var weeks = Weeks(true, true, true, true);

        var withBuff = Readiness.Calculate(activities, weeks, 10, TrailRunningPack.Pack, HundredKmTargets);
        var lowWithBuff = Readiness.Calculate([], Weeks(false), 5, TrailRunningPack.Pack, HundredKmTargets);

        Assert.Equal(100, withBuff.Score);
        Assert.Equal(1m, Part(withBuff, "Distance"));
        Assert.Equal(5, lowWithBuff.Score);
    }

    [Fact]
    public void BiggestWeekFailsLoudly()
    {
        var pack = TrailRunningPack.Pack with
        {
            ReadinessParts = [new ReadinessPart { Key = "Week", Label = "Biggest week", Description = "Biggest week.", Kind = ReadinessPartKind.BiggestWeek, SportTypes = [], TargetMultiplier = 1m }]
        };

        Assert.Throws<NotSupportedException>(CalculateWithBiggestWeek);

        void CalculateWithBiggestWeek()
        {
            Readiness.Calculate([], Weeks(), 0, pack, HundredKmTargets);
        }
    }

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
