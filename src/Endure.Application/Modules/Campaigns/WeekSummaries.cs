using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Campaigns;

internal static class WeekSummaries
{
    internal static WeekSummary Build(CampaignWeek week, ILookup<DateOnly, StravaActivity> activitiesByDay, XpConfig xpConfig, ContentPack contentPack, IReadOnlyDictionary<long, bool> recoveryOverrides)
    {
        var sessions = 0;
        var trainingLoadSeconds = 0;
        var restDays = new List<DateOnly>();

        for (var day = week.StartDate; day <= week.EndDate; day = day.AddDays(1))
        {
            var sessionsToday = SessionsOn(activitiesByDay[day], xpConfig, contentPack, recoveryOverrides);

            if (sessionsToday.Count == 0)
            {
                restDays.Add(day);
            }

            sessions += sessionsToday.Count;
            trainingLoadSeconds += sessionsToday.Sum(a => a.MovingTime);
        }

        var weekSummary = new WeekSummary
        {
            Week = week,
            Sessions = sessions,
            TrainingLoadSeconds = trainingLoadSeconds,
            RestDays = restDays,
            Qualifies = sessions >= xpConfig.SessionsPerQualifyingWeek
        };

        return weekSummary;
    }

    internal static IReadOnlyList<StravaActivity> SessionsOn(IEnumerable<StravaActivity> activities, XpConfig xpConfig, ContentPack contentPack, IReadOnlyDictionary<long, bool> recoveryOverrides)
    {
        return activities
            .Where(a => ActivityClassifier.Classify(a, xpConfig, contentPack, recoveryOverrides).IsSession)
            .ToList();
    }

    internal static int Streak(IReadOnlyList<WeekSummary> weekSummaries)
    {
        return weekSummaries.Reverse().TakeWhile(s => s.Qualifies).Count();
    }
}
