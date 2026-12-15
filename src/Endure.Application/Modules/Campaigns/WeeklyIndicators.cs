using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Activities.Entities;

namespace Endure.Application.Modules.Campaigns;

internal static class WeeklyIndicators
{
    internal static IReadOnlyList<WeekIndicatorDto> Build(CampaignWeek week, ILookup<DateOnly, StravaActivity> activitiesByDay, ContentPack contentPack)
    {
        var indicatorDtos = new List<WeekIndicatorDto>();

        foreach (var indicator in contentPack.WeeklyIndicators)
        {
            indicatorDtos.Add(BuildOne(week, activitiesByDay, indicator));
        }

        return indicatorDtos;
    }

    private static WeekIndicatorDto BuildOne(CampaignWeek week, ILookup<DateOnly, StravaActivity> activitiesByDay, WeeklyIndicator indicator)
    {
        // ASSUMPTION(M9-5): an indicator counts every session of its sport types in the week, recovery-tagged runs included, and the band edges are balanced (inclusive). Review: confirm recovery runs count and the edges are inclusive.
        var dayTotals = new List<decimal>();
        var sessions = 0;
        var longestSession = 0m;

        for (var day = week.StartDate; day <= week.EndDate; day = day.AddDays(1))
        {
            var measures = activitiesByDay[day]
                .Where(a => indicator.SportTypes.Contains(a.SportType))
                .Select(a => ActivityClassifier.Measured(a, indicator.Measure))
                .ToList();

            sessions += measures.Count;
            dayTotals.Add(measures.Sum());

            if (measures.Count > 0)
            {
                longestSession = Math.Max(longestSession, measures.Max());
            }
        }

        var weekTotal = dayTotals.Sum();
        var biggest = longestSession;

        if (indicator.Kind == WeeklyIndicatorKind.BackToBackShare)
        {
            biggest = 0m;

            for (var i = 0; i + 1 < dayTotals.Count; i++)
            {
                biggest = Math.Max(biggest, dayTotals[i] + dayTotals[i + 1]);
            }
        }

        decimal? share = null;
        var balanced = false;

        if (sessions >= indicator.MinSessions && weekTotal > 0)
        {
            share = biggest / weekTotal;
            balanced = indicator.BandLow <= share && share <= indicator.BandHigh;
        }

        var indicatorDto = new WeekIndicatorDto
        {
            Kind = indicator.Kind.ToString(),
            Measure = indicator.Measure.ToString(),
            Sessions = sessions,
            MinSessions = indicator.MinSessions,
            Share = share,
            BandLow = indicator.BandLow,
            BandHigh = indicator.BandHigh,
            Balanced = balanced
        };

        return indicatorDto;
    }
}
