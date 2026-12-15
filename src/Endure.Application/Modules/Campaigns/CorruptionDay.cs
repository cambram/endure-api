namespace Endure.Application.Modules.Campaigns;

public sealed record CorruptionDay
{
    public required DateOnly Date { get; init; }
    public required int StartMeter { get; init; }
    public required int EndMeter { get; init; }
    public required bool IsRestDay { get; init; }
    public required bool IsRecoveryDay { get; init; }
    public required LongRunSpike? LongRunSpike { get; init; }
}
