using Endure.Application.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Strava;
using Endure.Domain.Modules.Users.Entities;
using Endure.Domain.Modules.Users.Repositories;

namespace Endure.Infrastructure.Strava;

internal sealed class StravaTokenProvider : IStravaTokenProvider
{
    private static readonly TimeSpan RefreshWindow = TimeSpan.FromMinutes(5);

    private readonly IAppUserRepository _appUserRepository;
    private readonly IStravaOAuthClient _stravaOAuthClient;

    public StravaTokenProvider(IAppUserRepository appUserRepository, IStravaOAuthClient stravaOAuthClient)
    {
        _appUserRepository = appUserRepository;
        _stravaOAuthClient = stravaOAuthClient;
    }

    public async Task<string> GetAccessTokenAsync(AppUser appUser, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(appUser.StravaAccessToken)
            || string.IsNullOrEmpty(appUser.StravaRefreshToken)
            || appUser.StravaTokenExpiresAtUtc is null)
        {
            throw new ValidationException(StravaMessages.ReconnectRequired);
        }

        if (appUser.StravaTokenExpiresAtUtc.Value > DateTime.UtcNow.Add(RefreshWindow))
        {
            return appUser.StravaAccessToken;
        }

        var refreshed = await _stravaOAuthClient.RefreshAsync(appUser.StravaRefreshToken, cancellationToken);

        if (refreshed is null)
        {
            appUser.StravaAthleteId = null;
            appUser.StravaAccessToken = null;
            appUser.StravaRefreshToken = null;
            appUser.StravaTokenExpiresAtUtc = null;
            appUser.StravaScope = null;

            await _appUserRepository.SaveChangesAsync(cancellationToken);

            throw new ValidationException(StravaMessages.ReconnectRequired);
        }

        appUser.StravaAccessToken = refreshed.AccessToken;
        appUser.StravaRefreshToken = refreshed.RefreshToken;
        appUser.StravaTokenExpiresAtUtc = refreshed.ExpiresAtUtc;

        await _appUserRepository.SaveChangesAsync(cancellationToken);

        return refreshed.AccessToken;
    }
}
