using System.Globalization;
using Endure.Api.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.ContentPacks.Dtos;
using Endure.Application.Modules.ContentPacks.Queries;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Endure.Api.Endpoints.ContentPacks;

internal sealed class GetSuggestedClassEndpoint : IEndpoint
{
    public const string Name = nameof(GetSuggestedClassEndpoint);

    public static void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(ApiEndpoints.ContentPacks.GetSuggestedClass,
                async Task<Ok<SuggestedClassDto>> (
                    string id,
                    HttpRequest request,
                    [FromServices] ISender sender,
                    CancellationToken cancellationToken) =>
                {
                    var demands = ReadDemands(request);

                    var suggestedClass = await sender.Send(new GetSuggestedClassQuery(id, demands), cancellationToken);

                    return TypedResults.Ok(suggestedClass);
                })
            .WithName(Name)
            .WithTags(ApiEndpoints.ContentPacks.Tag)
            .WithSummary("Returns the class a content pack suggests for a race, or none. Send each race demand as a query value, for example ?DistanceKm=50&ElevationGainM=3000.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
    }

    private static Dictionary<string, decimal?> ReadDemands(HttpRequest request)
    {
        var demands = new Dictionary<string, decimal?>();

        foreach (var pair in request.Query)
        {
            if (!decimal.TryParse(pair.Value.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
            {
                throw new ValidationException($"The value of {pair.Key} must be a number.");
            }

            demands[pair.Key] = value;
        }

        return demands;
    }
}
