using Endure.Application.Common.Contracts;
using Endure.Application.Modules.Strava.Dtos;
using MediatR;

namespace Endure.Application.Modules.Strava.Queries;

public sealed class GetStravaAuthorizeUrlQuery : IRequest<StravaAuthorizeUrlDto>
{
    public GetStravaAuthorizeUrlQuery(Guid appUserId)
    {
        AppUserId = appUserId;
    }

    public Guid AppUserId { get; }
}

internal sealed class GetStravaAuthorizeUrlQueryHandler : IRequestHandler<GetStravaAuthorizeUrlQuery, StravaAuthorizeUrlDto>
{
    private readonly IStravaStateProtector _stateProtector;
    private readonly IStravaOAuthClient _stravaOAuthClient;

    public GetStravaAuthorizeUrlQueryHandler(IStravaStateProtector stateProtector, IStravaOAuthClient stravaOAuthClient)
    {
        _stateProtector = stateProtector;
        _stravaOAuthClient = stravaOAuthClient;
    }

    public Task<StravaAuthorizeUrlDto> Handle(GetStravaAuthorizeUrlQuery query, CancellationToken cancellationToken)
    {
        var state = _stateProtector.Protect(query.AppUserId);

        var stravaAuthorizeUrlDto = new StravaAuthorizeUrlDto
        {
            Url = _stravaOAuthClient.BuildAuthorizeUrl(state)
        };

        return Task.FromResult(stravaAuthorizeUrlDto);
    }
}
