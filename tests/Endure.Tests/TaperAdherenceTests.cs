using Endure.Application.Modules.Campaigns;
using Endure.Infrastructure.Persistence.Configuration.Xp;

namespace Endure.Tests;

public sealed class TaperAdherenceTests
{
    private const int TotalWeeks = 7;
    private const int Hour = 3600;

    [Fact]
    public void AWeekUnderTheLimitWithTwoRestDaysIsKept()
    {
        var weeks = PreTaper(10 * Hour);
        var taperWeek = Week(6, 7 * 6, 7, 7 * Hour, 2);
        weeks.Add(taperWeek);

        var result = TaperAdherence.Judge(taperWeek, weeks, TotalWeeks, XpConfigConfiguration.CreateDefault());

        Assert.NotNull(result);
        Assert.True(result.Kept);
        Assert.Equal(7 * Hour, result.LimitSeconds);
        Assert.Equal(5, TaperAdherence.Buff(weeks, TotalWeeks, XpConfigConfiguration.CreateDefault()));
    }

    [Fact]
    public void AWeekOverSeventyPercentOfThePreTaperAverageIsNotKept()
    {
        var weeks = PreTaper(10 * Hour);
        var taperWeek = Week(6, 7 * 6, 7, 7 * Hour + 1, 3);
        weeks.Add(taperWeek);

        var result = TaperAdherence.Judge(taperWeek, weeks, TotalWeeks, XpConfigConfiguration.CreateDefault());

        Assert.False(result!.Kept);
        Assert.Equal(0, TaperAdherence.Buff(weeks, TotalWeeks, XpConfigConfiguration.CreateDefault()));
    }

    [Fact]
    public void AWeekWithOnlyOneRestDayIsNotKept()
    {
        var weeks = PreTaper(10 * Hour);
        var taperWeek = Week(6, 7 * 6, 7, 3 * Hour, 1);
        weeks.Add(taperWeek);

        var result = TaperAdherence.Judge(taperWeek, weeks, TotalWeeks, XpConfigConfiguration.CreateDefault());

        Assert.False(result!.Kept);
    }

    [Fact]
    public void AShortFinalWeekIsJudgedByTheSameRules()
    {
        var weeks = PreTaper(10 * Hour);
        weeks.Add(Week(6, 7 * 6, 7, 7 * Hour, 2));
        var shortWeek = Week(7, 7 * 7, 3, 2 * Hour, 2);
        weeks.Add(shortWeek);

        var result = TaperAdherence.Judge(shortWeek, weeks, TotalWeeks, XpConfigConfiguration.CreateDefault());

        Assert.True(result!.Kept);
        Assert.Equal(10, TaperAdherence.Buff(weeks, TotalWeeks, XpConfigConfiguration.CreateDefault()));
    }

    [Fact]
    public void AWeekBeforeTheTaperWindowIsNotJudged()
    {
        var weeks = PreTaper(10 * Hour);

        var result = TaperAdherence.Judge(weeks[4], weeks, TotalWeeks, XpConfigConfiguration.CreateDefault());

        Assert.Null(result);
    }

    private static List<WeekSummary> PreTaper(int loadSeconds)
    {
        var weeks = new List<WeekSummary>();

        for (var number = 1; number <= 5; number++)
        {
            weeks.Add(Week(number, 7 * (number - 1), 7, loadSeconds, 1));
        }

        return weeks;
    }

    private static WeekSummary Week(int number, int startOffset, int days, int loadSeconds, int restDays)
    {
        var start = new DateOnly(2026, 1, 5).AddDays(startOffset);
        var rest = new List<DateOnly>();

        for (var i = 0; i < restDays; i++)
        {
            rest.Add(start.AddDays(i));
        }

        var weekSummary = new WeekSummary
        {
            Week = new CampaignWeek { Number = number, StartDate = start, EndDate = start.AddDays(days - 1) },
            Sessions = days - restDays,
            TrainingLoadSeconds = loadSeconds,
            RestDays = rest,
            Qualifies = days - restDays >= 3
        };

        return weekSummary;
    }
}
