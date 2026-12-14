namespace Endure.Application.Modules.Activities.Dtos;

public sealed record ActivityRecoveryDto
{
    public required long ActivityId { get; init; }
    public required bool? RecoveryOverride { get; init; }
    public required bool IsRecovery { get; init; }
}
