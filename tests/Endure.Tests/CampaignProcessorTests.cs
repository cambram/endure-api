using Endure.Application.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Campaigns.Commands;
using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.Xp.Commands;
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

[Collection("SharedTrailRunningPack")]
public sealed class CampaignProcessorTests
{
    private const long CampaignId = 1;
    private static readonly Guid AppUserId = Guid.NewGuid();

    private readonly FakeCampaignRepository _campaignRepository = new();
    private readonly FakeAppUserRepository _appUserRepository = new();
    private readonly FakeStravaActivityRepository _stravaActivityRepository = new();
    private readonly FakeActivityGameDataRepository _activityGameDataRepository = new();
    private readonly FakeXpAwardRepository _xpAwardRepository = new();
    private readonly FakeRecoveryLogRepository _recoveryLogRepository = new();

    public CampaignProcessorTests()
    {
        _appUserRepository.AppUser = new AppUser { Id = AppUserId, Timezone = "UTC" };

        _campaignRepository.Campaign = new Campaign
        {
            Id = CampaignId,
            AppUserId = AppUserId,
            ContentPackId = "trail-running",
            RaceDemands = new Dictionary<string, decimal> { ["DistanceKm"] = 50m, ["ElevationGainM"] = 3000m, ["PredictedRaceTimeMin"] = 480m },
            Class = "UltraNomad",
            StartDate = new DateOnly(2026, 1, 5),
            EndDate = new DateOnly(2026, 1, 11)
        };

        _stravaActivityRepository.Activities.AddRange(
        [
            Activity(1, "Hill reps", "TrailRun", 3630, 455m, new DateTime(2026, 1, 5, 7, 0, 0, DateTimeKind.Utc)),
            Activity(2, "Easy run", "Run", 2700, 125m, new DateTime(2026, 1, 6, 7, 0, 0, DateTimeKind.Utc)),
            Activity(3, "Gym", "WeightTraining", 1800, 0m, new DateTime(2026, 1, 7, 7, 0, 0, DateTimeKind.Utc)),
            Activity(4, "Sauna", "Run", 1200, 0m, new DateTime(2026, 1, 7, 18, 0, 0, DateTimeKind.Utc)),
            Activity(5, "Stretch", "Yoga", 1800, 0m, new DateTime(2026, 1, 8, 7, 0, 0, DateTimeKind.Utc)),
            Activity(6, "After the race", "Run", 3600, 300m, new DateTime(2026, 1, 12, 7, 0, 0, DateTimeKind.Utc))
        ]);
    }

    [Fact]
    public async Task OneRunAwardsHandWorkedXpAndASecondRunInsertsNothing()
    {
        var firstRun = await Handler(new QueuedDiceRoller(20, 7, 1)).Handle(new ProcessCampaignCommand(AppUserId, CampaignId), CancellationToken.None);

        (long?, StatKey, int)[] expectedAwards =
        [
            (1, StatKey.End, 80),
            (1, new StatKey("Vrt"), 164),
            (2, StatKey.End, 50),
            (2, new StatKey("Vrt"), 38),
            (3, StatKey.Str, 72),
            (null, StatKey.Wis, 25),
            (null, StatKey.Con, 75),
            (null, StatKey.Wis, 60),
            (null, StatKey.Wis, 60)
        ];

        Assert.Equal(9, firstRun.AwardsInserted);
        Assert.Equal(expectedAwards, AwardSummary());
        Assert.Equal([1L, 2L, 3L], _activityGameDataRepository.Rolls.Keys.Order());

        var secondRun = await Handler(new QueuedDiceRoller()).Handle(new ProcessCampaignCommand(AppUserId, CampaignId), CancellationToken.None);

        Assert.Equal(0, secondRun.AwardsInserted);
        Assert.Equal(expectedAwards, AwardSummary());
    }

