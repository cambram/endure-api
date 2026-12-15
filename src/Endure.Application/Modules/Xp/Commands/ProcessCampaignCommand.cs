using Endure.Application.Common.Contracts;
using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.Xp.Dtos;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Activities.Repositories;
using Endure.Domain.Modules.Campaigns.Entities;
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
    private static readonly StatKey Vrt = new StatKey("Vrt");

    private readonly CorruptionInputsLoader _corruptionInputsLoader;
    private readonly IActivityGameDataRepository _activityGameDataRepository;
    private readonly IXpAwardRepository _xpAwardRepository;
    private readonly IDiceRoller _diceRoller;

    public ProcessCampaignCommandHandler(
        CorruptionInputsLoader corruptionInputsLoader,
        IActivityGameDataRepository activityGameDataRepository,
        IXpAwardRepository xpAwardRepository,
        IDiceRoller diceRoller)
    {
        _corruptionInputsLoader = corruptionInputsLoader;
        _activityGameDataRepository = activityGameDataRepository;
        _xpAwardRepository = xpAwardRepository;
        _diceRoller = diceRoller;
    }

    public async Task<ProcessCampaignDto> Handle(ProcessCampaignCommand command, CancellationToken cancellationToken)
    {
        var inputs = await _corruptionInputsLoader.LoadAsync(command.AppUserId, command.CampaignId, cancellationToken);
        var campaign = inputs.Campaign;
        var xpConfig = inputs.XpConfig;
        var today = inputs.Today;
        var lastDay = inputs.LastDay;
        var weeks = inputs.Weeks;
        var activitiesByDay = inputs.ActivitiesByDay;
        var recoveryOverrides = inputs.RecoveryOverrides;

        var weekSummaries = new List<WeekSummary>();
        var corruptionWalk = inputs.Walk();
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
                    awards.Add(ActivityAward(campaign, activity, StatKey.End, movingMinutes * xpConfig.EndXpPerMinute, diceMultiplier, corruptionMultiplier, xpConfig));
                }

                if (classification.FeedsVrt)
                {
                    awards.Add(ActivityAward(campaign, activity, Vrt, activity.TotalElevationGain * xpConfig.VrtXpPerMetre, diceMultiplier, corruptionMultiplier, xpConfig));
                }

                if (classification.FeedsStr)
                {
                    awards.Add(ActivityAward(campaign, activity, StatKey.Str, movingMinutes * xpConfig.StrXpPerMinute, diceMultiplier, corruptionMultiplier, xpConfig));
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

                var taperResult = TaperAdherence.Judge(weekSummary, weekSummaries, weeks.Count, xpConfig);

                if (taperResult is not null && taperResult.Kept)
                {
                    awards.Add(TaperWeekAward(campaign, week, xpConfig));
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

    private static XpAward ActivityAward(Campaign campaign, StravaActivity activity, StatKey stat, decimal baseXp, decimal diceMultiplier, decimal corruptionMultiplier, XpConfig xpConfig)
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
            Stat = StatKey.Con,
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
            Stat = StatKey.Wis,
            Source = XpSource.RestDay,
            AwardDate = restDay,
            Xp = xpConfig.WisXpPerRestDay
        };

        return xpAward;
    }

    private static XpAward TaperWeekAward(Campaign campaign, CampaignWeek week, XpConfig xpConfig)
    {
        var xpAward = new XpAward
        {
            CampaignId = campaign.Id,
            ActivityId = null,
            Stat = StatKey.Wis,
            Source = XpSource.TaperWeek,
            AwardDate = week.StartDate,
            Xp = xpConfig.WisXpPerTaperWeek
        };

        return xpAward;
    }

    private static XpAward RecoveryDayAward(Campaign campaign, DateOnly recoveryDay, XpConfig xpConfig)
    {
        var xpAward = new XpAward
        {
            CampaignId = campaign.Id,
            ActivityId = null,
            Stat = StatKey.Wis,
            Source = XpSource.RecoveryDay,
            AwardDate = recoveryDay,
            Xp = xpConfig.WisXpPerRecoveryDay
        };

        return xpAward;
    }

    private static StatKey BonusStat(CharacterClass characterClass)
    {
        switch (characterClass)
        {
            case CharacterClass.MountainGoat:
                return Vrt;
            case CharacterClass.IronWarden:
                return StatKey.Str;
            default:
                return StatKey.End;
        }
    }
}
