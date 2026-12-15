using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.Xp;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Campaigns;

internal sealed record CorruptionInputs
{
    public required Campaign Campaign { get; init; }
    public required DateOnly Today { get; init; }
    public required DateOnly LastDay { get; init; }
    public required XpConfig XpConfig { get; init; }
    public required ContentPack ContentPack { get; init; }
    public required IReadOnlyList<CampaignWeek> Weeks { get; init; }
    public required IReadOnlyList<StravaActivity> Activities { get; init; }
    public required ILookup<DateOnly, StravaActivity> ActivitiesByDay { get; init; }
    public required ILookup<DateOnly, StravaActivity> LookbackByDay { get; init; }
    public required IReadOnlyDictionary<long, bool> RecoveryOverrides { get; init; }
    public required IReadOnlySet<DateOnly> LoggedRecoveryDays { get; init; }

    public CorruptionWalk Walk()
    {
        var corruptionWalk = CorruptionMeter.Walk(Weeks, Campaign.StartDate, LastDay, Today, CampaignRules.FirstRaceDay(Campaign), LookbackByDay, ActivitiesByDay, LoggedRecoveryDays, XpConfig, ContentPack, RecoveryOverrides);

        return corruptionWalk;
    }
}
