using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Endure.Application.Common.Contracts;
using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.Campaigns.Queries;
using Endure.Application.Modules.Xp.Commands;
using Endure.Application.Modules.Xp.Queries;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Recovery.Entities;
using Endure.Domain.Modules.Users.Entities;

namespace Endure.Tests;

[Collection("SharedTrailRunningPack")]
public sealed class GoldenMasterTests
{
    private const string RecordVariable = "ENDURE_RECORD_GOLDEN_MASTER";
    private const long CampaignId = 1;
    private static readonly Guid AppUserId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly DateOnly StartDate = new(2026, 1, 5);
    private static readonly DateOnly EndDate = new(2026, 3, 15);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CampaignProcessorTests.FakeCampaignRepository _campaignRepository = new();
    private readonly CampaignProcessorTests.FakeAppUserRepository _appUserRepository = new();
    private readonly CampaignProcessorTests.FakeStravaActivityRepository _stravaActivityRepository = new();
    private readonly CampaignProcessorTests.FakeActivityGameDataRepository _activityGameDataRepository = new();
    private readonly CampaignProcessorTests.FakeXpAwardRepository _xpAwardRepository = new();
    private readonly CampaignProcessorTests.FakeRecoveryLogRepository _recoveryLogRepository = new();
    private readonly CampaignProcessorTests.FakeXpConfigRepository _xpConfigRepository = new();

    [Theory]
    [InlineData("UltraNomad")]
    [InlineData("MountainGoat")]
    [InlineData("IronWarden")]
    public async Task TrailRunningCampaignKeepsEveryNumber(string characterClass)
    {
        Seed(characterClass);

        var corruptionInputsLoader = new CorruptionInputsLoader(
            _campaignRepository,
            _appUserRepository,
            _stravaActivityRepository,
            _xpConfigRepository,
            _activityGameDataRepository,
            _recoveryLogRepository);

        var processHandler = new ProcessCampaignCommandHandler(corruptionInputsLoader, _activityGameDataRepository, _xpAwardRepository, new CyclingDiceRoller());
        await processHandler.Handle(new ProcessCampaignCommand(AppUserId, CampaignId), CancellationToken.None);

        var awards = _xpAwardRepository.Awards
            .Select(a => new { a.ActivityId, Stat = a.Stat.ToString(), a.Source, a.AwardDate, a.Xp })
            .ToList();

        var characterHandler = new GetCharacterQueryHandler(_campaignRepository, _xpConfigRepository, _xpAwardRepository);
        var character = await characterHandler.Handle(new GetCharacterQuery(AppUserId, CampaignId), CancellationToken.None);

        var weeksHandler = new GetCampaignWeeksQueryHandler(corruptionInputsLoader, _xpAwardRepository);
        var weeks = await weeksHandler.Handle(new GetCampaignWeeksQuery(AppUserId, CampaignId), CancellationToken.None);

        var corruptionHandler = new GetCampaignCorruptionQueryHandler(corruptionInputsLoader);
        var corruption = await corruptionHandler.Handle(new GetCampaignCorruptionQuery(AppUserId, CampaignId), CancellationToken.None);

        var bossHandler = new GetCampaignBossQueryHandler(corruptionInputsLoader);
        var boss = await bossHandler.Handle(new GetCampaignBossQuery(AppUserId, CampaignId), CancellationToken.None);

        var campaignDto = CampaignDtoBuilder.Build(_campaignRepository.Campaign!, new DateOnly(2026, 2, 1), await _xpConfigRepository.GetAsync(CancellationToken.None));

        var folder = Path.Combine(GoldenMasterFolder(), characterClass.ToString());

        Check(folder, "xp-awards.json", awards);
        Check(folder, "character.json", character);
        Check(folder, "weeks.json", weeks);
        Check(folder, "corruption.json", corruption);
        Check(folder, "boss.json", boss);
        Check(folder, "campaign.json", campaignDto);
    }

    private static void Check(string folder, string fileName, object value)
    {
        var path = Path.Combine(folder, fileName);
        var actual = JsonSerializer.Serialize(value, JsonOptions).ReplaceLineEndings("\n") + "\n";

        if (Environment.GetEnvironmentVariable(RecordVariable) == "1")
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(path, actual);

            return;
        }

