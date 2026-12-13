using Endure.Domain.Common.Entities;

namespace Endure.Domain.Modules.Activities.Entities;

public class StravaActivity : BaseEntity
{
    public long Id { get; set; }

    public Guid AppUserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string SportType { get; set; } = string.Empty;
    public int? WorkoutType { get; set; }
    public decimal Distance { get; set; }
    public int MovingTime { get; set; }
    public int ElapsedTime { get; set; }
    public decimal TotalElevationGain { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime StartDateLocal { get; set; }
    public string? Timezone { get; set; }
    public int? UtcOffset { get; set; }
    public string? ExternalId { get; set; }
    public long? UploadId { get; set; }
    public string? DeviceName { get; set; }
    public decimal? AverageSpeed { get; set; }
    public decimal? MaxSpeed { get; set; }
    public bool HasHeartrate { get; set; }
    public decimal? AverageHeartrate { get; set; }
    public decimal? MaxHeartrate { get; set; }
    public decimal? AverageWatts { get; set; }
    public int? SufferScore { get; set; }
    public DateTime FetchedAtUtc { get; set; }
}
