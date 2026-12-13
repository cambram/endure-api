using System.Globalization;
using Endure.Application.Modules.Campaigns;
using Endure.Domain.Modules.Campaigns.Entities;

namespace Endure.Tests;

public sealed class CampaignRulesTests
{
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
        var raceTargets = CampaignRules.TrainingTargets(ParseKm(distanceKm), elevationGainM);

        Assert.Equal(ParseKm(expectedLongRunKm), raceTargets.LongRunKm);
        Assert.Equal(expectedClimbM, raceTargets.ClimbM);
    }

    [Theory]
    [InlineData("50", 1500, CharacterClass.MountainGoat)]
    [InlineData("50", 1499, CharacterClass.UltraNomad)]
    [InlineData("100", 6000, CharacterClass.MountainGoat)]
    [InlineData("120", 3000, CharacterClass.UltraNomad)]
    [InlineData("10", 0, CharacterClass.UltraNomad)]
    public void SuggestClassPicksMountainGoatFromThirtyMetresPerKm(string distanceKm, int elevationGainM, CharacterClass expectedClass)
    {
        var suggestedClass = CampaignRules.SuggestClass(ParseKm(distanceKm), elevationGainM);

        Assert.Equal(expectedClass, suggestedClass);
    }

    private static decimal ParseKm(string value)
    {
        return decimal.Parse(value, CultureInfo.InvariantCulture);
    }
}
