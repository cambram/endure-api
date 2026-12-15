using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.ContentPacks;
using ContentPackRegistry = Endure.Application.Modules.ContentPacks.ContentPacks;
using Endure.Application.Modules.Users;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Campaigns.Repositories;
using Endure.Domain.Modules.Users.Repositories;
using Endure.Domain.Modules.Xp.Repositories;
using MediatR;

namespace Endure.Application.Modules.Campaigns.Commands;

public sealed class CreateCampaignCommand : IRequest<CampaignDto>
{
    public CreateCampaignCommand(Guid appUserId, CreateCampaignRequest request)
    {
        AppUserId = appUserId;
        Request = request;
    }

    public Guid AppUserId { get; }
    public CreateCampaignRequest Request { get; }
}

internal sealed class CreateCampaignCommandHandler : IRequestHandler<CreateCampaignCommand, CampaignDto>
{
    private const int MaxRaceNameLength = 200;
    private const int FirstEventPredictionTokens = 2;
    private const int DefaultPredictionTokens = 1;

    private readonly ICampaignRepository _campaignRepository;
    private readonly IAppUserRepository _appUserRepository;
    private readonly IXpConfigRepository _xpConfigRepository;

    public CreateCampaignCommandHandler(ICampaignRepository campaignRepository, IAppUserRepository appUserRepository, IXpConfigRepository xpConfigRepository)
    {
        _campaignRepository = campaignRepository;
        _appUserRepository = appUserRepository;
        _xpConfigRepository = xpConfigRepository;
    }

    public async Task<CampaignDto> Handle(CreateCampaignCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var raceName = (request.RaceName ?? string.Empty).Trim();

        if (raceName.Length == 0 || raceName.Length > MaxRaceNameLength)
        {
            throw new ValidationException($"The race name must be between 1 and {MaxRaceNameLength} characters.");
        }

        var contentPack = ContentPackRegistry.Get(request.ContentPackId ?? string.Empty);

        var submittedDemands = request.RaceDemands ?? new Dictionary<string, decimal?>();

        var raceDemands = RaceDemandValidator.Validate(contentPack, submittedDemands);

        var classDefinition = contentPack.Classes.FirstOrDefault(c => string.Equals(c.Key, request.Class, StringComparison.OrdinalIgnoreCase));

        if (classDefinition is null)
        {
            var classKeys = string.Join(", ", contentPack.Classes.Select(c => c.Key));
            throw new ValidationException($"The class must be one of {classKeys}.");
        }

        if (request.StartDate is not { } startDate || request.EndDate is not { } endDate)
        {
            throw new ValidationException("The start date and the race date are required.");
        }

        if (endDate <= startDate)
        {
            throw new ValidationException("The race date must be after the start date.");
        }

        var appUser = await _appUserRepository.GetByIdAsync(command.AppUserId, cancellationToken);

        if (appUser is null)
        {
            throw new NotFoundException("The user does not exist.");
        }

        var today = UserTimezone.Today(appUser.Timezone);

        if (endDate < today)
        {
            throw new ValidationException("The race date cannot be in the past.");
        }

        if (await _campaignRepository.HasOverlapAsync(command.AppUserId, startDate, endDate, cancellationToken))
        {
            throw new ConflictException("This campaign overlaps another of your campaigns.");
        }

        var predictionTokens = DefaultPredictionTokens;

        if (request.FirstEventOfItsKind)
        {
            predictionTokens = FirstEventPredictionTokens;
        }

        var campaign = new Campaign
        {
            AppUserId = command.AppUserId,
            RaceName = raceName,
            ContentPackId = contentPack.Id,
            RaceDemands = raceDemands,
            PredictionTokens = predictionTokens,
            Class = classDefinition.Key,
            StartDate = startDate,
            EndDate = endDate
        };

        await _campaignRepository.AddAsync(campaign, cancellationToken);
        await _campaignRepository.SaveChangesAsync(cancellationToken);

        var xpConfig = await _xpConfigRepository.GetAsync(cancellationToken);

        var campaignDto = CampaignDtoBuilder.Build(campaign, today, xpConfig);

        return campaignDto;
    }
}
