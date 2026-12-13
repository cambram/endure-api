using Endure.Application.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Strava.Dtos;
using Endure.Application.Modules.Users.Dtos;
using Endure.Domain.Modules.Users.Repositories;
using MediatR;

namespace Endure.Application.Modules.Strava.Commands;

public sealed class ConnectStravaCommand : IRequest<AppUserDto>
{
    public ConnectStravaCommand(Guid appUserId, ConnectStravaRequest request)
    {
        AppUserId = appUserId;
        Request = request;
    }

    public Guid AppUserId { get; }
    public ConnectStravaRequest Request { get; }
}

internal sealed class ConnectStravaCommandHandler : IRequestHandler<ConnectStravaCommand, AppUserDto>
{
    private const string ActivityReadScope = "activity:read";
    private const string ActivityReadAllScope = "activity:read_all";

    private readonly IAppUserRepository _appUserRepository;
    private readonly IStravaStateProtector _stateProtector;
    private readonly IStravaOAuthClient _stravaOAuthClient;

    public ConnectStravaCommandHandler(
        IAppUserRepository appUserRepository,
        IStravaStateProtector stateProtector,
        IStravaOAuthClient stravaOAuthClient)
    {
        _appUserRepository = appUserRepository;
        _stateProtector = stateProtector;
        _stravaOAuthClient = stravaOAuthClient;
    }

    public async Task<AppUserDto> Handle(ConnectStravaCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var code = (request.Code ?? string.Empty).Trim();
        var state = (request.State ?? string.Empty).Trim();
        var scope = (request.Scope ?? string.Empty).Trim();

        if (code.Length == 0 || state.Length == 0)
        {
            throw new ValidationException("The Strava code and state are required.");
        }

        if (!_stateProtector.IsValid(state, command.AppUserId))
        {
            throw new ValidationException("The Strava connection link is invalid or has expired. Start the connection again.");
        }

        if (!HasActivityScope(scope))
        {
            throw new ValidationException("Strava did not grant access to your activities. Connect again and tick the box to view your activity data.");
        }

        var appUser = await _appUserRepository.GetByIdAsync(command.AppUserId, cancellationToken);

        if (appUser is null)
        {
            throw new NotFoundException("The user does not exist.");
        }

        var exchange = await _stravaOAuthClient.ExchangeCodeAsync(code, cancellationToken);

        var linkedUser = await _appUserRepository.GetByStravaAthleteIdAsync(exchange.AthleteId, cancellationToken);

        if (linkedUser is not null && linkedUser.Id != appUser.Id)
        {
            throw new ConflictException(StravaMessages.AthleteAlreadyLinked);
        }

        appUser.StravaAthleteId = exchange.AthleteId;
        appUser.StravaAccessToken = exchange.AccessToken;
        appUser.StravaRefreshToken = exchange.RefreshToken;
        appUser.StravaTokenExpiresAtUtc = exchange.ExpiresAtUtc;
        appUser.StravaScope = scope;

        await _appUserRepository.SaveChangesAsync(cancellationToken);

        var appUserDto = new AppUserDto
        {
            Id = appUser.Id,
            Email = appUser.Email,
            Timezone = appUser.Timezone,
            StravaConnected = true,
            CreatedAtUtc = appUser.CreatedAtUtc
        };

        return appUserDto;
    }

    private static bool HasActivityScope(string scope)
    {
        var scopes = scope.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return scopes.Contains(ActivityReadScope) || scopes.Contains(ActivityReadAllScope);
    }
}
