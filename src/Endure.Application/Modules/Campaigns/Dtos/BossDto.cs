namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record BossDto
{
    public required string RaceName { get; init; }
    public required IReadOnlyList<BossDemandDto> Demands { get; init; }
    public required IReadOnlyList<BossReadinessPartDto> ReadinessParts { get; init; }
    public required int Buff { get; init; }
    public required int Score { get; init; }
}
