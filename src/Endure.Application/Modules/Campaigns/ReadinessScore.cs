namespace Endure.Application.Modules.Campaigns;

public sealed record ReadinessScore
{
    public required decimal Distance { get; init; }
    public required decimal Climb { get; init; }
    public required decimal Consistency { get; init; }
    public required int Buff { get; init; }
    public required int Score { get; init; }
}
