using Endure.Api.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Common.Services;
using Endure.Application.Modules.Activities.Commands;
using Endure.Application.Modules.Activities.Dtos;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Endure.Api.Endpoints.Activities;

internal sealed class SetActivityRecoveryEndpoint : IEndpoint
{
    public const string Name = nameof(SetActivityRecoveryEndpoint);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(ApiEndpoints.Activities.SetRecovery,
                async Task<Ok<ActivityRecoveryDto>> (
                    long id,
                    SetActivityRecoveryRequest request,
                    [FromServices] ISender sender,
                    [FromServices] ICurrentUser currentUser,
                    CancellationToken cancellationToken) =>
                {
                    if (currentUser.AppUserId is not { } appUserId)
                    {
                        throw new UnauthorizedException("The request does not contain a valid access token.");
                    }

                    var activityRecovery = await sender.Send(new SetActivityRecoveryCommand(appUserId, id, request.IsRecovery), cancellationToken);

                    return TypedResults.Ok(activityRecovery);
                })
            .WithName(Name)
            .WithTags(ApiEndpoints.Activities.Tag)
            .WithSummary("Flags one of the logged-in user's activities as a recovery session (true), as not a recovery session (false), or returns the decision to the title match (null).")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();
    }
}
