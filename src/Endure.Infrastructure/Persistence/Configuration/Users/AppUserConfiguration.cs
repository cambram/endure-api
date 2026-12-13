using Endure.Domain.Modules.Users.Entities;
using Endure.Infrastructure.Persistence.Protection;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Endure.Infrastructure.Persistence.Configuration.Users;

public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    private readonly TokenProtectionConverter _tokenConverter;

    public AppUserConfiguration(IDataProtectionProvider dataProtectionProvider)
    {
        _tokenConverter = new TokenProtectionConverter(dataProtectionProvider);
    }

    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.ToTable("AppUsers", ConfigureTable);

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(320);

        builder.HasIndex(u => u.Email)
            .IsUnique();

        builder.Property(u => u.PasswordHash)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(u => u.Timezone)
            .IsRequired()
            .HasMaxLength(64)
            .HasDefaultValue("UTC");

        builder.Property(u => u.StravaAthleteId);

        builder.HasIndex(u => u.StravaAthleteId)
            .IsUnique();

        builder.Property(u => u.StravaAccessToken)
            .HasMaxLength(512)
            .HasConversion(_tokenConverter);

        builder.Property(u => u.StravaRefreshToken)
            .HasMaxLength(512)
            .HasConversion(_tokenConverter);

        builder.Property(u => u.StravaScope)
            .HasMaxLength(128);
    }

    private static void ConfigureTable(TableBuilder<AppUser> table)
    {
        table.HasCheckConstraint("CK_AppUsers_Email_Lowercase", "\"Email\" = lower(\"Email\")");
    }
}
