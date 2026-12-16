namespace Endure.Application.Modules.ContentPacks;

public sealed record ActivityCap
{
    public decimal? Fixed { get; init; }
    public string? Source { get; init; }
    public decimal? Factor { get; init; }
    public string? AlternativeSource { get; init; }
    public decimal? AlternativeFactor { get; init; }
    public decimal? Floor { get; init; }
    public decimal? Ceiling { get; init; }
    public int Decimals { get; init; }
    public required decimal TailShare { get; init; }
}
