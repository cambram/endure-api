using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Activities.Dtos;

public sealed record ActivityXpDto
{
    public required StatKey Stat { get; init; }
    public required int Xp { get; init; }
    public required int? UncappedXp { get; init; }
    public required int? PaceXp { get; init; }
    public required int? HeartRateXp { get; init; }
}
