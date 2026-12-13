using Endure.Application.Common.Contracts;
using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Strava.Commands;
using Endure.Application.Modules.Strava.Dtos;
using Endure.Domain.Modules.Users.Entities;
using Endure.Domain.Modules.Users.Repositories;
using Endure.Infrastructure.Strava;
using Microsoft.AspNetCore.DataProtection;

namespace Endure.Tests;

public sealed class StravaConnectTests
{
    private const string GrantedScope = "read,activity:read_all";
    private const long AthleteId = 4242;

    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private readonly EphemeralDataProtectionProvider _dataProtectionProvider = new();
    private readonly FakeAppUserRepository _appUserRepository = new();
    private readonly FakeStravaOAuthClient _stravaOAuthClient = new();
    private readonly StravaStateProtector _stateProtector;
    private readonly ConnectStravaCommandHandler _handler;

    public StravaConnectTests()
    {
        _stateProtector = new StravaStateProtector(_dataProtectionProvider);
        _appUserRepository.AppUsers.Add(new AppUser { Id = UserId, Timezone = "UTC" });
        _appUserRepository.AppUsers.Add(new AppUser { Id = OtherUserId, Timezone = "UTC" });
        _handler = new ConnectStravaCommandHandler(_appUserRepository, _stateProtector, _stravaOAuthClient);
    }

    [Fact]
    public async Task ValidStateLinksTheAthleteToTheUser()
    {
        var state = _stateProtector.Protect(UserId);

        var appUserDto = await Connect(UserId, state);

        Assert.True(appUserDto.StravaConnected);
        Assert.Equal(AthleteId, _appUserRepository.AppUsers.Single(u => u.Id == UserId).StravaAthleteId);
    }

    [Fact]
    public async Task TamperedStateIsRejected()
    {
        var state = _stateProtector.Protect(UserId);
        var tamperedState = state.Substring(0, state.Length - 4) + "AAAA";

        await AssertRejectedWithoutLinking(UserId, tamperedState);
    }

    [Fact]
    public async Task StateOfAnotherUserIsRejected()
    {
        var stateOfOtherUser = _stateProtector.Protect(OtherUserId);

        await AssertRejectedWithoutLinking(UserId, stateOfOtherUser);
    }

    [Fact]
    public async Task ExpiredStateIsRejected()
    {
        var expiredProtector = new StravaStateProtector(_dataProtectionProvider, TimeSpan.FromSeconds(-1));
        var expiredState = expiredProtector.Protect(UserId);

        await AssertRejectedWithoutLinking(UserId, expiredState);
    }

    [Fact]
    public async Task OneStravaAthleteCannotLinkToTwoUsers()
    {
        await Connect(UserId, _stateProtector.Protect(UserId));

        Task ConnectSecondUser()
        {
            return Connect(OtherUserId, _stateProtector.Protect(OtherUserId));
        }

        await Assert.ThrowsAsync<ConflictException>(ConnectSecondUser);
        Assert.Null(_appUserRepository.AppUsers.Single(u => u.Id == OtherUserId).StravaAthleteId);
    }

    private async Task AssertRejectedWithoutLinking(Guid appUserId, string state)
    {
        Task ConnectWithBadState()
        {
            return Connect(appUserId, state);
        }

        await Assert.ThrowsAsync<ValidationException>(ConnectWithBadState);
        Assert.Equal(0, _stravaOAuthClient.ExchangeCount);
        Assert.Null(_appUserRepository.AppUsers.Single(u => u.Id == appUserId).StravaAthleteId);
    }

    private Task<Endure.Application.Modules.Users.Dtos.AppUserDto> Connect(Guid appUserId, string state)
    {
        var request = new ConnectStravaRequest("code", state, GrantedScope);

        return _handler.Handle(new ConnectStravaCommand(appUserId, request), CancellationToken.None);
    }

    private sealed class FakeStravaOAuthClient : IStravaOAuthClient
    {
        public int ExchangeCount { get; private set; }

        public string BuildAuthorizeUrl(string state)
        {
            return state;
        }

        public Task<StravaTokenExchange> ExchangeCodeAsync(string code, CancellationToken cancellationToken)
        {
            ExchangeCount++;

            return Task.FromResult(new StravaTokenExchange(AthleteId, "access", "refresh", DateTime.UtcNow.AddHours(6)));
        }

        public Task<StravaTokenRefresh?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
        {
            return Task.FromResult<StravaTokenRefresh?>(null);
        }

        public Task DeauthorizeAsync(string accessToken, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class FakeAppUserRepository : IAppUserRepository
    {
        public List<AppUser> AppUsers { get; } = [];

        public Task<AppUser?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return Task.FromResult(AppUsers.FirstOrDefault(u => u.Id == id));
        }

        public Task<AppUser?> GetByEmailAsync(string email, CancellationToken cancellationToken)
        {
            return Task.FromResult(AppUsers.FirstOrDefault(u => u.Email == email));
        }

        public Task<AppUser?> GetByStravaAthleteIdAsync(long stravaAthleteId, CancellationToken cancellationToken)
        {
            return Task.FromResult(AppUsers.FirstOrDefault(u => u.StravaAthleteId == stravaAthleteId));
        }

        public Task<IReadOnlyList<Guid>> GetStravaSyncCandidateIdsAsync(DateOnly earliestCampaignEndDate, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<Guid>>([]);
        }

        public Task AddAsync(AppUser appUser, CancellationToken cancellationToken)
        {
            AppUsers.Add(appUser);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
