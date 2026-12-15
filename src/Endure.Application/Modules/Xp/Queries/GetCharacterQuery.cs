using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.ContentPacks;
using Endure.Application.Modules.Xp.Dtos;
using Endure.Domain.Modules.Campaigns.Repositories;
using Endure.Domain.Modules.Xp.Entities;
using Endure.Domain.Modules.Xp.Repositories;
using MediatR;

namespace Endure.Application.Modules.Xp.Queries;

public sealed class GetCharacterQuery : IRequest<CharacterDto>
{
    public GetCharacterQuery(Guid appUserId, long campaignId)
    {
        AppUserId = appUserId;
        CampaignId = campaignId;
    }

    public Guid AppUserId { get; }
    public long CampaignId { get; }
}

internal sealed class GetCharacterQueryHandler : IRequestHandler<GetCharacterQuery, CharacterDto>
{
    private readonly ICampaignRepository _campaignRepository;
    private readonly IXpConfigRepository _xpConfigRepository;
    private readonly IXpAwardRepository _xpAwardRepository;

    public GetCharacterQueryHandler(ICampaignRepository campaignRepository, IXpConfigRepository xpConfigRepository, IXpAwardRepository xpAwardRepository)
    {
        _campaignRepository = campaignRepository;
        _xpConfigRepository = xpConfigRepository;
        _xpAwardRepository = xpAwardRepository;
    }

    public async Task<CharacterDto> Handle(GetCharacterQuery query, CancellationToken cancellationToken)
    {
        var campaign = await _campaignRepository.GetByIdAsync(query.CampaignId, query.AppUserId, cancellationToken);

        if (campaign is null)
        {
            throw new NotFoundException("The campaign does not exist.");
        }

        var xpConfig = await _xpConfigRepository.GetAsync(cancellationToken);
        var awards = await _xpAwardRepository.ListByCampaignAsync(campaign.Id, cancellationToken);

        var statDtos = new List<CharacterStatDto>();
        var statLevels = new Dictionary<string, int>();

        var contentPack = ContentPacks.ContentPacks.Get(campaign.ContentPackId);

        foreach (var statDefinition in CoreStats.DisplayOrder(contentPack))
        {
            var stat = new StatKey(statDefinition.Key);
            var totalXp = awards.Where(a => a.Stat == stat).Sum(a => a.Xp);
            var levelProgress = LevelCurve.LevelFor(totalXp, xpConfig);

            var statDto = new CharacterStatDto
            {
                Stat = stat,
                Name = statDefinition.Name,
                Abbreviation = statDefinition.Abbreviation,
                Description = statDefinition.Description,
                TotalXp = totalXp,
                Level = levelProgress.Level,
                XpIntoLevel = levelProgress.XpIntoLevel,
                XpForNextLevel = levelProgress.XpForNextLevel
            };

            statDtos.Add(statDto);
            statLevels[statDefinition.Key] = levelProgress.Level;
        }

        var characterDto = new CharacterDto
        {
            CharacterLevel = CharacterLevel.For(statLevels, contentPack.LevelWeights),
            Stats = statDtos
        };

        return characterDto;
    }
}
