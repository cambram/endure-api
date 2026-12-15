using Endure.Application.Modules.ContentPacks;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Xp;

internal sealed record EfficiencyEarning
{
    public required long ActivityId { get; init; }
    public required StatKey Stat { get; init; }
    public required int PaceXp { get; init; }
    public required int HeartRateXp { get; init; }
    public required decimal SpeedMps { get; init; }
    public required decimal BaselineSpeedMps { get; init; }
    public required decimal? HeartRate { get; init; }
    public required decimal? BaselineHeartRate { get; init; }
}

internal static class EfficiencyXp
{
    private const int BaselineRuns = 3;

    internal static ILookup<long, EfficiencyEarning> Compute(IReadOnlyList<StravaActivity> activities, ContentPack contentPack, XpConfig xpConfig, IReadOnlyDictionary<long, bool> recoveryOverrides)
    {
        var earnings = new List<EfficiencyEarning>();

        foreach (var xpRule in contentPack.XpRules)
        {
            if (xpRule.Kind != XpRuleKind.Efficiency)
            {
                continue;
            }

            var bands = activities
                .Where(a => xpRule.SportTypes.Contains(a.SportType) && a.MovingTime > 0 && !ActivityClassifier.IsRecovery(a, xpConfig, recoveryOverrides))
                .Where(a => BandOf(xpRule, a) >= 0)
                .OrderBy(a => a.StartDate)
                .ThenBy(a => a.Id)
                .GroupBy(a => BandOf(xpRule, a));

            foreach (var band in bands)
            {
                earnings.AddRange(ComputeBand(xpRule, band.ToList()));
            }
        }

        return earnings.ToLookup(e => e.ActivityId);
    }

    private static List<EfficiencyEarning> ComputeBand(XpRule xpRule, List<StravaActivity> runs)
    {
        var earnings = new List<EfficiencyEarning>();

        if (runs.Count <= BaselineRuns)
        {
            return earnings;
        }

        // ASSUMPTION(M9-3): SPEC section 7 says a baseline never changes after it is set, but baselines are rebuilt from the first 3 qualifying runs found at processing time, so a late-synced earlier activity or a changed recovery override can shift a baseline; awards already written stay (ON CONFLICT DO NOTHING) but a never-awarded run is awarded against the shifted baseline. Review: confirm this is acceptable, or store the baselines.
        var baselineSpeed = Median(runs.Take(BaselineRuns).Select(Speed));
        var runsWithHeartRate = runs.Where(HasHeartRate).ToList();

        for (var i = BaselineRuns; i < runs.Count; i++)
        {
            var run = runs[i];
            var speed = Speed(run);
            var paceXp = Math.Max(0, Round((speed / baselineSpeed - 1m) * xpRule.Rate));
            var heartRateXp = 0;
            decimal? baselineHeartRate = null;
            var earlierHeartRateRuns = runsWithHeartRate.Where(r => r.StartDate < run.StartDate || (r.StartDate == run.StartDate && r.Id < run.Id)).ToList();

            if (HasHeartRate(run) && earlierHeartRateRuns.Count >= BaselineRuns)
            {
                baselineHeartRate = Median(earlierHeartRateRuns.Take(BaselineRuns).Select(r => r.AverageHeartrate!.Value));
            }

            if (baselineHeartRate is not null && speed >= baselineSpeed)
            {
                heartRateXp = Math.Max(0, Round((baselineHeartRate.Value / run.AverageHeartrate!.Value - 1m) * xpRule.Rate));
            }

            if (paceXp + heartRateXp > 0)
            {
                var efficiencyEarning = new EfficiencyEarning
                {
                    ActivityId = run.Id,
                    Stat = new StatKey(xpRule.Stat),
                    PaceXp = paceXp,
                    HeartRateXp = heartRateXp,
                    SpeedMps = speed,
                    BaselineSpeedMps = baselineSpeed,
                    HeartRate = run.AverageHeartrate,
                    BaselineHeartRate = baselineHeartRate
                };

                earnings.Add(efficiencyEarning);
            }
        }

        return earnings;
    }

    private static int BandOf(XpRule xpRule, StravaActivity activity)
    {
        var km = activity.Distance / 1000m;
        var band = -1;

        for (var i = 0; i < xpRule.DistanceBandsKm.Count; i++)
        {
            if (km >= xpRule.DistanceBandsKm[i])
            {
                band = i;
            }
        }

        return band;
    }

    private static decimal Speed(StravaActivity activity)
    {
        return activity.Distance / activity.MovingTime;
    }

    private static bool HasHeartRate(StravaActivity activity)
    {
        return activity.AverageHeartrate is > 0m;
    }

    private static int Round(decimal value)
    {
        return (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }

    private static decimal Median(IEnumerable<decimal> values)
    {
        return values.Order().ElementAt(BaselineRuns / 2);
    }
}
