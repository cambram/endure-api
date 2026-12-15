namespace Endure.Application.Modules.ContentPacks.Dtos;

public sealed record ContentPackTargetBracketTableDto
{
    public required string Demand { get; init; }
    public required IReadOnlyList<string> AppliesTo { get; init; }
    public required IReadOnlyList<ContentPackTargetBracketDto> Brackets { get; init; }
}
