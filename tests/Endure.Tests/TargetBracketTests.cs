using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.ContentPacks.Packs;

namespace Endure.Tests;

public sealed class TargetBracketTests
{
    private static readonly ContentPack TwoTablePack = TrailRunningPack.Pack with
    {
        RaceDemands =
        [
            Demand("SwimKm"),
            Demand("RunKm")
        ],
        DerivedMeasures = [],
        TargetBrackets =
        [
            new TargetBracketTable
            {
                Demand = "SwimKm",
                AppliesTo = ["SwimKm"],
                Brackets = [new TargetBracket { OverValue = 0m, TargetShare = 1.00m }]
            },
            new TargetBracketTable
            {
                Demand = "RunKm",
                AppliesTo = ["RunKm"],
                Brackets =
                [
                    new TargetBracket { OverValue = 0m, TargetShare = 1.00m },
                    new TargetBracket { OverValue = 21m, TargetShare = 0.75m },
                    new TargetBracket { OverValue = 42.2m, TargetShare = 0.60m }
                ]
            }
        ],
        ReadinessParts = [Part("Swim", "SwimKm"), Part("Run", "RunKm")]
    };

    [Fact]
    public void EachDemandTakesItsShareFromItsOwnTable()
    {
        var demands = new Dictionary<string, decimal> { ["SwimKm"] = 3.8m, ["RunKm"] = 50m };

        var targets = CampaignRules.TrainingTargets(demands, TwoTablePack);

        Assert.Equal(3.8m, targets.Single(t => t.Key == "Swim").Value);
        Assert.Equal(30m, targets.Single(t => t.Key == "Run").Value);
    }

    private static RaceDemandDefinition Demand(string key)
    {
        return new RaceDemandDefinition { Key = key, Label = key, Unit = "km", Min = 0m, Max = 100000m, IsRequired = true, IsPrediction = false };
    }

    private static ReadinessPart Part(string key, string source)
    {
        return new ReadinessPart { Key = key, Label = key, Description = key, Kind = ReadinessPartKind.LongestSingle, SportTypes = [], Measure = Measure.DistanceKm, TargetSource = source, TargetMultiplier = 1m };
    }
}
