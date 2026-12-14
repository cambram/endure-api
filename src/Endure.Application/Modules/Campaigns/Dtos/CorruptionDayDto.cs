namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record CorruptionDayDto
{
    public required DateOnly Date { get; init; }
    public required int Meter { get; init; }
    public required bool IsRestDay { get; init; }
    public required bool IsRecoveryDay { get; init; }
}
