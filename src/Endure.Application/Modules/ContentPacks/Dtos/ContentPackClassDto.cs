namespace Endure.Application.Modules.ContentPacks.Dtos;

public sealed record ContentPackClassDto
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required string SuitedTo { get; init; }
    public required string BonusStat { get; init; }
    public required decimal Bonus { get; init; }
}
