using Endure.Domain.Common.Entities;

namespace Endure.Domain.Modules.Campaigns.Entities;

public class Campaign : BaseEntity
{
    public long Id { get; set; }

    public Guid AppUserId { get; set; }
    public string RaceName { get; set; } = string.Empty;
    public decimal RaceDistanceKm { get; set; }
    public int RaceElevationGainM { get; set; }
    public CharacterClass Class { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateTime? LastSyncedAtUtc { get; set; }
}
