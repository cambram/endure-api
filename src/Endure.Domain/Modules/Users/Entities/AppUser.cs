using Endure.Domain.Common.Entities;

namespace Endure.Domain.Modules.Users.Entities;

public class AppUser : BaseEntity
{
    public Guid Id { get; set; }

    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Timezone { get; set; } = string.Empty;

    public long? StravaAthleteId { get; set; }
    public string? StravaAccessToken { get; set; }
    public string? StravaRefreshToken { get; set; }
    public DateTime? StravaTokenExpiresAtUtc { get; set; }
    public string? StravaScope { get; set; }

    public void ClearStravaConnection()
    {
        StravaAthleteId = null;
        StravaAccessToken = null;
        StravaRefreshToken = null;
        StravaTokenExpiresAtUtc = null;
        StravaScope = null;
    }
}
