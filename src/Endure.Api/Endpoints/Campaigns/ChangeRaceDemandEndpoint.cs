using Endure.Api.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Common.Services;
using Endure.Application.Modules.Campaigns.Commands;
using Endure.Application.Modules.Campaigns.Dtos;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Endure.Api.Endpoints.Campaigns;

internal sealed class ChangeRaceDemandEndpoint : IEndpoint
{
    public const string Name = nameof(ChangeRaceDemandEndpoint);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(ApiEndpoints.Campaigns.ChangeRaceDemand,
                async Task<Ok<CampaignDto>> (
                    long id,
                    string key,
                    ChangeRaceDemandRequest request,
                    [FromServices] ISender sender,
                    [FromServices] ICurrentUser currentUser,
                    CancellationToken cancellationToken) =>
                {
                    if (currentUser.AppUserId is not { } appUserId)
                    {
                        throw new UnauthorizedException("The request does not contain a valid access token.");
                    }

                    var campaign = await sender.Send(new ChangeRaceDemandCommand(appUserId, id, key, request.Value), cancellationToken);

                    return TypedResults.Ok(campaign);
                })
            .WithName(Name)
            .WithTags(ApiEndpoints.Campaigns.Tag)
            .WithSummary("Changes a predicted race demand of one of the logged-in user's campaigns and spends one prediction token.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization();
    }
}
