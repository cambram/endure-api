using Endure.Application.Common.Exceptions;

namespace Endure.Application.Modules.ContentPacks;

internal static class RaceDemandValidator
{
    internal static Dictionary<string, decimal> Validate(ContentPack contentPack, IReadOnlyDictionary<string, decimal?> submittedDemands)
    {
        var raceDemands = new Dictionary<string, decimal>();

        foreach (var demand in contentPack.RaceDemands)
        {
            submittedDemands.TryGetValue(demand.Key, out var submittedValue);

            if (submittedValue is not { } value)
            {
                if (IsRequired(demand, raceDemands))
                {
                    throw new ValidationException($"The race {demand.Label.ToLowerInvariant()} is required.");
                }

                if (demand.DefaultFromKey is not null && raceDemands.TryGetValue(demand.DefaultFromKey, out var inherited))
                {
                    raceDemands[demand.Key] = inherited;
                }
                else if (demand.Default is { } defaultValue)
                {
                    raceDemands[demand.Key] = defaultValue;
                }

                continue;
            }

            if (value < demand.Min || value > demand.Max)
            {
                throw new ValidationException($"The race {demand.Label.ToLowerInvariant()} must be between {demand.Min} and {demand.Max} {demand.Unit}.");
            }

            if (demand.AtMostKey is not null && raceDemands.TryGetValue(demand.AtMostKey, out var limit) && value > limit)
            {
                throw new ValidationException($"The race {demand.Label.ToLowerInvariant()} cannot be more than the total ({limit} {demand.Unit}).");
            }

            raceDemands[demand.Key] = value;
        }

        return raceDemands;
    }

    private static bool IsRequired(RaceDemandDefinition demand, Dictionary<string, decimal> raceDemands)
    {
        if (demand.IsRequired)
        {
            return true;
        }

        if (demand.RequiredWhenKey is null)
        {
            return false;
        }

        return raceDemands.TryGetValue(demand.RequiredWhenKey, out var other) && other > demand.RequiredWhenAbove;
    }
}
