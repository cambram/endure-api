using Endure.Api.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Common.Services;
using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.Campaigns.Queries;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Endure.Api.Endpoints.Campaigns;

internal sealed class ListCampaignsEndpoint : IEndpoint
{
    public const string Name = nameof(ListCampaignsEndpoint);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(ApiEndpoints.Campaigns.List,
                async Task<Ok<IReadOnlyList<CampaignDto>>> (
                    [FromServices] ISender sender,
                    [FromServices] ICurrentUser currentUser,
                    CancellationToken cancellationToken) =>
                {
                    if (currentUser.AppUserId is not { } appUserId)
                    {
                        throw new UnauthorizedException("The request does not contain a valid access token.");
                    }

                    var campaigns = await sender.Send(new ListCampaignsQuery(appUserId), cancellationToken);

                    return TypedResults.Ok(campaigns);
                })
            .WithName(Name)
            .WithTags(ApiEndpoints.Campaigns.Tag)
            .WithSummary("Lists all of the logged-in user's campaigns, newest first, past ones included.")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
    }
}
