using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.ContentPacks;
using Endure.Domain.Modules.Activities.Entities;

namespace Endure.Application.Modules.Campaigns;

internal static class Readiness
{
    private const int ConsistencyWindowWeeks = 4;
    private const int MetresPerKm = 1000;
    private const int SecondsPerMinute = 60;

    internal static ReadinessScore Calculate(IReadOnlyList<StravaActivity> activities, IReadOnlyList<WeekSummary> completedWeekSummaries, IReadOnlyList<CampaignWeek> weeks, int buff, ContentPack contentPack, IReadOnlyList<CampaignTargetDto> targets)
    {
        var parts = new List<BossReadinessPartDto>();

        foreach (var part in contentPack.ReadinessParts)
        {
            parts.Add(ScorePart(part, activities, completedWeekSummaries, weeks, targets));
        }

        var partsScore = (int)Math.Round(100 * parts.Sum(p => p.Value) / parts.Count, MidpointRounding.AwayFromZero);

        var readinessScore = new ReadinessScore
        {
            Parts = parts,
            Buff = buff,
            Score = Math.Min(partsScore + buff, 100)
        };

        return readinessScore;
    }

    private static BossReadinessPartDto ScorePart(ReadinessPart part, IReadOnlyList<StravaActivity> activities, IReadOnlyList<WeekSummary> completedWeekSummaries, IReadOnlyList<CampaignWeek> weeks, IReadOnlyList<CampaignTargetDto> targets)
    {
        if (part.Kind == ReadinessPartKind.Consistency)
        {
            return ScoreConsistency(part, completedWeekSummaries);
        }

        var target = targets.Single(t => t.Key == part.Key);
        var measure = part.Measure ?? throw new InvalidOperationException($"Readiness part {part.Key} has no measure.");

        var matching = activities
            .Where(a => part.SportTypes.Contains(a.SportType))
            .ToList();

        var best = 0m;
        BossBestDto? bestBy = null;

        if (matching.Count > 0 && part.Kind == ReadinessPartKind.LongestSingle)
        {
            var bestActivity = matching.MaxBy(a => MeasureOf(a, measure))!;
            best = MeasureOf(bestActivity, measure);
            bestBy = BestBy(bestActivity, measure);
        }

        if (matching.Count > 0 && part.Kind == ReadinessPartKind.BiggestDay)
        {
            var bestDay = matching
                .GroupBy(a => DateOnly.FromDateTime(a.StartDateLocal))
                .MaxBy(g => g.Sum(a => MeasureOf(a, measure)))!;
            var bestActivity = bestDay.MaxBy(a => MeasureOf(a, measure))!;
            best = bestDay.Sum(a => MeasureOf(a, measure));
            bestBy = BestBy(bestActivity, measure);
        }

        if (part.Kind == ReadinessPartKind.BiggestWeek)
        {
            best = BiggestWeek(matching, weeks, measure);
        }

        var partDto = new BossReadinessPartDto
        {
            Key = part.Key,
            Label = part.Label,
            Description = part.Description,
            Unit = target.Unit,
            Value = Ratio(best, target.Value),
            Best = best,
            Target = target.Value,
            BestBy = bestBy
        };

        return partDto;
    }

    private static decimal BiggestWeek(IReadOnlyList<StravaActivity> matching, IReadOnlyList<CampaignWeek> weeks, Measure measure)
    {
        var best = 0m;

        foreach (var week in weeks)
        {
            var total = matching
                .Where(a => week.StartDate <= DateOnly.FromDateTime(a.StartDateLocal) && DateOnly.FromDateTime(a.StartDateLocal) <= week.EndDate)
                .Sum(a => MeasureOf(a, measure));

            best = Math.Max(best, total);
        }

        return best;
    }

    private static BossReadinessPartDto ScoreConsistency(ReadinessPart part, IReadOnlyList<WeekSummary> completedWeekSummaries)
    {
        var recentWeeks = completedWeekSummaries
            .OrderBy(s => s.Week.Number)
            .TakeLast(ConsistencyWindowWeeks)
            .ToList();

        var qualifying = recentWeeks.Count(s => s.Qualifies);
        var value = 0m;

        if (recentWeeks.Count > 0)
        {
            value = (decimal)qualifying / recentWeeks.Count;
        }

        var partDto = new BossReadinessPartDto
        {
            Key = part.Key,
            Label = part.Label,
            Description = part.Description,
            Unit = "weeks",
            Value = value,
            Best = qualifying,
            Target = recentWeeks.Count,
            BestBy = null
        };

        return partDto;
    }

    private static BossBestDto BestBy(StravaActivity activity, Measure measure)
    {
        var bestBy = new BossBestDto
        {
            Date = DateOnly.FromDateTime(activity.StartDateLocal),
            ActivityId = activity.Id,
            ActivityName = activity.Name,
            ActivityValue = MeasureOf(activity, measure)
        };

        return bestBy;
    }

    private static decimal MeasureOf(StravaActivity activity, Measure measure)
    {
        switch (measure)
        {
            case Measure.DistanceKm:
                return activity.Distance / MetresPerKm;
            case Measure.ElevationM:
                return activity.TotalElevationGain;
            case Measure.MovingMinutes:
                return (decimal)activity.MovingTime / SecondsPerMinute;
            default:
                throw new NotSupportedException($"Measure {measure} is not supported.");
        }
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
