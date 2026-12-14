using Endure.Api.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Common.Services;
using Endure.Application.Modules.Campaigns.Dtos;
using Endure.Application.Modules.Campaigns.Queries;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Endure.Api.Endpoints.Campaigns;

internal sealed class GetCampaignWeeksEndpoint : IEndpoint
{
    public const string Name = nameof(GetCampaignWeeksEndpoint);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(ApiEndpoints.Campaigns.GetWeeks,
                async Task<Ok<IReadOnlyList<CampaignWeekDto>>> (
                    long id,
                    [FromServices] ISender sender,
                    [FromServices] ICurrentUser currentUser,
                    CancellationToken cancellationToken) =>
                {
                    if (currentUser.AppUserId is not { } appUserId)
                    {
                        throw new UnauthorizedException("The request does not contain a valid access token.");
                    }

                    var weeks = await sender.Send(new GetCampaignWeeksQuery(appUserId, id), cancellationToken);

                    return TypedResults.Ok(weeks);
                })
            .WithName(Name)
            .WithTags(ApiEndpoints.Campaigns.Tag)
            .WithSummary("Returns one row per started week of one of the logged-in user's campaigns: sessions, training load, rest days, whether it qualifies, the streak and the CON and WIS XP awarded, the load ratio against the previous weeks and the corruption gained. The current week shows progress so far.")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();
    }
}
