using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.Campaigns.Queries;
using Endure.Application.Modules.ContentPacks.Packs;
using Endure.Application.Modules.Xp.Commands;
using Endure.Application.Modules.Xp.Queries;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Users.Entities;
using System.Reflection;

namespace Endure.Tests;

[Collection("SharedTrailRunningPack")]
public sealed class UtctBlockTests
{
    private const long CampaignId = 1;
    private static readonly Guid AppUserId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private const string Block = """
        2026-08-03,WeightTraining,3019,0,0
        2026-08-04,Run,3624,8707.6,84
        2026-08-05,Run,3608,9510.1,0
        2026-08-07,Run,3133,7111.2,109
        2026-08-09,Run,3812,10219.8,128
        2026-08-10,WeightTraining,3437,0,0
        2026-08-12,Run,4264,10750,0
        2026-08-14,Run,4186,8145.3,238
        2026-08-15,Run,6698,16601.4,261
        2026-08-17,WeightTraining,3393,0,0
        2026-08-18,Run,3740,10097.4,98
        2026-08-18,WeightTraining,3012,0,0
        2026-08-19,Run,4057,10926.4,0
        2026-08-20,WeightTraining,2926,0,0
        2026-08-22,Run,1451,4114.5,61
        2026-08-23,Run,7119,21211.4,288
        2026-08-24,WeightTraining,3395,0,0
        2026-08-25,Run,3699,9322.7,83
        2026-08-26,Run,3459,9599.3,0
        2026-08-27,WeightTraining,3735,0,0
        2026-08-28,Run,3593,9179.4,178
        2026-08-29,Run,3077,7378.2,106
        2026-08-30,TrailRun,4684,12227.5,205
        2026-08-31,WeightTraining,3488,0,0
        2026-09-01,Ride,3602,18627.6,0
        2026-09-02,Run,3765,10341,0
        2026-09-03,WeightTraining,3248,0,0
        2026-09-04,Run,3613,7705.8,371
        2026-09-06,Run,5622,12412.2,0
        2026-09-07,WeightTraining,3686,0,0
        2026-09-08,Run,3600,9293.3,136
        2026-09-09,Run,4063,10793.5,0
        2026-09-09,Run,1663,4676.7,42
        2026-09-11,Run,3606,9117.7,213
        2026-09-12,Run,3765,10013,132
        2026-09-13,TrailRun,5303,8843.7,302
        2026-09-13,TrailRun,3717,9014.5,152
        2026-09-14,WeightTraining,4153,0,0
        2026-09-15,Ride,3602,22403.5,0
        2026-09-16,Run,4126,11207.9,0
        2026-09-17,WeightTraining,3152,0,0
        2026-09-18,Run,3765,9339.7,124
        2026-09-20,TrailRun,7471,17140.5,580
        2026-09-22,Run,1702,4164.5,54
        2026-09-23,Run,761,1956.4,23
        2026-09-23,Run,1277,5022.4,53
        2026-09-25,Hike,8487,7711.5,545
        2026-09-28,WeightTraining,3714,0,0
        2026-09-29,Run,4905,12799.3,147
        2026-09-30,Run,4056,10000,0
        2026-10-01,Run,1800,4540,0
        2026-10-01,WeightTraining,2913,0,0
        2026-10-03,Run,13005,33013.6,356
        2026-10-05,WeightTraining,2238,0,0
        2026-10-06,Run,3602,9483.1,129
        2026-10-07,Run,2704,6191.5,0
        2026-10-08,Run,1244,3378.5,58
        2026-10-09,Run,902,2427.3,34
        2026-10-10,TrailRun,12417,26029.8,564
        2026-10-12,WeightTraining,3281,0,0
        2026-10-13,Run,3598,9325.1,136
        2026-10-14,Run,4501,13402.8,11
        2026-10-15,Ride,3733,19790.8,0
        2026-10-17,TrailRun,15574,30020.4,1399
        2026-10-20,WeightTraining,3632,0,0
        2026-10-21,Run,3606,8624.2,0
        2026-10-23,Run,3881,6420.4,335
        2026-10-24,TrailRun,3612,9625.2,129
        2026-10-24,StairStepper,1806,0,0
        2026-10-25,TrailRun,10405,17728.9,730
        2026-10-26,WeightTraining,3283,0,0
        2026-10-29,StairStepper,2723,0,0
        2026-10-30,Run,1535,4110.6,61
        2026-10-31,TrailRun,16436,27035.3,1565
        2026-10-31,Hike,3393,3012.7,166
        2026-11-01,TrailRun,4821,8501.8,474
        2026-11-03,WeightTraining,2586,0,0
        2026-11-04,Run,2894,8058.9,118
        2026-11-05,WeightTraining,3171,0,0
        2026-11-06,Run,3704,10275.8,198
        2026-11-07,TrailRun,5481,11016.5,376
        2026-11-08,Run,3606,9420,0
        2026-11-10,WeightTraining,3423,0,0
        2026-11-11,Run,3017,9015.9,10
        2026-11-12,WeightTraining,3603,0,0
        2026-11-13,Run,3262,8069.2,213
        2026-11-14,TrailRun,4820,10424,167
        2026-11-16,TrailRun,2574,6557.2,79
        2026-11-18,Run,990,3116.1,0
        2026-11-20,TrailRun,33024,56451.2,2767
        """;

