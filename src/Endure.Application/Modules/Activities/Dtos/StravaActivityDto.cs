namespace Endure.Application.Modules.Activities.Dtos;

public sealed record StravaActivityDto
{
    public required long Id { get; init; }
    public required string Name { get; init; }
    public required string SportType { get; init; }
    public required decimal DistanceM { get; init; }
    public required int MovingTimeS { get; init; }
    public required decimal TotalElevationGainM { get; init; }
    public required DateTime StartDateLocal { get; init; }
    public required bool IsRecovery { get; init; }
    public required bool? RecoveryOverride { get; init; }
    public required int? D20Roll { get; init; }
    public required int? D20DroppedRoll { get; init; }
    public required IReadOnlyList<ActivityXpDto> Awards { get; init; }
}
