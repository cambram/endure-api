namespace Endure.Application.Modules.ContentPacks;

public sealed record XpRule
{
    public required XpRuleKind Kind { get; init; }
    public required IReadOnlyList<string> SportTypes { get; init; }
    public required string Stat { get; init; }
    public required Measure Measure { get; init; }
    public required decimal Rate { get; init; }
    public ActivityCap? ActivityCap { get; init; }
    public IReadOnlyList<decimal> DistanceBandsKm { get; init; } = [];
}
