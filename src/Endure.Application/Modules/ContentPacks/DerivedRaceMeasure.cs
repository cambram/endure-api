namespace Endure.Application.Modules.ContentPacks;

public sealed record DerivedRaceMeasure
{
    public required string Key { get; init; }
    public required string Unit { get; init; }
    public int Decimals { get; init; }
    public required IReadOnlyList<DerivedRaceTerm> Terms { get; init; }
}
