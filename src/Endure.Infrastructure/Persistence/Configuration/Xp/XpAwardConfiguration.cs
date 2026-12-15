using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Xp.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Endure.Infrastructure.Persistence.Configuration.Xp;

public class XpAwardConfiguration : IEntityTypeConfiguration<XpAward>
{
    public void Configure(EntityTypeBuilder<XpAward> builder)
    {
        builder.ToTable("XpAwards");

        builder.HasKey(a => a.Id);

        builder.HasOne<Campaign>()
            .WithMany()
            .HasForeignKey(a => a.CampaignId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<StravaActivity>()
            .WithMany()
            .HasForeignKey(a => a.ActivityId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(a => new { a.CampaignId, a.Stat, a.Source, a.ActivityId, a.AwardDate })
            .IsUnique()
            .AreNullsDistinct(false);

        builder.Property(a => a.Stat)
            .HasConversion<StatKeyConverter>()
            .HasMaxLength(16);

        builder.Property(a => a.Source)
            .HasConversion<string>()
            .HasMaxLength(32);
    }
}
