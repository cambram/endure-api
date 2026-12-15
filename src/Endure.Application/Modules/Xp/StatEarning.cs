using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Xp;

public sealed record StatEarning
{
    public required StatKey Stat { get; init; }
    public required decimal BaseXp { get; init; }
}
