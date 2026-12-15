using Endure.Application.Modules.Campaigns.Dtos;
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
    private readonly CorruptionInputsLoader _corruptionInputsLoader;
    private readonly IXpAwardRepository _xpAwardRepository;

    public GetCampaignWeeksQueryHandler(CorruptionInputsLoader corruptionInputsLoader, IXpAwardRepository xpAwardRepository)
    {
        _corruptionInputsLoader = corruptionInputsLoader;
        _xpAwardRepository = xpAwardRepository;
    }

    public async Task<IReadOnlyList<CampaignWeekDto>> Handle(GetCampaignWeeksQuery query, CancellationToken cancellationToken)
    {
        var inputs = await _corruptionInputsLoader.LoadAsync(query.AppUserId, query.CampaignId, cancellationToken);
        var campaign = inputs.Campaign;
        var xpConfig = inputs.XpConfig;
        var today = inputs.Today;
        var activitiesByDay = inputs.ActivitiesByDay;
        var recoveryOverrides = inputs.RecoveryOverrides;
        var corruptionWalk = inputs.Walk();

        var awards = await _xpAwardRepository.ListByCampaignAsync(campaign.Id, cancellationToken);
        var datedAwards = awards
            .Where(a => a.AwardDate != null)
            .ToList();

        var weeks = inputs.Weeks;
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

            var weekSummary = WeekSummaries.Build(summarisedWeek, activitiesByDay, xpConfig, inputs.ContentPack, recoveryOverrides);
            var restDays = weekSummary.RestDays
                .Where(d => d < today)
                .ToList();

            if (isComplete || weekSummary.Qualifies)
            {
                weekSummaries.Add(weekSummary);
            }

            var judgedSummary = weekSummary with { RestDays = restDays };
            var taperResult = TaperAdherence.Judge(judgedSummary, weekSummaries, weeks.Count, xpConfig);
            TaperWeekDto? taperDto = null;

            if (taperResult is not null)
            {
                taperDto = new TaperWeekDto
                {
                    MaxLoadRatio = xpConfig.TaperMaxLoadRatio,
                    LimitSeconds = (int)taperResult.LimitSeconds,
                    MinRestDays = xpConfig.TaperMinRestDays,
                    Kept = taperResult.Kept
                };
            }

            var streak = WeekSummaries.Streak(weekSummaries);

            var weekAwards = datedAwards
                .Where(a => week.StartDate <= a.AwardDate && a.AwardDate <= week.EndDate)
                .ToList();

            var corruptionWeek = corruptionWalk.Weeks.FirstOrDefault(w => w.Summary.Week.Number == week.Number);
            decimal? loadRatio = null;
            var corruptionGained = 0;

            if (corruptionWeek is not null)
            {
                loadRatio = corruptionWeek.LoadRatio;
                corruptionGained = corruptionWeek.CorruptionGained;
            }

            var indicatorDtos = WeeklyIndicators.Build(summarisedWeek, activitiesByDay, inputs.ContentPack);
            IReadOnlyList<WeekIndicatorDto>? indicators = null;

            if (indicatorDtos.Count > 0)
            {
                indicators = indicatorDtos;
            }

            var spikeDtos = new List<WeekSpikeDto>();

            foreach (var corruptionDay in corruptionWalk.Days.Where(d => week.StartDate <= d.Date && d.Date <= week.EndDate && d.LongRunSpike is not null))
            {
                var spikeDto = new WeekSpikeDto
                {
                    Date = corruptionDay.Date,
                    Measure = corruptionDay.LongRunSpike!.Measure.ToString(),
                    Ratio = corruptionDay.LongRunSpike.Ratio,
                    CorruptionGained = corruptionDay.LongRunSpike.CorruptionGained
                };

                spikeDtos.Add(spikeDto);
            }

            IReadOnlyList<WeekSpikeDto>? longRunSpikes = null;

            if (spikeDtos.Count > 0)
            {
                longRunSpikes = spikeDtos;
            }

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
                ConXp = weekAwards.Where(a => a.Stat == StatKey.Con).Sum(a => a.Xp),
                WisXp = weekAwards.Where(a => a.Stat == StatKey.Wis).Sum(a => a.Xp),
                LoadRatio = loadRatio,
                CorruptionGained = corruptionGained,
                Taper = taperDto,
                Indicators = indicators,
                LongRunSpikes = longRunSpikes
            };

            weekDtos.Add(weekDto);
        }

        return weekDtos;
    }
}
