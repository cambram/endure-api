namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record WeekIndicatorDto
{
    public required string Kind { get; init; }
    public required string Measure { get; init; }
    public required int Sessions { get; init; }
    public required int MinSessions { get; init; }
    public required decimal? Share { get; init; }
    public required decimal BandLow { get; init; }
    public required decimal BandHigh { get; init; }
    public required bool Balanced { get; init; }
}
