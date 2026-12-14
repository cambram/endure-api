using Endure.Domain.Common.Entities;

namespace Endure.Domain.Modules.Xp.Entities;

public class ActivityGameData : BaseEntity
{
    public long ActivityId { get; set; }

    public bool? RecoveryOverride { get; set; }
    public int? D20Roll { get; set; }
    public int? D20DroppedRoll { get; set; }
    public bool? RolledWithAdvantage { get; set; }
}
