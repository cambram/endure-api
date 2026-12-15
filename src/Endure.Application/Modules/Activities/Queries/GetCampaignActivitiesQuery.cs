using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Activities.Dtos;
using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.Users;
using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Activities.Repositories;
using Endure.Domain.Modules.Campaigns.Repositories;
using Endure.Domain.Modules.Users.Repositories;
using Endure.Domain.Modules.Xp.Entities;
using Endure.Domain.Modules.Xp.Repositories;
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
    private readonly IXpConfigRepository _xpConfigRepository;
    private readonly IXpAwardRepository _xpAwardRepository;
    private readonly IActivityGameDataRepository _activityGameDataRepository;

    public GetCampaignActivitiesQueryHandler(
        ICampaignRepository campaignRepository,
        IAppUserRepository appUserRepository,
        IStravaActivityRepository stravaActivityRepository,
        IXpConfigRepository xpConfigRepository,
        IXpAwardRepository xpAwardRepository,
        IActivityGameDataRepository activityGameDataRepository)
    {
        _campaignRepository = campaignRepository;
        _appUserRepository = appUserRepository;
        _stravaActivityRepository = stravaActivityRepository;
        _xpConfigRepository = xpConfigRepository;
        _xpAwardRepository = xpAwardRepository;
        _activityGameDataRepository = activityGameDataRepository;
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

        var xpConfig = await _xpConfigRepository.GetAsync(cancellationToken);
        var contentPack = ContentPacks.ContentPacks.Get(campaign.ContentPackId);
        var awards = await _xpAwardRepository.ListByCampaignAsync(campaign.Id, cancellationToken);
        var awardsByActivity = awards
            .Where(a => a.Source == XpSource.Activity)
            .ToLookup(a => a.ActivityId);
        var recoveryOverrides = await _activityGameDataRepository.GetRecoveryOverridesAsync(activities.Select(a => a.Id).ToList(), cancellationToken);
        var rolls = await _activityGameDataRepository.GetRollsAsync(activities.Select(a => a.Id).ToList(), cancellationToken);

        var efficiencyEarnings = EfficiencyXp.Compute(activities, contentPack, xpConfig, recoveryOverrides);
        var activityDtos = new List<StravaActivityDto>();

        foreach (var activity in activities)
        {
            var classification = ActivityClassifier.Classify(activity, xpConfig, contentPack, recoveryOverrides);

            bool? recoveryOverride = null;

            if (recoveryOverrides.TryGetValue(activity.Id, out var storedOverride))
            {
                recoveryOverride = storedOverride;
            }

            int? d20Roll = null;
            int? d20DroppedRoll = null;

            if (rolls.TryGetValue(activity.Id, out var storedRoll))
            {
                d20Roll = storedRoll.D20Roll;
                d20DroppedRoll = storedRoll.D20DroppedRoll;
            }

            var awardDtos = new List<ActivityXpDto>();
            var isRaceDay = DateOnly.FromDateTime(activity.StartDateLocal) == campaign.EndDate;

            foreach (var award in awardsByActivity[activity.Id])
            {
                // ASSUMPTION(M8-6): the uncapped XP is recomputed from the pack caps at read time, so an award written before M8 shows as capped when today's cap would cut it. Review: confirm that is acceptable, or store the uncapped XP on the award.
                int? uncappedXp = null;
                var earning = classification.Earnings.FirstOrDefault(e => e.Stat == award.Stat);

                if (earning is not null)
                {
                    uncappedXp = ActivityCaps.UncappedXp(award.Xp, earning, campaign, contentPack, isRaceDay);
                }

                EfficiencyEarning? efficiency = null;

                if (award.PaceXp is not null)
                {
                    efficiency = efficiencyEarnings[activity.Id].FirstOrDefault(e => e.Stat == award.Stat);
                }

                var awardDto = new ActivityXpDto
                {
                    Stat = award.Stat,
                    Xp = award.Xp,
                    UncappedXp = uncappedXp,
                    PaceXp = award.PaceXp,
                    HeartRateXp = award.HeartRateXp,
                    SpeedMps = efficiency?.SpeedMps,
                    BaselineSpeedMps = efficiency?.BaselineSpeedMps,
                    HeartRate = efficiency?.HeartRate,
                    BaselineHeartRate = efficiency?.BaselineHeartRate
                };

                awardDtos.Add(awardDto);
            }

            var activityDto = new StravaActivityDto
            {
                Id = activity.Id,
                Name = activity.Name,
                SportType = activity.SportType,
                DistanceM = activity.Distance,
                MovingTimeS = activity.MovingTime,
                TotalElevationGainM = activity.TotalElevationGain,
                StartDateLocal = activity.StartDateLocal,
                IsRecovery = classification.IsRecovery,
                RecoveryOverride = recoveryOverride,
                D20Roll = d20Roll,
                D20DroppedRoll = d20DroppedRoll,
                Awards = awardDtos
            };

            activityDtos.Add(activityDto);
        }

        return activityDtos;
    }
}
