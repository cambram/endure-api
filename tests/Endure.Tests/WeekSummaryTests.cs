using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.ContentPacks.Packs;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Infrastructure.Persistence.Configuration.Xp;

namespace Endure.Tests;

public sealed class WeekSummaryTests
{
    [Fact]
    public void ADayWithOnlyYogaIsStillARestDay()
    {
        var week = new CampaignWeek { Number = 1, StartDate = new DateOnly(2026, 1, 5), EndDate = new DateOnly(2026, 1, 11) };
        var activities = new List<(DateOnly Day, StravaActivity Activity)>
        {
            (new DateOnly(2026, 1, 5), new StravaActivity { Name = "Easy run", SportType = "Run", MovingTime = 1800 }),
            (new DateOnly(2026, 1, 6), new StravaActivity { Name = "Evening Yoga", SportType = "Yoga", MovingTime = 3600 }),
            (new DateOnly(2026, 1, 7), new StravaActivity { Name = "Leg day", SportType = "WeightTraining", MovingTime = 2400 }),
            (new DateOnly(2026, 1, 8), new StravaActivity { Name = "Run to the sauna", SportType = "Run", MovingTime = 600 }),
            (new DateOnly(2026, 1, 9), new StravaActivity { Name = "Long run", SportType = "TrailRun", MovingTime = 5400 })
        };
        var activitiesByDay = activities.ToLookup(a => a.Day, a => a.Activity);

        var weekSummary = WeekSummaries.Build(week, activitiesByDay, XpConfigConfiguration.CreateDefault(), TrailRunningPack.Pack, new Dictionary<long, bool>());

        Assert.Equal(3, weekSummary.Sessions);
        Assert.Equal(1800 + 2400 + 5400, weekSummary.TrainingLoadSeconds);
        Assert.Equal([new DateOnly(2026, 1, 6), new DateOnly(2026, 1, 8), new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 11)], weekSummary.RestDays);
        Assert.True(weekSummary.Qualifies);
    }
}
