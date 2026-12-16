namespace Endure.Application.Modules.ContentPacks;

public sealed record WeeklyIndicator
{
    public string? Label { get; init; }
    public required WeeklyIndicatorKind Kind { get; init; }
    public required IReadOnlyList<string> SportTypes { get; init; }
    public required Measure Measure { get; init; }
    public required int MinSessions { get; init; }
    public required decimal BandLow { get; init; }
    public required decimal BandHigh { get; init; }
}
