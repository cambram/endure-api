namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record BossReadinessPartDto
{
    public required string Key { get; init; }
    public required string Label { get; init; }
    public required string Description { get; init; }
    public required string Unit { get; init; }
    public required decimal Value { get; init; }
    public required decimal Best { get; init; }
    public required decimal Target { get; init; }
    public required BossBestDto? BestBy { get; init; }
}
