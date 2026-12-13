namespace Endure.Infrastructure.Strava;

public sealed class StravaClient
{
    public StravaClient(HttpClient httpClient)
    {
        HttpClient = httpClient;
    }

    public HttpClient HttpClient { get; }
}
