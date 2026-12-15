using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.ContentPacks.Packs;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Infrastructure.Persistence.Configuration.Xp;

namespace Endure.Tests;

public sealed class CorruptionMeterTests
{
    private const int SteadyWeekSeconds = 36000;
    private static readonly DateOnly Start = new(2026, 1, 5);
    private static readonly DateOnly End = new(2026, 3, 1);
    private static readonly DateOnly Today = new(2026, 6, 1);

    [Theory]
    [InlineData(39600, 0)]
    [InlineData(46800, 20)]
    [InlineData(54000, 40)]
    [InlineData(72000, 90)]
    public void LoadRatioGainsCorruptionAsInTheSpecTable(int fifthWeekSeconds, int expectedGain)
    {
        var walk = Walk(SteadyBlockThen(fifthWeekSeconds));

        Assert.Equal(expectedGain, walk.Weeks[4].CorruptionGained);
    }

    [Fact]
    public void ASteadyTenPercentBuildAddsNothing()
    {
        var walk = Walk(SteadyBlockThen(39600));

        Assert.Equal(1.1m, walk.Weeks[4].LoadRatio);
        Assert.Equal(0, walk.Days[^1].EndMeter);
        Assert.All(walk.Weeks, w => Assert.Equal(0, w.CorruptionGained));
    }

    [Fact]
    public void AWeekInTheTaperWindowGainsNothing()
    {
        var activities = SteadyBlockThen(0);
        activities.Add(WeekActivity(7, 72000));

        var walk = Walk(activities);

        Assert.Equal(0, walk.Weeks[6].CorruptionGained);
    }

    [Fact]
    public void OneRestDayLiftsCorrupted()
    {
        var walk = Walk(SteadyBlockThen(75600));
        var lastDayOfWeekFive = walk.Days.Single(d => d.Date == Start.AddDays(34));
        var firstDayOfWeekSix = walk.Days.Single(d => d.Date == Start.AddDays(35));

        Assert.Equal(100, lastDayOfWeekFive.EndMeter);
        Assert.Equal(100, firstDayOfWeekSix.StartMeter);
        Assert.True(firstDayOfWeekSix.IsRestDay);
        Assert.Equal(70, firstDayOfWeekSix.EndMeter);
    }

    private static CorruptionWalk Walk(List<(DateOnly Day, StravaActivity Activity)> activities)
    {
        var weeks = CampaignCalendar.Weeks(Start, End);
        var activitiesByDay = activities.ToLookup(a => a.Day, a => a.Activity);

        var walk = CorruptionMeter.Walk(weeks, Start, End, Today, End, activitiesByDay, activitiesByDay, new HashSet<DateOnly>(), XpConfigConfiguration.CreateDefault(), TrailRunningPack.Pack, new Dictionary<long, bool>());

        return walk;
    }

    private static List<(DateOnly Day, StravaActivity Activity)> SteadyBlockThen(int fifthWeekSeconds)
    {
        var activities = new List<(DateOnly Day, StravaActivity Activity)>
        {
            WeekActivity(1, SteadyWeekSeconds),
            WeekActivity(2, SteadyWeekSeconds),
            WeekActivity(3, SteadyWeekSeconds),
            WeekActivity(4, SteadyWeekSeconds)
        };

        if (fifthWeekSeconds > 0)
        {
            activities.Add(WeekActivity(5, fifthWeekSeconds));
        }

        return activities;
    }

    private static (DateOnly Day, StravaActivity Activity) WeekActivity(int weekNumber, int movingTime)
    {
        var day = Start.AddDays((weekNumber - 1) * 7);
        var activity = new StravaActivity { Name = "Run", SportType = "Run", MovingTime = movingTime };

        return (day, activity);
    }
}
