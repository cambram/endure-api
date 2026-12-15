namespace Endure.Application.Modules.ContentPacks;

public sealed record TargetBracketTable
{
    public required string Demand { get; init; }
    public required IReadOnlyList<string> AppliesTo { get; init; }
    public required IReadOnlyList<TargetBracket> Brackets { get; init; }
}
