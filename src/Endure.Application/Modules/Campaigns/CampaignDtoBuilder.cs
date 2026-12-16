using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Campaigns;

internal static class CampaignDtoBuilder
{
    internal static CampaignDto Build(Campaign campaign, DateOnly today, XpConfig xpConfig)
    {
        var contentPack = ContentPacks.ContentPacks.Get(campaign.ContentPackId);
        var distanceKm = CampaignRules.DistanceKm(campaign, contentPack);
        var elevationGainM = CampaignRules.ElevationGainM(campaign);
        var targets = CampaignRules.TrainingTargets(campaign.RaceDemands, contentPack);

        var weeks = CampaignCalendar.Weeks(campaign.StartDate, campaign.EndDate);

        var campaignDto = new CampaignDto
        {
            Id = campaign.Id,
            RaceName = campaign.RaceName,
            RaceDistanceKm = distanceKm,
            RaceElevationGainM = elevationGainM,
            PredictionTokens = campaign.PredictionTokens,
            Class = campaign.Class,
            SuggestedClass = CampaignRules.SuggestClass(campaign.RaceDemands, contentPack),
            ContentPackId = contentPack.Id,
            ContentPackName = contentPack.Name,
            BossHp = distanceKm,
            BossHeight = elevationGainM,
            RaceDemands = CampaignRules.Demands(campaign.RaceDemands, contentPack),
            Targets = targets,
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
