using Endure.Application.Modules.Recovery.Dtos;
using Endure.Domain.Modules.Recovery.Repositories;
using MediatR;

namespace Endure.Application.Modules.Recovery.Queries;

public sealed class ListRecoveryLogsQuery : IRequest<IReadOnlyList<RecoveryLogDto>>
{
    public ListRecoveryLogsQuery(Guid appUserId)
    {
        AppUserId = appUserId;
    }

    public Guid AppUserId { get; }
}

internal sealed class ListRecoveryLogsQueryHandler : IRequestHandler<ListRecoveryLogsQuery, IReadOnlyList<RecoveryLogDto>>
{
    private readonly IRecoveryLogRepository _recoveryLogRepository;

    public ListRecoveryLogsQueryHandler(IRecoveryLogRepository recoveryLogRepository)
    {
        _recoveryLogRepository = recoveryLogRepository;
    }

    public async Task<IReadOnlyList<RecoveryLogDto>> Handle(ListRecoveryLogsQuery query, CancellationToken cancellationToken)
    {
        var recoveryLogs = await _recoveryLogRepository.ListAsync(query.AppUserId, cancellationToken);

        var recoveryLogDtos = new List<RecoveryLogDto>();

        foreach (var recoveryLog in recoveryLogs)
        {
            var recoveryLogDto = new RecoveryLogDto
            {
                Id = recoveryLog.Id,
                RecoveryDate = recoveryLog.RecoveryDate,
                Kind = recoveryLog.Kind
            };

            recoveryLogDtos.Add(recoveryLogDto);
        }

        return recoveryLogDtos;
    }
}
