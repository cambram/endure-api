using Endure.Domain.Modules.Recovery.Entities;

namespace Endure.Application.Modules.Recovery.Dtos;

public sealed record RecoveryLogDto
{
    public required long Id { get; init; }
    public required DateOnly RecoveryDate { get; init; }
    public required RecoveryKind Kind { get; init; }
}