    [Fact]
    public async Task QualifyingWeeksEarnConForTheStreakAndAShortWeekResetsIt()
    {
        var startDate = new DateOnly(2026, 1, 5);
        _campaignRepository.Campaign!.StartDate = startDate;
        _campaignRepository.Campaign.EndDate = startDate.AddDays(7 * 7 - 1);
        _stravaActivityRepository.Activities.Clear();

        int[] sessionsPerWeek = [3, 3, 3, 3, 3, 2, 3];
        var id = 0L;

        for (var weekIndex = 0; weekIndex < sessionsPerWeek.Length; weekIndex++)
        {
            for (var session = 0; session < sessionsPerWeek[weekIndex]; session++)
            {
                id++;
                var day = startDate.AddDays(weekIndex * 7 + session);
                _stravaActivityRepository.Activities.Add(Activity(id, "Easy run", "Run", 2700, 0m, day.ToDateTime(new TimeOnly(7, 0), DateTimeKind.Utc)));
            }
        }

        await Handler(new QueuedDiceRoller(Enumerable.Repeat(10, 2 * (int)id).ToArray())).Handle(new ProcessCampaignCommand(AppUserId, CampaignId), CancellationToken.None);

        var conAwards = _xpAwardRepository.Awards
            .Where(a => a.Source == XpSource.ConWeek && a.Stat == StatKey.Con)
            .Select(a => (a.AwardDate, a.Xp))
            .ToArray();

        (DateOnly?, int)[] expectedConAwards =
        [
            (startDate, 75),
            (startDate.AddDays(7), 150),
            (startDate.AddDays(14), 225),
            (startDate.AddDays(21), 300),
            (startDate.AddDays(28), 300),
            (startDate.AddDays(42), 75)
        ];

        Assert.Equal(expectedConAwards, conAwards);
    }

    [Fact]
    public async Task AWeekWithFiveRestDaysEarnsWisForTheFirstTwo()
    {
        _stravaActivityRepository.Activities.Clear();
        _stravaActivityRepository.Activities.AddRange(
        [
            Activity(1, "Easy run", "Run", 2700, 0m, new DateTime(2026, 1, 6, 7, 0, 0, DateTimeKind.Utc)),
            Activity(2, "Long run", "TrailRun", 5400, 0m, new DateTime(2026, 1, 9, 7, 0, 0, DateTimeKind.Utc))
        ]);

        await Handler(new QueuedDiceRoller(10, 10)).Handle(new ProcessCampaignCommand(AppUserId, CampaignId), CancellationToken.None);

        var wisAwards = _xpAwardRepository.Awards
            .Where(a => a.Source == XpSource.RestDay && a.Stat == StatKey.Wis)
            .Select(a => (a.AwardDate, a.Xp))
            .ToArray();

        (DateOnly?, int)[] expectedWisAwards =
        [
            (new DateOnly(2026, 1, 5), 60),
            (new DateOnly(2026, 1, 7), 60)
        ];

        Assert.Equal(expectedWisAwards, wisAwards);
    }

    [Fact]
    public async Task ASaunaActivityAndALoggedIceBathOnOneDayEarnTwentyFiveWisNotFifty()
    {
        _recoveryLogRepository.Logs.Add(new RecoveryLog { AppUserId = AppUserId, RecoveryDate = new DateOnly(2026, 1, 7), Kind = RecoveryKind.IceBath });
        _recoveryLogRepository.Logs.Add(new RecoveryLog { AppUserId = AppUserId, RecoveryDate = new DateOnly(2026, 1, 9), Kind = RecoveryKind.Sauna });

        await Handler(new QueuedDiceRoller(10, 10, 10)).Handle(new ProcessCampaignCommand(AppUserId, CampaignId), CancellationToken.None);

        var recoveryAwards = _xpAwardRepository.Awards
            .Where(a => a.Source == XpSource.RecoveryDay)
            .Select(a => (a.Stat, a.AwardDate, a.Xp))
            .ToArray();

        (StatKey, DateOnly?, int)[] expectedRecoveryAwards =
        [
            (StatKey.Wis, new DateOnly(2026, 1, 7), 25),
            (StatKey.Wis, new DateOnly(2026, 1, 9), 25)
        ];

        Assert.Equal(expectedRecoveryAwards, recoveryAwards);
    }

