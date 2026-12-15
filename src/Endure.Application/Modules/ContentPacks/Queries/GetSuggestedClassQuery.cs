using Endure.Application.Modules.Campaigns;
using Endure.Application.Modules.ContentPacks.Dtos;
using MediatR;

namespace Endure.Application.Modules.ContentPacks.Queries;

public sealed class GetSuggestedClassQuery : IRequest<SuggestedClassDto>
{
    public GetSuggestedClassQuery(string contentPackId, IReadOnlyDictionary<string, decimal?> demands)
    {
        ContentPackId = contentPackId;
        Demands = demands;
    }

    public string ContentPackId { get; }
    public IReadOnlyDictionary<string, decimal?> Demands { get; }
}

internal sealed class GetSuggestedClassQueryHandler : IRequestHandler<GetSuggestedClassQuery, SuggestedClassDto>
{
    public Task<SuggestedClassDto> Handle(GetSuggestedClassQuery query, CancellationToken cancellationToken)
    {
        var contentPack = ContentPacks.Get(query.ContentPackId);
        var raceDemands = RaceDemandValidator.Validate(contentPack, query.Demands);

        var suggestedClassDto = new SuggestedClassDto
        {
            Class = CampaignRules.SuggestClass(raceDemands, contentPack)
        };

        return Task.FromResult(suggestedClassDto);
    }
}
