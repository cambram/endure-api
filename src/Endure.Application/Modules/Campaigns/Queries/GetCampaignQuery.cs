using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Domain.Modules.Campaigns.Repositories;
using MediatR;

namespace Endure.Application.Modules.Campaigns.Queries;

public sealed class GetCampaignQuery : IRequest<CampaignDto>
{
    public GetCampaignQuery(Guid appUserId, long campaignId)
    {
        AppUserId = appUserId;
        CampaignId = campaignId;
    }

    public Guid AppUserId { get; }
    public long CampaignId { get; }
}

internal sealed class GetCampaignQueryHandler : IRequestHandler<GetCampaignQuery, CampaignDto>
{
    private readonly ICampaignRepository _campaignRepository;

    public GetCampaignQueryHandler(ICampaignRepository campaignRepository)
    {
        _campaignRepository = campaignRepository;
    }

    public async Task<CampaignDto> Handle(GetCampaignQuery query, CancellationToken cancellationToken)
    {
        var campaign = await _campaignRepository.GetByIdAsync(query.CampaignId, query.AppUserId, cancellationToken);

        if (campaign is null)
        {
            throw new NotFoundException("The campaign does not exist.");
        }

        var raceTargets = CampaignRules.TrainingTargets(campaign.RaceDistanceKm, campaign.RaceElevationGainM);

        var campaignDto = new CampaignDto
        {
            Id = campaign.Id,
            RaceName = campaign.RaceName,
            RaceDistanceKm = campaign.RaceDistanceKm,
            RaceElevationGainM = campaign.RaceElevationGainM,
            Class = campaign.Class,
            SuggestedClass = CampaignRules.SuggestClass(campaign.RaceDistanceKm, campaign.RaceElevationGainM),
            BossHp = campaign.RaceDistanceKm,
            BossHeight = campaign.RaceElevationGainM,
            LongRunTargetKm = raceTargets.LongRunKm,
            ClimbTargetM = raceTargets.ClimbM,
            StartDate = campaign.StartDate,
            EndDate = campaign.EndDate,
            CreatedAtUtc = campaign.CreatedAtUtc
        };

        return campaignDto;
    }
}
