namespace Endure.Application.Modules.Campaigns;

public sealed record CorruptionWeek
{
    public required WeekSummary Summary { get; init; }
    public required decimal? LoadRatio { get; init; }
    public required int CorruptionGained { get; init; }
}
