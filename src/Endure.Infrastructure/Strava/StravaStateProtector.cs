using System.Security.Cryptography;
using Endure.Application.Common.Contracts;
using Microsoft.AspNetCore.DataProtection;

namespace Endure.Infrastructure.Strava;

internal sealed class StravaStateProtector : IStravaStateProtector
{
    private const string Purpose = "Endure.StravaState";
    private static readonly TimeSpan DefaultLifetime = TimeSpan.FromMinutes(10);

    private readonly IDataProtector _protector;
    private readonly TimeSpan _lifetime;

    public StravaStateProtector(IDataProtectionProvider dataProtectionProvider)
        : this(dataProtectionProvider, DefaultLifetime)
    {
    }

    internal StravaStateProtector(IDataProtectionProvider dataProtectionProvider, TimeSpan lifetime)
    {
        _protector = dataProtectionProvider.CreateProtector(Purpose);
        _lifetime = lifetime;
    }

    public string Protect(Guid appUserId)
    {
        var expiresAt = DateTimeOffset.UtcNow.Add(_lifetime).ToUnixTimeSeconds();

        return _protector.Protect($"{appUserId:N}.{expiresAt}");
    }

    public bool IsValid(string state, Guid appUserId)
    {
        try
        {
            var payload = _protector.Unprotect(state);

            var parts = payload.Split('.');

            if (parts.Length != 2 || parts[0] != appUserId.ToString("N"))
            {
                return false;
            }

            return long.TryParse(parts[1], out var expiresAt) && expiresAt > DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
