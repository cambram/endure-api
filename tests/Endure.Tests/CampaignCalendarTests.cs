using Endure.Application.Modules.Campaigns;

namespace Endure.Tests;

public sealed class CampaignCalendarTests
{
    [Fact]
    public void ACampaignOfExactWeeksEndsItsLastWeekOnTheRaceDate()
    {
        var weeks = CampaignCalendar.Weeks(new DateOnly(2026, 1, 5), new DateOnly(2026, 1, 18));

        Assert.Equal(2, weeks.Count);
        Assert.Equal(new CampaignWeek { Number = 1, StartDate = new DateOnly(2026, 1, 5), EndDate = new DateOnly(2026, 1, 11) }, weeks[0]);
        Assert.Equal(new CampaignWeek { Number = 2, StartDate = new DateOnly(2026, 1, 12), EndDate = new DateOnly(2026, 1, 18) }, weeks[1]);

        Assert.Equal(1, CampaignCalendar.WeekOf(weeks, new DateOnly(2026, 1, 11))!.Number);
        Assert.Equal(2, CampaignCalendar.WeekOf(weeks, new DateOnly(2026, 1, 12))!.Number);
        Assert.Null(CampaignCalendar.WeekOf(weeks, new DateOnly(2026, 1, 4)));
        Assert.Null(CampaignCalendar.WeekOf(weeks, new DateOnly(2026, 1, 19)));

        Assert.False(CampaignCalendar.IsComplete(weeks[0], new DateOnly(2026, 1, 11)));
        Assert.True(CampaignCalendar.IsComplete(weeks[0], new DateOnly(2026, 1, 12)));
    }

    [Fact]
    public void ACampaignWithAShortFinalWeekEndsThatWeekOnTheRaceDate()
    {
        var weeks = CampaignCalendar.Weeks(new DateOnly(2026, 1, 5), new DateOnly(2026, 1, 21));

        Assert.Equal(3, weeks.Count);
        Assert.Equal(new CampaignWeek { Number = 3, StartDate = new DateOnly(2026, 1, 19), EndDate = new DateOnly(2026, 1, 21) }, weeks[2]);

        Assert.Equal(3, CampaignCalendar.WeekOf(weeks, new DateOnly(2026, 1, 21))!.Number);
        Assert.Null(CampaignCalendar.WeekOf(weeks, new DateOnly(2026, 1, 22)));

        Assert.False(CampaignCalendar.IsComplete(weeks[2], new DateOnly(2026, 1, 21)));
        Assert.True(CampaignCalendar.IsComplete(weeks[2], new DateOnly(2026, 1, 22)));
    }
}
