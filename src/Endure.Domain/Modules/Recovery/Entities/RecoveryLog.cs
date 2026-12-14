using Endure.Domain.Common.Entities;

namespace Endure.Domain.Modules.Recovery.Entities;

public class RecoveryLog : BaseEntity
{
    public long Id { get; set; }

    public Guid AppUserId { get; set; }
    public DateOnly RecoveryDate { get; set; }
    public RecoveryKind Kind { get; set; }
}
