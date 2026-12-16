using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.ContentPacks.Packs;
using Endure.Application.Modules.ContentPacks.Queries;
using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Infrastructure.Persistence.Configuration.Xp;

namespace Endure.Tests;

public sealed class RoadRunningPackTests
{
    private readonly ContentPack _roadRunning = RoadRunningPack.Pack;

    [Theory]
    [InlineData(5, "SwiftBlade")]
    [InlineData(21.1, "RoadRanger")]
    [InlineData(42.2, "RoadRanger")]
    public void TheClassSuggestionFollowsTheRaceDistance(double distanceKm, string expectedClass)
    {
        var demands = new Dictionary<string, decimal> { ["DistanceKm"] = (decimal)distanceKm, ["PredictedRaceTimeMin"] = 200m };

        Assert.Equal(expectedClass, CampaignRules.SuggestClass(demands, _roadRunning));
    }

    [Fact]
    public void ATrailRunEarnsEnduranceAndNoVertical()
    {
        var activity = new StravaActivity { Id = 1, Name = "Morning run", SportType = "TrailRun" };

        var classification = ActivityClassifier.Classify(activity, XpConfigConfiguration.CreateDefault(), _roadRunning, new Dictionary<long, bool>());

        Assert.Equal(["End"], classification.Earnings.Select(e => e.Stat.ToString()).ToArray());
    }

    [Theory]
    [InlineData(42.2, 180, 190)]
    [InlineData(42.2, 300, 210)]
    [InlineData(5, 25, 75)]
    [InlineData(21.1, 150, 105)]
    public void TheEnduranceCapIsTheLargerOfTheDistanceAndThePredictedTime(double distanceKm, int predictedMinutes, int expectedCap)
    {
        var campaign = new Campaign
        {
            RaceDemands = new Dictionary<string, decimal> { ["DistanceKm"] = (decimal)distanceKm, ["PredictedRaceTimeMin"] = predictedMinutes }
        };

        Assert.Equal(expectedCap, ActivityCaps.Resolve(_roadRunning.EndActivityCap!, campaign, _roadRunning));
    }

    [Fact]
    public void TheRoadPackHasSpeedThreeReadinessPartsAndNoVertical()
    {
        Assert.Equal(["Spd"], _roadRunning.PackStats.Select(s => s.Key).ToArray());
        Assert.Equal(
            [ReadinessPartKind.LongestSingle, ReadinessPartKind.BiggestWeek, ReadinessPartKind.Consistency],
            _roadRunning.ReadinessParts.Select(p => p.Kind).ToArray());
        Assert.Equal(XpRuleKind.Efficiency, Assert.Single(_roadRunning.XpRules).Kind);
        Assert.Equal(WeeklyIndicatorKind.LongSessionShare, Assert.Single(_roadRunning.WeeklyIndicators).Kind);
        Assert.Equal(CorruptionRuleKind.LongRunSpike, Assert.Single(_roadRunning.CorruptionRules).Kind);
    }

    [Fact]
    public async Task TheContentPackListIncludesRoadRunning()
    {
        var handler = new ListContentPacksQueryHandler();

        var contentPacks = await handler.Handle(new ListContentPacksQuery(), CancellationToken.None);

        Assert.Equal(["trail-running", "road-running", "mountain-biking", "triathlon"], contentPacks.Select(p => p.Id).ToArray());
    }
}
