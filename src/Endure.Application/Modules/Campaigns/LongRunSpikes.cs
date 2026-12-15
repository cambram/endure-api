using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Activities.Entities;

namespace Endure.Application.Modules.Campaigns;

internal static class LongRunSpikes
{
    internal static LongRunSpike? Find(DateOnly day, DateOnly raceDate, ILookup<DateOnly, StravaActivity> lookbackByDay, ContentPack contentPack, decimal corruptionPerRatio)
    {
        if (day == raceDate)
        {
            return null;
        }

        foreach (var rule in contentPack.CorruptionRules)
        {
            var spike = FindForRule(day, lookbackByDay, rule, corruptionPerRatio);

            if (spike is not null)
            {
                return spike;
            }
        }

        return null;
    }

    private static LongRunSpike? FindForRule(DateOnly day, ILookup<DateOnly, StravaActivity> lookbackByDay, CorruptionRule rule, decimal corruptionPerRatio)
    {
        var todays = Measures(lookbackByDay[day], rule);

        if (todays.Count == 0)
        {
            return null;
        }

        var previousLongest = 0m;

        for (var offset = 1; offset <= rule.LookbackDays; offset++)
        {
            var earlier = Measures(lookbackByDay[day.AddDays(-offset)], rule);

            if (earlier.Count > 0)
            {
                previousLongest = Math.Max(previousLongest, earlier.Max());
            }
        }

        if (previousLongest <= 0)
        {
            return null;
        }

        // ASSUMPTION(M9-4): a day adds one spike, from its longest run against the longest run of the 30 previous days; recovery runs count like any run; today's runs are walked too, so a run synced this morning raises today's displayed meter at once (XP unaffected, the processor reads StartMeter). Review: confirm one spike per day, whether recovery-tagged runs should be left out, and whether to walk today or skip it.
        var ratio = todays.Max() / previousLongest;
        var gained = (int)Math.Round((ratio - (1m + rule.MaxGrowth)) * corruptionPerRatio, MidpointRounding.AwayFromZero);

        if (gained <= 0)
        {
            return null;
        }

        var longRunSpike = new LongRunSpike
        {
            Measure = rule.Measure,
            Ratio = ratio,
            CorruptionGained = gained
        };

        return longRunSpike;
    }

    private static List<decimal> Measures(IEnumerable<StravaActivity> activities, CorruptionRule rule)
    {
        return activities
            .Where(a => rule.SportTypes.Contains(a.SportType))
            .Select(a => ActivityClassifier.Measured(a, rule.Measure))
            .ToList();
    }
}
