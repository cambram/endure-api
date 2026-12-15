using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.ContentPacks.Packs;
using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Tests;

public sealed class StageRaceTests
{
    private static readonly DateOnly RaceDate = new(2026, 5, 10);

    private static readonly ContentPack StagePack = TrailRunningPack.Pack with
    {
        RaceDemands =
        [
            Demand("DistanceKm", true),
            Demand("ElevationGainM", true),
            new RaceDemandDefinition { Key = "Stages", Label = "Stages", Unit = "stages", Min = 1m, Max = 30m, Decimals = 0, IsRequired = false, Default = 1m, IsPrediction = false },
            new RaceDemandDefinition { Key = "LongestStageKm", Label = "Longest stage distance", Unit = "km", Min = 0.01m, Max = 9999.99m, IsRequired = false, RequiredWhenKey = "Stages", RequiredWhenAbove = 1m, DefaultFromKey = "DistanceKm", AtMostKey = "DistanceKm", IsPrediction = false },
            new RaceDemandDefinition { Key = "LongestStageClimbM", Label = "Longest stage elevation gain", Unit = "m", Min = 0m, Max = 2147483647m, Decimals = 0, IsRequired = false, RequiredWhenKey = "Stages", RequiredWhenAbove = 1m, DefaultFromKey = "ElevationGainM", AtMostKey = "ElevationGainM", IsPrediction = false },
            Demand("PredictedRaceTimeMin", true)
        ],
        TargetBrackets =
        [
            new TargetBracketTable
            {
                Demand = "LongestStageKm",
                AppliesTo = ["LongestStageKm", "LongestStageClimbM"],
                Brackets =
                [
                    new TargetBracket { OverValue = 0m, TargetShare = 1.00m },
                    new TargetBracket { OverValue = 100m, TargetShare = 0.80m },
                    new TargetBracket { OverValue = 160m, TargetShare = 0.65m }
                ]
            }
        ],
        ReadinessParts =
        [
            Part("StageKm", "LongestStageKm"),
            Part("StageClimb", "LongestStageClimbM")
        ]
    };

    [Fact]
    public void AThreeStageRaceTargetsItsLongestStageAtOneHundredPercent()
    {
        var demands = Validate(Submitted(271m, 4275m, 3m, 97.9m, 1633m));

        var targets = CampaignRules.TrainingTargets(demands, StagePack);

        Assert.Equal(97.9m, targets.Single(t => t.Key == "StageKm").Value);
        Assert.Equal(1633m, targets.Single(t => t.Key == "StageClimb").Value);
    }

    [Fact]
    public void AOneStageRaceDefaultsTheLongestStageToTheWholeRace()
    {
        var demands = Validate(Submitted(120m, 2000m, null, null, null));

        Assert.Equal(1m, demands["Stages"]);
        Assert.Equal(120m, demands["LongestStageKm"]);
        Assert.Equal(2000m, demands["LongestStageClimbM"]);
        Assert.Equal(96m, CampaignRules.TrainingTargets(demands, StagePack).Single(t => t.Key == "StageKm").Value);
    }

    [Fact]
    public void AStageRaceMustNameItsLongestStage()
    {
        Assert.Throws<ValidationException>(ValidateMissingLongestStage);
    }

    private static void ValidateMissingLongestStage()
    {
        Validate(Submitted(271m, 4275m, 3m, null, null));
    }

    [Fact]
    public void ALongestStageLongerThanTheRaceIsRejected()
    {
        Assert.Throws<ValidationException>(ValidateTooLongStage);
    }

    private static void ValidateTooLongStage()
    {
        Validate(Submitted(271m, 4275m, 3m, 300m, 1633m));
    }

    [Fact]
    public void EveryDayOfAStageRaceIsARaceDayAndTheDayBeforeIsNot()
    {
        var campaign = new Campaign { EndDate = RaceDate, RaceDemands = new Dictionary<string, decimal> { ["Stages"] = 3m } };

        Assert.True(CampaignRules.IsRaceDay(RaceDate.AddDays(-2), campaign));
        Assert.True(CampaignRules.IsRaceDay(RaceDate, campaign));
        Assert.False(CampaignRules.IsRaceDay(RaceDate.AddDays(-3), campaign));
    }

    [Fact]
    public void ARideTwoDaysBeforeTheRaceDateOfAThreeStageRaceIsUncapped()
    {
        var campaign = new Campaign { EndDate = RaceDate, RaceDemands = Validate(Submitted(271m, 4275m, 3m, 97.9m, 1633m)) };
        var earning = new StatEarning { Stat = StatKey.End, Quantity = 600m, Rate = 1m, Cap = StagePack.EndActivityCap };
        var stageDay = RaceDate.AddDays(-2);
        var trainingDay = RaceDate.AddDays(-3);

        Assert.Equal(600m, ActivityCaps.CappedBaseXp(earning, campaign, StagePack, CampaignRules.IsRaceDay(stageDay, campaign)));
        Assert.True(ActivityCaps.CappedBaseXp(earning, campaign, StagePack, CampaignRules.IsRaceDay(trainingDay, campaign)) < 600m);
    }

    private static Dictionary<string, decimal> Validate(Dictionary<string, decimal?> submitted)
    {
        return RaceDemandValidator.Validate(StagePack, submitted);
    }

    private static Dictionary<string, decimal?> Submitted(decimal km, decimal climb, decimal? stages, decimal? stageKm, decimal? stageClimb)
    {
        return new Dictionary<string, decimal?>
        {
            ["DistanceKm"] = km,
            ["ElevationGainM"] = climb,
            ["Stages"] = stages,
            ["LongestStageKm"] = stageKm,
            ["LongestStageClimbM"] = stageClimb,
            ["PredictedRaceTimeMin"] = 344m
        };
    }

    private static RaceDemandDefinition Demand(string key, bool required)
    {
        return new RaceDemandDefinition { Key = key, Label = key, Unit = "u", Min = 0m, Max = 100000m, IsRequired = required, IsPrediction = false };
    }

    private static ReadinessPart Part(string key, string source)
    {
        return new ReadinessPart { Key = key, Label = key, Description = key, Kind = ReadinessPartKind.LongestSingle, SportTypes = [], Measure = Measure.DistanceKm, TargetSource = source, TargetMultiplier = 1m };
    }
}
