using Endure.Domain.Modules.Recovery.Entities;

namespace Endure.Application.Modules.Recovery.Dtos;

public sealed record CreateRecoveryLogRequest(DateOnly? RecoveryDate, RecoveryKind? Kind);
