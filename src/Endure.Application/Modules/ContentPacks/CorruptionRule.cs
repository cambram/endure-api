namespace Endure.Application.Modules.ContentPacks;

public sealed record CorruptionRule
{
    public required CorruptionRuleKind Kind { get; init; }
    public required IReadOnlyList<string> SportTypes { get; init; }
    public required Measure Measure { get; init; }
    public required decimal MaxGrowth { get; init; }
    public required int LookbackDays { get; init; }
}
