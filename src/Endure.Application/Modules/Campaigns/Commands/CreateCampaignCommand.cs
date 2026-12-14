using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.Users;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Campaigns.Repositories;
using Endure.Domain.Modules.Users.Repositories;
using Endure.Domain.Modules.Xp.Repositories;
using MediatR;

namespace Endure.Application.Modules.Campaigns.Commands;

public sealed class CreateCampaignCommand : IRequest<CampaignDto>
{
    public CreateCampaignCommand(Guid appUserId, CreateCampaignRequest request)
    {
        AppUserId = appUserId;
        Request = request;
    }

    public Guid AppUserId { get; }
    public CreateCampaignRequest Request { get; }
}

internal sealed class CreateCampaignCommandHandler : IRequestHandler<CreateCampaignCommand, CampaignDto>
{
    private const int MaxRaceNameLength = 200;
    private const decimal MaxRaceDistanceKm = 9999.99m;

    private readonly ICampaignRepository _campaignRepository;
    private readonly IAppUserRepository _appUserRepository;
    private readonly IXpConfigRepository _xpConfigRepository;

    public CreateCampaignCommandHandler(ICampaignRepository campaignRepository, IAppUserRepository appUserRepository, IXpConfigRepository xpConfigRepository)
    {
        _campaignRepository = campaignRepository;
        _appUserRepository = appUserRepository;
        _xpConfigRepository = xpConfigRepository;
    }

    public async Task<CampaignDto> Handle(CreateCampaignCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var raceName = (request.RaceName ?? string.Empty).Trim();

        if (raceName.Length == 0 || raceName.Length > MaxRaceNameLength)
        {
            throw new ValidationException($"The race name must be between 1 and {MaxRaceNameLength} characters.");
        }

        if (request.RaceDistanceKm is not { } raceDistanceKm || raceDistanceKm <= 0 || raceDistanceKm > MaxRaceDistanceKm)
        {
            throw new ValidationException($"The race distance must be more than 0 and at most {MaxRaceDistanceKm} km.");
        }

        if (request.RaceElevationGainM is not { } raceElevationGainM || raceElevationGainM < 0)
        {
            throw new ValidationException("The race elevation gain must be 0 m or more.");
        }

        if (request.Class is not { } characterClass || !Enum.IsDefined(characterClass))
        {
            throw new ValidationException("The class must be MountainGoat, UltraNomad or IronWarden.");
        }

        if (request.StartDate is not { } startDate || request.EndDate is not { } endDate)
        {
            throw new ValidationException("The start date and the race date are required.");
        }

        if (endDate <= startDate)
        {
            throw new ValidationException("The race date must be after the start date.");
        }

        var appUser = await _appUserRepository.GetByIdAsync(command.AppUserId, cancellationToken);

        if (appUser is null)
        {
            throw new NotFoundException("The user does not exist.");
        }

        var today = UserTimezone.Today(appUser.Timezone);

        if (endDate < today)
        {
            throw new ValidationException("The race date cannot be in the past.");
        }

        if (await _campaignRepository.HasOverlapAsync(command.AppUserId, startDate, endDate, cancellationToken))
        {
            throw new ConflictException("This campaign overlaps another of your campaigns.");
        }

        var campaign = new Campaign
        {
            AppUserId = command.AppUserId,
            RaceName = raceName,
            RaceDistanceKm = raceDistanceKm,
            RaceElevationGainM = raceElevationGainM,
            Class = characterClass,
            StartDate = startDate,
            EndDate = endDate
        };

        await _campaignRepository.AddAsync(campaign, cancellationToken);
        await _campaignRepository.SaveChangesAsync(cancellationToken);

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
