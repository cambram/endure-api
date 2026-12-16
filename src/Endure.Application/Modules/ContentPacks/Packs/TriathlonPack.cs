namespace Endure.Application.Modules.ContentPacks.Packs;

public static class TriathlonPack
{
    private static readonly string[] SwimSportTypes = ["Swim"];

    private static ActivityCap DisciplineCap(string targetKey)
    {
        return new ActivityCap
        {
            Source = targetKey,
            Floor = 0.1m,
            Decimals = 2,
            TailShare = 0.25m
        };
    }

    public static ContentPack Pack { get; } = new ContentPack
    {
        Id = "triathlon",
        Name = "Triathlon",
        Description = "Train for a triathlon. Each discipline earns its own stat, and running straight off the bike earns Brick.",
        EndXpPerMinute = 0.8m,
        EndActivityCap = new ActivityCap
        {
            Source = "EstimatedRaceMinutes",
            Factor = 0.6m,
            Floor = 120m,
            Ceiling = 420m,
            TailShare = 0.25m
        },
        DistanceDemandKeys = ["SwimKm", "BikeKm", "RunKm"],
        DerivedMeasures =
        [
            new DerivedRaceMeasure
            {
                Key = "EstimatedRaceMinutes",
                Unit = "min",
                Terms =
                [
                    new DerivedRaceTerm { Demand = "SwimKm", PerUnit = 15m },
                    new DerivedRaceTerm { Demand = "BikeKm", PerUnit = 1.65m },
                    new DerivedRaceTerm { Demand = "RunKm", PerUnit = 4.5m },
                    new DerivedRaceTerm { Demand = "PredictedRaceTimeMin", PerUnit = 0.25m }
                ]
            }
        ],
        PackStats =
        [
            new StatDefinition
            {
                Key = "Swm",
                Abbreviation = "SWM",
                Name = "Swim",
                Description = "Distance swum."
            },
            new StatDefinition
            {
                Key = "Bik",
                Abbreviation = "BIK",
                Name = "Bike",
                Description = "Distance ridden on non-electric bikes."
            },
            new StatDefinition
            {
                Key = "Run",
                Abbreviation = "RUN",
                Name = "Run",
                Description = "Distance run."
            },
            new StatDefinition
            {
                Key = "Brk",
                Abbreviation = "BRK",
                Name = "Brick",
                Description = "Running straight off the bike."
            }
        ],
        LevelWeights = new Dictionary<string, decimal>
        {
            ["Str"] = 0.25m,
            ["Con"] = 0.25m,
            ["Wis"] = 0.25m,
            ["Brk"] = 0.25m
        },
        XpRules =
        [
            new XpRule
            {
                Kind = XpRuleKind.PerActivity,
                SportTypes = SwimSportTypes,
                Stat = "Swm",
                Measure = Measure.DistanceKm,
                Rate = 93m,
                ActivityCap = DisciplineCap("Swim")
            },
            new XpRule
            {
                Kind = XpRuleKind.PerActivity,
                SportTypes = SportTypes.Rides,
                Stat = "Bik",
                Measure = Measure.DistanceKm,
                Rate = 3.3m,
                ActivityCap = DisciplineCap("Ride")
            },
            new XpRule
            {
                Kind = XpRuleKind.PerActivity,
                SportTypes = SportTypes.Runs,
                Stat = "Run",
                Measure = Measure.DistanceKm,
                Rate = 18.5m,
                ActivityCap = DisciplineCap("Run")
            },
            new XpRule
            {
                Kind = XpRuleKind.Brick,
                SportTypes = SportTypes.Runs,
                Stat = "Brk",
                Measure = Measure.MovingMinutes,
                Rate = 6m
            }
        ],
        Classes =
        [
            new ClassDefinition { Key = "Tidecaller", Name = "Tidecaller", SuitedTo = "Swim-heavy races", BonusStat = "Swm" },
            new ClassDefinition { Key = "IronSteed", Name = "Iron Steed", SuitedTo = "Bike-heavy races", BonusStat = "Bik" },
            new ClassDefinition { Key = "Strider", Name = "Strider", SuitedTo = "Run-heavy races", BonusStat = "Run" }
        ],
        ClassBonus = 0.10m,
        RaceDemands =
        [
            new RaceDemandDefinition
            {
                Key = "SwimKm",
                Label = "Swim distance",
                Unit = "km",
                Min = 0.01m,
                Max = 99.99m,
                IsRequired = true,
                IsPrediction = false
            },
            new RaceDemandDefinition
            {
                Key = "BikeKm",
                Label = "Bike distance",
                Unit = "km",
                Min = 0.01m,
                Max = 9999.99m,
                IsRequired = true,
                IsPrediction = false
            },
            new RaceDemandDefinition
            {
                Key = "RunKm",
                Label = "Run distance",
                Unit = "km",
                Min = 0.01m,
                Max = 999.99m,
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
                Demand = "SwimKm",
                AppliesTo = ["SwimKm"],
                Brackets =
                [
                    new TargetBracket { OverValue = 0m, TargetShare = 1.00m }
                ]
            },
            new TargetBracketTable
            {
                Demand = "BikeKm",
                AppliesTo = ["BikeKm"],
                Brackets =
                [
                    new TargetBracket { OverValue = 0m, TargetShare = 1.00m },
                    new TargetBracket { OverValue = 90m, TargetShare = 0.85m }
                ]
            },
            new TargetBracketTable
            {
                Demand = "RunKm",
                AppliesTo = ["RunKm"],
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
                Key = "Swim",
                Description = "Your longest single swim against the swim distance target.",
                Label = "Longest swim",
                Kind = ReadinessPartKind.LongestSingle,
                SportTypes = SwimSportTypes,
                Measure = Measure.DistanceKm,
                TargetSource = "SwimKm",
                TargetMultiplier = 1m
            },
            new ReadinessPart
            {
                Key = "Ride",
                Description = "Your longest single ride against the bike distance target.",
                Label = "Longest ride",
                Kind = ReadinessPartKind.LongestSingle,
                SportTypes = SportTypes.Rides,
                Measure = Measure.DistanceKm,
                TargetSource = "BikeKm",
                TargetMultiplier = 1m
            },
            new ReadinessPart
            {
                Key = "Run",
                Description = "Your longest single run against the run distance target.",
                Label = "Longest run",
                Kind = ReadinessPartKind.LongestSingle,
                SportTypes = SportTypes.Runs,
                Measure = Measure.DistanceKm,
                TargetSource = "RunKm",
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
                Label = "Long-swim share",
                Kind = WeeklyIndicatorKind.LongSessionShare,
                SportTypes = SwimSportTypes,
                Measure = Measure.MovingMinutes,
                MinSessions = 2,
                BandLow = 0.50m,
                BandHigh = 0.60m
            },
            new WeeklyIndicator
            {
                Label = "Long-ride share",
                Kind = WeeklyIndicatorKind.LongSessionShare,
                SportTypes = SportTypes.Rides,
                Measure = Measure.MovingMinutes,
                MinSessions = 2,
                BandLow = 0.50m,
                BandHigh = 0.70m
            },
            new WeeklyIndicator
            {
                Label = "Long-run share",
                Kind = WeeklyIndicatorKind.LongSessionShare,
                SportTypes = SportTypes.Runs,
                Measure = Measure.MovingMinutes,
                MinSessions = 2,
                BandLow = 0.45m,
                BandHigh = 0.65m
            }
        ],
        CorruptionRules = []
    };
}
