using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Endure.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddXpConfig : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "XpConfigs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    BaseMultiplier = table.Column<decimal>(type: "numeric", nullable: false),
                    GrowthExponent = table.Column<decimal>(type: "numeric", nullable: false),
                    EndXpPerMinute = table.Column<decimal>(type: "numeric", nullable: false),
                    VrtXpPerMetre = table.Column<decimal>(type: "numeric", nullable: false),
                    StrXpPerMinute = table.Column<decimal>(type: "numeric", nullable: false),
                    ClassBonus = table.Column<decimal>(type: "numeric", nullable: false),
                    MountainGoatThresholdMPerKm = table.Column<decimal>(type: "numeric", nullable: false),
                    CritHitMultiplier = table.Column<decimal>(type: "numeric", nullable: false),
                    CritFailMultiplier = table.Column<decimal>(type: "numeric", nullable: false),
                    ConXpPerWeek = table.Column<int>(type: "integer", nullable: false),
                    ConStreakCap = table.Column<int>(type: "integer", nullable: false),
                    SessionsPerQualifyingWeek = table.Column<int>(type: "integer", nullable: false),
                    WisXpPerRestDay = table.Column<int>(type: "integer", nullable: false),
                    WisRestDaysPerWeek = table.Column<int>(type: "integer", nullable: false),
                    WisXpPerRecoveryDay = table.Column<int>(type: "integer", nullable: false),
                    WisXpPerTaperWeek = table.Column<int>(type: "integer", nullable: false),
                    CorruptionFreeLoadRatio = table.Column<decimal>(type: "numeric", nullable: false),
                    CorruptionPerRatio = table.Column<decimal>(type: "numeric", nullable: false),
                    CorruptionMinAverageMinutes = table.Column<int>(type: "integer", nullable: false),
                    CorruptedThreshold = table.Column<int>(type: "integer", nullable: false),
                    CorruptedXpMultiplier = table.Column<decimal>(type: "numeric", nullable: false),
                    CorruptionRemovedPerRestDay = table.Column<int>(type: "integer", nullable: false),
                    CorruptionRemovedPerRecovery = table.Column<int>(type: "integer", nullable: false),
                    RecoverySessionsPerDay = table.Column<int>(type: "integer", nullable: false),
                    RecoveryKeywords = table.Column<string[]>(type: "text[]", nullable: false),
                    TaperWeeks = table.Column<int>(type: "integer", nullable: false),
                    TaperMaxLoadRatio = table.Column<decimal>(type: "numeric", nullable: false),
                    TaperMinRestDays = table.Column<int>(type: "integer", nullable: false),
                    BattleReadyBuff = table.Column<int>(type: "integer", nullable: false),
                    ReadinessBrackets = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_XpConfigs", x => x.Id);
                    table.CheckConstraint("CK_XpConfigs_SingleRow", "\"Id\" = 1");
                });

            migrationBuilder.InsertData(
                table: "XpConfigs",
                columns: new[] { "Id", "BaseMultiplier", "BattleReadyBuff", "ClassBonus", "ConStreakCap", "ConXpPerWeek", "CorruptedThreshold", "CorruptedXpMultiplier", "CorruptionFreeLoadRatio", "CorruptionMinAverageMinutes", "CorruptionPerRatio", "CorruptionRemovedPerRecovery", "CorruptionRemovedPerRestDay", "CreatedAtUtc", "CritFailMultiplier", "CritHitMultiplier", "EndXpPerMinute", "GrowthExponent", "MountainGoatThresholdMPerKm", "ReadinessBrackets", "RecoveryKeywords", "RecoverySessionsPerDay", "SessionsPerQualifyingWeek", "StrXpPerMinute", "TaperMaxLoadRatio", "TaperMinRestDays", "TaperWeeks", "UpdatedAtUtc", "VrtXpPerMetre", "WisRestDaysPerWeek", "WisXpPerRecoveryDay", "WisXpPerRestDay", "WisXpPerTaperWeek" },
                values: new object[] { 1, 100m, 5, 0.10m, 4, 50, 100, 0.50m, 1.1m, 60, 100m, 15, 30, new DateTime(2026, 12, 13, 0, 0, 0, 0, DateTimeKind.Utc), 0.80m, 1.20m, 1m, 1.5m, 30m, "[{\"overKm\":0,\"targetShare\":1.00},{\"overKm\":21,\"targetShare\":0.75},{\"overKm\":42.2,\"targetShare\":0.60},{\"overKm\":60,\"targetShare\":0.45},{\"overKm\":100,\"targetShare\":0.35}]", new[] { "sauna", "ice bath", "cold plunge" }, 1, 3, 2m, 0.70m, 2, 2, new DateTime(2026, 12, 13, 0, 0, 0, 0, DateTimeKind.Utc), 0.1m, 2, 10, 25, 100 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "XpConfigs");
        }
    }
}