    [Fact]
    public async Task ASessionOnTheDayAfterTheMeterHitsOneHundredEarnsHalfXpAndOneAfterARestDayEarnsFull()
    {
        _campaignRepository.Campaign!.EndDate = new DateOnly(2026, 3, 1);
        _stravaActivityRepository.Activities.Clear();
        _stravaActivityRepository.Activities.AddRange(
        [
            Activity(1, "Steady", "Run", 36000, 0m, new DateTime(2026, 1, 5, 7, 0, 0, DateTimeKind.Utc)),
            Activity(2, "Steady", "Run", 36000, 0m, new DateTime(2026, 1, 12, 7, 0, 0, DateTimeKind.Utc)),
            Activity(3, "Steady", "Run", 36000, 0m, new DateTime(2026, 1, 19, 7, 0, 0, DateTimeKind.Utc)),
            Activity(4, "Steady", "Run", 36000, 0m, new DateTime(2026, 1, 26, 7, 0, 0, DateTimeKind.Utc)),
            Activity(5, "Spike", "Run", 79200, 0m, new DateTime(2026, 2, 4, 7, 0, 0, DateTimeKind.Utc)),
            Activity(6, "Corrupted day", "Run", 2400, 0m, new DateTime(2026, 2, 9, 7, 0, 0, DateTimeKind.Utc)),
            Activity(7, "After a rest day", "Run", 2400, 0m, new DateTime(2026, 2, 11, 7, 0, 0, DateTimeKind.Utc))
        ]);

        await Handler(new QueuedDiceRoller(Enumerable.Repeat(10, 40).ToArray())).Handle(new ProcessCampaignCommand(AppUserId, CampaignId), CancellationToken.None);

        var enduranceXp = _xpAwardRepository.Awards
            .Where(a => a.Source == XpSource.Activity && a.Stat == StatKey.End)
            .ToDictionary(a => a.ActivityId!.Value, a => a.Xp);

        Assert.Equal(44, enduranceXp[7]);
        Assert.Equal(22, enduranceXp[6]);
    }

    [Fact]
    public async Task ARaceDayRunOf550MinutesEarns550EnduranceAndATrainingDayRunIsCapped()
    {
        _campaignRepository.Campaign!.Class = "IronWarden";
        _campaignRepository.Campaign.EndDate = new DateOnly(2026, 1, 11);
        _stravaActivityRepository.Activities.Clear();
        _stravaActivityRepository.Activities.AddRange(
        [
            Activity(1, "Long training run", "Run", 33000, 0m, new DateTime(2026, 1, 8, 7, 0, 0, DateTimeKind.Utc)),
            Activity(2, "The race", "Run", 33000, 0m, new DateTime(2026, 1, 11, 7, 0, 0, DateTimeKind.Utc))
        ]);

        await Handler(new QueuedDiceRoller(10, 10)).Handle(new ProcessCampaignCommand(AppUserId, CampaignId), CancellationToken.None);

        var enduranceXp = _xpAwardRepository.Awards
            .Where(a => a.Source == XpSource.Activity && a.Stat == StatKey.End)
            .ToDictionary(a => a.ActivityId!.Value, a => a.Xp);

        Assert.Equal(329, enduranceXp[1]);
        Assert.Equal(550, enduranceXp[2]);

        var secondRun = await Handler(new QueuedDiceRoller()).Handle(new ProcessCampaignCommand(AppUserId, CampaignId), CancellationToken.None);

        Assert.Equal(0, secondRun.AwardsInserted);
    }

    private ChangeRaceDemandCommandHandler ChangeHandler()
    {
        return new ChangeRaceDemandCommandHandler(_campaignRepository, _appUserRepository, new FakeXpConfigRepository());
    }

    private Task<Endure.Application.Modules.Campaigns.Dtos.CampaignDto> ChangePrediction(decimal value)
    {
        return ChangeHandler().Handle(new ChangeRaceDemandCommand(AppUserId, CampaignId, "PredictedRaceTimeMin", value), CancellationToken.None);
    }

