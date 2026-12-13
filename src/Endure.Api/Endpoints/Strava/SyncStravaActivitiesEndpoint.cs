using Endure.Api.Common.Configuration;
using Endure.Api.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Common.Services;
using Endure.Application.Modules.Strava.Commands;
using Endure.Application.Modules.Strava.Dtos;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Endure.Api.Endpoints.Strava;

internal sealed class SyncStravaActivitiesEndpoint : IEndpoint
{
    public const string Name = nameof(SyncStravaActivitiesEndpoint);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(ApiEndpoints.Strava.Sync,
                async Task<Ok<StravaSyncDto>> (
                    [FromServices] ISender sender,
                    [FromServices] ICurrentUser currentUser,
                    CancellationToken cancellationToken) =>
                {
                    if (currentUser.AppUserId is not { } appUserId)
                    {
                        throw new UnauthorizedException("The request does not contain a valid access token.");
                    }

                    var stravaSync = await sender.Send(new SyncUserActivitiesCommand(appUserId), cancellationToken);

                    return TypedResults.Ok(stravaSync);
                })
            .WithName(Name)
            .WithTags(ApiEndpoints.Strava.Tag)
            .WithSummary("Fetches the logged-in user's Strava activities inside the active campaign window.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitPolicies.Sync);
    }
}
