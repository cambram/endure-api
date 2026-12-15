using System.Reflection;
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

[Collection("SharedTrailRunningPack")]
public sealed class EfficiencyXpTests
{
    private static readonly Guid AppUserId = Guid.NewGuid();
    private static readonly DateOnly StartDate = new(2026, 1, 5);

    private static readonly XpRule EfficiencyRule = new XpRule
    {
        Kind = XpRuleKind.Efficiency,
        SportTypes = ["Run", "TrailRun"],
        Stat = "Spd",
        Measure = Measure.DistanceKm,
        Rate = 1000m,
        DistanceBandsKm = [3m, 7m, 12m, 18m, 25m, 35m]
    };

    [Fact]
    public void TheFirstThreeRunsInABandEarnNothing()
    {
        var runs = Baseline(3);

        Assert.Empty(Compute(runs).SelectMany(g => g));
    }

    [Fact]
    public void A79PercentFasterRunAt53PercentLowerHeartRateEarns132()
    {
        var runs = Baseline(3);
        runs.Add(Run(10, 3, 9711m, 3000, 150m / 1.053m));

        var earning = Assert.Single(Compute(runs)[10]);

        Assert.Equal(79, earning.PaceXp);
        Assert.Equal(53, earning.HeartRateXp);
    }

    [Fact]
    public void A5PercentFasterRunWithNoHeartRateEarns50()
    {
        var runs = Baseline(3);
        runs.Add(Run(10, 3, 9450m, 3000, null));

        var earning = Assert.Single(Compute(runs)[10]);

        Assert.Equal(50, earning.PaceXp);
        Assert.Equal(0, earning.HeartRateXp);
    }

    [Fact]
    public void ASlowerRunWithALowerHeartRateEarnsNothing()
    {
        var runs = Baseline(3);
        runs.Add(Run(10, 3, 8800m, 3000, 120m));

        Assert.Empty(Compute(runs)[10]);
    }

    [Fact]
    public void AFiveKilometreRunIsNotComparedWithFifteenKilometreRuns()
    {
        var runs = new List<StravaActivity>
        {
            Run(1, 0, 15000m, 5000, 150m),
            Run(2, 1, 15000m, 5000, 150m),
            Run(3, 2, 15000m, 5000, 150m),
            Run(4, 3, 5000m, 1000, 140m)
        };

        Assert.Empty(Compute(runs).SelectMany(g => g));
    }

    [Fact]
    public async Task ProcessingTwiceWritesTheSameAwardOnceWithBothParts()
    {
        var xpRulesField = typeof(ContentPack).GetField("<XpRules>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var xpRules = TrailRunningPack.Pack.XpRules;
        xpRulesField.SetValue(TrailRunningPack.Pack, new List<XpRule>(xpRules) { EfficiencyRule });

        try
        {
            var stravaActivityRepository = new CampaignProcessorTests.FakeStravaActivityRepository();
            var xpAwardRepository = new CampaignProcessorTests.FakeXpAwardRepository();
            var activityGameDataRepository = new CampaignProcessorTests.FakeActivityGameDataRepository();
            var campaignRepository = new CampaignProcessorTests.FakeCampaignRepository
            {
                Campaign = new Campaign
                {
                    Id = 1,
                    AppUserId = AppUserId,
                    ContentPackId = "trail-running",
                    RaceDemands = new Dictionary<string, decimal> { ["DistanceKm"] = 50m, ["ElevationGainM"] = 3000m, ["PredictedRaceTimeMin"] = 480m },
                    Class = "UltraNomad",
                    StartDate = StartDate,
                    EndDate = StartDate.AddDays(9)
                }
            };

            var appUserRepository = new CampaignProcessorTests.FakeAppUserRepository
            {
                AppUser = new AppUser { Id = AppUserId, Timezone = "UTC" }
            };

            var runs = Baseline(3);
            runs.Add(Run(10, 3, 9711m, 3000, 150m / 1.053m));
            stravaActivityRepository.Activities.AddRange(runs);

            var corruptionInputsLoader = new CorruptionInputsLoader(
                campaignRepository,
                appUserRepository,
                stravaActivityRepository,
                new CampaignProcessorTests.FakeXpConfigRepository(),
                activityGameDataRepository,
                new CampaignProcessorTests.FakeRecoveryLogRepository());

            var handler = new ProcessCampaignCommandHandler(
                corruptionInputsLoader,
                activityGameDataRepository,
                xpAwardRepository,
                new CampaignProcessorTests.QueuedDiceRoller(10, 10, 10, 10));

            var first = await handler.Handle(new ProcessCampaignCommand(AppUserId, 1), CancellationToken.None);
            var awardsAfterFirst = xpAwardRepository.Awards.Select(a => (a.ActivityId, a.Stat, a.Xp, a.PaceXp, a.HeartRateXp)).ToList();
            var second = await handler.Handle(new ProcessCampaignCommand(AppUserId, 1), CancellationToken.None);

            var speedAward = Assert.Single(xpAwardRepository.Awards, a => a.Stat.Value == "Spd");

            Assert.Equal(10, speedAward.ActivityId);
            Assert.Equal(132, speedAward.Xp);
            Assert.Equal(79, speedAward.PaceXp);
            Assert.Equal(53, speedAward.HeartRateXp);
            Assert.True(first.AwardsInserted > 0);
            Assert.Equal(0, second.AwardsInserted);
            Assert.Equal(awardsAfterFirst, xpAwardRepository.Awards.Select(a => (a.ActivityId, a.Stat, a.Xp, a.PaceXp, a.HeartRateXp)).ToList());
        }
        finally
        {
            xpRulesField.SetValue(TrailRunningPack.Pack, xpRules);
        }
    }

    private static ILookup<long, EfficiencyEarning> Compute(IReadOnlyList<StravaActivity> runs)
    {
        var contentPack = TrailRunningPack.Pack with { XpRules = [EfficiencyRule] };

        return EfficiencyXp.Compute(runs, contentPack, XpConfigConfiguration.CreateDefault(), new Dictionary<long, bool>());
    }

    private static List<StravaActivity> Baseline(int count)
    {
        var runs = new List<StravaActivity>();

        for (var i = 0; i < count; i++)
        {
            runs.Add(Run(i + 1, i, 9000m, 3000, 150m));
        }

        return runs;
    }

    private static StravaActivity Run(long id, int dayOffset, decimal distanceM, int movingSeconds, decimal? heartRate)
    {
        var activity = new StravaActivity
        {
            Id = id,
            AppUserId = AppUserId,
            Name = "Run",
            SportType = "Run",
            Distance = distanceM,
            MovingTime = movingSeconds,
            ElapsedTime = movingSeconds,
            StartDate = new DateTime(2026, 1, 5, 7, 0, 0, DateTimeKind.Utc).AddDays(dayOffset),
            AverageHeartrate = heartRate,
            HasHeartrate = heartRate is not null
        };

        return activity;
    }
}
