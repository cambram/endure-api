using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Xp.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Endure.Infrastructure.Persistence.Configuration.Xp;

public class ActivityGameDataConfiguration : IEntityTypeConfiguration<ActivityGameData>
{
    public void Configure(EntityTypeBuilder<ActivityGameData> builder)
    {
        builder.ToTable("ActivityGameData", ConfigureTable);

        builder.HasKey(g => g.ActivityId);

        builder.Property(g => g.ActivityId)
            .ValueGeneratedNever();

        builder.HasOne<StravaActivity>()
            .WithOne()
            .HasForeignKey<ActivityGameData>(g => g.ActivityId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureTable(TableBuilder<ActivityGameData> table)
    {
        table.HasCheckConstraint("CK_ActivityGameData_D20Roll_Range", "\"D20Roll\" BETWEEN 1 AND 20");
        table.HasCheckConstraint("CK_ActivityGameData_D20DroppedRoll_Range", "\"D20DroppedRoll\" BETWEEN 1 AND 20");
    }
}
