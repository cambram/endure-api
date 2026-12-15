namespace Endure.Application.Modules.ContentPacks;

public sealed record ClassDefinition
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required string SuitedTo { get; init; }
    public required string BonusStat { get; init; }
}
