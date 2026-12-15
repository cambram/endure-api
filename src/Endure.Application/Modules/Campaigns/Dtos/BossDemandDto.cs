namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record BossDemandDto
{
    public required string Key { get; init; }
    public required string Label { get; init; }
    public required string Unit { get; init; }
    public required decimal Value { get; init; }
}
