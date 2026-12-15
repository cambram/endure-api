namespace Endure.Application.Modules.ContentPacks;

public sealed record DerivedRaceTerm
{
    public required string Demand { get; init; }
    public required decimal PerUnit { get; init; }
}
