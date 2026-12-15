using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.ContentPacks.Packs;
using Endure.Application.Modules.Xp;
using Endure.Application.Modules.Xp.Commands;
using Endure.Domain.Modules.Users.Entities;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Infrastructure.Persistence.Configuration.Xp;

namespace Endure.Tests;

public sealed class MountainBikingPackTests
{
    private static readonly ContentPack Pack = MountainBikingPack.Pack;

    private static readonly Guid UserId = Guid.NewGuid();

    private static readonly DateOnly RaceDate = new(2026, 5, 10);

    private static readonly Dictionary<string, decimal> Sani2c = new()
    {
        ["DistanceKm"] = 271m,
        ["ElevationGainM"] = 4275m,
        ["Stages"] = 3m,
        ["LongestStageKm"] = 97.9m,
        ["LongestStageClimbM"] = 1633m,
        ["PredictedRaceTimeMin"] = 344m
    };

    private static readonly Campaign Campaign = new() { EndDate = RaceDate, RaceDemands = Sani2c };

    [Fact]
    public void TheStageTargetsComeFromTheLongestStage()
    {
        var targets = CampaignRules.TrainingTargets(Sani2c, Pack);

        Assert.Equal(97.9m, targets.Single(t => t.Key == "Distance").Value);
        Assert.Equal(1633m, targets.Single(t => t.Key == "Climb").Value);
    }

    [Fact]
    public void TheCapIsTheEstimatedTimeOfTheLongestStage()
    {
        Assert.Equal(343m, ActivityCaps.Resolve(Pack.EndActivityCap!, Campaign, Pack));
    }

    [Fact]
    public void AFourHundredMinuteTrainingRideIsCappedAndOnAStageDayIsNot()
    {
        var earning = new StatEarning { Stat = new Endure.Domain.Modules.Xp.Entities.StatKey("End"), Quantity = 400m, Rate = 1m, Cap = Pack.EndActivityCap };

        Assert.InRange(ActivityCaps.CappedBaseXp(earning, Campaign, Pack, CampaignRules.IsRaceDay(RaceDate.AddDays(-5), Campaign)), 343.01m, 399.99m);
        Assert.Equal(400m, ActivityCaps.CappedBaseXp(earning, Campaign, Pack, CampaignRules.IsRaceDay(RaceDate.AddDays(-1), Campaign)));
    }

    [Fact]
    public void RidesEarnTheRightStats()
    {
        Assert.Equal(["End", "Vrt", "Grt"], Stats("MountainBikeRide"));
        Assert.Equal(["End", "Vrt"], Stats("Ride"));
        Assert.Empty(Stats("EMountainBikeRide"));
    }

    [Theory]
    [InlineData(1000, 50, "HillCrusher")]
    [InlineData(800, 50, "TrailShredder")]
    public void TwentyMetresPerKmSuggestsTheHillCrusher(int climb, int km, string expectedClass)
    {
        var demands = new Dictionary<string, decimal> { ["DistanceKm"] = km, ["ElevationGainM"] = climb };

        Assert.Equal(expectedClass, CampaignRules.SuggestClass(demands, Pack));
    }

    [Fact]
    public async Task TheTrailShredderBonusMultipliesGritByOnePointOne()
    {
        var campaignRepository = new CampaignProcessorTests.FakeCampaignRepository
        {
            Campaign = new Campaign
            {
                Id = 1,
                AppUserId = UserId,
                ContentPackId = "mountain-biking",
                RaceDemands = Sani2c,
                Class = "TrailShredder",
                StartDate = new DateOnly(2026, 3, 1),
                EndDate = RaceDate
            }
        };
        var activities = new CampaignProcessorTests.FakeStravaActivityRepository();
        activities.Activities.Add(new StravaActivity
        {
            Id = 1,
            AppUserId = UserId,
            Name = "Ride",
            SportType = "MountainBikeRide",
            MovingTime = 3600,
            ElapsedTime = 7200,
            TotalElevationGain = 0m,
            StartDate = new DateTime(2026, 3, 2, 7, 0, 0, DateTimeKind.Utc)
        });
        var awards = new CampaignProcessorTests.FakeXpAwardRepository();
        var gameData = new CampaignProcessorTests.FakeActivityGameDataRepository();
        var appUsers = new CampaignProcessorTests.FakeAppUserRepository { AppUser = new AppUser { Id = UserId, Timezone = "UTC" } };
        var loader = new CorruptionInputsLoader(campaignRepository, appUsers, activities, new CampaignProcessorTests.FakeXpConfigRepository(), gameData, new CampaignProcessorTests.FakeRecoveryLogRepository());
        var handler = new ProcessCampaignCommandHandler(loader, gameData, awards, new CampaignProcessorTests.QueuedDiceRoller(Enumerable.Repeat(10, 10).ToArray()));

        await handler.Handle(new ProcessCampaignCommand(UserId, 1), CancellationToken.None);

        Assert.Equal(132, awards.Awards.Single(a => a.Stat == new Endure.Domain.Modules.Xp.Entities.StatKey("Grt")).Xp);
        Assert.Equal(60, awards.Awards.Single(a => a.Stat == Endure.Domain.Modules.Xp.Entities.StatKey.End).Xp);
    }

    [Fact]
    public void TheEasterWeekIsBalancedAndASingleBigRideIsNot()
    {
        var easter = Build(Ride(2, 264), Ride(3, 194), Ride(5, 40));
        var spread = Build(Ride(2, 44), Ride(4, 28), Ride(6, 28));

        Assert.Equal(458m / 498m, easter.Share);
        Assert.True(easter.Balanced);
        Assert.Equal(0.44m, spread.Share);
        Assert.False(spread.Balanced);
    }

    private static string[] Stats(string sportType)
    {
        var activity = new StravaActivity { Id = 1, Name = "Ride", SportType = sportType, MovingTime = 3600, TotalElevationGain = 500m };
        var classification = ActivityClassifier.Classify(activity, XpConfigConfiguration.CreateDefault(), Pack, new Dictionary<long, bool>());

        return classification.Earnings.Select(e => e.Stat.ToString()).ToArray();
    }

    private static Endure.Application.Modules.Campaigns.Dtos.WeekIndicatorDto Build(params StravaActivity[] activities)
    {
        var week = new CampaignWeek { Number = 1, StartDate = new DateOnly(2026, 3, 2), EndDate = new DateOnly(2026, 3, 8) };
        var byDay = activities.ToLookup(a => DateOnly.FromDateTime(a.StartDateLocal));

        return WeeklyIndicators.Build(week, byDay, Pack).Single();
    }

    private static StravaActivity Ride(int day, int minutes)
    {
        return new StravaActivity { SportType = "MountainBikeRide", MovingTime = minutes * 60, StartDateLocal = new DateTime(2026, 3, day, 8, 0, 0) };
    }
}
