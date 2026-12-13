using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Activities.Dtos;
using Endure.Application.Modules.Users;
using Endure.Domain.Modules.Activities.Repositories;
using Endure.Domain.Modules.Campaigns.Repositories;
using Endure.Domain.Modules.Users.Repositories;
using MediatR;

namespace Endure.Application.Modules.Activities.Queries;

public sealed class GetCampaignActivitiesQuery : IRequest<IReadOnlyList<StravaActivityDto>>
{
    public GetCampaignActivitiesQuery(Guid appUserId, long campaignId)
    {
        AppUserId = appUserId;
        CampaignId = campaignId;
    }

    public Guid AppUserId { get; }
    public long CampaignId { get; }
}

internal sealed class GetCampaignActivitiesQueryHandler : IRequestHandler<GetCampaignActivitiesQuery, IReadOnlyList<StravaActivityDto>>
{
    private readonly ICampaignRepository _campaignRepository;
    private readonly IAppUserRepository _appUserRepository;
    private readonly IStravaActivityRepository _stravaActivityRepository;

    public GetCampaignActivitiesQueryHandler(
        ICampaignRepository campaignRepository,
        IAppUserRepository appUserRepository,
        IStravaActivityRepository stravaActivityRepository)
    {
        _campaignRepository = campaignRepository;
        _appUserRepository = appUserRepository;
        _stravaActivityRepository = stravaActivityRepository;
    }

    public async Task<IReadOnlyList<StravaActivityDto>> Handle(GetCampaignActivitiesQuery query, CancellationToken cancellationToken)
    {
        var campaign = await _campaignRepository.GetByIdAsync(query.CampaignId, query.AppUserId, cancellationToken);

        if (campaign is null)
        {
            throw new NotFoundException("The campaign does not exist.");
        }

        var appUser = await _appUserRepository.GetByIdAsync(query.AppUserId, cancellationToken);

        if (appUser is null)
        {
            throw new NotFoundException("The user does not exist.");
        }

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(appUser.Timezone);
        var windowStartUtc = UserTimezone.LocalMidnightUtc(campaign.StartDate, timeZone);
        var windowEndUtc = UserTimezone.LocalMidnightUtc(campaign.EndDate.AddDays(1), timeZone);

        var activities = await _stravaActivityRepository.ListInWindowAsync(appUser.Id, windowStartUtc, windowEndUtc, cancellationToken);

        var activityDtos = new List<StravaActivityDto>();

        foreach (var activity in activities)
        {
            var activityDto = new StravaActivityDto
            {
                Id = activity.Id,
                Name = activity.Name,
                SportType = activity.SportType,
                DistanceM = activity.Distance,
                MovingTimeS = activity.MovingTime,
                TotalElevationGainM = activity.TotalElevationGain,
                StartDateLocal = activity.StartDateLocal
            };

            activityDtos.Add(activityDto);
        }

        return activityDtos;
    }
}
