using Endure.Application.Modules.Xp;

namespace Endure.Tests;

public sealed class CharacterLevelTests
{
    private static readonly Dictionary<string, decimal> NoWeights = new Dictionary<string, decimal>();

    [Fact]
    public void Section4_example_rounds_to_5()
    {
        var statLevels = new Dictionary<string, int> { ["Str"] = 5, ["Vrt"] = 4, ["Con"] = 3, ["Wis"] = 8, ["End"] = 7 };

        Assert.Equal(5, CharacterLevel.For(statLevels, NoWeights));
    }

    [Fact]
    public void New_campaign_is_level_1()
    {
        var statLevels = new Dictionary<string, int> { ["End"] = 1, ["Str"] = 1, ["Con"] = 1, ["Wis"] = 1, ["Vrt"] = 1 };

        Assert.Equal(1, CharacterLevel.For(statLevels, NoWeights));
    }

    [Fact]
    public void Halves_round_up()
    {
        var statLevels = new Dictionary<string, int> { ["End"] = 4, ["Str"] = 5 };

        Assert.Equal(5, CharacterLevel.For(statLevels, NoWeights));
    }

    [Fact]
    public void Pack_with_more_stats_gives_the_same_level_when_all_stats_match()
    {
        var five = new Dictionary<string, int> { ["A"] = 40, ["B"] = 40, ["C"] = 40, ["D"] = 40, ["E"] = 40 };
        var eight = new Dictionary<string, int> { ["A"] = 40, ["B"] = 40, ["C"] = 40, ["D"] = 40, ["E"] = 40, ["F"] = 40, ["G"] = 40, ["H"] = 40 };

        Assert.Equal(CharacterLevel.For(five, NoWeights), CharacterLevel.For(eight, NoWeights));
    }

    [Fact]
    public void Weighted_stats_count_less()
    {
        var statLevels = new Dictionary<string, int>
        {
            ["End"] = 92, ["Swm"] = 92, ["Bik"] = 92, ["Run"] = 92,
            ["Str"] = 45, ["Con"] = 45, ["Wis"] = 45, ["Brk"] = 45
        };
        var weights = new Dictionary<string, decimal> { ["Str"] = 0.25m, ["Con"] = 0.25m, ["Wis"] = 0.25m, ["Brk"] = 0.25m };

        Assert.Equal(83, CharacterLevel.For(statLevels, weights));
    }
}
