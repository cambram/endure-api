using Endure.Domain.Modules.Recovery.Entities;
using Endure.Domain.Modules.Users.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Endure.Infrastructure.Persistence.Configuration.Recovery;

public class RecoveryLogConfiguration : IEntityTypeConfiguration<RecoveryLog>
{
    public void Configure(EntityTypeBuilder<RecoveryLog> builder)
    {
        builder.ToTable("RecoveryLogs");

        builder.HasKey(r => r.Id);

        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(r => r.AppUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(r => new { r.AppUserId, r.RecoveryDate });

        builder.Property(r => r.Kind)
            .HasConversion<string>()
            .HasMaxLength(16);
    }
}
