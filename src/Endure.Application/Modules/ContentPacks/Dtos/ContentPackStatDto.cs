namespace Endure.Application.Modules.ContentPacks.Dtos;

public sealed record ContentPackStatDto
{
    public required string Key { get; init; }
    public required string Abbreviation { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
}
