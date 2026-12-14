namespace Endure.Application.Modules.Campaigns;

public sealed record CorruptionWalk
{
    public required IReadOnlyList<CorruptionDay> Days { get; init; }
    public required IReadOnlyList<CorruptionWeek> Weeks { get; init; }
}
