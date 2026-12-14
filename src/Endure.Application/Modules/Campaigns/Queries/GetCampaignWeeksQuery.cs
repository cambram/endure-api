using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.Users;
using Endure.Domain.Modules.Activities.Repositories;
using Endure.Domain.Modules.Campaigns.Repositories;
using Endure.Domain.Modules.Users.Repositories;
using Endure.Domain.Modules.Xp.Entities;
using Endure.Domain.Modules.Xp.Repositories;
using MediatR;

namespace Endure.Application.Modules.Campaigns.Queries;

public sealed class GetCampaignWeeksQuery : IRequest<IReadOnlyList<CampaignWeekDto>>
{
    public GetCampaignWeeksQuery(Guid appUserId, long campaignId)
    {
        AppUserId = appUserId;
        CampaignId = campaignId;
    }

    public Guid AppUserId { get; }
    public long CampaignId { get; }
}

internal sealed class GetCampaignWeeksQueryHandler : IRequestHandler<GetCampaignWeeksQuery, IReadOnlyList<CampaignWeekDto>>
{
    private readonly ICampaignRepository _campaignRepository;
    private readonly IAppUserRepository _appUserRepository;
    private readonly IStravaActivityRepository _stravaActivityRepository;
    private readonly IXpConfigRepository _xpConfigRepository;
    private readonly IXpAwardRepository _xpAwardRepository;
    private readonly IActivityGameDataRepository _activityGameDataRepository;

    public GetCampaignWeeksQueryHandler(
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

    public async Task<IReadOnlyList<CampaignWeekDto>> Handle(GetCampaignWeeksQuery query, CancellationToken cancellationToken)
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

        var xpConfig = await _xpConfigRepository.GetAsync(cancellationToken);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(appUser.Timezone);
        var today = UserTimezone.Today(appUser.Timezone);

        var windowStartUtc = UserTimezone.LocalMidnightUtc(campaign.StartDate, timeZone);
        var windowEndUtc = UserTimezone.LocalMidnightUtc(campaign.EndDate.AddDays(1), timeZone);
        var activities = await _stravaActivityRepository.ListInWindowAsync(appUser.Id, windowStartUtc, windowEndUtc, cancellationToken);
        var activitiesByDay = activities
            .ToLookup(a => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(a.StartDate, timeZone)));

        var recoveryOverrides = await _activityGameDataRepository.GetRecoveryOverridesAsync(activities.Select(a => a.Id).ToList(), cancellationToken);

        var awards = await _xpAwardRepository.ListByCampaignAsync(campaign.Id, cancellationToken);
        var datedAwards = awards
            .Where(a => a.AwardDate != null)
            .ToList();

        var weeks = CampaignCalendar.Weeks(campaign.StartDate, campaign.EndDate);
        var weekSummaries = new List<WeekSummary>();
        var weekDtos = new List<CampaignWeekDto>();

        foreach (var week in weeks.Where(w => w.StartDate <= today))
        {
            var isComplete = CampaignCalendar.IsComplete(week, today);
            var summarisedWeek = week;

            if (!isComplete)
            {
                summarisedWeek = week with { EndDate = today };
            }

            var weekSummary = WeekSummaries.Build(summarisedWeek, activitiesByDay, xpConfig, recoveryOverrides);
            var restDays = weekSummary.RestDays
                .Where(d => d < today)
                .ToList();

            if (isComplete || weekSummary.Qualifies)
            {
                weekSummaries.Add(weekSummary);
            }

            var streak = WeekSummaries.Streak(weekSummaries);

            var weekAwards = datedAwards
                .Where(a => week.StartDate <= a.AwardDate && a.AwardDate <= week.EndDate)
                .ToList();

            var weekDto = new CampaignWeekDto
            {
                Number = week.Number,
                StartDate = week.StartDate,
                EndDate = week.EndDate,
                IsComplete = isComplete,
                Sessions = weekSummary.Sessions,
                SessionsToQualify = xpConfig.SessionsPerQualifyingWeek,
                TrainingLoadSeconds = weekSummary.TrainingLoadSeconds,
                RestDays = restDays,
                Qualifies = weekSummary.Qualifies,
                Streak = streak,
                ConXp = weekAwards.Where(a => a.Stat == Stat.Con).Sum(a => a.Xp),
                WisXp = weekAwards.Where(a => a.Stat == Stat.Wis).Sum(a => a.Xp)
            };

            weekDtos.Add(weekDto);
        }

        return weekDtos;
    }
}
