namespace Endure.Application.Modules.Xp;

internal static class CharacterLevel
{
    internal static int For(IReadOnlyDictionary<string, int> statLevels, IReadOnlyDictionary<string, decimal> levelWeights)
    {
        var weightedSum = 0m;
        var totalWeight = 0m;

        foreach (var statLevel in statLevels)
        {
            var weight = 1m;

            if (levelWeights.TryGetValue(statLevel.Key, out var packWeight))
            {
                weight = packWeight;
            }

            weightedSum += weight * statLevel.Value;
            totalWeight += weight;
        }

        var characterLevel = (int)Math.Round(weightedSum / totalWeight, MidpointRounding.AwayFromZero);

        return characterLevel;
    }
}
