using Endure.Api.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Common.Services;
using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.Campaigns.Queries;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Endure.Api.Endpoints.Campaigns;

internal sealed class GetCampaignEndpoint : IEndpoint
{
    public const string Name = nameof(GetCampaignEndpoint);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(ApiEndpoints.Campaigns.Get,
                async Task<Ok<CampaignDto>> (
                    long id,
                    [FromServices] ISender sender,
                    [FromServices] ICurrentUser currentUser,
                    CancellationToken cancellationToken) =>
                {
                    if (currentUser.AppUserId is not { } appUserId)
                    {
                        throw new UnauthorizedException("The request does not contain a valid access token.");
                    }

                    var campaign = await sender.Send(new GetCampaignQuery(appUserId, id), cancellationToken);

                    return TypedResults.Ok(campaign);
                })
            .WithName(Name)
            .WithTags(ApiEndpoints.Campaigns.Tag)
            .WithSummary("Returns one of the logged-in user's campaigns.")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();
    }
}
