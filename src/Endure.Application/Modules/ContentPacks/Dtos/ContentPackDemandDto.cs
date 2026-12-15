namespace Endure.Application.Modules.ContentPacks.Dtos;

public sealed record ContentPackDemandDto
{
    public required string Key { get; init; }
    public required string Label { get; init; }
    public required string Unit { get; init; }
    public required decimal Min { get; init; }
    public required decimal Max { get; init; }
    public required int Decimals { get; init; }
    public required bool IsRequired { get; init; }
    public decimal? Default { get; init; }
    public string? RequiredWhenKey { get; init; }
    public decimal RequiredWhenAbove { get; init; }
    public required bool IsPrediction { get; init; }
}
