namespace Endure.Application.Modules.ContentPacks.Packs;

public static class RoadRunningPack
{
    private static readonly string[] RunningSportTypes = ["Run", "TrailRun", "VirtualRun"];

    public static ContentPack Pack { get; } = new ContentPack
    {
        Id = "road-running",
        Name = "Road Running",
        Description = "Train for a road race of any distance. Running faster at a lower heart rate earns Speed.",
        EndXpPerMinute = 1m,
        EndActivityCap = new ActivityCap
        {
            Source = "DistanceKm",
            Factor = 4.5m,
            AlternativeSource = "PredictedRaceTimeMin",
            AlternativeFactor = 0.7m,
            Floor = 75m,
            Ceiling = 210m,
            TailShare = 0.25m
        },
        PackStats =
        [
            new StatDefinition
            {
                Key = "Spd",
                Abbreviation = "SPD",
                Name = "Speed",
                Description = "Running faster, and at a lower heart rate, than similar runs earlier in the campaign."
            }
        ],
        LevelWeights = new Dictionary<string, decimal>(),
        XpRules =
        [
            new XpRule
            {
                Kind = XpRuleKind.Efficiency,
                SportTypes = RunningSportTypes,
                Stat = "Spd",
                Measure = Measure.DistanceKm,
                Rate = 1000m,
                DistanceBandsKm = [3m, 7m, 12m, 18m, 25m, 35m]
            }
        ],
        Classes =
        [
            new ClassDefinition { Key = "RoadRanger", Name = "Road Ranger", SuitedTo = "Long races", BonusStat = "End" },
            new ClassDefinition { Key = "SwiftBlade", Name = "Swift Blade", SuitedTo = "Short races", BonusStat = "Spd" },
            new ClassDefinition { Key = "IronWarden", Name = "Iron Warden", SuitedTo = "Strength focus, injury-prone athletes", BonusStat = "Str" }
        ],
        ClassBonus = 0.10m,
        ClassSuggestion = new ClassSuggestionRule
        {
            Numerator = "DistanceKm",
            Threshold = 21.1m,
            ClassAtOrAbove = "RoadRanger",
            ClassBelow = "SwiftBlade"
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
                IsRequired = false,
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
                AppliesTo = ["DistanceKm"],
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
                Key = "Week",
                Description = "Your biggest week of running distance against 2.5 times the distance target.",
                Label = "Peak week",
                Kind = ReadinessPartKind.BiggestWeek,
                SportTypes = RunningSportTypes,
                Measure = Measure.DistanceKm,
                TargetSource = "DistanceKm",
                TargetMultiplier = 2.5m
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
                Measure = Measure.DistanceKm,
                MaxGrowth = 0.15m,
                LookbackDays = 30
            }
        ]
    };
}
