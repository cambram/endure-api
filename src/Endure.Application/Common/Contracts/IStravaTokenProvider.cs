using Endure.Domain.Modules.Users.Entities;

namespace Endure.Application.Common.Contracts;

public interface IStravaTokenProvider
{
    Task<string> GetAccessTokenAsync(AppUser appUser, CancellationToken cancellationToken);
}
