using Endure.Application.Modules.Campaigns.Dtos;
using MediatR;

namespace Endure.Application.Modules.Campaigns.Queries;

public sealed class GetCampaignBossQuery : IRequest<BossDto>
{
    public GetCampaignBossQuery(Guid appUserId, long campaignId)
    {
        AppUserId = appUserId;
        CampaignId = campaignId;
    }

    public Guid AppUserId { get; }
    public long CampaignId { get; }
}

internal sealed class GetCampaignBossQueryHandler : IRequestHandler<GetCampaignBossQuery, BossDto>
{
    private readonly CorruptionInputsLoader _corruptionInputsLoader;

    public GetCampaignBossQueryHandler(CorruptionInputsLoader corruptionInputsLoader)
    {
        _corruptionInputsLoader = corruptionInputsLoader;
    }

    public async Task<BossDto> Handle(GetCampaignBossQuery query, CancellationToken cancellationToken)
    {
        var inputs = await _corruptionInputsLoader.LoadAsync(query.AppUserId, query.CampaignId, cancellationToken);
        var campaign = inputs.Campaign;

        var completedWeekSummaries = new List<WeekSummary>();

        foreach (var week in inputs.Weeks.Where(w => CampaignCalendar.IsComplete(w, inputs.Today)))
        {
            var weekSummary = WeekSummaries.Build(week, inputs.ActivitiesByDay, inputs.XpConfig, inputs.ContentPack, inputs.RecoveryOverrides);
            completedWeekSummaries.Add(weekSummary);
        }

        var targets = CampaignRules.TrainingTargets(campaign.RaceDemands, inputs.ContentPack);

        var battleReadyBuff = TaperAdherence.Buff(completedWeekSummaries, inputs.Weeks.Count, inputs.XpConfig);
        var readinessScore = Readiness.Calculate(inputs.Activities, completedWeekSummaries, battleReadyBuff, inputs.ContentPack, targets);

        var demands = new List<BossDemandDto>();

        foreach (var demand in inputs.ContentPack.RaceDemands.Where(d => campaign.RaceDemands.ContainsKey(d.Key)))
        {
            var demandDto = new BossDemandDto
            {
                Key = demand.Key,
                Label = demand.Label,
                Unit = demand.Unit,
                Value = campaign.RaceDemands[demand.Key]
            };

            demands.Add(demandDto);
        }

        var bossDto = new BossDto
        {
            RaceName = campaign.RaceName,
            Demands = demands,
            ReadinessParts = readinessScore.Parts,
            Buff = readinessScore.Buff,
            Score = readinessScore.Score
        };

        return bossDto;
    }
}
