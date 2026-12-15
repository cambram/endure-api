using Endure.Domain.Modules.Campaigns.Entities;

namespace Endure.Application.Modules.Campaigns.Dtos;

public sealed record CampaignDto
{
    public required long Id { get; init; }
    public required string RaceName { get; init; }
    public required decimal RaceDistanceKm { get; init; }
    public required int RaceElevationGainM { get; init; }
    public required CharacterClass Class { get; init; }
    public required CharacterClass SuggestedClass { get; init; }
    public required decimal BossHp { get; init; }
    public required int BossHeight { get; init; }
    public required decimal LongRunTargetKm { get; init; }
    public required int ClimbTargetM { get; init; }
    public required DateOnly StartDate { get; init; }
    public required DateOnly EndDate { get; init; }
    public required bool IsFinished { get; init; }
    public required int? CurrentWeek { get; init; }
    public required int TotalWeeks { get; init; }
    public required int TaperStartWeek { get; init; }
    public required int DaysUntilRace { get; init; }
    public required DateTime? LastSyncedAtUtc { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
}
