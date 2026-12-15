using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Activities.Dtos;

public sealed record ActivityXpDto
{
    public required StatKey Stat { get; init; }
    public required int Xp { get; init; }
    public required int? UncappedXp { get; init; }
    public int? PaceXp { get; init; }
    public int? HeartRateXp { get; init; }
}
