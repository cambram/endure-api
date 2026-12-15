namespace Endure.Application.Modules.ContentPacks;

public sealed record DerivedRaceMeasure
{
    public required string Key { get; init; }
    public required IReadOnlyList<DerivedRaceTerm> Terms { get; init; }
}
