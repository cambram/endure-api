using Endure.Application.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.Users;
using Endure.Application.Modules.Xp.Dtos;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Activities.Repositories;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Campaigns.Repositories;
using Endure.Domain.Modules.Recovery.Repositories;
using Endure.Domain.Modules.Users.Repositories;
using Endure.Domain.Modules.Xp.Entities;
using Endure.Domain.Modules.Xp.Repositories;
using MediatR;

namespace Endure.Application.Modules.Xp.Commands;

public sealed class ProcessCampaignCommand : IRequest<ProcessCampaignDto>
{
    public ProcessCampaignCommand(Guid appUserId, long campaignId)
    {
        AppUserId = appUserId;
        CampaignId = campaignId;
    }

    public Guid AppUserId { get; }
    public long CampaignId { get; }
}

internal sealed class ProcessCampaignCommandHandler : IRequestHandler<ProcessCampaignCommand, ProcessCampaignDto>
{
    private readonly ICampaignRepository _campaignRepository;
    private readonly IAppUserRepository _appUserRepository;
    private readonly IStravaActivityRepository _stravaActivityRepository;
    private readonly IXpConfigRepository _xpConfigRepository;
    private readonly IActivityGameDataRepository _activityGameDataRepository;
    private readonly IXpAwardRepository _xpAwardRepository;
    private readonly IRecoveryLogRepository _recoveryLogRepository;
    private readonly IDiceRoller _diceRoller;

    public ProcessCampaignCommandHandler(
        ICampaignRepository campaignRepository,
        IAppUserRepository appUserRepository,
        IStravaActivityRepository stravaActivityRepository,
        IXpConfigRepository xpConfigRepository,
        IActivityGameDataRepository activityGameDataRepository,
        IXpAwardRepository xpAwardRepository,
        IRecoveryLogRepository recoveryLogRepository,
        IDiceRoller diceRoller)
    {
        _campaignRepository = campaignRepository;
        _appUserRepository = appUserRepository;
        _stravaActivityRepository = stravaActivityRepository;
        _xpConfigRepository = xpConfigRepository;
        _activityGameDataRepository = activityGameDataRepository;
        _xpAwardRepository = xpAwardRepository;
        _recoveryLogRepository = recoveryLogRepository;
        _diceRoller = diceRoller;
    }

    public async Task<ProcessCampaignDto> Handle(ProcessCampaignCommand command, CancellationToken cancellationToken)
    {
        var campaign = await _campaignRepository.GetByIdAsync(command.CampaignId, command.AppUserId, cancellationToken);

        if (campaign is null)
        {
            throw new NotFoundException("The campaign does not exist.");
        }

        var appUser = await _appUserRepository.GetByIdAsync(command.AppUserId, cancellationToken);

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
        var activities = await _stravaActivityRepository.ListInWindowAsync(appUser.Id, windowStartUtc, windowEndUtc, cancellationToken);
        var activitiesByDay = activities
            .OrderBy(a => a.StartDate)
            .ToLookup(a => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(a.StartDate, timeZone)));

        var recoveryOverrides = await _activityGameDataRepository.GetRecoveryOverridesAsync(activities.Select(a => a.Id).ToList(), cancellationToken);

        var recoveryLogs = await _recoveryLogRepository.ListInRangeAsync(appUser.Id, campaign.StartDate, lastDay, cancellationToken);
        var loggedRecoveryDays = recoveryLogs.Select(r => r.RecoveryDate).ToHashSet();

        var weeks = CampaignCalendar.Weeks(campaign.StartDate, campaign.EndDate);
        var weekSummaries = new List<WeekSummary>();
        var corruptionWalk = CorruptionMeter.Walk(weeks, campaign.StartDate, lastDay, today, activitiesByDay, loggedRecoveryDays, xpConfig, recoveryOverrides);
        var awards = new List<XpAward>();

