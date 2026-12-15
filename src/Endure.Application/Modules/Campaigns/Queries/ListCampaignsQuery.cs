using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.Users;
using Endure.Domain.Modules.Campaigns.Repositories;
using Endure.Domain.Modules.Users.Repositories;
using Endure.Domain.Modules.Xp.Repositories;
using MediatR;

namespace Endure.Application.Modules.Campaigns.Queries;

public sealed class ListCampaignsQuery : IRequest<IReadOnlyList<CampaignDto>>
{
    public ListCampaignsQuery(Guid appUserId)
    {
        AppUserId = appUserId;
    }

    public Guid AppUserId { get; }
}

internal sealed class ListCampaignsQueryHandler : IRequestHandler<ListCampaignsQuery, IReadOnlyList<CampaignDto>>
{
    private readonly ICampaignRepository _campaignRepository;
    private readonly IAppUserRepository _appUserRepository;
    private readonly IXpConfigRepository _xpConfigRepository;

    public ListCampaignsQueryHandler(ICampaignRepository campaignRepository, IAppUserRepository appUserRepository, IXpConfigRepository xpConfigRepository)
    {
        _campaignRepository = campaignRepository;
        _appUserRepository = appUserRepository;
        _xpConfigRepository = xpConfigRepository;
    }

    public async Task<IReadOnlyList<CampaignDto>> Handle(ListCampaignsQuery query, CancellationToken cancellationToken)
    {
        var appUser = await _appUserRepository.GetByIdAsync(query.AppUserId, cancellationToken);

        if (appUser is null)
        {
            throw new NotFoundException("The user does not exist.");
        }

        var today = UserTimezone.Today(appUser.Timezone);
        var xpConfig = await _xpConfigRepository.GetAsync(cancellationToken);
        var campaigns = await _campaignRepository.ListAsync(query.AppUserId, cancellationToken);
        var campaignDtos = new List<CampaignDto>();

        foreach (var campaign in campaigns)
        {
            campaignDtos.Add(CampaignDtoBuilder.Build(campaign, today, xpConfig));
        }

        return campaignDtos;
    }
}
