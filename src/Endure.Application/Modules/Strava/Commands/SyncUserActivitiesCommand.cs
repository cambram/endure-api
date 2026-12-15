using Endure.Application.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Strava.Dtos;
using Endure.Application.Modules.Users;
using Endure.Application.Modules.Xp.Commands;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Activities.Repositories;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Campaigns.Repositories;
using Endure.Domain.Modules.Users.Repositories;
using MediatR;

namespace Endure.Application.Modules.Strava.Commands;

public sealed class SyncUserActivitiesCommand : IRequest<StravaSyncDto>
{
    public SyncUserActivitiesCommand(Guid appUserId)
    {
        AppUserId = appUserId;
    }

    public Guid AppUserId { get; }
}

internal sealed class SyncUserActivitiesCommandHandler : IRequestHandler<SyncUserActivitiesCommand, StravaSyncDto>
{
    private const int PerPage = 200;
    private const int LeadInDays = 30;
    private static readonly TimeSpan Overlap = TimeSpan.FromDays(2);

    private readonly IAppUserRepository _appUserRepository;
    private readonly ICampaignRepository _campaignRepository;
    private readonly IStravaActivityRepository _stravaActivityRepository;
    private readonly IStravaActivityClient _stravaActivityClient;
    private readonly IStravaTokenProvider _stravaTokenProvider;
    private readonly ISender _sender;

    public SyncUserActivitiesCommandHandler(
        IAppUserRepository appUserRepository,
        ICampaignRepository campaignRepository,
        IStravaActivityRepository stravaActivityRepository,
        IStravaActivityClient stravaActivityClient,
        IStravaTokenProvider stravaTokenProvider,
        ISender sender)
    {
        _appUserRepository = appUserRepository;
        _campaignRepository = campaignRepository;
        _stravaActivityRepository = stravaActivityRepository;
        _stravaActivityClient = stravaActivityClient;
        _stravaTokenProvider = stravaTokenProvider;
        _sender = sender;
    }

    public async Task<StravaSyncDto> Handle(SyncUserActivitiesCommand command, CancellationToken cancellationToken)
    {
        var startedAtUtc = DateTime.UtcNow;

        var appUser = await _appUserRepository.GetByIdAsync(command.AppUserId, cancellationToken);

        if (appUser is null)
        {
            throw new NotFoundException("The user does not exist.");
        }

        var today = UserTimezone.Today(appUser.Timezone);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(appUser.Timezone);
        var campaign = await _campaignRepository.GetActiveAsync(appUser.Id, today, cancellationToken);

        if (campaign is null)
        {
            var endedCampaign = await _campaignRepository.GetLatestEndedAsync(appUser.Id, today, cancellationToken);

            if (endedCampaign is not null && !HasFinalPass(endedCampaign, timeZone))
            {
                campaign = endedCampaign;
            }
        }

        if (campaign is null || appUser.StravaAthleteId is null)
        {
            var skippedDto = new StravaSyncDto
            {
                Skipped = true,
                ActivityCount = 0,
                AwardsInserted = 0,
                LastSyncedAtUtc = campaign?.LastSyncedAtUtc
            };

            return skippedDto;
        }

        var windowStartUtc = UserTimezone.LocalMidnightUtc(campaign.StartDate.AddDays(-LeadInDays), timeZone);
        var windowEndUtc = UserTimezone.LocalMidnightUtc(campaign.EndDate.AddDays(1), timeZone);

        if (campaign.LastSyncedAtUtc is { } lastSyncedAtUtc && lastSyncedAtUtc - Overlap > windowStartUtc)
        {
            windowStartUtc = DateTime.SpecifyKind(lastSyncedAtUtc - Overlap, DateTimeKind.Utc);
        }

        var accessToken = await _stravaTokenProvider.GetAccessTokenAsync(appUser, cancellationToken);
        var after = new DateTimeOffset(windowStartUtc).ToUnixTimeSeconds();
        var before = new DateTimeOffset(windowEndUtc).ToUnixTimeSeconds();
        var activities = new List<StravaActivity>();
        var page = 1;
        var pageSize = PerPage;

        while (pageSize == PerPage)
        {
            var pageActivities = await _stravaActivityClient.GetActivitiesAsync(accessToken, after, before, page, PerPage, cancellationToken);

            activities.AddRange(pageActivities);
            pageSize = pageActivities.Count;
            page++;
        }

        foreach (var activity in activities)
        {
            activity.AppUserId = appUser.Id;
            activity.FetchedAtUtc = startedAtUtc;
        }

        await _stravaActivityRepository.UpsertAsync(activities, cancellationToken);

        campaign.LastSyncedAtUtc = startedAtUtc;
        await _campaignRepository.SaveChangesAsync(cancellationToken);

        var processCampaign = await _sender.Send(new ProcessCampaignCommand(appUser.Id, campaign.Id), cancellationToken);

        var stravaSyncDto = new StravaSyncDto
        {
            Skipped = false,
            ActivityCount = activities.Count,
            AwardsInserted = processCampaign.AwardsInserted,
            LastSyncedAtUtc = startedAtUtc
        };

        return stravaSyncDto;
    }

    private static bool HasFinalPass(Campaign campaign, TimeZoneInfo timeZone)
    {
        if (campaign.LastSyncedAtUtc is not { } lastSyncedAtUtc)
        {
            return false;
        }

        return lastSyncedAtUtc >= UserTimezone.LocalMidnightUtc(campaign.EndDate.AddDays(1), timeZone);
    }
}
