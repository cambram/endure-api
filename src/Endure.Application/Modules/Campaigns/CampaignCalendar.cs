namespace Endure.Application.Modules.Campaigns;

internal static class CampaignCalendar
{
    internal static IReadOnlyList<CampaignWeek> Weeks(DateOnly startDate, DateOnly endDate)
    {
        var weeks = new List<CampaignWeek>();
        var weekStart = startDate;

        while (weekStart <= endDate)
        {
            var weekEnd = weekStart.AddDays(6);
            if (weekEnd > endDate)
            {
                weekEnd = endDate;
            }

            var week = new CampaignWeek
            {
                Number = weeks.Count + 1,
                StartDate = weekStart,
                EndDate = weekEnd
            };
            weeks.Add(week);

            weekStart = weekStart.AddDays(7);
        }

        return weeks;
    }

    internal static CampaignWeek? WeekOf(IReadOnlyList<CampaignWeek> weeks, DateOnly day)
    {
        return weeks.FirstOrDefault(w => w.StartDate <= day && day <= w.EndDate);
    }

    internal static bool IsComplete(CampaignWeek week, DateOnly today)
    {
        return week.EndDate < today;
    }
}
