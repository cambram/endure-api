namespace Endure.Application.Modules.ContentPacks.Dtos;

public sealed record ContentPackReadinessPartDto
{
    public required string Key { get; init; }
    public required string Label { get; init; }
    public required string Kind { get; init; }
    public string? TargetSource { get; init; }
    public required decimal TargetMultiplier { get; init; }
}
