using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Endure.Application.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Strava;
using Endure.Domain.Modules.Activities.Entities;

namespace Endure.Infrastructure.Strava;

internal sealed class StravaActivityClient : IStravaActivityClient
{
    private readonly HttpClient _httpClient;

    public StravaActivityClient(StravaClient stravaClient)
    {
        _httpClient = stravaClient.HttpClient;
    }

    public async Task<IReadOnlyList<StravaActivity>> GetActivitiesAsync(
        string accessToken,
        long afterEpochSeconds,
        long beforeEpochSeconds,
        int page,
        int perPage,
        CancellationToken cancellationToken)
    {
        var url = $"/api/v3/athlete/activities?after={afterEpochSeconds}&before={beforeEpochSeconds}&page={page}&per_page={perPage}";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            throw new StravaRateLimitException(StravaMessages.RateLimited);
        }

        response.EnsureSuccessStatusCode();

        var summaries = await response.Content.ReadFromJsonAsync<List<ActivityResponse>>(cancellationToken);

        var activities = new List<StravaActivity>();

        foreach (var summary in summaries ?? [])
        {
            activities.Add(ToEntity(summary));
        }

        return activities;
    }

    private static StravaActivity ToEntity(ActivityResponse summary)
    {
        var activity = new StravaActivity
        {
            Id = summary.Id,
            Name = summary.Name ?? string.Empty,
            Type = summary.Type ?? string.Empty,
            SportType = summary.SportType ?? string.Empty,
            WorkoutType = summary.WorkoutType,
            Distance = summary.Distance,
            MovingTime = summary.MovingTime,
            ElapsedTime = summary.ElapsedTime,
            TotalElevationGain = summary.TotalElevationGain,
            StartDate = DateTime.SpecifyKind(summary.StartDate, DateTimeKind.Utc),
            StartDateLocal = DateTime.SpecifyKind(summary.StartDateLocal, DateTimeKind.Unspecified),
            Timezone = summary.Timezone,
            UtcOffset = ToWholeNumber(summary.UtcOffset),
            ExternalId = summary.ExternalId,
            UploadId = summary.UploadId,
            DeviceName = summary.DeviceName,
            AverageSpeed = summary.AverageSpeed,
            MaxSpeed = summary.MaxSpeed,
            HasHeartrate = summary.HasHeartrate,
            AverageHeartrate = summary.AverageHeartrate,
            MaxHeartrate = summary.MaxHeartrate,
            AverageWatts = summary.AverageWatts,
            SufferScore = ToWholeNumber(summary.SufferScore)
        };

        return activity;
    }

    private static int? ToWholeNumber(double? value)
    {
        if (value is null)
        {
            return null;
        }

        return (int)Math.Round(value.Value);
    }

    private sealed record ActivityResponse(
        [property: JsonPropertyName("id")] long Id,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("type")] string? Type,
        [property: JsonPropertyName("sport_type")] string? SportType,
        [property: JsonPropertyName("workout_type")] int? WorkoutType,
        [property: JsonPropertyName("distance")] decimal Distance,
        [property: JsonPropertyName("moving_time")] int MovingTime,
        [property: JsonPropertyName("elapsed_time")] int ElapsedTime,
        [property: JsonPropertyName("total_elevation_gain")] decimal TotalElevationGain,
        [property: JsonPropertyName("start_date")] DateTime StartDate,
        [property: JsonPropertyName("start_date_local")] DateTime StartDateLocal,
        [property: JsonPropertyName("timezone")] string? Timezone,
        [property: JsonPropertyName("utc_offset")] double? UtcOffset,
        [property: JsonPropertyName("external_id")] string? ExternalId,
        [property: JsonPropertyName("upload_id")] long? UploadId,
        [property: JsonPropertyName("device_name")] string? DeviceName,
        [property: JsonPropertyName("average_speed")] decimal? AverageSpeed,
        [property: JsonPropertyName("max_speed")] decimal? MaxSpeed,
        [property: JsonPropertyName("has_heartrate")] bool HasHeartrate,
        [property: JsonPropertyName("average_heartrate")] decimal? AverageHeartrate,
        [property: JsonPropertyName("max_heartrate")] decimal? MaxHeartrate,
        [property: JsonPropertyName("average_watts")] decimal? AverageWatts,
        [property: JsonPropertyName("suffer_score")] double? SufferScore);
}
