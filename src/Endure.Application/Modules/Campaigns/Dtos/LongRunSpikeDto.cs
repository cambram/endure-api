namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record LongRunSpikeDto
{
    public required string Measure { get; init; }
    public required decimal Ratio { get; init; }
    public required int CorruptionGained { get; init; }
}
