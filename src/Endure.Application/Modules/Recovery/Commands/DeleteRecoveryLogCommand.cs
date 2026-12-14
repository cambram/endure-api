using Endure.Application.Common.Exceptions;
using Endure.Domain.Modules.Recovery.Repositories;
using MediatR;

namespace Endure.Application.Modules.Recovery.Commands;

public sealed class DeleteRecoveryLogCommand : IRequest
{
    public DeleteRecoveryLogCommand(Guid appUserId, long recoveryLogId)
    {
        AppUserId = appUserId;
        RecoveryLogId = recoveryLogId;
    }

    public Guid AppUserId { get; }
    public long RecoveryLogId { get; }
}

internal sealed class DeleteRecoveryLogCommandHandler : IRequestHandler<DeleteRecoveryLogCommand>
{
    private readonly IRecoveryLogRepository _recoveryLogRepository;

    public DeleteRecoveryLogCommandHandler(IRecoveryLogRepository recoveryLogRepository)
    {
        _recoveryLogRepository = recoveryLogRepository;
    }

    public async Task Handle(DeleteRecoveryLogCommand command, CancellationToken cancellationToken)
    {
        var deleted = await _recoveryLogRepository.DeleteAsync(command.RecoveryLogId, command.AppUserId, cancellationToken);

        if (!deleted)
        {
            throw new NotFoundException("The recovery log does not exist.");
        }
    }
}
