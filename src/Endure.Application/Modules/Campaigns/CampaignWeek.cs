namespace Endure.Application.Modules.Campaigns;

public sealed record CampaignWeek
{
    public required int Number { get; init; }
    public required DateOnly StartDate { get; init; }
    public required DateOnly EndDate { get; init; }
}
