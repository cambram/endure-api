namespace Endure.Application.Common.Contracts;

public sealed record StravaTokenExchange(long AthleteId, string AccessToken, string RefreshToken, DateTime ExpiresAtUtc);

public sealed record StravaTokenRefresh(string AccessToken, string RefreshToken, DateTime ExpiresAtUtc);

public interface IStravaOAuthClient
{
    string BuildAuthorizeUrl(string state);
    Task<StravaTokenExchange> ExchangeCodeAsync(string code, CancellationToken cancellationToken);
    Task<StravaTokenRefresh?> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
    Task DeauthorizeAsync(string accessToken, CancellationToken cancellationToken);
}
