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

        var distanceKm = CampaignRules.DistanceKm(campaign);
        var elevationGainM = CampaignRules.ElevationGainM(campaign);
        var targets = CampaignRules.TrainingTargets(campaign.RaceDemands, inputs.ContentPack);

        var raceTargets = new RaceTargets
        {
            LongRunKm = targets.Single(t => t.Key == "Distance").Value,
            ClimbM = (int)targets.Single(t => t.Key == "Climb").Value
        };

        var battleReadyBuff = TaperAdherence.Buff(completedWeekSummaries, inputs.Weeks.Count, inputs.XpConfig);
        var readinessScore = Readiness.Calculate(inputs.Activities, completedWeekSummaries, battleReadyBuff, raceTargets);

        var runs = Readiness.Runs(inputs.Activities);

        BossLongestRunDto? longestRunDto = null;
        BossClimbDayDto? biggestClimbDayDto = null;

        if (runs.Count > 0)
        {
            var longestRun = runs.MaxBy(a => a.Distance)!;

            longestRunDto = new BossLongestRunDto
            {
                ActivityId = longestRun.Id,
                ActivityName = longestRun.Name,
                StartDateLocal = longestRun.StartDateLocal,
                DistanceKm = longestRun.Distance / 1000
            };

            var biggestClimbGroup = runs
                .GroupBy(a => DateOnly.FromDateTime(a.StartDateLocal))
                .MaxBy(g => g.Sum(a => a.TotalElevationGain))!;
            var climbActivity = biggestClimbGroup.MaxBy(a => a.TotalElevationGain)!;

            biggestClimbDayDto = new BossClimbDayDto
            {
                Date = biggestClimbGroup.Key,
                ClimbM = biggestClimbGroup.Sum(a => a.TotalElevationGain),
                ActivityId = climbActivity.Id,
                ActivityName = climbActivity.Name,
                ActivityClimbM = climbActivity.TotalElevationGain
            };
        }

        var bossDto = new BossDto
        {
            RaceName = campaign.RaceName,
            Hp = distanceKm,
            Height = elevationGainM,
            LongRunTargetKm = raceTargets.LongRunKm,
            ClimbTargetM = raceTargets.ClimbM,
            LongestRun = longestRunDto,
            BiggestClimbDay = biggestClimbDayDto,
            Distance = readinessScore.Distance,
            Climb = readinessScore.Climb,
            Consistency = readinessScore.Consistency,
            Buff = readinessScore.Buff,
            Score = readinessScore.Score
        };

        return bossDto;
    }
}
