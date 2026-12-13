using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Endure.Infrastructure.Persistence.Protection;

public sealed class TokenProtectionConverter : ValueConverter<string?, string>
{
    private const string Purpose = "Endure.StravaTokens.v1";

    public TokenProtectionConverter(IDataProtectionProvider dataProtectionProvider)
        : this(dataProtectionProvider.CreateProtector(Purpose))
    {
    }

    private TokenProtectionConverter(IDataProtector protector)
        : base(
            plain => protector.Protect(plain ?? string.Empty),
            protectedValue => protector.Unprotect(protectedValue))
    {
    }
}
