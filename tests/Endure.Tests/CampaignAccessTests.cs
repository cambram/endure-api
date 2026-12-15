using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Activities.Commands;
using Endure.Application.Modules.Activities.Queries;
using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.Campaigns.Commands;
using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.Campaigns.Queries;
using Endure.Application.Modules.Recovery.Commands;
using Endure.Application.Modules.Xp.Queries;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Activities.Repositories;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Campaigns.Repositories;
using Endure.Domain.Modules.Recovery.Entities;
using Endure.Domain.Modules.Recovery.Repositories;
using Endure.Domain.Modules.Users.Entities;
using Endure.Domain.Modules.Users.Repositories;
using Endure.Domain.Modules.Xp.Entities;
using Endure.Domain.Modules.Xp.Repositories;
using Endure.Infrastructure.Persistence.Configuration.Xp;

namespace Endure.Tests;

public sealed class CampaignAccessTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private readonly FakeCampaignRepository _campaignRepository = new();
    private readonly FakeAppUserRepository _appUserRepository = new();

    public CampaignAccessTests()
    {
        _appUserRepository.AppUsers.Add(new AppUser { Id = OwnerId, Timezone = "UTC" });
        _appUserRepository.AppUsers.Add(new AppUser { Id = OtherUserId, Timezone = "UTC" });

        _campaignRepository.Campaigns.Add(new Campaign
        {
            Id = 1,
            AppUserId = OwnerId,
            RaceName = "Owner's race",
            ContentPackId = "trail-running",
            RaceDemands = new Dictionary<string, decimal> { ["DistanceKm"] = 50m, ["ElevationGainM"] = 3000m, ["PredictedRaceTimeMin"] = 480m },
            Class = "MountainGoat",
            StartDate = Today,
            EndDate = Today.AddDays(90)
        });
    }

    [Fact]
    public async Task GetCampaignOfAnotherUserThrowsNotFound()
    {
        var handler = new GetCampaignQueryHandler(_campaignRepository, _appUserRepository, new FakeXpConfigRepository());

        Task GetOwnersCampaignAsOtherUser()
        {
            return handler.Handle(new GetCampaignQuery(OtherUserId, 1), CancellationToken.None);
        }

        await Assert.ThrowsAsync<NotFoundException>(GetOwnersCampaignAsOtherUser);
    }

    [Fact]
    public async Task GetActivitiesOfAnotherUsersCampaignThrowsNotFound()
    {
        var handler = new GetCampaignActivitiesQueryHandler(
            _campaignRepository,
            _appUserRepository,
            new FakeStravaActivityRepository(),
            new FakeXpConfigRepository(),
            new FakeXpAwardRepository(),
            new FakeActivityGameDataRepository());

        Task GetOwnersActivitiesAsOtherUser()
        {
            return handler.Handle(new GetCampaignActivitiesQuery(OtherUserId, 1), CancellationToken.None);
        }

        await Assert.ThrowsAsync<NotFoundException>(GetOwnersActivitiesAsOtherUser);
    }

    [Fact]
    public async Task SetRecoveryOfAnotherUsersActivityThrowsNotFound()
    {
        var activityRepository = new FakeStravaActivityRepository();
        activityRepository.Activities.Add(new StravaActivity { Id = 7, AppUserId = OwnerId, Name = "Easy run", SportType = "Run" });
        var handler = new SetActivityRecoveryCommandHandler(activityRepository, new FakeXpConfigRepository(), new FakeActivityGameDataRepository());

        Task FlagOwnersActivityAsOtherUser()
        {
            return handler.Handle(new SetActivityRecoveryCommand(OtherUserId, 7, true), CancellationToken.None);
        }

        await Assert.ThrowsAsync<NotFoundException>(FlagOwnersActivityAsOtherUser);
    }

    [Fact]
    public async Task DeleteAnotherUsersRecoveryLogThrowsNotFoundAndKeepsTheLog()
    {
        var recoveryLogRepository = new FakeRecoveryLogRepository();
        recoveryLogRepository.RecoveryLogs.Add(new RecoveryLog { Id = 5, AppUserId = OwnerId, RecoveryDate = Today, Kind = RecoveryKind.Sauna });
        var handler = new DeleteRecoveryLogCommandHandler(recoveryLogRepository);

        Task DeleteOwnersLogAsOtherUser()
        {
            return handler.Handle(new DeleteRecoveryLogCommand(OtherUserId, 5), CancellationToken.None);
        }

        await Assert.ThrowsAsync<NotFoundException>(DeleteOwnersLogAsOtherUser);
        Assert.Single(recoveryLogRepository.RecoveryLogs);
    }

    [Fact]
    public async Task GetCharacterOfAnotherUsersCampaignThrowsNotFound()
    {
        var handler = new GetCharacterQueryHandler(_campaignRepository, new FakeXpConfigRepository(), new FakeXpAwardRepository());

        Task GetOwnersCharacterAsOtherUser()
        {
            return handler.Handle(new GetCharacterQuery(OtherUserId, 1), CancellationToken.None);
        }

        await Assert.ThrowsAsync<NotFoundException>(GetOwnersCharacterAsOtherUser);
    }

    [Fact]
    public async Task GetWeeksOfAnotherUsersCampaignThrowsNotFound()
    {
        var handler = new GetCampaignWeeksQueryHandler(CorruptionInputsLoader(), new FakeXpAwardRepository());

        Task GetOwnersWeeksAsOtherUser()
        {
            return handler.Handle(new GetCampaignWeeksQuery(OtherUserId, 1), CancellationToken.None);
        }

        await Assert.ThrowsAsync<NotFoundException>(GetOwnersWeeksAsOtherUser);
    }

    [Fact]
    public async Task GetCorruptionOfAnotherUsersCampaignThrowsNotFound()
    {
        var handler = new GetCampaignCorruptionQueryHandler(CorruptionInputsLoader());

        Task GetOwnersCorruptionAsOtherUser()
        {
            return handler.Handle(new GetCampaignCorruptionQuery(OtherUserId, 1), CancellationToken.None);
        }

        await Assert.ThrowsAsync<NotFoundException>(GetOwnersCorruptionAsOtherUser);
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 2)]
    public async Task CreateCampaignGivesOneTokenOrTwoForAFirstEvent(bool firstEvent, int expectedTokens)
    {
        var request = CreateRequest("trail-running", 480m, "UltraNomad", firstEvent);

        var campaign = await CreateCampaignHandler().Handle(new CreateCampaignCommand(OwnerId, request), CancellationToken.None);

        Assert.Equal(expectedTokens, campaign.PredictionTokens);
        Assert.Contains(campaign.RaceDemands, d => d.Key == "PredictedRaceTimeMin" && d.Value == 480m);
    }

    [Theory]
    [InlineData("mountain-biking", 480, "UltraNomad", "The content pack does not exist.")]
    [InlineData("trail-running", null, "UltraNomad", "predicted race time is required")]
    [InlineData("trail-running", 0, "UltraNomad", "predicted race time must be between")]
    [InlineData("trail-running", 480, "Swift Blade", "MountainGoat, UltraNomad, IronWarden")]
    public async Task CreateCampaignRejectsBadInputNamingTheProblem(string packId, int? predictedMinutes, string characterClass, string expectedMessage)
    {
        decimal? predicted = predictedMinutes;
        var request = CreateRequest(packId, predicted, characterClass, false);

        Task CreateBadCampaign()
        {
            return CreateCampaignHandler().Handle(new CreateCampaignCommand(OwnerId, request), CancellationToken.None);
        }

        var exception = await Assert.ThrowsAsync<ValidationException>(CreateBadCampaign);
        Assert.Contains(expectedMessage, exception.Message);
    }

    [Fact]
    public async Task ARoadCampaignForAMarathonWithAFirstEventGetsTwoTokens()
    {
        var demands = new Dictionary<string, decimal?> { ["DistanceKm"] = 42.2m, ["PredictedRaceTimeMin"] = 210m };
        var request = new CreateCampaignRequest("Marathon", "road-running", demands, "RoadRanger", true, Today.AddDays(200), Today.AddDays(300));

        var campaign = await CreateCampaignHandler().Handle(new CreateCampaignCommand(OwnerId, request), CancellationToken.None);

        Assert.Equal(2, campaign.PredictionTokens);
        Assert.Equal("RoadRanger", campaign.SuggestedClass);
        Assert.Equal(["DistanceKm", "PredictedRaceTimeMin"], campaign.RaceDemands.Select(d => d.Key).ToArray());
    }

    [Theory]
    [InlineData(null, 0, 2)]
    [InlineData(600, 600, 3)]
    public async Task ARoadCampaignTakesAnOptionalClimbAndShowsZeroWithout(int? elevationGainM, int expectedClimb, int expectedDemandCount)
    {
        var demands = new Dictionary<string, decimal?> { ["DistanceKm"] = 56m, ["ElevationGainM"] = elevationGainM, ["PredictedRaceTimeMin"] = 330m };
        var request = new CreateCampaignRequest("Two Oceans", "road-running", demands, "RoadRanger", false, Today.AddDays(200), Today.AddDays(300));

        var campaign = await CreateCampaignHandler().Handle(new CreateCampaignCommand(OwnerId, request), CancellationToken.None);

        Assert.Equal(expectedClimb, campaign.RaceElevationGainM);
        Assert.Equal(expectedDemandCount, campaign.RaceDemands.Count);
        Assert.Equal("RoadRanger", campaign.SuggestedClass);
    }

    [Fact]
    public async Task ARoadCampaignRejectsAnOutOfRangeClimbNamingTheDemand()
    {
        var demands = new Dictionary<string, decimal?> { ["DistanceKm"] = 56m, ["ElevationGainM"] = -5m, ["PredictedRaceTimeMin"] = 330m };
        var request = new CreateCampaignRequest("Two Oceans", "road-running", demands, "RoadRanger", false, Today.AddDays(200), Today.AddDays(300));

        Task CreateBadCampaign()
        {
            return CreateCampaignHandler().Handle(new CreateCampaignCommand(OwnerId, request), CancellationToken.None);
        }

        var exception = await Assert.ThrowsAsync<ValidationException>(CreateBadCampaign);
        Assert.Contains("elevation gain must be between", exception.Message);
    }

    [Fact]
    public async Task AFinishedCampaignCannotChangeAPredictionOrSpendAToken()
    {
        _campaignRepository.Campaigns.Add(new Campaign
        {
            Id = 2,
            AppUserId = OwnerId,
            RaceName = "Finished race",
            ContentPackId = "road-running",
            RaceDemands = new Dictionary<string, decimal> { ["DistanceKm"] = 10m, ["PredictedRaceTimeMin"] = 60m },
            Class = "SwiftBlade",
            PredictionTokens = 1,
            StartDate = Today.AddDays(-30),
            EndDate = Today.AddDays(-1)
        });
        var handler = new ChangeRaceDemandCommandHandler(_campaignRepository, _appUserRepository, new FakeXpConfigRepository());

        Task ChangeFinishedPrediction()
        {
            return handler.Handle(new ChangeRaceDemandCommand(OwnerId, 2, "PredictedRaceTimeMin", 55m), CancellationToken.None);
        }

        var exception = await Assert.ThrowsAsync<ConflictException>(ChangeFinishedPrediction);
        var campaign = _campaignRepository.Campaigns.Single(c => c.Id == 2);
        Assert.Contains("finished campaign", exception.Message);
        Assert.Equal(1, campaign.PredictionTokens);
        Assert.Equal(60m, campaign.RaceDemands["PredictedRaceTimeMin"]);
    }

    [Fact]
    public async Task AnActiveCampaignCanStillChangeAPrediction()
    {
        _campaignRepository.Campaigns[0].PredictionTokens = 1;
        var handler = new ChangeRaceDemandCommandHandler(_campaignRepository, _appUserRepository, new FakeXpConfigRepository());

        var campaign = await handler.Handle(new ChangeRaceDemandCommand(OwnerId, 1, "PredictedRaceTimeMin", 450m), CancellationToken.None);

        Assert.Equal(0, campaign.PredictionTokens);
        Assert.Contains(campaign.RaceDemands, d => d.Key == "PredictedRaceTimeMin" && d.Value == 450m);
    }

    private CreateCampaignCommandHandler CreateCampaignHandler()
    {
        return new CreateCampaignCommandHandler(_campaignRepository, _appUserRepository, new FakeXpConfigRepository());
    }

    private static CreateCampaignRequest CreateRequest(string packId, decimal? predictedMinutes, string characterClass, bool firstEvent)
    {
        var demands = new Dictionary<string, decimal?>
        {
            ["DistanceKm"] = 50m,
            ["ElevationGainM"] = 3000m,
            ["PredictedRaceTimeMin"] = predictedMinutes
        };

        return new CreateCampaignRequest("New race", packId, demands, characterClass, firstEvent, Today.AddDays(200), Today.AddDays(300));
    }

    [Theory]
    [InlineData(-10, 1)]
    [InlineData(90, 120)]
    [InlineData(10, 20)]
    [InlineData(-10, 120)]
    public async Task CreateOverlappingCampaignThrowsConflict(int startOffsetDays, int endOffsetDays)
    {
        var handler = new CreateCampaignCommandHandler(_campaignRepository, _appUserRepository, new FakeXpConfigRepository());
        var request = new CreateCampaignRequest(
            "Overlapping race",
            "trail-running",
            new Dictionary<string, decimal?> { ["DistanceKm"] = 42.2m, ["ElevationGainM"] = 1500m, ["PredictedRaceTimeMin"] = 400m },
            "UltraNomad",
            false,
            Today.AddDays(startOffsetDays),
            Today.AddDays(endOffsetDays));

        Task CreateOverlappingCampaign()
        {
            return handler.Handle(new CreateCampaignCommand(OwnerId, request), CancellationToken.None);
        }

        await Assert.ThrowsAsync<ConflictException>(CreateOverlappingCampaign);
        Assert.Single(_campaignRepository.Campaigns);
    }

    private CorruptionInputsLoader CorruptionInputsLoader()
    {
        return new CorruptionInputsLoader(
            _campaignRepository,
            _appUserRepository,
            new FakeStravaActivityRepository(),
            new FakeXpConfigRepository(),
            new FakeActivityGameDataRepository(),
            new FakeRecoveryLogRepository());
    }

    private sealed class FakeXpConfigRepository : IXpConfigRepository
    {
        public Task<XpConfig> GetAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(XpConfigConfiguration.CreateDefault());
        }
    }

    private sealed class FakeXpAwardRepository : IXpAwardRepository
    {
        public Task<IReadOnlyList<XpAward>> ListByCampaignAsync(long campaignId, CancellationToken cancellationToken)
        {
            IReadOnlyList<XpAward> awards = [];

            return Task.FromResult(awards);
        }

        public Task<int> InsertAsync(IReadOnlyCollection<XpAward> awards, CancellationToken cancellationToken)
        {
            return Task.FromResult(0);
        }
    }

    private sealed class FakeActivityGameDataRepository : IActivityGameDataRepository
    {
        public Task<int?> GetRollAsync(long activityId, CancellationToken cancellationToken)
        {
            return Task.FromResult<int?>(null);
        }

        public Task<IReadOnlyDictionary<long, ActivityGameData>> GetRollsAsync(IReadOnlyCollection<long> activityIds, CancellationToken cancellationToken)
        {
            IReadOnlyDictionary<long, ActivityGameData> rolls = new Dictionary<long, ActivityGameData>();

            return Task.FromResult(rolls);
        }

        public Task<IReadOnlyDictionary<long, bool>> GetRecoveryOverridesAsync(IReadOnlyCollection<long> activityIds, CancellationToken cancellationToken)
        {
            IReadOnlyDictionary<long, bool> recoveryOverrides = new Dictionary<long, bool>();

            return Task.FromResult(recoveryOverrides);
        }

        public Task SetRecoveryOverrideAsync(long activityId, bool? recoveryOverride, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task<int> SaveRollAsync(long activityId, int d20Roll, int? d20DroppedRoll, CancellationToken cancellationToken)
        {
            return Task.FromResult(d20Roll);
        }
    }

    private sealed class FakeStravaActivityRepository : IStravaActivityRepository
    {
        public List<StravaActivity> Activities { get; } = [];

        public Task<IReadOnlyList<StravaActivity>> ListInWindowAsync(Guid appUserId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
        {
            IReadOnlyList<StravaActivity> activities = [];

            return Task.FromResult(activities);
        }

        public Task<StravaActivity?> GetByIdAsync(long id, Guid appUserId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Activities.FirstOrDefault(a => a.Id == id && a.AppUserId == appUserId));
        }

        public Task UpsertAsync(IReadOnlyCollection<StravaActivity> activities, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class FakeCampaignRepository : ICampaignRepository
    {
        public List<Campaign> Campaigns { get; } = [];

        public Task<Campaign?> GetByIdAsync(long id, Guid appUserId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Campaigns.FirstOrDefault(c => c.Id == id && c.AppUserId == appUserId));
        }

        public Task<Campaign?> GetActiveAsync(Guid appUserId, DateOnly today, CancellationToken cancellationToken)
        {
            return Task.FromResult(Campaigns
                .Where(c => c.AppUserId == appUserId && c.EndDate >= today)
                .OrderBy(c => c.StartDate)
                .FirstOrDefault());
        }

        public Task<Campaign?> GetLatestEndedAsync(Guid appUserId, DateOnly today, CancellationToken cancellationToken)
        {
            return Task.FromResult<Campaign?>(null);
        }

        public Task<IReadOnlyList<Campaign>> ListAsync(Guid appUserId, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<Campaign>>(new List<Campaign>());
        }

        public Task<bool> HasOverlapAsync(Guid appUserId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
        {
            return Task.FromResult(Campaigns.Any(c => c.AppUserId == appUserId && c.StartDate <= endDate && c.EndDate >= startDate));
        }

        public Task AddAsync(Campaign campaign, CancellationToken cancellationToken)
        {
            Campaigns.Add(campaign);
            return Task.CompletedTask;
        }

        public Task<bool> TrySpendPredictionTokenAsync(Campaign campaign, string demandKey, decimal value, CancellationToken cancellationToken)
        {
            if (campaign.PredictionTokens <= 0)
            {
                return Task.FromResult(false);
            }

            campaign.PredictionTokens--;
            campaign.RaceDemands[demandKey] = value;

            return Task.FromResult(true);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class FakeRecoveryLogRepository : IRecoveryLogRepository
    {
        public List<RecoveryLog> RecoveryLogs { get; } = [];

        public Task<IReadOnlyList<RecoveryLog>> ListAsync(Guid appUserId, CancellationToken cancellationToken)
        {
            IReadOnlyList<RecoveryLog> owned = RecoveryLogs.Where(r => r.AppUserId == appUserId).ToList();
            return Task.FromResult(owned);
        }

        public Task<IReadOnlyList<RecoveryLog>> ListInRangeAsync(Guid appUserId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken)
        {
            IReadOnlyList<RecoveryLog> inRange = RecoveryLogs
                .Where(r => r.AppUserId == appUserId && r.RecoveryDate >= fromDate && r.RecoveryDate <= toDate)
                .ToList();
            return Task.FromResult(inRange);
        }

        public Task AddAsync(RecoveryLog recoveryLog, CancellationToken cancellationToken)
        {
            RecoveryLogs.Add(recoveryLog);
            return Task.CompletedTask;
        }

        public Task<bool> DeleteAsync(long id, Guid appUserId, CancellationToken cancellationToken)
        {
            var removed = RecoveryLogs.RemoveAll(r => r.Id == id && r.AppUserId == appUserId);
            return Task.FromResult(removed > 0);
        }
    }

    private sealed class FakeAppUserRepository : IAppUserRepository
    {
        public List<AppUser> AppUsers { get; } = [];

        public Task<AppUser?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return Task.FromResult(AppUsers.FirstOrDefault(u => u.Id == id));
        }

        public Task<AppUser?> GetByEmailAsync(string email, CancellationToken cancellationToken)
        {
            return Task.FromResult(AppUsers.FirstOrDefault(u => u.Email == email));
        }

        public Task<AppUser?> GetByStravaAthleteIdAsync(long stravaAthleteId, CancellationToken cancellationToken)
        {
            return Task.FromResult(AppUsers.FirstOrDefault(u => u.StravaAthleteId == stravaAthleteId));
        }

        public Task<IReadOnlyList<Guid>> GetStravaSyncCandidateIdsAsync(DateOnly earliestCampaignEndDate, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<Guid>>([]);
        }

        public Task AddAsync(AppUser appUser, CancellationToken cancellationToken)
        {
            AppUsers.Add(appUser);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
