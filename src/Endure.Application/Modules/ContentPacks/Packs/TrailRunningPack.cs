namespace Endure.Application.Modules.ContentPacks.Packs;

public static class TrailRunningPack
{
    private static readonly string[] RunningSportTypes = ["Run", "TrailRun", "VirtualRun"];

    public static ContentPack Pack { get; } = new ContentPack
    {
        Id = "trail-running",
        Name = "Trail Running",
        Description = "Train for a trail race. Climbing earns Vertical.",
        EndXpPerMinute = 1m,
        EndActivityCap = new ActivityCap
        {
            Source = "EstimatedRaceMinutes",
            Factor = 0.55m,
            Floor = 90m,
            Ceiling = 360m,
            TailShare = 0.25m
        },
        DerivedMeasures =
        [
            new DerivedRaceMeasure
            {
                Key = "EstimatedRaceMinutes",
                Unit = "min",
                Terms =
                [
                    new DerivedRaceTerm { Demand = "DistanceKm", PerUnit = 4.5m },
                    new DerivedRaceTerm { Demand = "ElevationGainM", PerUnit = 0.045m },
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
                Description = "Climbing ability through elevation gain on running activities."
            }
        ],
        LevelWeights = new Dictionary<string, decimal>(),
        XpRules =
        [
            new XpRule
            {
                Kind = XpRuleKind.PerActivity,
                SportTypes = RunningSportTypes,
                Stat = "Vrt",
                Measure = Measure.ElevationM,
                Rate = 0.3m,
                // ASSUMPTION(M8-4): the VRT cap has a 1 m floor so a flat race (climb target 0) still has a valid cap. Review: confirm the floor, or give flat races no VRT cap.
                ActivityCap = new ActivityCap { Source = "Climb", Floor = 1m, TailShare = 0.25m }
            }
        ],
        Classes =
        [
            new ClassDefinition { Key = "MountainGoat", Name = "Mountain Goat", SuitedTo = "Steep races", BonusStat = "Vrt" },
            new ClassDefinition { Key = "UltraNomad", Name = "Ultra Nomad", SuitedTo = "Long, flatter races", BonusStat = "End" },
            new ClassDefinition { Key = "IronWarden", Name = "Iron Warden", SuitedTo = "Strength focus, injury-prone athletes", BonusStat = "Str" }
        ],
        ClassBonus = 0.10m,
        ClassSuggestion = new ClassSuggestionRule
        {
            Numerator = "ElevationGainM",
            Denominator = "DistanceKm",
            Threshold = 30m,
            ClassAtOrAbove = "MountainGoat",
            ClassBelow = "UltraNomad"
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
                Key = "PredictedRaceTimeMin",
                Label = "Predicted race time",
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
                Demand = "DistanceKm",
                AppliesTo = ["DistanceKm", "ElevationGainM", "EstimatedRaceMinutes"],
                Brackets =
                [
                    new TargetBracket { OverValue = 0m, TargetShare = 1.00m },
                    new TargetBracket { OverValue = 21m, TargetShare = 0.75m },
                    new TargetBracket { OverValue = 42.2m, TargetShare = 0.60m },
                    new TargetBracket { OverValue = 60m, TargetShare = 0.45m },
                    new TargetBracket { OverValue = 100m, TargetShare = 0.35m }
                ]
            }
        ],
        ReadinessParts =
        [
            new ReadinessPart
            {
                Key = "Distance",
                Description = "Your longest single run against the distance target.",
                Label = "Longest run",
                Kind = ReadinessPartKind.LongestSingle,
                SportTypes = RunningSportTypes,
                Measure = Measure.DistanceKm,
                TargetSource = "DistanceKm",
                TargetMultiplier = 1m
            },
            new ReadinessPart
            {
                Key = "Climb",
                Description = "Your biggest day of running climb against the climb target.",
                Label = "Biggest climb day",
                Kind = ReadinessPartKind.BiggestDay,
                SportTypes = RunningSportTypes,
                Measure = Measure.ElevationM,
                TargetSource = "ElevationGainM",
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
            },
            new ReadinessPart
            {
                Key = "Time",
                Description = "Your longest single run's moving time against the time-on-feet target.",
                Label = "Time on feet",
                Kind = ReadinessPartKind.LongestSingle,
                SportTypes = RunningSportTypes,
                Measure = Measure.MovingMinutes,
                TargetSource = "EstimatedRaceMinutes",
                TargetMultiplier = 1m
            }
        ],
        WeeklyIndicators =
        [
            new WeeklyIndicator
            {
                Kind = WeeklyIndicatorKind.LongSessionShare,
                SportTypes = RunningSportTypes,
                Measure = Measure.DistanceKm,
                MinSessions = 3,
                BandLow = 0.30m,
                BandHigh = 0.50m
            }
        ],
        CorruptionRules =
        [
            new CorruptionRule
            {
                Kind = CorruptionRuleKind.LongRunSpike,
                SportTypes = RunningSportTypes,
                Measure = Measure.MovingMinutes,
                MaxGrowth = 0.15m,
                LookbackDays = 30
            }
        ]
    };
}