    private readonly CampaignProcessorTests.FakeCampaignRepository _campaignRepository = new();
    private readonly CampaignProcessorTests.FakeAppUserRepository _appUserRepository = new();
    private readonly CampaignProcessorTests.FakeStravaActivityRepository _stravaActivityRepository = new();
    private readonly CampaignProcessorTests.FakeActivityGameDataRepository _activityGameDataRepository = new();
    private readonly CampaignProcessorTests.FakeXpAwardRepository _xpAwardRepository = new();
    private readonly CampaignProcessorTests.FakeRecoveryLogRepository _recoveryLogRepository = new();
    private readonly CampaignProcessorTests.FakeXpConfigRepository _xpConfigRepository = new();

    [Fact]
    public async Task UtctBlockLandsWithinOneLevelOfTheCalibrationTargets()
    {
        Seed();

        var classBonusField = typeof(Endure.Application.Modules.ContentPacks.ContentPack).GetField("<ClassBonus>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var classBonus = TrailRunningPack.Pack.ClassBonus;
        classBonusField.SetValue(TrailRunningPack.Pack, 0m);

        try
        {
            await ProcessAndAssertAsync();
        }
        finally
        {
            classBonusField.SetValue(TrailRunningPack.Pack, classBonus);
        }
    }

    private async Task ProcessAndAssertAsync()
    {

        var corruptionInputsLoader = new CorruptionInputsLoader(
            _campaignRepository,
            _appUserRepository,
            _stravaActivityRepository,
            _xpConfigRepository,
            _activityGameDataRepository,
            _recoveryLogRepository);

        var processHandler = new ProcessCampaignCommandHandler(corruptionInputsLoader, _activityGameDataRepository, _xpAwardRepository, new FixedDiceRoller());
        await processHandler.Handle(new ProcessCampaignCommand(AppUserId, CampaignId), CancellationToken.None);

        var characterHandler = new GetCharacterQueryHandler(_campaignRepository, _xpConfigRepository, _xpAwardRepository);
        var character = await characterHandler.Handle(new GetCharacterQuery(AppUserId, CampaignId), CancellationToken.None);

        var levels = character.Stats.ToDictionary(s => s.Abbreviation, s => s.Level);
        var summary = string.Join(", ", character.Stats.Select(s => $"{s.Abbreviation} {s.Level}")) + $", character {character.CharacterLevel}";

        Assert.True(Math.Abs(levels["END"] - 78) <= 1, summary);
        Assert.True(Math.Abs(levels["VRT"] - 73) <= 1, summary);
        Assert.True(Math.Abs(levels["STR"] - 68) <= 1, summary);
        Assert.True(Math.Abs(levels["CON"] - 74) <= 1, summary);
        Assert.True(Math.Abs(levels["WIS"] - 53) <= 1, summary);
        Assert.True(Math.Abs(character.CharacterLevel - 69) <= 1, summary);
    }

    private void Seed()
    {
        _appUserRepository.AppUser = new AppUser { Id = AppUserId, Timezone = "UTC" };

        _campaignRepository.Campaign = new Campaign
        {
            Id = CampaignId,
            AppUserId = AppUserId,
            RaceName = "UTCT 55",
            ContentPackId = "trail-running",
            RaceDemands = new Dictionary<string, decimal> { ["DistanceKm"] = 56.45m, ["ElevationGainM"] = 2767m, ["PredictedRaceTimeMin"] = 505m },
            Class = "UltraNomad",
            StartDate = new DateOnly(2026, 8, 3),
            EndDate = new DateOnly(2026, 11, 20)
        };

        var id = 0L;

        foreach (var line in Block.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            id++;
            var parts = line.Split(',');
            var startDate = DateTime.SpecifyKind(DateTime.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture).AddHours(7), DateTimeKind.Utc);
            var movingSeconds = int.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);

            _stravaActivityRepository.Activities.Add(new StravaActivity
            {
                Id = id,
                AppUserId = AppUserId,
                Name = "Activity",
                SportType = parts[1],
                Distance = decimal.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture),
                MovingTime = movingSeconds,
                ElapsedTime = movingSeconds,
                TotalElevationGain = decimal.Parse(parts[4], System.Globalization.CultureInfo.InvariantCulture),
                StartDate = startDate,
                StartDateLocal = startDate
            });
        }
    }

    private sealed class FixedDiceRoller : Endure.Application.Common.Contracts.IDiceRoller
    {
        public int RollD20()
        {
            return 10;
        }
    }
}
