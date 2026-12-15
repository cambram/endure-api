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
                if (demand.IsRequired)
                {
                    throw new ValidationException($"The race {demand.Label.ToLowerInvariant()} is required.");
                }

                continue;
            }

            if (value < demand.Min || value > demand.Max)
            {
                throw new ValidationException($"The race {demand.Label.ToLowerInvariant()} must be between {demand.Min} and {demand.Max} {demand.Unit}.");
            }

            raceDemands[demand.Key] = value;
        }

        return raceDemands;
    }
}
