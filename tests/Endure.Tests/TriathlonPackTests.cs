using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.ContentPacks.Packs;
using Endure.Application.Modules.Xp;
using Endure.Application.Modules.Xp.Commands;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Users.Entities;
using Endure.Domain.Modules.Xp.Entities;
using Endure.Infrastructure.Persistence.Configuration.Xp;

namespace Endure.Tests;

public sealed class TriathlonPackTests
{
    private static readonly ContentPack Pack = TriathlonPack.Pack;

    private static readonly Guid UserId = Guid.NewGuid();

    private static readonly DateOnly RaceDate = new(2026, 4, 20);

    private static readonly Dictionary<string, decimal> Ironman = new()
    {
        ["SwimKm"] = 3.8m,
        ["BikeKm"] = 180m,
        ["RunKm"] = 42.2m,
        ["PredictedRaceTimeMin"] = 780m
    };

    private static readonly Campaign IronmanCampaign = new() { EndDate = RaceDate, RaceDemands = Ironman, ContentPackId = "triathlon" };

    [Theory]
    [InlineData("Swim", new[] { "End", "Swm" })]
    [InlineData("Ride", new[] { "End", "Bik" })]
    [InlineData("MountainBikeRide", new[] { "End", "Bik" })]
    [InlineData("Handcycle", new[] { "End", "Bik" })]
    [InlineData("Run", new[] { "End", "Run" })]
    [InlineData("TrailRun", new[] { "End", "Run" })]
    [InlineData("EBikeRide", new string[0])]
    public void EachDisciplineEarnsOnlyItsOwnStat(string sportType, string[] expected)
    {
        Assert.Equal(expected, Earnings(sportType).Select(e => e.Stat.ToString()).ToArray());
    }

    [Fact]
    public void TheRatesAreThePackRates()
    {
        Assert.Equal(48m, Earnings("Swim").Single(e => e.Stat == StatKey.End).BaseXp);
        Assert.Equal(93m * 3m, Earnings("Swim").Single(e => e.Stat.ToString() == "Swm").BaseXp);
        Assert.Equal(3.3m * 40m, Earnings("Ride", 40000).Single(e => e.Stat.ToString() == "Bik").BaseXp);
        Assert.Equal(18.5m * 10m, Earnings("Run", 10000).Single(e => e.Stat.ToString() == "Run").BaseXp);
        Assert.Equal(6m, Pack.XpRules.Single(r => r.Kind == XpRuleKind.Brick).Rate);
        Assert.Equal(0.8m, Pack.EndXpPerMinute);
    }

    [Fact]
    public void TheCharacterLevelWeightsStrConWisAndBrkAtAQuarter()
    {
        var levels = new Dictionary<string, int> { ["End"] = 92, ["Swm"] = 93, ["Bik"] = 92, ["Run"] = 93, ["Brk"] = 61, ["Str"] = 45, ["Con"] = 72, ["Wis"] = 33 };

        Assert.Equal(85, CharacterLevel.For(levels, Pack.LevelWeights));
    }

    [Fact]
    public void TheTargetsComeFromOneTablePerDiscipline()
    {
        var targets = CampaignRules.TrainingTargets(Ironman, Pack);

        Assert.Equal(3.8m, targets.Single(t => t.Key == "Swim").Value);
        Assert.Equal(153m, targets.Single(t => t.Key == "Ride").Value);
        Assert.Equal(31.65m, targets.Single(t => t.Key == "Run").Value);
    }

    [Fact]
    public void ReadinessHasFourParts()
    {
        Assert.Equal(["Swim", "Ride", "Run", "Consistency"], Pack.ReadinessParts.Select(p => p.Key).ToArray());
    }

    [Fact]
    public void TheEndCapBlendsTheEstimateAndThePredictedTime()
    {
        var sprint = new Campaign { EndDate = RaceDate, RaceDemands = new Dictionary<string, decimal> { ["SwimKm"] = 0.75m, ["BikeKm"] = 20m, ["RunKm"] = 5m, ["PredictedRaceTimeMin"] = 75m } };

        Assert.Equal(420m, ActivityCaps.Resolve(Pack.EndActivityCap!, IronmanCampaign, Pack));
        Assert.Equal(120m, ActivityCaps.Resolve(Pack.EndActivityCap!, sprint, Pack));
    }

    [Fact]
    public void AFiveKmSwimEarnsFourPointFiveKmAgainstTheSwimTarget()
    {
        var earning = Earnings("Swim", 5000).Single(e => e.Stat.ToString() == "Swm");

        var xp = ActivityCaps.CappedBaseXp(earning, IronmanCampaign, Pack, false);

        Assert.InRange(xp / 93m, 4.47m, 4.49m);
    }

    [Fact]
    public void NoClassIsSuggested()
    {
        Assert.Null(Pack.ClassSuggestion);
        Assert.Null(CampaignRules.SuggestClass(Ironman, Pack));
        Assert.Equal(["Tidecaller", "IronSteed", "Strider"], Pack.Classes.Select(c => c.Key).ToArray());
    }

