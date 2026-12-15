namespace Endure.Application.Modules.ContentPacks;

public sealed record RaceDemandDefinition
{
    public required string Key { get; init; }
    public required string Label { get; init; }
    public required string Unit { get; init; }
    public required decimal Min { get; init; }
    public required decimal Max { get; init; }
    public int Decimals { get; init; } = 2;
    public required bool IsRequired { get; init; }
    public decimal? Default { get; init; }
    public required bool IsPrediction { get; init; }
    public string? RequiredWhenKey { get; init; }
    public decimal RequiredWhenAbove { get; init; }
    public string? DefaultFromKey { get; init; }
    public string? AtMostKey { get; init; }
}
