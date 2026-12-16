using System.Globalization;
using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.ContentPacks.Packs;
using Endure.Domain.Modules.Campaigns.Entities;

namespace Endure.Tests;

public sealed class CampaignRulesTests
{
    private readonly ContentPack _trailRunning = TrailRunningPack.Pack;

    [Theory]
    [InlineData("21", 1000, "21", 1000)]
    [InlineData("21.01", 1000, "15.76", 750)]
    [InlineData("42.2", 2000, "31.65", 1500)]
    [InlineData("42.21", 2000, "25.33", 1200)]
    [InlineData("60", 3000, "36", 1800)]
    [InlineData("60.01", 3000, "27", 1350)]
    [InlineData("100", 6000, "45", 2700)]
    [InlineData("100.01", 6000, "35", 2100)]
    public void TrainingTargetsUseTheBracketOfTheRaceDistance(string distanceKm, int elevationGainM, string expectedLongRunKm, int expectedClimbM)
    {
        var targets = CampaignRules.TrainingTargets(Demands(distanceKm, elevationGainM), _trailRunning);

        Assert.Equal(["Distance", "Climb", "Time"], targets.Select(t => t.Key));
        Assert.Equal(ParseKm(expectedLongRunKm), targets[0].Value);
        Assert.Equal(expectedClimbM, targets[1].Value);
    }

    [Theory]
    [InlineData("50", 1500, "MountainGoat")]
    [InlineData("50", 1499, "UltraNomad")]
    [InlineData("100", 6000, "MountainGoat")]
    [InlineData("120", 3000, "UltraNomad")]
    [InlineData("10", 0, "UltraNomad")]
    public void SuggestClassPicksMountainGoatFromThirtyMetresPerKm(string distanceKm, int elevationGainM, string expectedClass)
    {
        var suggestedClass = CampaignRules.SuggestClass(Demands(distanceKm, elevationGainM), _trailRunning);

        Assert.Equal(expectedClass, suggestedClass);
    }

    [Fact]
    public void AUtctSizedRaceWithA550MinutePredictionHasA310MinuteTimeOnFeetTarget()
    {
        var raceDemands = new Dictionary<string, decimal> { ["DistanceKm"] = 56.45m, ["ElevationGainM"] = 2767m, ["PredictedRaceTimeMin"] = 550m };

        var timeTarget = CampaignRules.TrainingTargets(raceDemands, _trailRunning).Single(t => t.Key == "Time");
        var estimate = CampaignRules.DerivedValue(_trailRunning.DerivedMeasures.Single(), raceDemands);

        Assert.Equal(516m, Math.Round(estimate));
        Assert.Equal(310m, timeTarget.Value);
        Assert.Equal("min", timeTarget.Unit);
    }

    [Fact]
    public void APackWithoutASuggestionReturnsNone()
    {
        var noSuggestion = _trailRunning with { ClassSuggestion = null };

        Assert.Null(CampaignRules.SuggestClass(Demands("50", 3000), noSuggestion));
    }

    [Fact]
    public void ATriathlonRaceDistanceIsTheSumOfItsLegs()
    {
        var campaign = new Campaign { RaceDemands = new Dictionary<string, decimal> { ["SwimKm"] = 3.8m, ["BikeKm"] = 180m, ["RunKm"] = 42.2m } };

        Assert.Equal(226m, CampaignRules.DistanceKm(campaign, TriathlonPack.Pack));
    }

    private static Dictionary<string, decimal> Demands(string distanceKm, int elevationGainM)
    {
        return new Dictionary<string, decimal> { ["DistanceKm"] = ParseKm(distanceKm), ["ElevationGainM"] = elevationGainM, ["PredictedRaceTimeMin"] = Math.Round(6m * (ParseKm(distanceKm) + elevationGainM / 100m)) };
    }

    private static decimal ParseKm(string value)
    {
        return decimal.Parse(value, CultureInfo.InvariantCulture);
    }
}
