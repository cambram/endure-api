using Endure.Api.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Common.Services;
using Endure.Application.Modules.Recovery.Dtos;
using Endure.Application.Modules.Recovery.Queries;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Endure.Api.Endpoints.Recovery;

internal sealed class ListRecoveryLogsEndpoint : IEndpoint
{
    public const string Name = nameof(ListRecoveryLogsEndpoint);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(ApiEndpoints.RecoveryLogs.List,
                async Task<Ok<IReadOnlyList<RecoveryLogDto>>> (
                    [FromServices] ISender sender,
                    [FromServices] ICurrentUser currentUser,
                    CancellationToken cancellationToken) =>
                {
                    if (currentUser.AppUserId is not { } appUserId)
                    {
                        throw new UnauthorizedException("The request does not contain a valid access token.");
                    }

                    var recoveryLogs = await sender.Send(new ListRecoveryLogsQuery(appUserId), cancellationToken);

                    return TypedResults.Ok(recoveryLogs);
                })
            .WithName(Name)
            .WithTags(ApiEndpoints.RecoveryLogs.Tag)
            .WithSummary("Returns the logged-in user's recovery logs, newest day first.")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
    }
}
