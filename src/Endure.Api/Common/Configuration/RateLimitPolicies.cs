namespace Endure.Api.Common.Configuration;

internal static class RateLimitPolicies
{
    public const string Auth = "auth";
    public const int AuthPermitLimit = 10;
    public static readonly TimeSpan AuthWindow = TimeSpan.FromMinutes(1);

    public const string Sync = "sync";
    public const int SyncPermitLimit = 1;
    public static readonly TimeSpan SyncWindow = TimeSpan.FromSeconds(30);
}
