namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record CreateCampaignRequest(
    string? RaceName,
    decimal? RaceDistanceKm,
    int? RaceElevationGainM,
    string? Class,
    DateOnly? StartDate,
    DateOnly? EndDate);