        for (var day = campaign.StartDate; day <= lastDay; day = day.AddDays(1))
        {
            var week = CampaignCalendar.WeekOf(weeks, day)!;
            var withAdvantage = weekSummaries.Count > 0 && weekSummaries[^1].Qualifies;
            var corruptionMultiplier = 1.00m;

            if (corruptionWalk.Days[day.DayNumber - campaign.StartDate.DayNumber].StartMeter >= xpConfig.CorruptedThreshold)
            {
                corruptionMultiplier = xpConfig.CorruptedXpMultiplier;
            }

            foreach (var activity in activitiesByDay[day])
            {
                var classification = ActivityClassifier.Classify(activity, xpConfig, recoveryOverrides);

                if (!classification.IsSession)
                {
                    continue;
                }

                var d20Roll = await Dice.EnsureRollAsync(activity.Id, _activityGameDataRepository, _diceRoller, withAdvantage, cancellationToken);
                var diceMultiplier = Dice.MultiplierFor(d20Roll, xpConfig);
                var movingMinutes = activity.MovingTime / 60m;

                if (classification.FeedsEnd)
                {
                    awards.Add(ActivityAward(campaign, activity, Stat.End, movingMinutes * xpConfig.EndXpPerMinute, diceMultiplier, corruptionMultiplier, xpConfig));
                }

                if (classification.FeedsVrt)
                {
                    awards.Add(ActivityAward(campaign, activity, Stat.Vrt, activity.TotalElevationGain * xpConfig.VrtXpPerMetre, diceMultiplier, corruptionMultiplier, xpConfig));
                }

                if (classification.FeedsStr)
                {
                    awards.Add(ActivityAward(campaign, activity, Stat.Str, movingMinutes * xpConfig.StrXpPerMinute, diceMultiplier, corruptionMultiplier, xpConfig));
                }
            }

            if (corruptionWalk.Days[day.DayNumber - campaign.StartDate.DayNumber].IsRecoveryDay)
            {
                awards.Add(RecoveryDayAward(campaign, day, xpConfig));
            }

            if (day == week.EndDate && CampaignCalendar.IsComplete(week, today))
            {
                var weekSummary = corruptionWalk.Weeks.First(w => w.Summary.Week.Number == week.Number).Summary;
                weekSummaries.Add(weekSummary);

                if (weekSummary.Qualifies)
                {
                    awards.Add(ConWeekAward(campaign, week, WeekSummaries.Streak(weekSummaries), xpConfig));
                }

                foreach (var restDay in weekSummary.RestDays.Take(xpConfig.WisRestDaysPerWeek))
                {
                    awards.Add(RestDayAward(campaign, restDay, xpConfig));
                }
            }
        }

        var awardsInserted = await _xpAwardRepository.InsertAsync(awards, cancellationToken);

        var processCampaignDto = new ProcessCampaignDto
        {
            AwardsInserted = awardsInserted
        };

        return processCampaignDto;
    }

    private static XpAward ActivityAward(Campaign campaign, StravaActivity activity, Stat stat, decimal baseXp, decimal diceMultiplier, decimal corruptionMultiplier, XpConfig xpConfig)
    {
        var classMultiplier = 1.00m;

        if (BonusStat(campaign.Class) == stat)
        {
            classMultiplier += xpConfig.ClassBonus;
        }

        var xp = Math.Round(baseXp * classMultiplier * corruptionMultiplier * diceMultiplier, MidpointRounding.AwayFromZero);

        var xpAward = new XpAward
        {
            CampaignId = campaign.Id,
            ActivityId = activity.Id,
            Stat = stat,
            Source = XpSource.Activity,
            AwardDate = null,
            Xp = (int)xp
        };

        return xpAward;
    }

    private static XpAward ConWeekAward(Campaign campaign, CampaignWeek week, int streak, XpConfig xpConfig)
    {
        var xpAward = new XpAward
        {
            CampaignId = campaign.Id,
            ActivityId = null,
            Stat = Stat.Con,
            Source = XpSource.ConWeek,
            AwardDate = week.StartDate,
            Xp = xpConfig.ConXpPerWeek * Math.Min(streak, xpConfig.ConStreakCap)
        };

        return xpAward;
    }

    private static XpAward RestDayAward(Campaign campaign, DateOnly restDay, XpConfig xpConfig)
    {
        var xpAward = new XpAward
        {
            CampaignId = campaign.Id,
            ActivityId = null,
            Stat = Stat.Wis,
            Source = XpSource.RestDay,
            AwardDate = restDay,
            Xp = xpConfig.WisXpPerRestDay
        };

        return xpAward;
    }

    private static XpAward RecoveryDayAward(Campaign campaign, DateOnly recoveryDay, XpConfig xpConfig)
    {
        var xpAward = new XpAward
        {
            CampaignId = campaign.Id,
            ActivityId = null,
            Stat = Stat.Wis,
            Source = XpSource.RecoveryDay,
            AwardDate = recoveryDay,
            Xp = xpConfig.WisXpPerRecoveryDay
        };

        return xpAward;
    }

    private static Stat BonusStat(CharacterClass characterClass)
    {
        switch (characterClass)
        {
            case CharacterClass.MountainGoat:
                return Stat.Vrt;
            case CharacterClass.IronWarden:
                return Stat.Str;
            default:
                return Stat.End;
        }
    }
}
