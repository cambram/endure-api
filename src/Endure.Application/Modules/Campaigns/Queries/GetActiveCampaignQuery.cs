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
            throw new NotFoundException("You have no active or upcoming campaign.");
        }

        var xpConfig = await _xpConfigRepository.GetAsync(cancellationToken);

        var raceTargets = CampaignRules.TrainingTargets(campaign.RaceDistanceKm, campaign.RaceElevationGainM, xpConfig);

        var weeks = CampaignCalendar.Weeks(campaign.StartDate, campaign.EndDate);

        var campaignDto = new CampaignDto
        {
            Id = campaign.Id,
            RaceName = campaign.RaceName,
            RaceDistanceKm = campaign.RaceDistanceKm,
            RaceElevationGainM = campaign.RaceElevationGainM,
            Class = campaign.Class,
            SuggestedClass = CampaignRules.SuggestClass(campaign.RaceDistanceKm, campaign.RaceElevationGainM, xpConfig),
            BossHp = campaign.RaceDistanceKm,
            BossHeight = campaign.RaceElevationGainM,
            LongRunTargetKm = raceTargets.LongRunKm,
            ClimbTargetM = raceTargets.ClimbM,
            StartDate = campaign.StartDate,
            EndDate = campaign.EndDate,
            CurrentWeek = CampaignCalendar.WeekOf(weeks, today)?.Number,
            TotalWeeks = weeks.Count,
            TaperStartWeek = TaperAdherence.StartWeek(weeks.Count, xpConfig),
            DaysUntilRace = campaign.EndDate.DayNumber - today.DayNumber,
            LastSyncedAtUtc = campaign.LastSyncedAtUtc,
            CreatedAtUtc = campaign.CreatedAtUtc
        };

        return campaignDto;
    }
}
