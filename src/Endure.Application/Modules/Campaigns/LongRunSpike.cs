using Endure.Application.Modules.ContentPacks;

namespace Endure.Application.Modules.Campaigns;

public sealed record LongRunSpike
{
    public required Measure Measure { get; init; }
    public required decimal Ratio { get; init; }
    public required int CorruptionGained { get; init; }
}
