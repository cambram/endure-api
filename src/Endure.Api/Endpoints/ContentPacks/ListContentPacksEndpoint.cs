using Endure.Api.Common.Contracts;
using Endure.Application.Modules.ContentPacks.Dtos;
using Endure.Application.Modules.ContentPacks.Queries;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Endure.Api.Endpoints.ContentPacks;

internal sealed class ListContentPacksEndpoint : IEndpoint
{
    public const string Name = nameof(ListContentPacksEndpoint);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(ApiEndpoints.ContentPacks.List,
                async Task<Ok<IReadOnlyList<ContentPackDto>>> (
                    [FromServices] ISender sender,
                    CancellationToken cancellationToken) =>
                {
                    var contentPacks = await sender.Send(new ListContentPacksQuery(), cancellationToken);

                    return TypedResults.Ok(contentPacks);
                })
            .WithName(Name)
            .WithTags(ApiEndpoints.ContentPacks.Tag)
            .WithSummary("Returns every content pack with its stats in display order, classes, race demands, target brackets and readiness parts.")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
    }
}
