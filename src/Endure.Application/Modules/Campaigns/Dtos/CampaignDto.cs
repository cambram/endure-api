using Endure.Domain.Modules.Campaigns.Entities;

namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record CampaignDto
{
    public required long Id { get; init; }
    public required string RaceName { get; init; }
    public required decimal RaceDistanceKm { get; init; }
    public required int RaceElevationGainM { get; init; }
    public required CharacterClass Class { get; init; }
    public required DateOnly StartDate { get; init; }
    public required DateOnly EndDate { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
}
