using Endure.Application.Modules.Campaigns.Dtos;
using MediatR;

namespace Endure.Application.Modules.Campaigns.Queries;

public sealed class GetCampaignCorruptionQuery : IRequest<CorruptionDto>
{
    public GetCampaignCorruptionQuery(Guid appUserId, long campaignId)
    {
        AppUserId = appUserId;
        CampaignId = campaignId;
    }

    public Guid AppUserId { get; }
    public long CampaignId { get; }
}

internal sealed class GetCampaignCorruptionQueryHandler : IRequestHandler<GetCampaignCorruptionQuery, CorruptionDto>
{
    private readonly CorruptionInputsLoader _corruptionInputsLoader;

    public GetCampaignCorruptionQueryHandler(CorruptionInputsLoader corruptionInputsLoader)
    {
        _corruptionInputsLoader = corruptionInputsLoader;
    }

    public async Task<CorruptionDto> Handle(GetCampaignCorruptionQuery query, CancellationToken cancellationToken)
    {
        var inputs = await _corruptionInputsLoader.LoadAsync(query.AppUserId, query.CampaignId, cancellationToken);
        var corruptionWalk = inputs.Walk();

        var dayDtos = new List<CorruptionDayDto>();

        foreach (var day in corruptionWalk.Days)
        {
            LongRunSpikeDto? longRunSpikeDto = null;

            if (day.LongRunSpike is not null)
            {
                longRunSpikeDto = new LongRunSpikeDto
                {
                    Measure = day.LongRunSpike.Measure.ToString(),
                    Ratio = day.LongRunSpike.Ratio,
                    CorruptionGained = day.LongRunSpike.CorruptionGained
                };
            }

            var dayDto = new CorruptionDayDto
            {
                Date = day.Date,
                Meter = day.EndMeter,
                IsRestDay = day.IsRestDay,
                IsRecoveryDay = day.IsRecoveryDay,
                LongRunSpike = longRunSpikeDto
            };

            dayDtos.Add(dayDto);
        }

        var meter = 0;

        if (corruptionWalk.Days.Count > 0)
        {
            meter = corruptionWalk.Days[^1].EndMeter;
        }

        var corruptionDto = new CorruptionDto
        {
            Meter = meter,
            IsCorrupted = meter >= inputs.XpConfig.CorruptedThreshold,
            Days = dayDtos
        };

        return corruptionDto;
    }
}
