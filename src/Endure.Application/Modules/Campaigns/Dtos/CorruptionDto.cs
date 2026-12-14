namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record CorruptionDto
{
    public required int Meter { get; init; }
    public required bool IsCorrupted { get; init; }
    public required IReadOnlyList<CorruptionDayDto> Days { get; init; }
}
