namespace Endure.Application.Common.Configuration;

public sealed class StravaOptions
{
    public const string SectionName = "Strava";

    public const string BaseUrl = "https://www.strava.com";

    public const string InvalidClientIdMessage =
        "'Strava:ClientId' is missing. Set it with: dotnet user-secrets set \"Strava:ClientId\" \"<client id>\" --project src/Endure.Api";

    public const string InvalidClientSecretMessage =
        "'Strava:ClientSecret' is missing. Set it with: dotnet user-secrets set \"Strava:ClientSecret\" \"<client secret>\" --project src/Endure.Api";

    public const string InvalidRedirectUriMessage =
        "'Strava:RedirectUri' must be an absolute http or https URL, for example http://localhost:5173/strava/callback.";

    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string RedirectUri { get; set; } = string.Empty;

    public bool HasClientId()
    {
        return !string.IsNullOrWhiteSpace(ClientId);
    }

    public bool HasClientSecret()
    {
        return !string.IsNullOrWhiteSpace(ClientSecret);
    }

    public bool HasUsableRedirectUri()
    {
        if (!Uri.TryCreate(RedirectUri, UriKind.Absolute, out var uri))
        {
            return false;
        }

        return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
    }
}
