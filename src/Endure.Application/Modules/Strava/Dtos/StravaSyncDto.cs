namespace Endure.Application.Modules.Strava.Dtos;

public sealed record StravaSyncDto
{
    public required bool Skipped { get; init; }
    public required int ActivityCount { get; init; }
    public required int AwardsInserted { get; init; }
    public required DateTime? LastSyncedAtUtc { get; init; }
}
