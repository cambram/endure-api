using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Recovery.Dtos;
using Endure.Domain.Modules.Recovery.Entities;
using Endure.Domain.Modules.Recovery.Repositories;
using MediatR;

namespace Endure.Application.Modules.Recovery.Commands;

public sealed class CreateRecoveryLogCommand : IRequest<RecoveryLogDto>
{
    public CreateRecoveryLogCommand(Guid appUserId, CreateRecoveryLogRequest request)
    {
        AppUserId = appUserId;
        Request = request;
    }

    public Guid AppUserId { get; }
    public CreateRecoveryLogRequest Request { get; }
}

internal sealed class CreateRecoveryLogCommandHandler : IRequestHandler<CreateRecoveryLogCommand, RecoveryLogDto>
{
    private readonly IRecoveryLogRepository _recoveryLogRepository;

    public CreateRecoveryLogCommandHandler(IRecoveryLogRepository recoveryLogRepository)
    {
        _recoveryLogRepository = recoveryLogRepository;
    }

    public async Task<RecoveryLogDto> Handle(CreateRecoveryLogCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;

        if (request.RecoveryDate is not { } recoveryDate)
        {
            throw new ValidationException("The recovery date is required.");
        }

        if (request.Kind is not { } kind || !Enum.IsDefined(kind))
        {
            throw new ValidationException("The kind must be Sauna, IceBath, ColdPlunge or Other.");
        }

        var recoveryLog = new RecoveryLog
        {
            AppUserId = command.AppUserId,
            RecoveryDate = recoveryDate,
            Kind = kind
        };

        await _recoveryLogRepository.AddAsync(recoveryLog, cancellationToken);

        var recoveryLogDto = new RecoveryLogDto
        {
            Id = recoveryLog.Id,
            RecoveryDate = recoveryLog.RecoveryDate,
            Kind = recoveryLog.Kind
        };

        return recoveryLogDto;
    }
}
