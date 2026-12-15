using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.Users;
using Endure.Domain.Modules.Campaigns.Repositories;
using Endure.Domain.Modules.Users.Repositories;
using Endure.Domain.Modules.Xp.Repositories;
using MediatR;

namespace Endure.Application.Modules.Campaigns.Queries;

public sealed class GetActiveCampaignQuery : IRequest<CampaignDto>
{
    public GetActiveCampaignQuery(Guid appUserId)
    {
        AppUserId = appUserId;
    }

    public Guid AppUserId { get; }
}

internal sealed class GetActiveCampaignQueryHandler : IRequestHandler<GetActiveCampaignQuery, CampaignDto>
{
    private readonly ICampaignRepository _campaignRepository;
    private readonly IAppUserRepository _appUserRepository;
    private readonly IXpConfigRepository _xpConfigRepository;

    public GetActiveCampaignQueryHandler(ICampaignRepository campaignRepository, IAppUserRepository appUserRepository, IXpConfigRepository xpConfigRepository)
    {
        _campaignRepository = campaignRepository;
        _appUserRepository = appUserRepository;
        _xpConfigRepository = xpConfigRepository;
    }

    public async Task<CampaignDto> Handle(GetActiveCampaignQuery query, CancellationToken cancellationToken)
    {
        var appUser = await _appUserRepository.GetByIdAsync(query.AppUserId, cancellationToken);

        if (appUser is null)
        {
            throw new NotFoundException("The user does not exist.");
        }

        var today = UserTimezone.Today(appUser.Timezone);
        var campaign = await _campaignRepository.GetActiveAsync(query.AppUserId, today, cancellationToken);

        if (campaign is null)
        {
            campaign = await _campaignRepository.GetLatestEndedAsync(query.AppUserId, today, cancellationToken);
        }

        if (campaign is null)
        {
            throw new NotFoundException("You have no campaign.");
        }

        var xpConfig = await _xpConfigRepository.GetAsync(cancellationToken);

        var campaignDto = CampaignDtoBuilder.Build(campaign, today, xpConfig);

        return campaignDto;
    }
}
