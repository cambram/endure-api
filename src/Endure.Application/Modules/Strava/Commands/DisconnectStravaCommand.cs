using Endure.Application.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Users.Dtos;
using Endure.Domain.Modules.Users.Entities;
using Endure.Domain.Modules.Users.Repositories;
using MediatR;

namespace Endure.Application.Modules.Strava.Commands;

public sealed class DisconnectStravaCommand : IRequest<AppUserDto>
{
    public DisconnectStravaCommand(Guid appUserId)
    {
        AppUserId = appUserId;
    }

    public Guid AppUserId { get; }
}

internal sealed class DisconnectStravaCommandHandler : IRequestHandler<DisconnectStravaCommand, AppUserDto>
{
    private readonly IAppUserRepository _appUserRepository;
    private readonly IStravaOAuthClient _stravaOAuthClient;
    private readonly IStravaTokenProvider _stravaTokenProvider;

    public DisconnectStravaCommandHandler(
        IAppUserRepository appUserRepository,
        IStravaOAuthClient stravaOAuthClient,
        IStravaTokenProvider stravaTokenProvider)
    {
        _appUserRepository = appUserRepository;
        _stravaOAuthClient = stravaOAuthClient;
        _stravaTokenProvider = stravaTokenProvider;
    }

    public async Task<AppUserDto> Handle(DisconnectStravaCommand command, CancellationToken cancellationToken)
    {
        var appUser = await _appUserRepository.GetByIdAsync(command.AppUserId, cancellationToken);

        if (appUser is null)
        {
            throw new NotFoundException("The user does not exist.");
        }

        if (appUser.StravaAthleteId is not null)
        {
            await DeauthorizeAsync(appUser, cancellationToken);

            appUser.ClearStravaConnection();
            await _appUserRepository.SaveChangesAsync(cancellationToken);
        }

        var appUserDto = new AppUserDto
        {
            Id = appUser.Id,
            Email = appUser.Email,
            Timezone = appUser.Timezone,
            StravaConnected = false,
            CreatedAtUtc = appUser.CreatedAtUtc
        };

        return appUserDto;
    }

    private async Task DeauthorizeAsync(AppUser appUser, CancellationToken cancellationToken)
    {
        string accessToken;

        try
        {
            accessToken = await _stravaTokenProvider.GetAccessTokenAsync(appUser, cancellationToken);
        }
        catch (ValidationException)
        {
            return;
        }

        await _stravaOAuthClient.DeauthorizeAsync(accessToken, cancellationToken);
    }
}
