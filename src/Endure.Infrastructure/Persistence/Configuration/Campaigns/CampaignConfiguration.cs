using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Users.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Endure.Infrastructure.Persistence.Configuration.Campaigns;

public class CampaignConfiguration : IEntityTypeConfiguration<Campaign>
{
    public void Configure(EntityTypeBuilder<Campaign> builder)
    {
        builder.ToTable("Campaigns", ConfigureTable);

        builder.HasKey(c => c.Id);

        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(c => c.AppUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(c => c.AppUserId);

        builder.Property(c => c.RaceName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(c => c.RaceDistanceKm)
            .HasPrecision(6, 2);

        builder.Property(c => c.Class)
            .HasConversion<string>()
            .HasMaxLength(32);
    }

    private static void ConfigureTable(TableBuilder<Campaign> table)
    {
        table.HasCheckConstraint("CK_Campaigns_RaceDistanceKm_Positive", "\"RaceDistanceKm\" > 0");
        table.HasCheckConstraint("CK_Campaigns_RaceElevationGainM_NonNegative", "\"RaceElevationGainM\" >= 0");
        table.HasCheckConstraint("CK_Campaigns_EndDate_AfterStartDate", "\"EndDate\" > \"StartDate\"");
    }
}
