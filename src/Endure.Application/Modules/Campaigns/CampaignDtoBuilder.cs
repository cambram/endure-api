using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Campaigns;

internal static class CampaignDtoBuilder
{
    internal static CampaignDto Build(Campaign campaign, DateOnly today, XpConfig xpConfig)
    {
        var distanceKm = CampaignRules.DistanceKm(campaign);
        var elevationGainM = CampaignRules.ElevationGainM(campaign);
        var raceTargets = CampaignRules.TrainingTargets(distanceKm, elevationGainM, xpConfig);

        var weeks = CampaignCalendar.Weeks(campaign.StartDate, campaign.EndDate);

        var campaignDto = new CampaignDto
        {
            Id = campaign.Id,
            RaceName = campaign.RaceName,
            RaceDistanceKm = distanceKm,
            RaceElevationGainM = elevationGainM,
            Class = campaign.Class,
            SuggestedClass = CampaignRules.SuggestClass(distanceKm, elevationGainM, xpConfig),
            BossHp = distanceKm,
            BossHeight = elevationGainM,
            LongRunTargetKm = raceTargets.LongRunKm,
            ClimbTargetM = raceTargets.ClimbM,
            StartDate = campaign.StartDate,
            EndDate = campaign.EndDate,
            IsFinished = campaign.EndDate < today,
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
