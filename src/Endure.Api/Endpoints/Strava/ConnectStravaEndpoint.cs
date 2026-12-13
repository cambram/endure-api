using Endure.Api.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Common.Services;
using Endure.Application.Modules.Strava.Commands;
using Endure.Application.Modules.Strava.Dtos;
using Endure.Application.Modules.Users.Dtos;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Endure.Api.Endpoints.Strava;

internal sealed class ConnectStravaEndpoint : IEndpoint
{
    public const string Name = nameof(ConnectStravaEndpoint);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(ApiEndpoints.Strava.Connect,
                async Task<Ok<AppUserDto>> (
                    ConnectStravaRequest request,
                    [FromServices] ISender sender,
                    [FromServices] ICurrentUser currentUser,
                    CancellationToken cancellationToken) =>
                {
                    if (currentUser.AppUserId is not { } appUserId)
                    {
                        throw new UnauthorizedException("The request does not contain a valid access token.");
                    }

                    var appUser = await sender.Send(new ConnectStravaCommand(appUserId, request), cancellationToken);

                    return TypedResults.Ok(appUser);
                })
            .WithName(Name)
            .WithTags(ApiEndpoints.Strava.Tag)
            .WithSummary("Exchanges the Strava authorization code and links the athlete to the logged-in user.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization();
    }
}
