using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Campaigns;

internal static class CorruptionMeter
{
    private const int RecentWeeks = 4;

    internal static CorruptionWalk Walk(
        IReadOnlyList<CampaignWeek> weeks,
        DateOnly startDate,
        DateOnly lastDay,
        DateOnly today,
        DateOnly firstRaceDay,
        ILookup<DateOnly, StravaActivity> lookbackByDay,
        ILookup<DateOnly, StravaActivity> activitiesByDay,
        IReadOnlySet<DateOnly> loggedRecoveryDays,
        XpConfig xpConfig,
        ContentPack contentPack,
        IReadOnlyDictionary<long, bool> recoveryOverrides)
    {
        var meter = 0;
        var days = new List<CorruptionDay>();
        var corruptionWeeks = new List<CorruptionWeek>();

        for (var day = startDate; day <= lastDay; day = day.AddDays(1))
        {
            var week = CampaignCalendar.WeekOf(weeks, day)!;
            var activitiesToday = activitiesByDay[day].ToList();
            var isRestDay = WeekSummaries.SessionsOn(activitiesToday, xpConfig, contentPack, recoveryOverrides).Count == 0;
            var isRecoveryDay = loggedRecoveryDays.Contains(day)
                || activitiesToday.Any(a => ActivityClassifier.Classify(a, xpConfig, contentPack, recoveryOverrides).IsRecovery);
            var startMeter = meter;

            if (day < today)
            {
                if (isRestDay)
                {
                    meter -= xpConfig.CorruptionRemovedPerRestDay;
                }

                if (isRecoveryDay)
                {
                    meter -= xpConfig.CorruptionRemovedPerRecovery;
                }

                meter = Math.Max(0, meter);
            }

            var longRunSpike = LongRunSpikes.Find(day, firstRaceDay, lookbackByDay, contentPack, xpConfig.CorruptionPerRatio);

            if (longRunSpike is not null)
            {
                meter = Math.Min(xpConfig.CorruptedThreshold, meter + longRunSpike.CorruptionGained);
            }

            if (day == week.EndDate && CampaignCalendar.IsComplete(week, today))
            {
                var summary = WeekSummaries.Build(week, activitiesByDay, xpConfig, contentPack, recoveryOverrides);
                var corruptionWeek = BuildWeek(summary, corruptionWeeks, weeks.Count, xpConfig);
                corruptionWeeks.Add(corruptionWeek);
                meter = Math.Min(xpConfig.CorruptedThreshold, meter + corruptionWeek.CorruptionGained);
            }

            var corruptionDay = new CorruptionDay
            {
                Date = day,
                StartMeter = startMeter,
                EndMeter = meter,
                IsRestDay = isRestDay,
                IsRecoveryDay = isRecoveryDay,
                LongRunSpike = longRunSpike
            };
            days.Add(corruptionDay);
        }

        var corruptionWalk = new CorruptionWalk
        {
            Days = days,
            Weeks = corruptionWeeks
        };

        return corruptionWalk;
    }

    private static CorruptionWeek BuildWeek(WeekSummary summary, IReadOnlyList<CorruptionWeek> previousWeeks, int weekCount, XpConfig xpConfig)
    {
        decimal? loadRatio = null;
        var gained = 0;

        var recent = previousWeeks.TakeLast(RecentWeeks).ToList();

        if (recent.Count > 0)
        {
            var average = recent.Average(w => (decimal)w.Summary.TrainingLoadSeconds);

            if (average > 0)
            {
                loadRatio = summary.TrainingLoadSeconds / average;
            }

            var inTaper = summary.Week.Number > weekCount - xpConfig.TaperWeeks;
            var averageIsEnough = average >= xpConfig.CorruptionMinAverageMinutes * 60m;

            if (loadRatio is not null && averageIsEnough && !inTaper)
            {
                var raw = Math.Round((loadRatio.Value - xpConfig.CorruptionFreeLoadRatio) * xpConfig.CorruptionPerRatio, MidpointRounding.AwayFromZero);
                gained = Math.Max(0, (int)raw);
            }
        }

        var corruptionWeek = new CorruptionWeek
        {
            Summary = summary,
            LoadRatio = loadRatio,
            CorruptionGained = gained
        };

        return corruptionWeek;
    }
}
