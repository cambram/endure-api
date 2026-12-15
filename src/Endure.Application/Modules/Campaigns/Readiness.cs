using Endure.Domain.Modules.Activities.Entities;

namespace Endure.Application.Modules.Campaigns;

internal static class Readiness
{
    private const int ConsistencyWindowWeeks = 4;
    private const int MetresPerKm = 1000;

    private static readonly string[] RunningSportTypes = ["Run", "TrailRun", "VirtualRun"];

    internal static ReadinessScore Calculate(IReadOnlyList<StravaActivity> activities, IReadOnlyList<WeekSummary> completedWeekSummaries, int buff, RaceTargets raceTargets)
    {
        var runs = Runs(activities);

        var longestRunKm = 0m;
        if (runs.Count > 0)
        {
            longestRunKm = runs.Max(a => a.Distance) / MetresPerKm;
        }

        var biggestClimbM = 0m;
        if (runs.Count > 0)
        {
            biggestClimbM = runs
                .GroupBy(a => DateOnly.FromDateTime(a.StartDateLocal))
                .Max(g => g.Sum(a => a.TotalElevationGain));
        }

        var recentWeeks = completedWeekSummaries
            .OrderBy(s => s.Week.Number)
            .TakeLast(ConsistencyWindowWeeks)
            .ToList();

        var consistency = 0m;
        if (recentWeeks.Count > 0)
        {
            consistency = (decimal)recentWeeks.Count(s => s.Qualifies) / recentWeeks.Count;
        }

        var distance = Ratio(longestRunKm, raceTargets.LongRunKm);
        var climb = Ratio(biggestClimbM, raceTargets.ClimbM);

        var parts = (int)Math.Round(100 * (distance + climb + consistency) / 3, MidpointRounding.AwayFromZero);

        var readinessScore = new ReadinessScore
        {
            Distance = distance,
            Climb = climb,
            Consistency = consistency,
            Buff = buff,
            Score = Math.Min(parts + buff, 100)
        };

        return readinessScore;
    }

    internal static IReadOnlyList<StravaActivity> Runs(IReadOnlyList<StravaActivity> activities)
    {
        return activities
            .Where(a => RunningSportTypes.Contains(a.SportType))
            .ToList();
    }

    private static decimal Ratio(decimal value, decimal target)
    {
        if (target <= 0)
        {
            return 1m;
        }

        return Math.Min(value / target, 1m);
    }
}
