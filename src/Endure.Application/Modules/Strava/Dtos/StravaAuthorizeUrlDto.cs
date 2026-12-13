namespace Endure.Application.Modules.Strava.Dtos;

public sealed record StravaAuthorizeUrlDto
{
    public required string Url { get; init; }
}
