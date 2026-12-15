using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.Users;
using Endure.Domain.Modules.Activities.Repositories;
using Endure.Domain.Modules.Campaigns.Repositories;
using Endure.Domain.Modules.Recovery.Repositories;
using Endure.Domain.Modules.Users.Repositories;
using Endure.Domain.Modules.Xp.Repositories;

namespace Endure.Application.Modules.Campaigns;

internal sealed class CorruptionInputsLoader
{
    private readonly ICampaignRepository _campaignRepository;
    private readonly IAppUserRepository _appUserRepository;
    private readonly IStravaActivityRepository _stravaActivityRepository;
    private readonly IXpConfigRepository _xpConfigRepository;
    private readonly IActivityGameDataRepository _activityGameDataRepository;
    private readonly IRecoveryLogRepository _recoveryLogRepository;

    public CorruptionInputsLoader(
        ICampaignRepository campaignRepository,
        IAppUserRepository appUserRepository,
        IStravaActivityRepository stravaActivityRepository,
        IXpConfigRepository xpConfigRepository,
        IActivityGameDataRepository activityGameDataRepository,
        IRecoveryLogRepository recoveryLogRepository)
    {
        _campaignRepository = campaignRepository;
        _appUserRepository = appUserRepository;
        _stravaActivityRepository = stravaActivityRepository;
        _xpConfigRepository = xpConfigRepository;
        _activityGameDataRepository = activityGameDataRepository;
        _recoveryLogRepository = recoveryLogRepository;
    }

    public async Task<CorruptionInputs> LoadAsync(Guid appUserId, long campaignId, CancellationToken cancellationToken)
    {
        var campaign = await _campaignRepository.GetByIdAsync(campaignId, appUserId, cancellationToken);

        if (campaign is null)
        {
            throw new NotFoundException("The campaign does not exist.");
        }

        var appUser = await _appUserRepository.GetByIdAsync(appUserId, cancellationToken);

        if (appUser is null)
        {
            throw new NotFoundException("The user does not exist.");
        }

        var xpConfig = await _xpConfigRepository.GetAsync(cancellationToken);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(appUser.Timezone);

        var today = UserTimezone.Today(appUser.Timezone);
        var lastDay = today;

        if (campaign.EndDate < lastDay)
        {
            lastDay = campaign.EndDate;
        }

        var windowStartUtc = UserTimezone.LocalMidnightUtc(campaign.StartDate, timeZone);
        var windowEndUtc = UserTimezone.LocalMidnightUtc(lastDay.AddDays(1), timeZone);
        var contentPack = ContentPacks.ContentPacks.Get(campaign.ContentPackId);
        var lookbackDays = 0;

        foreach (var rule in contentPack.CorruptionRules)
        {
            lookbackDays = Math.Max(lookbackDays, rule.LookbackDays);
        }

        var lookbackStartUtc = UserTimezone.LocalMidnightUtc(campaign.StartDate.AddDays(-lookbackDays), timeZone);
        var lookbackActivities = await _stravaActivityRepository.ListInWindowAsync(appUser.Id, lookbackStartUtc, windowEndUtc, cancellationToken);
        var lookbackByDay = lookbackActivities
            .OrderBy(a => a.StartDate)
            .ToLookup(a => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(a.StartDate, timeZone)));
        var activities = lookbackActivities.Where(a => a.StartDate >= windowStartUtc).ToList();
        var activitiesByDay = activities
            .OrderBy(a => a.StartDate)
            .ToLookup(a => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(a.StartDate, timeZone)));

        var recoveryOverrides = await _activityGameDataRepository.GetRecoveryOverridesAsync(activities.Select(a => a.Id).ToList(), cancellationToken);

        var recoveryLogs = await _recoveryLogRepository.ListInRangeAsync(appUser.Id, campaign.StartDate, lastDay, cancellationToken);
        var loggedRecoveryDays = recoveryLogs.Select(r => r.RecoveryDate).ToHashSet();

        var corruptionInputs = new CorruptionInputs
        {
            Campaign = campaign,
            Today = today,
            LastDay = lastDay,
            XpConfig = xpConfig,
            ContentPack = contentPack,
            Weeks = CampaignCalendar.Weeks(campaign.StartDate, campaign.EndDate),
            Activities = activities,
            ActivitiesByDay = activitiesByDay,
            LookbackByDay = lookbackByDay,
            RecoveryOverrides = recoveryOverrides,
            LoggedRecoveryDays = loggedRecoveryDays
        };

        return corruptionInputs;
    }
}
