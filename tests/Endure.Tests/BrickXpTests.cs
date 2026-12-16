using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.ContentPacks.Packs;
using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Infrastructure.Persistence.Configuration.Xp;

namespace Endure.Tests;

[Collection("SharedTrailRunningPack")]
public sealed class BrickXpTests
{
    private static readonly DateTime RideStart = new(2026, 3, 7, 7, 0, 0, DateTimeKind.Utc);

    private static readonly XpRule BrickRule = new XpRule
    {
        Kind = XpRuleKind.Brick,
        SportTypes = ["Run", "TrailRun", "VirtualRun"],
        Stat = "Brk",
        Measure = Measure.MovingMinutes,
        Rate = 6m
    };

    [Theory]
    [InlineData(4, true)]
    [InlineData(17, true)]
    [InlineData(25, false)]
    public void ARunAfterARideEarnsBrickOnlyWithinTwentyMinutes(int gapMinutes, bool earns)
    {
        var ride = Activity(1, "Ride", RideStart, 3600);
        var run = Activity(2, "Run", RideStart.AddSeconds(3600).AddMinutes(gapMinutes), 1800);

        var earnings = Compute(ride, run);

        Assert.Equal(earns, earnings[2].Any());
    }

    [Fact]
    public void ARunEarnsTheRulesRatePerMinuteOfTheRun()
    {
        var earnings = Compute(Activity(1, "Ride", RideStart, 3600), Activity(2, "Run", RideStart.AddMinutes(64), 1800));

        var earning = Assert.Single(earnings[2]);

        Assert.Equal("Brk", earning.Stat.Value);
        Assert.Equal(180m, earning.BaseXp);
    }

    [Fact]
    public void ARideAfterARunEarnsNothing()
    {
        var run = Activity(1, "Run", RideStart, 1800);
        var ride = Activity(2, "Ride", RideStart.AddMinutes(34), 3600);

        Assert.Empty(Compute(run, ride).SelectMany(g => g));
    }

    [Fact]
    public void TwoRidesBeforeOneRunAwardTheRunOnce()
    {
        var firstRide = Activity(1, "Ride", RideStart, 3600);
        var secondRide = Activity(2, "VirtualRide", RideStart.AddMinutes(61), 600);
        var run = Activity(3, "Run", RideStart.AddMinutes(75), 1800);

        var earnings = Compute(firstRide, secondRide, run);

        Assert.Single(earnings[3]);
        Assert.Single(earnings.SelectMany(g => g));
    }

    [Fact]
    public void ARecoveryRunEarnsNothing()
    {
        var ride = Activity(1, "Ride", RideStart, 3600);
        var run = Activity(2, "Run", RideStart.AddMinutes(64), 1800);

        var contentPack = TrailRunningPack.Pack with { XpRules = [BrickRule] };
        var overrides = new Dictionary<long, bool> { [2] = true };
        var earnings = BrickXp.Compute([ride, run], contentPack, XpConfigConfiguration.CreateDefault(), overrides);

        Assert.Empty(earnings.SelectMany(g => g));
    }

    private static ILookup<long, StatEarning> Compute(params StravaActivity[] activities)
    {
        var contentPack = TrailRunningPack.Pack with { XpRules = [BrickRule] };

        return BrickXp.Compute(activities, contentPack, XpConfigConfiguration.CreateDefault(), new Dictionary<long, bool>());
    }

    private static StravaActivity Activity(long id, string sportType, DateTime start, int seconds)
    {
        var activity = new StravaActivity
        {
            Id = id,
            Name = sportType,
            SportType = sportType,
            MovingTime = seconds,
            ElapsedTime = seconds,
            StartDate = start
        };

        return activity;
    }
}
