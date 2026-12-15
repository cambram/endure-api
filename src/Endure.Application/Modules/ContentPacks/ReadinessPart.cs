namespace Endure.Application.Modules.ContentPacks;

public sealed record ReadinessPart
{
    public required string Key { get; init; }
    public required string Label { get; init; }
    public required string Description { get; init; }
    public required ReadinessPartKind Kind { get; init; }
    public required IReadOnlyList<string> SportTypes { get; init; }
    public Measure? Measure { get; init; }
    public string? TargetSource { get; init; }
    public required decimal TargetMultiplier { get; init; }
}
