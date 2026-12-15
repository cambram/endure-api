namespace Endure.Application.Modules.ContentPacks;

public sealed record ClassSuggestionRule
{
    public required string Numerator { get; init; }
    public string? Denominator { get; init; }
    public required decimal Threshold { get; init; }
    public required string ClassAtOrAbove { get; init; }
    public required string ClassBelow { get; init; }
}
