using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Users.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Endure.Infrastructure.Persistence.Configuration.Activities;

public class StravaActivityConfiguration : IEntityTypeConfiguration<StravaActivity>
{
    public void Configure(EntityTypeBuilder<StravaActivity> builder)
    {
        builder.ToTable("StravaActivities");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .ValueGeneratedNever();

        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(a => a.AppUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(a => new { a.AppUserId, a.StartDate });

        builder.Property(a => a.Name)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(a => a.Type)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(a => a.SportType)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(a => a.Distance)
            .HasPrecision(12, 2);

        builder.Property(a => a.TotalElevationGain)
            .HasPrecision(10, 2);

        builder.Property(a => a.StartDateLocal)
            .HasColumnType("timestamp without time zone");

        builder.Property(a => a.Timezone)
            .HasMaxLength(100);

        builder.Property(a => a.ExternalId)
            .HasMaxLength(200);

        builder.Property(a => a.DeviceName)
            .HasMaxLength(200);

        builder.Property(a => a.AverageSpeed)
            .HasPrecision(8, 3);

        builder.Property(a => a.MaxSpeed)
            .HasPrecision(8, 3);

        builder.Property(a => a.AverageHeartrate)
            .HasPrecision(5, 1);

        builder.Property(a => a.MaxHeartrate)
            .HasPrecision(5, 1);

        builder.Property(a => a.AverageWatts)
            .HasPrecision(7, 1);
    }
}
