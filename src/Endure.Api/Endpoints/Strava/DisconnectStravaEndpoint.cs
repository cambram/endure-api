using Endure.Api.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Common.Services;
using Endure.Application.Modules.Strava.Commands;
using Endure.Application.Modules.Users.Dtos;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Endure.Api.Endpoints.Strava;

internal sealed class DisconnectStravaEndpoint : IEndpoint
{
    public const string Name = nameof(DisconnectStravaEndpoint);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(ApiEndpoints.Strava.Connection,
                async Task<Ok<AppUserDto>> (
                    [FromServices] ISender sender,
                    [FromServices] ICurrentUser currentUser,
                    CancellationToken cancellationToken) =>
                {
                    if (currentUser.AppUserId is not { } appUserId)
                    {
                        throw new UnauthorizedException("The request does not contain a valid access token.");
                    }

                    var appUser = await sender.Send(new DisconnectStravaCommand(appUserId), cancellationToken);

                    return TypedResults.Ok(appUser);
                })
            .WithName(Name)
            .WithTags(ApiEndpoints.Strava.Tag)
            .WithSummary("Revokes Endure's access on Strava and clears the logged-in user's Strava connection. Synced activities are kept.")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();
    }
}
