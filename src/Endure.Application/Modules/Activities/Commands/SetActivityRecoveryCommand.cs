using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Activities.Dtos;
using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Activities.Repositories;
using Endure.Domain.Modules.Xp.Repositories;
using MediatR;

namespace Endure.Application.Modules.Activities.Commands;

public sealed class SetActivityRecoveryCommand : IRequest<ActivityRecoveryDto>
{
    public SetActivityRecoveryCommand(Guid appUserId, long activityId, bool? isRecovery)
    {
        AppUserId = appUserId;
        ActivityId = activityId;
        IsRecovery = isRecovery;
    }

    public Guid AppUserId { get; }
    public long ActivityId { get; }
    public bool? IsRecovery { get; }
}

internal sealed class SetActivityRecoveryCommandHandler : IRequestHandler<SetActivityRecoveryCommand, ActivityRecoveryDto>
{
    private readonly IStravaActivityRepository _stravaActivityRepository;
    private readonly IXpConfigRepository _xpConfigRepository;
    private readonly IActivityGameDataRepository _activityGameDataRepository;

    public SetActivityRecoveryCommandHandler(
        IStravaActivityRepository stravaActivityRepository,
        IXpConfigRepository xpConfigRepository,
        IActivityGameDataRepository activityGameDataRepository)
    {
        _stravaActivityRepository = stravaActivityRepository;
        _xpConfigRepository = xpConfigRepository;
        _activityGameDataRepository = activityGameDataRepository;
    }

    public async Task<ActivityRecoveryDto> Handle(SetActivityRecoveryCommand command, CancellationToken cancellationToken)
    {
        var activity = await _stravaActivityRepository.GetByIdAsync(command.ActivityId, command.AppUserId, cancellationToken);

        if (activity is null)
        {
            throw new NotFoundException("The activity does not exist.");
        }

        await _activityGameDataRepository.SetRecoveryOverrideAsync(activity.Id, command.IsRecovery, cancellationToken);

        var xpConfig = await _xpConfigRepository.GetAsync(cancellationToken);
        var recoveryOverrides = new Dictionary<long, bool>();

        if (command.IsRecovery is { } isRecovery)
        {
            recoveryOverrides[activity.Id] = isRecovery;
        }

        var classification = ActivityClassifier.Classify(activity, xpConfig, recoveryOverrides);

        var activityRecoveryDto = new ActivityRecoveryDto
        {
            ActivityId = activity.Id,
            RecoveryOverride = command.IsRecovery,
            IsRecovery = classification.IsRecovery
        };

        return activityRecoveryDto;
    }
}
