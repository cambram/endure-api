using Endure.Domain.Modules.Campaigns.Entities;

namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record CreateCampaignRequest(
    string? RaceName,
    decimal? RaceDistanceKm,
    int? RaceElevationGainM,
    CharacterClass? Class,
    DateOnly? StartDate,
    DateOnly? EndDate);
