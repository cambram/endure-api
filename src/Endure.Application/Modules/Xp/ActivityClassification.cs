namespace Endure.Application.Modules.Xp;

public sealed record ActivityClassification
{
    public required bool IsRecovery { get; init; }
    public required bool FeedsEnd { get; init; }
    public required bool FeedsVrt { get; init; }
    public required bool FeedsStr { get; init; }

    public bool IsSession
    {
        get
        {
            return FeedsEnd || FeedsStr;
        }
    }
}
