namespace Endure.Application.Modules.Campaigns;

public sealed record WeekSummary
{
    public required CampaignWeek Week { get; init; }
    public required int Sessions { get; init; }
    public required int TrainingLoadSeconds { get; init; }
    public required IReadOnlyList<DateOnly> RestDays { get; init; }
    public required bool Qualifies { get; init; }
}