    [Fact]
    public async Task TwoTokensAllowTwoPredictionChangesAndTheThirdIsAConflict()
    {
        _campaignRepository.Campaign!.RaceDemands["PredictedRaceTimeMin"] = 480m;
        _campaignRepository.Campaign.PredictionTokens = 2;
        _campaignRepository.Campaign.EndDate = new DateOnly(2100, 1, 1);

        var first = await ChangePrediction(500m);
        var second = await ChangePrediction(520m);

        Assert.Equal(1, first.PredictionTokens);
        Assert.Equal(0, second.PredictionTokens);
        Assert.Equal(520m, _campaignRepository.Campaign.RaceDemands["PredictedRaceTimeMin"]);

        async Task ThirdChange()
        {
            await ChangePrediction(540m);
        }

        await Assert.ThrowsAsync<ConflictException>(ThirdChange);
        Assert.Equal(520m, _campaignRepository.Campaign.RaceDemands["PredictedRaceTimeMin"]);
    }

    [Fact]
    public async Task ChangingTheDistanceOrAnOutOfRangePredictionIsRejectedAndSpendsNothing()
    {
        _campaignRepository.Campaign!.RaceDemands["PredictedRaceTimeMin"] = 480m;
        _campaignRepository.Campaign.PredictionTokens = 2;
        _campaignRepository.Campaign.EndDate = new DateOnly(2100, 1, 1);

        async Task ChangeDistance()
        {
            await ChangeHandler().Handle(new ChangeRaceDemandCommand(AppUserId, CampaignId, "DistanceKm", 60m), CancellationToken.None);
        }

        async Task ChangeToZero()
        {
            await ChangePrediction(0m);
        }

        await Assert.ThrowsAsync<ValidationException>(ChangeDistance);
        await Assert.ThrowsAsync<ValidationException>(ChangeToZero);
        Assert.Equal(2, _campaignRepository.Campaign.PredictionTokens);
        Assert.Equal(50m, _campaignRepository.Campaign.RaceDemands["DistanceKm"]);
    }

    [Fact]
    public async Task AnAwardWrittenBeforeAPredictionChangeKeepsItsValueAndLaterAwardsUseTheNewCap()
    {
        _campaignRepository.Campaign!.PredictionTokens = 1;
        _stravaActivityRepository.Activities.Add(Activity(7, "Long ride", "Ride", 300 * 60, 0m, new DateTime(2026, 1, 9, 7, 0, 0, DateTimeKind.Utc)));

        await Handler(new QueuedDiceRoller(Enumerable.Repeat(10, 20).ToArray())).Handle(new ProcessCampaignCommand(AppUserId, CampaignId), CancellationToken.None);
        var awardsBefore = AwardSummary();
        var firstRideXp = awardsBefore.Single(a => a.Item1 == 7 && a.Item2 == StatKey.End).Item3;

        var raceDay = _campaignRepository.Campaign.EndDate;
        _campaignRepository.Campaign.EndDate = new DateOnly(2100, 1, 1);

        await ChangePrediction(100m);

        _campaignRepository.Campaign.EndDate = raceDay;

        _stravaActivityRepository.Activities.Add(Activity(8, "Same long ride", "Ride", 300 * 60, 0m, new DateTime(2026, 1, 10, 7, 0, 0, DateTimeKind.Utc)));

        var rerun = await Handler(new QueuedDiceRoller(Enumerable.Repeat(10, 20).ToArray())).Handle(new ProcessCampaignCommand(AppUserId, CampaignId), CancellationToken.None);
        var awardsAfter = AwardSummary();
        var secondRideXp = awardsAfter.Single(a => a.Item1 == 8 && a.Item2 == StatKey.End).Item3;

        Assert.True(rerun.AwardsInserted > 0);
        Assert.Equal(awardsBefore.Where(a => a.Item1 is not null), awardsAfter.Where(a => a.Item1 is not null && a.Item1 != 8));
        Assert.True(secondRideXp < firstRideXp, $"{secondRideXp} should be below {firstRideXp}");
    }

