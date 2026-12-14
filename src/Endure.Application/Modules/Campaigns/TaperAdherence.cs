using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Campaigns;

internal static class TaperAdherence
{
    private const int PreTaperWeeks = 4;

    internal static int StartWeek(int totalWeeks, XpConfig xpConfig)
    {
        return totalWeeks - xpConfig.TaperWeeks + 1;
    }

    internal static TaperWeekResult? Judge(WeekSummary weekSummary, IReadOnlyList<WeekSummary> completedWeekSummaries, int totalWeeks, XpConfig xpConfig)
    {
        var taperStart = StartWeek(totalWeeks, xpConfig);

        if (weekSummary.Week.Number < taperStart)
        {
            return null;
        }

        var preTaperLoads = completedWeekSummaries
            .Where(s => s.Week.Number < taperStart && s.Week.Number >= taperStart - PreTaperWeeks)
            .Select(s => s.TrainingLoadSeconds)
            .ToList();

        var preTaperAverage = 0m;
        if (preTaperLoads.Count > 0)
        {
            preTaperAverage = (decimal)preTaperLoads.Average();
        }

        var limit = preTaperAverage * xpConfig.TaperMaxLoadRatio;
        var kept = weekSummary.TrainingLoadSeconds <= limit && weekSummary.RestDays.Count >= xpConfig.TaperMinRestDays;

        var taperWeekResult = new TaperWeekResult
        {
            Week = weekSummary.Week,
            LoadSeconds = weekSummary.TrainingLoadSeconds,
            LimitSeconds = limit,
            RestDays = weekSummary.RestDays.Count,
            Kept = kept
        };

        return taperWeekResult;
    }

    internal static int Buff(IReadOnlyList<WeekSummary> completedWeekSummaries, int totalWeeks, XpConfig xpConfig)
    {
        var keptWeeks = 0;

        foreach (var weekSummary in completedWeekSummaries)
        {
            var result = Judge(weekSummary, completedWeekSummaries, totalWeeks, xpConfig);

            if (result is not null && result.Kept)
            {
                keptWeeks++;
            }
        }

        return keptWeeks * xpConfig.BattleReadyBuff;
    }
}
