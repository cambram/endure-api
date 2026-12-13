using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Activities.Dtos;

public sealed record ActivityXpDto
{
    public required Stat Stat { get; init; }
    public required int Xp { get; init; }
}
