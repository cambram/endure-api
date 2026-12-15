namespace Endure.Application.Modules.ContentPacks.Dtos;

public sealed record ContentPackDto
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required IReadOnlyList<ContentPackStatDto> Stats { get; init; }
    public required IReadOnlyList<ContentPackClassDto> Classes { get; init; }
    public required IReadOnlyList<ContentPackDemandDto> Demands { get; init; }
    public required IReadOnlyList<ContentPackTargetBracketTableDto> TargetBrackets { get; init; }
    public required IReadOnlyList<ContentPackReadinessPartDto> ReadinessParts { get; init; }
}
