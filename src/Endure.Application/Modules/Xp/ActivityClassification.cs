namespace Endure.Application.Modules.Xp;

public sealed record ActivityClassification
{
    public required bool IsRecovery { get; init; }
    public required IReadOnlyList<StatEarning> Earnings { get; init; }

    public bool IsSession
    {
        get
        {
            return Earnings.Count > 0;
        }
    }
}
