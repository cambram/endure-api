using Endure.Application.Common.Contracts;
using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.Strava.Commands;
using Endure.Application.Modules.Xp.Commands;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Users.Entities;
using MediatR;

namespace Endure.Tests;

[Collection("SharedTrailRunningPack")]
public sealed class LeadInTests
{
    private const long CampaignId = 1;
    private const long LeadInActivityId = 1;
    private const long CampaignActivityId = 2;
    private static readonly Guid AppUserId = Guid.NewGuid();
    private static readonly DateOnly StartDate = new(2026, 1, 5);

    private readonly CampaignProcessorTests.FakeCampaignRepository _campaignRepository = new();
    private readonly CampaignProcessorTests.FakeAppUserRepository _appUserRepository = new();
    private readonly CampaignProcessorTests.FakeStravaActivityRepository _stravaActivityRepository = new();
    private readonly CampaignProcessorTests.FakeActivityGameDataRepository _activityGameDataRepository = new();
    private readonly CampaignProcessorTests.FakeXpAwardRepository _xpAwardRepository = new();
    private readonly CampaignProcessorTests.FakeRecoveryLogRepository _recoveryLogRepository = new();
    private readonly FakeStravaActivityClient _stravaActivityClient = new();
    private readonly CorruptionInputsLoader _corruptionInputsLoader;

    public LeadInTests()
    {
        _appUserRepository.AppUser = new AppUser { Id = AppUserId, Timezone = "UTC", StravaAthleteId = 7 };

        _campaignRepository.Campaign = new Campaign
        {
            Id = CampaignId,
            AppUserId = AppUserId,
            ContentPackId = "trail-running",
            RaceDemands = new Dictionary<string, decimal> { ["DistanceKm"] = 50m, ["ElevationGainM"] = 3000m, ["PredictedRaceTimeMin"] = 480m },
            Class = "UltraNomad",
            StartDate = StartDate,
            EndDate = StartDate.AddDays(6)
        };

        _stravaActivityClient.Available.Add(Activity(LeadInActivityId, new DateTime(2025, 12, 20, 7, 0, 0, DateTimeKind.Utc)));
        _stravaActivityClient.Available.Add(Activity(CampaignActivityId, new DateTime(2026, 1, 6, 7, 0, 0, DateTimeKind.Utc)));
        _stravaActivityClient.Available.Add(Activity(3, new DateTime(2025, 12, 1, 7, 0, 0, DateTimeKind.Utc)));

        _corruptionInputsLoader = new CorruptionInputsLoader(
            _campaignRepository,
            _appUserRepository,
            _stravaActivityRepository,
            new CampaignProcessorTests.FakeXpConfigRepository(),
            _activityGameDataRepository,
            _recoveryLogRepository);
    }

    [Fact]
    public async Task ASyncFetches30DaysBeforeTheStartAndALeadInRunEarnsNothingAndIsNotInWeekOne()
    {
        var processHandler = new ProcessCampaignCommandHandler(
            _corruptionInputsLoader,
            _activityGameDataRepository,
            _xpAwardRepository,
            new CampaignProcessorTests.QueuedDiceRoller(10, 10, 10));

        var syncHandler = new SyncUserActivitiesCommandHandler(
            _appUserRepository,
            _campaignRepository,
            _stravaActivityRepository,
            _stravaActivityClient,
            new FakeStravaTokenProvider(),
            new ProcessSender(processHandler));

        var syncDto = await syncHandler.Handle(new SyncUserActivitiesCommand(AppUserId), CancellationToken.None);

        var expectedAfter = new DateTimeOffset(2025, 12, 6, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();

        Assert.Equal(expectedAfter, _stravaActivityClient.LastAfter);
        Assert.Equal(2, syncDto.ActivityCount);
        Assert.Equal([LeadInActivityId, CampaignActivityId], _stravaActivityRepository.Activities.Select(a => a.Id).Order());

        Assert.DoesNotContain(_xpAwardRepository.Awards, a => a.ActivityId == LeadInActivityId);
        Assert.Contains(_xpAwardRepository.Awards, a => a.ActivityId == CampaignActivityId);
        Assert.Equal([CampaignActivityId], _activityGameDataRepository.Rolls.Keys.ToArray());

        var inputs = await _corruptionInputsLoader.LoadAsync(AppUserId, CampaignId, CancellationToken.None);
        var weekOne = WeekSummaries.Build(inputs.Weeks[0], inputs.ActivitiesByDay, inputs.XpConfig, inputs.ContentPack, inputs.RecoveryOverrides);

        Assert.Equal([CampaignActivityId], inputs.Activities.Select(a => a.Id));
        Assert.Equal(1, weekOne.Sessions);
    }

    private static StravaActivity Activity(long id, DateTime startDate)
    {
        var activity = new StravaActivity
        {
            Id = id,
            Name = "Easy run",
            SportType = "Run",
            MovingTime = 2700,
            ElapsedTime = 2700,
            StartDate = startDate
        };

        return activity;
    }

    private sealed class FakeStravaActivityClient : IStravaActivityClient
    {
        public List<StravaActivity> Available { get; } = [];
        public long LastAfter { get; private set; }

        public Task<IReadOnlyList<StravaActivity>> GetActivitiesAsync(string accessToken, long afterEpochSeconds, long beforeEpochSeconds, int page, int perPage, CancellationToken cancellationToken)
        {
            LastAfter = afterEpochSeconds;

            IReadOnlyList<StravaActivity> activities = Available
                .Where(a => new DateTimeOffset(a.StartDate).ToUnixTimeSeconds() >= afterEpochSeconds && new DateTimeOffset(a.StartDate).ToUnixTimeSeconds() < beforeEpochSeconds)
                .ToList();

            return Task.FromResult(activities);
        }
    }

    private sealed class FakeStravaTokenProvider : IStravaTokenProvider
    {
        public Task<string> GetAccessTokenAsync(AppUser appUser, CancellationToken cancellationToken)
        {
            return Task.FromResult("token");
        }
    }

    private sealed class ProcessSender : ISender
    {
        private readonly ProcessCampaignCommandHandler _handler;

        public ProcessSender(ProcessCampaignCommandHandler handler)
        {
            _handler = handler;
        }

        public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            var response = await _handler.Handle((ProcessCampaignCommand)(object)request, cancellationToken);

            return (TResponse)(object)response;
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
            where TRequest : IRequest
        {
            throw new NotSupportedException();
        }

        public Task<object?> Send(object request, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }
}
