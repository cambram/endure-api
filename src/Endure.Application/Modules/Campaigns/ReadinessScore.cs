using Endure.Application.Modules.Campaigns.Dtos;

namespace Endure.Application.Modules.Campaigns;

public sealed record ReadinessScore
{
    public required IReadOnlyList<BossReadinessPartDto> Parts { get; init; }
    public required int Buff { get; init; }
    public required int Score { get; init; }
}
