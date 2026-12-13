using Endure.Api.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Common.Services;
using Endure.Application.Modules.Strava.Dtos;
using Endure.Application.Modules.Strava.Queries;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Endure.Api.Endpoints.Strava;

internal sealed class GetStravaAuthorizeUrlEndpoint : IEndpoint
{
    public const string Name = nameof(GetStravaAuthorizeUrlEndpoint);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(ApiEndpoints.Strava.AuthorizeUrl,
                async Task<Ok<StravaAuthorizeUrlDto>> (
                    [FromServices] ISender sender,
                    [FromServices] ICurrentUser currentUser,
                    CancellationToken cancellationToken) =>
                {
                    if (currentUser.AppUserId is not { } appUserId)
                    {
                        throw new UnauthorizedException("The request does not contain a valid access token.");
                    }

                    var stravaAuthorizeUrl = await sender.Send(new GetStravaAuthorizeUrlQuery(appUserId), cancellationToken);

                    return TypedResults.Ok(stravaAuthorizeUrl);
                })
            .WithName(Name)
            .WithTags(ApiEndpoints.Strava.Tag)
            .WithSummary("Returns the Strava authorize URL for the logged-in user.")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
    }
}
