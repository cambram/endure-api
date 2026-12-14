namespace Endure.Application.Modules.Campaigns;

public sealed record TaperWeekResult
{
    public required CampaignWeek Week { get; init; }
    public required int LoadSeconds { get; init; }
    public required decimal LimitSeconds { get; init; }
    public required int RestDays { get; init; }
    public required bool Kept { get; init; }
}