    [Fact]
    public void EachDisciplineHasItsOwnLongSessionShare()
    {
        var swims = Build(Activity("Swim", 2, 50), Activity("Swim", 4, 30));
        var rides = Build(Activity("Handcycle", 2, 100), Activity("Ride", 4, 60));
        var onlyOneRun = Build(Activity("Run", 2, 60));

        Assert.Equal(["Long-swim share", "Long-ride share", "Long-run share"], swims.Select(i => i.Label!).ToArray());
        Assert.Equal(50m / 80m, swims[0].Share);
        Assert.False(swims[0].Balanced);
        Assert.Equal(100m / 160m, rides[1].Share);
        Assert.True(rides[1].Balanced);
        Assert.Null(onlyOneRun[2].Share);
    }

    [Fact]
    public async Task TheTidecallerBonusMultipliesSwimByOnePointOneAndARunOffTheBikeEarnsBrick()
    {
        var campaignRepository = new CampaignProcessorTests.FakeCampaignRepository
        {
            Campaign = new Campaign
            {
                Id = 1,
                AppUserId = UserId,
                ContentPackId = "triathlon",
                RaceDemands = Ironman,
                Class = "Tidecaller",
                StartDate = new DateOnly(2026, 3, 1),
                EndDate = RaceDate
            }
        };
        var activities = new CampaignProcessorTests.FakeStravaActivityRepository();
        activities.Activities.Add(Strava(1, "Swim", new DateTime(2026, 3, 2, 6, 0, 0, DateTimeKind.Utc), 3600, 3000));
        activities.Activities.Add(Strava(2, "Ride", new DateTime(2026, 3, 3, 6, 0, 0, DateTimeKind.Utc), 7200, 40000));
        activities.Activities.Add(Strava(3, "Run", new DateTime(2026, 3, 3, 8, 5, 0, DateTimeKind.Utc), 1800, 5000));
        var awards = new CampaignProcessorTests.FakeXpAwardRepository();
        var gameData = new CampaignProcessorTests.FakeActivityGameDataRepository();
        var appUsers = new CampaignProcessorTests.FakeAppUserRepository { AppUser = new AppUser { Id = UserId, Timezone = "UTC" } };
        var loader = new CorruptionInputsLoader(campaignRepository, appUsers, activities, new CampaignProcessorTests.FakeXpConfigRepository(), gameData, new CampaignProcessorTests.FakeRecoveryLogRepository());
        var handler = new ProcessCampaignCommandHandler(loader, gameData, awards, new CampaignProcessorTests.QueuedDiceRoller(Enumerable.Repeat(10, 10).ToArray()));

        await handler.Handle(new ProcessCampaignCommand(UserId, 1), CancellationToken.None);

        Assert.Equal(307, awards.Awards.Single(a => a.Stat.ToString() == "Swm").Xp);
        Assert.Equal(132, awards.Awards.Single(a => a.Stat.ToString() == "Bik").Xp);
        Assert.Equal(93, awards.Awards.Single(a => a.Stat.ToString() == "Run").Xp);
        Assert.Equal(180, awards.Awards.Single(a => a.Stat.ToString() == "Brk").Xp);
    }

    private static IReadOnlyList<StatEarning> Earnings(string sportType, int distanceMetres = 3000)
    {
        var activity = Strava(1, sportType, new DateTime(2026, 3, 2, 6, 0, 0, DateTimeKind.Utc), 3600, distanceMetres);

        return ActivityClassifier.Classify(activity, XpConfigConfiguration.CreateDefault(), Pack, new Dictionary<long, bool>()).Earnings;
    }

    private static StravaActivity Strava(long id, string sportType, DateTime start, int movingSeconds, int distanceMetres)
    {
        return new StravaActivity
        {
            Id = id,
            AppUserId = UserId,
            Name = "Session",
            SportType = sportType,
            MovingTime = movingSeconds,
            ElapsedTime = movingSeconds,
            Distance = distanceMetres,
            StartDate = start,
            StartDateLocal = start
        };
    }

    private static IReadOnlyList<Endure.Application.Modules.Campaigns.Dtos.WeekIndicatorDto> Build(params StravaActivity[] activities)
    {
        var week = new CampaignWeek { Number = 1, StartDate = new DateOnly(2026, 3, 2), EndDate = new DateOnly(2026, 3, 8) };
        var byDay = activities.ToLookup(a => DateOnly.FromDateTime(a.StartDateLocal));

        return WeeklyIndicators.Build(week, byDay, Pack);
    }

    private static StravaActivity Activity(string sportType, int day, int minutes)
    {
        return new StravaActivity { SportType = sportType, MovingTime = minutes * 60, StartDateLocal = new DateTime(2026, 3, day, 8, 0, 0) };
    }
}
