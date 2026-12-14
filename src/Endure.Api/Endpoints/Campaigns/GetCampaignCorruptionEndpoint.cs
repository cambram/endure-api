using Endure.Api.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Common.Services;
using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.Campaigns.Queries;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Endure.Api.Endpoints.Campaigns;

internal sealed class GetCampaignCorruptionEndpoint : IEndpoint
{
    public const string Name = nameof(GetCampaignCorruptionEndpoint);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(ApiEndpoints.Campaigns.GetCorruption,
                async Task<Ok<CorruptionDto>> (
                    long id,
                    [FromServices] ISender sender,
                    [FromServices] ICurrentUser currentUser,
                    CancellationToken cancellationToken) =>
                {
                    if (currentUser.AppUserId is not { } appUserId)
                    {
                        throw new UnauthorizedException("The request does not contain a valid access token.");
                    }

                    var corruption = await sender.Send(new GetCampaignCorruptionQuery(appUserId, id), cancellationToken);

                    return TypedResults.Ok(corruption);
                })
            .WithName(Name)
            .WithTags(ApiEndpoints.Campaigns.Tag)
            .WithSummary("Returns the corruption meter of one of the logged-in user's campaigns: the current meter, whether the athlete is Corrupted, and the meter at the end of each day. It is computed on every read from the activities, recovery flags and recovery logs.")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();
    }
}
