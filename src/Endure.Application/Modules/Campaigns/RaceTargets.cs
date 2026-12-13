namespace Endure.Application.Modules.Campaigns;

public sealed record RaceTargets
{
    public required decimal LongRunKm { get; init; }
    public required int ClimbM { get; init; }
}
