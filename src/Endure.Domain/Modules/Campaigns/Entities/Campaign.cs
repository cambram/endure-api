using Endure.Domain.Common.Entities;

namespace Endure.Domain.Modules.Campaigns.Entities;

public class Campaign : BaseEntity
{
    public long Id { get; set; }

    public Guid AppUserId { get; set; }
    public string RaceName { get; set; } = string.Empty;
    public string ContentPackId { get; set; } = string.Empty;
    public Dictionary<string, decimal> RaceDemands { get; set; } = new();
    public int PredictionTokens { get; set; } = 1;
    public string Class { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateTime? LastSyncedAtUtc { get; set; }
}
