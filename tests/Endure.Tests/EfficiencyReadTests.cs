using Endure.Application.Modules.Activities.Queries;
using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.Xp.Commands;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Users.Entities;

namespace Endure.Tests;

public sealed class EfficiencyReadTests
{
    private static readonly Guid AppUserId = Guid.NewGuid();
    private static readonly DateOnly StartDate = new(2026, 1, 5);

    [Fact]
    public async Task TheActivityListShowsTheRunAndTheBandBaselinesBesideTheStoredParts()
    {
        var stravaActivityRepository = new CampaignProcessorTests.FakeStravaActivityRepository();
        var xpAwardRepository = new CampaignProcessorTests.FakeXpAwardRepository();
        var activityGameDataRepository = new CampaignProcessorTests.FakeActivityGameDataRepository();
        var xpConfigRepository = new CampaignProcessorTests.FakeXpConfigRepository();
        var campaignRepository = new CampaignProcessorTests.FakeCampaignRepository
        {
            Campaign = new Campaign
            {
                Id = 1,
                AppUserId = AppUserId,
                ContentPackId = "road-running",
                RaceDemands = new Dictionary<string, decimal> { ["DistanceKm"] = 42.2m, ["PredictedRaceTimeMin"] = 210m },
                Class = "RoadRanger",
                StartDate = StartDate,
                EndDate = StartDate.AddDays(9)
            }
        };

        var appUserRepository = new CampaignProcessorTests.FakeAppUserRepository
        {
            AppUser = new AppUser { Id = AppUserId, Timezone = "UTC" }
        };

        stravaActivityRepository.Activities.Add(Run(1, 0, 9000m, 3000, 150m));
        stravaActivityRepository.Activities.Add(Run(2, 1, 9000m, 3000, 150m));
        stravaActivityRepository.Activities.Add(Run(3, 2, 9000m, 3000, 150m));
        stravaActivityRepository.Activities.Add(Run(4, 3, 9711m, 3000, 150m / 1.053m));

        var corruptionInputsLoader = new CorruptionInputsLoader(
            campaignRepository,
            appUserRepository,
            stravaActivityRepository,
            xpConfigRepository,
            activityGameDataRepository,
            new CampaignProcessorTests.FakeRecoveryLogRepository());

        var processHandler = new ProcessCampaignCommandHandler(
            corruptionInputsLoader,
            activityGameDataRepository,
            xpAwardRepository,
            new CampaignProcessorTests.QueuedDiceRoller(10, 10, 10, 10));
        await processHandler.Handle(new ProcessCampaignCommand(AppUserId, 1), CancellationToken.None);

        var listHandler = new GetCampaignActivitiesQueryHandler(
            campaignRepository,
            appUserRepository,
            stravaActivityRepository,
            xpConfigRepository,
            xpAwardRepository,
            activityGameDataRepository);
        var activities = await listHandler.Handle(new GetCampaignActivitiesQuery(AppUserId, 1), CancellationToken.None);

        var award = Assert.Single(activities.Single(a => a.Id == 4).Awards, a => a.Stat.Value == "Spd");

        Assert.Equal(79, award.PaceXp);
        Assert.Equal(53, award.HeartRateXp);
        Assert.Equal(3m, award.BaselineSpeedMps);
        Assert.Equal(9711m / 3000m, award.SpeedMps);
        Assert.Equal(150m, award.BaselineHeartRate);
        Assert.Equal(150m / 1.053m, award.HeartRate);
        Assert.All(activities.Where(a => a.Id < 4), a => Assert.DoesNotContain(a.Awards, x => x.Stat.Value == "Spd"));
    }

    private static StravaActivity Run(long id, int dayOffset, decimal distanceM, int movingSeconds, decimal heartRate)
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
            StartDateLocal = new DateTime(2026, 1, 5, 7, 0, 0, DateTimeKind.Unspecified).AddDays(dayOffset),
            AverageHeartrate = heartRate,
            HasHeartrate = true
        };

        return activity;
    }
}