    private ProcessCampaignCommandHandler Handler(IDiceRoller diceRoller)
    {
        var corruptionInputsLoader = new CorruptionInputsLoader(
            _campaignRepository,
            _appUserRepository,
            _stravaActivityRepository,
            new FakeXpConfigRepository(),
            _activityGameDataRepository,
            _recoveryLogRepository);

        return new ProcessCampaignCommandHandler(corruptionInputsLoader, _activityGameDataRepository, _xpAwardRepository, diceRoller);
    }

    private (long?, StatKey, int)[] AwardSummary()
    {
        return _xpAwardRepository.Awards
            .Select(a => (a.ActivityId, a.Stat, a.Xp))
            .ToArray();
    }

    private static StravaActivity Activity(long id, string name, string sportType, int movingTime, decimal elevationGain, DateTime startDate)
    {
        var activity = new StravaActivity
        {
            Id = id,
            AppUserId = AppUserId,
            Name = name,
            SportType = sportType,
            MovingTime = movingTime,
            ElapsedTime = movingTime * 2,
            TotalElevationGain = elevationGain,
            StartDate = startDate
        };

        return activity;
    }

    internal sealed class QueuedDiceRoller : IDiceRoller
    {
        private readonly Queue<int> _rolls;

        public QueuedDiceRoller(params int[] rolls)
        {
            _rolls = new Queue<int>(rolls);
        }

        public int RollD20()
        {
            return _rolls.Dequeue();
        }
    }

    internal sealed class FakeRecoveryLogRepository : IRecoveryLogRepository
    {
        public List<RecoveryLog> Logs { get; } = [];

        public Task<IReadOnlyList<RecoveryLog>> ListAsync(Guid appUserId, CancellationToken cancellationToken)
        {
            IReadOnlyList<RecoveryLog> logs = Logs.Where(l => l.AppUserId == appUserId).ToList();

            return Task.FromResult(logs);
        }

        public Task<IReadOnlyList<RecoveryLog>> ListInRangeAsync(Guid appUserId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken)
        {
            IReadOnlyList<RecoveryLog> logs = Logs
                .Where(l => l.AppUserId == appUserId && l.RecoveryDate >= fromDate && l.RecoveryDate <= toDate)
                .ToList();

            return Task.FromResult(logs);
        }

        public Task AddAsync(RecoveryLog recoveryLog, CancellationToken cancellationToken)
        {
            Logs.Add(recoveryLog);

            return Task.CompletedTask;
        }

        public Task<bool> DeleteAsync(long id, Guid appUserId, CancellationToken cancellationToken)
        {
            return Task.FromResult(false);
        }
    }

