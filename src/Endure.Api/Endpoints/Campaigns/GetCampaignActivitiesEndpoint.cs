using Endure.Api.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Common.Services;
using Endure.Application.Modules.Activities.Dtos;
using Endure.Application.Modules.Activities.Queries;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Endure.Api.Endpoints.Campaigns;

internal sealed class GetCampaignActivitiesEndpoint : IEndpoint
{
    public const string Name = nameof(GetCampaignActivitiesEndpoint);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(ApiEndpoints.Campaigns.GetActivities,
                async Task<Ok<IReadOnlyList<StravaActivityDto>>> (
                    long id,
                    [FromServices] ISender sender,
                    [FromServices] ICurrentUser currentUser,
                    CancellationToken cancellationToken) =>
                {
                    if (currentUser.AppUserId is not { } appUserId)
                    {
                        throw new UnauthorizedException("The request does not contain a valid access token.");
                    }

                    var activities = await sender.Send(new GetCampaignActivitiesQuery(appUserId, id), cancellationToken);

                    return TypedResults.Ok(activities);
                })
            .WithName(Name)
            .WithTags(ApiEndpoints.Campaigns.Tag)
            .WithSummary("Returns the logged-in user's activities inside one campaign's window, newest first, each with its XP awards, d20 roll and recovery status.")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();
    }
}
