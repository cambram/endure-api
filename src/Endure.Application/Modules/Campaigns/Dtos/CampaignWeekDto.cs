using System.Text.Json.Serialization;

namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record CampaignWeekDto
{
    public required int Number { get; init; }
    public required DateOnly StartDate { get; init; }
    public required DateOnly EndDate { get; init; }
    public required bool IsComplete { get; init; }
    public required int Sessions { get; init; }
    public required int SessionsToQualify { get; init; }
    public required int TrainingLoadSeconds { get; init; }
    public required IReadOnlyList<DateOnly> RestDays { get; init; }
    public required bool Qualifies { get; init; }
    public required int Streak { get; init; }
    public required int ConXp { get; init; }
    public required int WisXp { get; init; }
    public required decimal? LoadRatio { get; init; }
    public required int CorruptionGained { get; init; }
    public required TaperWeekDto? Taper { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public required IReadOnlyList<WeekIndicatorDto>? Indicators { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public required IReadOnlyList<WeekSpikeDto>? LongRunSpikes { get; init; }
}
