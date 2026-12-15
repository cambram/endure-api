using Endure.Domain.Modules.Xp.Entities;
using CapRule = Endure.Application.Modules.ContentPacks.ActivityCap;

namespace Endure.Application.Modules.Xp;

public sealed record StatEarning
{
    public required StatKey Stat { get; init; }
    public required decimal Quantity { get; init; }
    public required decimal Rate { get; init; }
    public CapRule? Cap { get; init; }

    public decimal BaseXp
    {
        get
        {
            return Quantity * Rate;
        }
    }
}
