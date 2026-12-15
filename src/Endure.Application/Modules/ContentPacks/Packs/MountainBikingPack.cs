namespace Endure.Application.Modules.ContentPacks.Packs;

public static class MountainBikingPack
{
    private static readonly string[] RideSportTypes = ["Ride", "MountainBikeRide", "GravelRide", "VirtualRide"];
    private static readonly string[] RideAndRunSportTypes = ["Ride", "MountainBikeRide", "GravelRide", "VirtualRide", "Handcycle", "Velomobile", "Run", "TrailRun", "VirtualRun"];

    private static ActivityCap StageCap()
    {
        return new ActivityCap
        {
            Source = "EstimatedStageMinutes",
            Factor = 1m,
            Floor = 120m,
            Ceiling = 360m,
            TailShare = 0.25m
        };
    }

    public static ContentPack Pack { get; } = new ContentPack
    {
        Id = "mountain-biking",
        Name = "Mountain Biking",
        Description = "Train for a mountain bike race or stage race. Riding earns Grit and climbing earns Vertical.",
        EndXpPerMinute = 1m,
        EndActivityCap = StageCap(),
        DerivedMeasures =
        [
            new DerivedRaceMeasure
            {
                Key = "EstimatedStageMinutes",
                Unit = "min",
                Terms =
                [
                    new DerivedRaceTerm { Demand = "LongestStageKm", PerUnit = 2.25m },
                    new DerivedRaceTerm { Demand = "LongestStageClimbM", PerUnit = 0.0225m },
                    new DerivedRaceTerm { Demand = "PredictedRaceTimeMin", PerUnit = 0.25m }
                ]
            }
        ],
        PackStats =
        [
            new StatDefinition
            {
                Key = "Vrt",
                Abbreviation = "VRT",
                Name = "Vertical",
                Description = "Climbing ability through elevation gain on rides and runs."
            },
            new StatDefinition
            {
                Key = "Grt",
                Abbreviation = "GRT",
                Name = "Grit",
                Description = "Time spent on a mountain bike."
            }
        ],
        LevelWeights = new Dictionary<string, decimal>(),
        XpRules =
        [
            new XpRule
            {
                Kind = XpRuleKind.PerActivity,
                SportTypes = RideAndRunSportTypes,
                Stat = "Vrt",
                Measure = Measure.ElevationM,
                Rate = 0.3m,
                ActivityCap = new ActivityCap { Source = "Climb", Floor = 1m, TailShare = 0.25m }
            },
            new XpRule
            {
                Kind = XpRuleKind.PerActivity,
                SportTypes = ["MountainBikeRide"],
                Stat = "Grt",
                Measure = Measure.MovingMinutes,
                Rate = 2m,
                ActivityCap = StageCap()
            }
        ],
        Classes =
        [
            new ClassDefinition { Key = "HillCrusher", Name = "Hill Crusher", SuitedTo = "Steep races", BonusStat = "Vrt" },
            new ClassDefinition { Key = "TrailShredder", Name = "Trail Shredder", SuitedTo = "Technical, flowing races", BonusStat = "Grt" },
            new ClassDefinition { Key = "IronWarden", Name = "Iron Warden", SuitedTo = "Strength focus, injury-prone athletes", BonusStat = "Str" }
        ],
        ClassBonus = 0.10m,
        ClassSuggestion = new ClassSuggestionRule
        {
            Numerator = "ElevationGainM",
            Denominator = "DistanceKm",
            Threshold = 20m,
            ClassAtOrAbove = "HillCrusher",
            ClassBelow = "TrailShredder"
        },
        RaceDemands =
        [
            new RaceDemandDefinition
            {
                Key = "DistanceKm",
                Label = "Distance",
                Unit = "km",
                Min = 0.01m,
                Max = 9999.99m,
                IsRequired = true,
                IsPrediction = false
            },
            new RaceDemandDefinition
            {
                Key = "ElevationGainM",
                Label = "Elevation gain",
                Unit = "m",
                Min = 0m,
                Max = 2147483647m,
                Decimals = 0,
                IsRequired = true,
                IsPrediction = false
            },
            new RaceDemandDefinition
            {
                Key = "Stages",
                Label = "Stages",
                Unit = "stages",
                Min = 1m,
                Max = 30m,
                Decimals = 0,
                IsRequired = false,
                Default = 1m,
                IsPrediction = false
            },
            new RaceDemandDefinition
            {
                Key = "LongestStageKm",
                Label = "Longest stage distance",
                Unit = "km",
                Min = 0.01m,
                Max = 9999.99m,
                IsRequired = false,
                RequiredWhenKey = "Stages",
                RequiredWhenAbove = 1m,
                DefaultFromKey = "DistanceKm",
                AtMostKey = "DistanceKm",
                IsPrediction = false
            },
            new RaceDemandDefinition
            {
                Key = "LongestStageClimbM",
                Label = "Longest stage elevation gain",
                Unit = "m",
                Min = 0m,
                Max = 2147483647m,
                Decimals = 0,
                IsRequired = false,
                RequiredWhenKey = "Stages",
                RequiredWhenAbove = 1m,
                DefaultFromKey = "ElevationGainM",
                AtMostKey = "ElevationGainM",
                IsPrediction = false
            },
            new RaceDemandDefinition
            {
                Key = "PredictedRaceTimeMin",
                Label = "Predicted time (longest stage)",
                Unit = "min",
                Min = 1m,
                Max = 100000m,
                Decimals = 0,
                IsRequired = true,
                IsPrediction = true
            }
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
            new ReadinessPart
            {
                Key = "Distance",
                Description = "Your longest single ride against the stage distance target.",
                Label = "Longest ride",
                Kind = ReadinessPartKind.LongestSingle,
                SportTypes = RideSportTypes,
                Measure = Measure.DistanceKm,
                TargetSource = "LongestStageKm",
                TargetMultiplier = 1m
            },
            new ReadinessPart
            {
                Key = "Climb",
                Description = "Your biggest day of riding climb against the stage climb target.",
                Label = "Biggest climb day",
                Kind = ReadinessPartKind.BiggestDay,
                SportTypes = RideSportTypes,
                Measure = Measure.ElevationM,
                TargetSource = "LongestStageClimbM",
                TargetMultiplier = 1m
            },
            new ReadinessPart
            {
                Key = "Consistency",
                Description = "Qualifying weeks among the last 4 completed weeks.",
                Label = "Consistency",
                Kind = ReadinessPartKind.Consistency,
                SportTypes = [],
                TargetMultiplier = 1m
            }
        ],
        WeeklyIndicators =
        [
            new WeeklyIndicator
            {
                Kind = WeeklyIndicatorKind.BackToBackShare,
                SportTypes = RideSportTypes,
                Measure = Measure.MovingMinutes,
                MinSessions = 3,
                BandLow = 0.60m,
                BandHigh = 0.95m
            }
        ],
        CorruptionRules = []
    };
}
