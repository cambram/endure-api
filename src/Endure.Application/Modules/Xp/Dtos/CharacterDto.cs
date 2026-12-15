namespace Endure.Application.Modules.Xp.Dtos;

public sealed record CharacterDto
{
    public required int CharacterLevel { get; init; }
    public required IReadOnlyList<CharacterStatDto> Stats { get; init; }
}
