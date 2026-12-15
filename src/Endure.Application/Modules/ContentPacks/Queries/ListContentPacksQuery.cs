using Endure.Application.Modules.ContentPacks.Dtos;
using MediatR;

namespace Endure.Application.Modules.ContentPacks.Queries;

public sealed class ListContentPacksQuery : IRequest<IReadOnlyList<ContentPackDto>>
{
}

internal sealed class ListContentPacksQueryHandler : IRequestHandler<ListContentPacksQuery, IReadOnlyList<ContentPackDto>>
{
    public Task<IReadOnlyList<ContentPackDto>> Handle(ListContentPacksQuery query, CancellationToken cancellationToken)
    {
        var contentPackDtos = new List<ContentPackDto>();

        foreach (var contentPack in ContentPacks.All)
        {
            contentPackDtos.Add(ContentPackDtoBuilder.Build(contentPack));
        }

        return Task.FromResult<IReadOnlyList<ContentPackDto>>(contentPackDtos);
    }
}
