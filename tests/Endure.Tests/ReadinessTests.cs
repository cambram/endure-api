using Endure.Application.Modules.Campaigns;
using Endure.Domain.Modules.Activities.Entities;

namespace Endure.Tests;

public sealed class ReadinessTests
{
    private static readonly RaceTargets HundredKmTargets = new() { LongRunKm = 45m, ClimbM = 2700 };

    [Fact]
    public void HalfTheTargetsAndHalfTheWeeksGiveFifty()
    {
        var activities = new List<StravaActivity>
        {
            Run(1, 22500m, 1350m),
            Run(2, 5000m, 350m)
        };
        var weeks = Weeks(true, false, true, false);

        var score = Readiness.Calculate(activities, weeks, 0, HundredKmTargets);

        Assert.Equal(0.5m, score.Distance);
        Assert.Equal(0.5m, score.Climb);
        Assert.Equal(0.5m, score.Consistency);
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

        var score = Readiness.Calculate(activities, Weeks(), 0, HundredKmTargets);

        Assert.Equal(0.5m, score.Climb);
        Assert.Equal(5m / 45m, score.Distance);
    }

    [Fact]
    public void ConsistencyIsZeroInWeekOne()
    {
        var score = Readiness.Calculate([Run(1, 45000m, 2700m)], Weeks(), 0, HundredKmTargets);

        Assert.Equal(0m, score.Consistency);
        Assert.Equal(67, score.Score);
    }

    [Fact]
    public void ConsistencyDividesByCompletedWeeksBeforeFourAndUsesTheLastFour()
    {
        var beforeFour = Readiness.Calculate([], Weeks(true, false), 0, HundredKmTargets);
        var afterSix = Readiness.Calculate([], Weeks(false, false, true, true, true, false), 0, HundredKmTargets);

        Assert.Equal(0.5m, beforeFour.Consistency);
        Assert.Equal(0.75m, afterSix.Consistency);
    }

    [Fact]
    public void TheBuffIsAddedAndTheScoreCapsAtOneHundred()
    {
        var activities = new List<StravaActivity> { Run(1, 50000m, 3000m) };
        var weeks = Weeks(true, true, true, true);

        var withBuff = Readiness.Calculate(activities, weeks, 10, HundredKmTargets);
        var lowWithBuff = Readiness.Calculate([], Weeks(false), 5, HundredKmTargets);

        Assert.Equal(100, withBuff.Score);
        Assert.Equal(1m, withBuff.Distance);
        Assert.Equal(5, lowWithBuff.Score);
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
