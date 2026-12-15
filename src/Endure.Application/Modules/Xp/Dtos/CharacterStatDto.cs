using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Xp.Dtos;

public sealed record CharacterStatDto
{
    public required StatKey Stat { get; init; }
    public required string Name { get; init; }
    public required string Abbreviation { get; init; }
    public required string Description { get; init; }
    public required int TotalXp { get; init; }
    public required int Level { get; init; }
    public required int XpIntoLevel { get; init; }
    public required int XpForNextLevel { get; init; }
}
