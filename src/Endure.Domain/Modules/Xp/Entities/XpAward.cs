using Endure.Domain.Common.Entities;

namespace Endure.Domain.Modules.Xp.Entities;

public class XpAward : BaseEntity
{
    public long Id { get; set; }

    public long CampaignId { get; set; }
    public long? ActivityId { get; set; }
    public StatKey Stat { get; set; }
    public XpSource Source { get; set; }
    public DateOnly? AwardDate { get; set; }
    public int Xp { get; set; }
    public int? PaceXp { get; set; }
    public int? HeartRateXp { get; set; }
}
