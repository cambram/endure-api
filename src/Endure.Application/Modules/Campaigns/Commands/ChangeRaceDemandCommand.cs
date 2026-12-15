using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.Users;
using Endure.Domain.Modules.Campaigns.Repositories;
using Endure.Domain.Modules.Users.Repositories;
using Endure.Domain.Modules.Xp.Repositories;
using MediatR;

namespace Endure.Application.Modules.Campaigns.Commands;

public sealed class ChangeRaceDemandCommand : IRequest<CampaignDto>
{
    public ChangeRaceDemandCommand(Guid appUserId, long campaignId, string demandKey, decimal? value)
    {
        AppUserId = appUserId;
        CampaignId = campaignId;
        DemandKey = demandKey;
        Value = value;
    }

    public Guid AppUserId { get; }
    public long CampaignId { get; }
    public string DemandKey { get; }
    public decimal? Value { get; }
}

internal sealed class ChangeRaceDemandCommandHandler : IRequestHandler<ChangeRaceDemandCommand, CampaignDto>
{
    private readonly ICampaignRepository _campaignRepository;
    private readonly IAppUserRepository _appUserRepository;
    private readonly IXpConfigRepository _xpConfigRepository;

    public ChangeRaceDemandCommandHandler(ICampaignRepository campaignRepository, IAppUserRepository appUserRepository, IXpConfigRepository xpConfigRepository)
    {
        _campaignRepository = campaignRepository;
        _appUserRepository = appUserRepository;
        _xpConfigRepository = xpConfigRepository;
    }

    public async Task<CampaignDto> Handle(ChangeRaceDemandCommand command, CancellationToken cancellationToken)
    {
        var campaign = await _campaignRepository.GetByIdAsync(command.CampaignId, command.AppUserId, cancellationToken);

        if (campaign is null)
        {
            throw new NotFoundException("The campaign does not exist.");
        }

        var contentPack = ContentPacks.ContentPacks.Get(campaign.ContentPackId);

        var demand = contentPack.RaceDemands.FirstOrDefault(d => string.Equals(d.Key, command.DemandKey, StringComparison.OrdinalIgnoreCase));

        if (demand is null || !demand.IsPrediction)
        {
            throw new ValidationException("Only a predicted race demand can be changed.");
        }

        if (command.Value is not { } value)
        {
            throw new ValidationException($"The race {demand.Label.ToLowerInvariant()} is required.");
        }

        if (value < demand.Min || value > demand.Max)
        {
            throw new ValidationException($"The race {demand.Label.ToLowerInvariant()} must be between {demand.Min} and {demand.Max} {demand.Unit}.");
        }

        // ASSUMPTION(M9-6): a finished campaign can still spend a token and change a prediction (the web hides the panel but the API allows it). Review: confirm, or reject finished campaigns with 409/400.
        var wasSpent = await _campaignRepository.TrySpendPredictionTokenAsync(campaign, demand.Key, value, cancellationToken);

        if (!wasSpent)
        {
            throw new ConflictException("You have no prediction tokens left.");
        }

        var appUser = await _appUserRepository.GetByIdAsync(command.AppUserId, cancellationToken);

        if (appUser is null)
        {
            throw new NotFoundException("The user does not exist.");
        }

        var today = UserTimezone.Today(appUser.Timezone);

        var xpConfig = await _xpConfigRepository.GetAsync(cancellationToken);

        var campaignDto = CampaignDtoBuilder.Build(campaign, today, xpConfig);

        return campaignDto;
    }
}
