using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Endure.Application.Common.Configuration;
using Endure.Application.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Microsoft.Extensions.Options;

namespace Endure.Infrastructure.Strava;

internal sealed class StravaOAuthClient : IStravaOAuthClient
{
    private const string RequestedScope = "activity:read_all";

    private readonly HttpClient _httpClient;
    private readonly StravaOptions _options;

    public StravaOAuthClient(StravaClient stravaClient, IOptions<StravaOptions> options)
    {
        _httpClient = stravaClient.HttpClient;
        _options = options.Value;
    }

    public string BuildAuthorizeUrl(string state)
    {
        return $"{StravaOptions.BaseUrl}/oauth/authorize"
            + $"?client_id={Uri.EscapeDataString(_options.ClientId)}"
            + $"&redirect_uri={Uri.EscapeDataString(_options.RedirectUri)}"
            + "&response_type=code"
            + "&approval_prompt=auto"
            + $"&scope={RequestedScope}"
            + $"&state={Uri.EscapeDataString(state)}";
    }

    public async Task<StravaTokenExchange> ExchangeCodeAsync(string code, CancellationToken cancellationToken)
    {
        var form = new Dictionary<string, string>
        {
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret,
            ["code"] = code,
            ["grant_type"] = "authorization_code"
        };

        var token = await RequestTokenAsync(form, cancellationToken);

        if (token is null)
        {
            throw new ValidationException("Strava rejected the authorization code. Start the connection again.");
        }

        if (token.Athlete is null)
        {
            throw new InvalidOperationException("Strava returned an incomplete token response.");
        }

        var expiresAtUtc = DateTimeOffset.FromUnixTimeSeconds(token.ExpiresAt).UtcDateTime;

        return new StravaTokenExchange(token.Athlete.Id, token.AccessToken!, token.RefreshToken!, expiresAtUtc);
    }

    public async Task<StravaTokenRefresh?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var form = new Dictionary<string, string>
        {
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret,
            ["refresh_token"] = refreshToken,
            ["grant_type"] = "refresh_token"
        };

        var token = await RequestTokenAsync(form, cancellationToken);

        if (token is null)
        {
            return null;
        }

        var expiresAtUtc = DateTimeOffset.FromUnixTimeSeconds(token.ExpiresAt).UtcDateTime;

        return new StravaTokenRefresh(token.AccessToken!, token.RefreshToken!, expiresAtUtc);
    }

    public async Task DeauthorizeAsync(string accessToken, CancellationToken cancellationToken)
    {
        var form = new Dictionary<string, string>
        {
            ["access_token"] = accessToken
        };

        try
        {
            using var response = await _httpClient.PostAsync("/oauth/deauthorize", new FormUrlEncodedContent(form), cancellationToken);
        }
        catch (HttpRequestException)
        {
        }
    }

    private async Task<TokenResponse?> RequestTokenAsync(Dictionary<string, string> form, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.PostAsync("/oauth/token", new FormUrlEncodedContent(form), cancellationToken);

        if (response.StatusCode == HttpStatusCode.BadRequest || response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);

        if (token is null || string.IsNullOrEmpty(token.AccessToken) || string.IsNullOrEmpty(token.RefreshToken))
        {
            throw new InvalidOperationException("Strava returned an incomplete token response.");
        }

        return token;
    }

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string? AccessToken,
        [property: JsonPropertyName("refresh_token")] string? RefreshToken,
        [property: JsonPropertyName("expires_at")] long ExpiresAt,
        [property: JsonPropertyName("athlete")] AthleteResponse? Athlete);

    private sealed record AthleteResponse([property: JsonPropertyName("id")] long Id);
}