    internal sealed class FakeXpConfigRepository : IXpConfigRepository
    {
        public Task<XpConfig> GetAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(XpConfigConfiguration.CreateDefault());
        }
    }

    internal sealed class FakeXpAwardRepository : IXpAwardRepository
    {
        public List<XpAward> Awards { get; } = [];

        public Task<IReadOnlyList<XpAward>> ListByCampaignAsync(long campaignId, CancellationToken cancellationToken)
        {
            IReadOnlyList<XpAward> awards = Awards.Where(a => a.CampaignId == campaignId).ToList();

            return Task.FromResult(awards);
        }

        public Task<int> InsertAsync(IReadOnlyCollection<XpAward> awards, CancellationToken cancellationToken)
        {
            var inserted = 0;

            foreach (var award in awards)
            {
                var exists = Awards.Any(a =>
                    a.CampaignId == award.CampaignId
                    && a.Stat == award.Stat
                    && a.Source == award.Source
                    && a.ActivityId == award.ActivityId
                    && a.AwardDate == award.AwardDate);

                if (!exists)
                {
                    Awards.Add(award);
                    inserted++;
                }
            }

            return Task.FromResult(inserted);
        }
    }

    internal sealed class FakeActivityGameDataRepository : IActivityGameDataRepository
    {
        public Dictionary<long, int> Rolls { get; } = new();
        public Dictionary<long, bool> RecoveryOverrides { get; } = new();

        public Task<int?> GetRollAsync(long activityId, CancellationToken cancellationToken)
        {
            if (Rolls.TryGetValue(activityId, out var roll))
            {
                return Task.FromResult<int?>(roll);
            }

            return Task.FromResult<int?>(null);
        }

        public Task<IReadOnlyDictionary<long, ActivityGameData>> GetRollsAsync(IReadOnlyCollection<long> activityIds, CancellationToken cancellationToken)
        {
            IReadOnlyDictionary<long, ActivityGameData> rolls = Rolls
                .Where(r => activityIds.Contains(r.Key))
                .ToDictionary(r => r.Key, r => new ActivityGameData { ActivityId = r.Key, D20Roll = r.Value });

            return Task.FromResult(rolls);
        }

        public Task<IReadOnlyDictionary<long, bool>> GetRecoveryOverridesAsync(IReadOnlyCollection<long> activityIds, CancellationToken cancellationToken)
        {
            IReadOnlyDictionary<long, bool> recoveryOverrides = RecoveryOverrides
                .Where(r => activityIds.Contains(r.Key))
                .ToDictionary(r => r.Key, r => r.Value);

            return Task.FromResult(recoveryOverrides);
        }

        public Task SetRecoveryOverrideAsync(long activityId, bool? recoveryOverride, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task<int> SaveRollAsync(long activityId, int d20Roll, int? d20DroppedRoll, CancellationToken cancellationToken)
        {
            Rolls[activityId] = d20Roll;

            return Task.FromResult(d20Roll);
        }
    }

    internal sealed class FakeStravaActivityRepository : IStravaActivityRepository
    {
        public List<StravaActivity> Activities { get; } = [];

        public Task<IReadOnlyList<StravaActivity>> ListInWindowAsync(Guid appUserId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
        {
            IReadOnlyList<StravaActivity> activities = Activities
                .Where(a => a.AppUserId == appUserId && a.StartDate >= fromUtc && a.StartDate < toUtc)
                .OrderByDescending(a => a.StartDate)
                .ToList();

            return Task.FromResult(activities);
        }

        public Task<StravaActivity?> GetByIdAsync(long id, Guid appUserId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Activities.FirstOrDefault(a => a.Id == id && a.AppUserId == appUserId));
        }

        public Task UpsertAsync(IReadOnlyCollection<StravaActivity> activities, CancellationToken cancellationToken)
        {
            Activities.RemoveAll(a => activities.Any(u => u.Id == a.Id));
            Activities.AddRange(activities);

            return Task.CompletedTask;
        }
    }

    internal sealed class FakeCampaignRepository : ICampaignRepository
    {
        public Campaign? Campaign { get; set; }

        public Task<Campaign?> GetByIdAsync(long id, Guid appUserId, CancellationToken cancellationToken)
        {
            if (Campaign is not null && Campaign.Id == id && Campaign.AppUserId == appUserId)
            {
                return Task.FromResult<Campaign?>(Campaign);
            }

            return Task.FromResult<Campaign?>(null);
        }

        public Task<Campaign?> GetActiveAsync(Guid appUserId, DateOnly today, CancellationToken cancellationToken)
        {
            return Task.FromResult(Campaign);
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
            return Task.FromResult(false);
        }

        public Task AddAsync(Campaign campaign, CancellationToken cancellationToken)
        {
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

    internal sealed class FakeAppUserRepository : IAppUserRepository
    {
        public AppUser? AppUser { get; set; }

        public Task<AppUser?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return Task.FromResult(AppUser);
        }

        public Task<AppUser?> GetByEmailAsync(string email, CancellationToken cancellationToken)
        {
            return Task.FromResult<AppUser?>(null);
        }

        public Task<AppUser?> GetByStravaAthleteIdAsync(long stravaAthleteId, CancellationToken cancellationToken)
        {
            return Task.FromResult<AppUser?>(null);
        }

        public Task<IReadOnlyList<Guid>> GetStravaSyncCandidateIdsAsync(DateOnly earliestCampaignEndDate, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<Guid>>([]);
        }

        public Task AddAsync(AppUser appUser, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
