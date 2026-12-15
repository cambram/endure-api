namespace Endure.Application.Modules.ContentPacks.Dtos;

public sealed record ContentPackTargetBracketDto
{
    public required decimal OverValue { get; init; }
    public required decimal TargetShare { get; init; }
}
