using Endure.Api.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Common.Services;
using Endure.Application.Modules.Recovery.Commands;
using Endure.Application.Modules.Recovery.Dtos;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Endure.Api.Endpoints.Recovery;

internal sealed class CreateRecoveryLogEndpoint : IEndpoint
{
    public const string Name = nameof(CreateRecoveryLogEndpoint);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(ApiEndpoints.RecoveryLogs.Create,
                async Task<Created<RecoveryLogDto>> (
                    CreateRecoveryLogRequest request,
                    [FromServices] ISender sender,
                    [FromServices] ICurrentUser currentUser,
                    CancellationToken cancellationToken) =>
                {
                    if (currentUser.AppUserId is not { } appUserId)
                    {
                        throw new UnauthorizedException("The request does not contain a valid access token.");
                    }

                    var recoveryLog = await sender.Send(new CreateRecoveryLogCommand(appUserId, request), cancellationToken);

                    return TypedResults.Created($"/{ApiEndpoints.RecoveryLogs.Create}/{recoveryLog.Id}", recoveryLog);
                })
            .WithName(Name)
            .WithTags(ApiEndpoints.RecoveryLogs.Tag)
            .WithSummary("Logs a recovery session (sauna, ice bath, cold plunge or other) on a local day for the logged-in user.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
    }
}
