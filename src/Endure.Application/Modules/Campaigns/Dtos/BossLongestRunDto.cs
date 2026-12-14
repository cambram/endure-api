namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record BossLongestRunDto
{
    public required long ActivityId { get; init; }
    public required string ActivityName { get; init; }
    public required DateTime StartDateLocal { get; init; }
    public required decimal DistanceKm { get; init; }
}