        Assert.True(File.Exists(path), $"Missing golden master file {path}. Set {RecordVariable}=1 to record it.");

        var expected = File.ReadAllText(path).ReplaceLineEndings("\n");

        Assert.Equal(expected, actual);
    }

    private static string GoldenMasterFolder([CallerFilePath] string testFilePath = "")
    {
        return Path.Combine(Path.GetDirectoryName(testFilePath)!, "GoldenMaster");
    }

    private void Seed(string characterClass)
    {
        _appUserRepository.AppUser = new AppUser { Id = AppUserId, Timezone = "UTC" };

        _campaignRepository.Campaign = new Campaign
        {
            Id = CampaignId,
            AppUserId = AppUserId,
            RaceName = "Golden 50K",
            ContentPackId = "trail-running",
            RaceDemands = new Dictionary<string, decimal> { ["DistanceKm"] = 50m, ["ElevationGainM"] = 3000m, ["PredictedRaceTimeMin"] = 480m },
            Class = characterClass,
            StartDate = StartDate,
            EndDate = EndDate
        };

        var activities = _stravaActivityRepository.Activities;

        activities.Add(Activity(1, "Before the campaign", "Run", 60, 10, 100, "2026-01-04"));

        activities.Add(Activity(2, "Hill reps", "TrailRun", 60, 10, 300, "2026-01-05"));
        activities.Add(Activity(3, "Easy run", "Run", 45, 7, 50, "2026-01-07"));
        activities.Add(Activity(4, "Gym", "WeightTraining", 40, 0, 0, "2026-01-09"));
        activities.Add(Activity(5, "Long ride", "Ride", 90, 40, 400, "2026-01-11"));

        activities.Add(Activity(6, "Tempo", "Run", 50, 9, 80, "2026-01-13"));
        activities.Add(Activity(7, "Trail climb", "TrailRun", 70, 14, 500, "2026-01-15"));
        activities.Add(Activity(8, "Pool", "Swim", 40, 2, 0, "2026-01-17"));
        activities.Add(Activity(9, "Walk in the hills", "Hike", 120, 8, 600, "2026-01-18"));

        activities.Add(Activity(10, "Sauna", "Run", 20, 0, 0, "2026-01-19"));
        activities.Add(Activity(11, "Steady", "Run", 60, 10, 120, "2026-01-20"));
        activities.Add(Activity(12, "Strength", "WeightTraining", 45, 0, 0, "2026-01-21"));
        activities.Add(Activity(13, "Long trail run", "TrailRun", 120, 22, 1100, "2026-01-24"));

        activities.Add(Activity(14, "Easy run", "Run", 45, 7, 60, "2026-01-28"));
        activities.Add(Activity(15, "Easy spin", "Ride", 60, 20, 100, "2026-01-29"));
        activities.Add(Activity(16, "Stretch", "Yoga", 30, 0, 0, "2026-01-30"));
        activities.Add(Activity(17, "Easy run", "Run", 50, 8, 90, "2026-01-31"));

        activities.Add(Activity(18, "Monday run", "Run", 90, 14, 200, "2026-02-02"));
        activities.Add(Activity(19, "Big trail day", "TrailRun", 120, 20, 900, "2026-02-03"));
        activities.Add(Activity(20, "Big ride", "Ride", 180, 80, 800, "2026-02-04"));
        activities.Add(Activity(21, "Thursday run", "Run", 90, 14, 150, "2026-02-05"));
        activities.Add(Activity(22, "Peak long run", "TrailRun", 300, 32, 900, "2026-02-07"));
        activities.Add(Activity(23, "Sunday ride", "Ride", 240, 100, 1000, "2026-02-08"));

        activities.Add(Activity(24, "Corrupted day", "Run", 60, 10, 100, "2026-02-09"));
        activities.Add(Activity(25, "After a rest day", "TrailRun", 60, 9, 250, "2026-02-11"));
        activities.Add(Activity(26, "Friday run", "Run", 45, 7, 60, "2026-02-13"));
        activities.Add(Activity(27, "Strength", "WeightTraining", 40, 0, 0, "2026-02-14"));

        activities.Add(Activity(28, "Monday run", "Run", 50, 8, 70, "2026-02-16"));
        activities.Add(Activity(29, "Hilly trail", "TrailRun", 80, 15, 600, "2026-02-18"));
        activities.Add(Activity(30, "Pool", "Swim", 45, 2, 0, "2026-02-20"));
        activities.Add(Activity(31, "Sauna run", "Run", 30, 5, 20, "2026-02-21"));
        activities.Add(Activity(32, "Sunday ride", "Ride", 100, 45, 300, "2026-02-22"));

        activities.Add(Activity(33, "Run", "Run", 45, 7, 60, "2026-02-24"));
        activities.Add(Activity(34, "Trail run", "TrailRun", 60, 10, 400, "2026-02-26"));
        activities.Add(Activity(35, "Run", "Run", 60, 10, 80, "2026-02-28"));
        activities.Add(Activity(36, "Treadmill", "VirtualRun", 30, 5, 0, "2026-03-01"));

        activities.Add(Activity(37, "Taper run", "Run", 30, 5, 40, "2026-03-03"));
        activities.Add(Activity(38, "Taper run", "Run", 30, 5, 40, "2026-03-05"));
        activities.Add(Activity(39, "Taper trail", "TrailRun", 40, 6, 150, "2026-03-07"));

        activities.Add(Activity(40, "Shakeout", "Run", 20, 3, 20, "2026-03-09"));
        activities.Add(Activity(41, "Shakeout", "Run", 20, 3, 20, "2026-03-10"));
        activities.Add(Activity(42, "Shakeout", "Run", 20, 3, 20, "2026-03-11"));
        activities.Add(Activity(43, "Shakeout", "Run", 20, 3, 20, "2026-03-12"));
        activities.Add(Activity(44, "Shakeout", "Run", 20, 3, 20, "2026-03-13"));
        activities.Add(Activity(45, "Shakeout", "Run", 20, 3, 20, "2026-03-14"));

        activities.Add(Activity(47, "Race day", "TrailRun", 330, 50, 3000, "2026-03-15"));

        activities.Add(Activity(46, "After the race", "Run", 60, 10, 300, "2026-03-16"));

        _activityGameDataRepository.RecoveryOverrides[15] = true;
        _activityGameDataRepository.RecoveryOverrides[31] = false;

        _recoveryLogRepository.Logs.Add(NewRecoveryLog(new DateOnly(2026, 1, 19), RecoveryKind.IceBath));
        _recoveryLogRepository.Logs.Add(NewRecoveryLog(new DateOnly(2026, 1, 22), RecoveryKind.Sauna));
        _recoveryLogRepository.Logs.Add(NewRecoveryLog(new DateOnly(2026, 2, 15), RecoveryKind.IceBath));
    }

    private static StravaActivity Activity(long id, string name, string sportType, int minutes, int distanceKm, int elevationGainM, string date)
    {
        var startDate = DateTime.SpecifyKind(DateTime.Parse(date, System.Globalization.CultureInfo.InvariantCulture).AddHours(7), DateTimeKind.Utc);

        var activity = new StravaActivity
        {
            Id = id,
            AppUserId = AppUserId,
            Name = name,
            SportType = sportType,
            Distance = distanceKm * 1000m,
            MovingTime = minutes * 60,
            ElapsedTime = minutes * 60 + 300,
            TotalElevationGain = elevationGainM,
            StartDate = startDate,
            StartDateLocal = startDate
        };

        return activity;
    }

    private static RecoveryLog NewRecoveryLog(DateOnly recoveryDate, RecoveryKind kind)
    {
        var recoveryLog = new RecoveryLog
        {
            AppUserId = AppUserId,
            RecoveryDate = recoveryDate,
            Kind = kind
        };

        return recoveryLog;
    }

    private sealed class CyclingDiceRoller : IDiceRoller
    {
        private static readonly int[] Rolls = [10, 20, 1, 15, 7, 12, 3, 18, 9, 14, 5, 20, 2, 11, 8, 16, 1, 13, 6, 19];

        private int _next;

        public int RollD20()
        {
            var roll = Rolls[_next % Rolls.Length];
            _next++;

            return roll;
        }
    }
}
