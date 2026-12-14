using Endure.Domain.Modules.Xp.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Endure.Infrastructure.Persistence.Configuration.Xp;

public class XpConfigConfiguration : IEntityTypeConfiguration<XpConfig>
{
    internal const int SingleRowId = 1;

    public void Configure(EntityTypeBuilder<XpConfig> builder)
    {
        builder.ToTable("XpConfigs", ConfigureTable);

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .ValueGeneratedNever();

        builder.Property(c => c.RecoveryKeywords)
            .HasColumnType("text[]");

        builder.Property(c => c.ReadinessBrackets)
            .HasConversion(new ReadinessBracketsConverter())
            .HasColumnType("jsonb");

        builder.HasData(CreateDefault());
    }

    private static void ConfigureTable(TableBuilder<XpConfig> table)
    {
        table.HasCheckConstraint("CK_XpConfigs_SingleRow", $"\"Id\" = {SingleRowId}");
    }

    internal static XpConfig CreateDefault()
    {
        var seededAtUtc = new DateTime(2026, 12, 13, 0, 0, 0, DateTimeKind.Utc);

        var xpConfig = new XpConfig
        {
            Id = SingleRowId,
            BaseMultiplier = 100m,
            GrowthExponent = 1.5m,
            EndXpPerMinute = 1m,
            VrtXpPerMetre = 0.1m,
            StrXpPerMinute = 2m,
            ClassBonus = 0.10m,
            MountainGoatThresholdMPerKm = 30m,
            CritHitMultiplier = 1.20m,
            CritFailMultiplier = 0.80m,
            ConXpPerWeek = 50,
            ConStreakCap = 4,
            SessionsPerQualifyingWeek = 3,
            WisXpPerRestDay = 25,
            WisRestDaysPerWeek = 2,
            WisXpPerRecoveryDay = 10,
            WisXpPerTaperWeek = 100,
            CorruptionFreeLoadRatio = 1.1m,
            CorruptionPerRatio = 100m,
            CorruptionMinAverageMinutes = 60,
            CorruptedThreshold = 100,
            CorruptedXpMultiplier = 0.50m,
            CorruptionRemovedPerRestDay = 30,
            CorruptionRemovedPerRecovery = 15,
            RecoverySessionsPerDay = 1,
            RecoveryKeywords = ["sauna", "ice bath", "cold plunge"],
            TaperWeeks = 2,
            TaperMaxLoadRatio = 0.70m,
            TaperMinRestDays = 2,
            BattleReadyBuff = 5,
            ReadinessBrackets =
            [
                new ReadinessBracket { OverKm = 0m, TargetShare = 1.00m },
                new ReadinessBracket { OverKm = 21m, TargetShare = 0.75m },
                new ReadinessBracket { OverKm = 42.2m, TargetShare = 0.60m },
                new ReadinessBracket { OverKm = 60m, TargetShare = 0.45m },
                new ReadinessBracket { OverKm = 100m, TargetShare = 0.35m }
            ],
            CreatedAtUtc = seededAtUtc,
            UpdatedAtUtc = seededAtUtc
        };

        return xpConfig;
    }
}
