namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record CreateCampaignRequest(
    string? RaceName,
    string? ContentPackId,
    Dictionary<string, decimal?>? RaceDemands,
    string? Class,
    bool FirstEventOfItsKind,
    DateOnly? StartDate,
    DateOnly? EndDate);
