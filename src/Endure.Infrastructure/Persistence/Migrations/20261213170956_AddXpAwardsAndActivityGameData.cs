using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Endure.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddXpAwardsAndActivityGameData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ActivityGameData",
                columns: table => new
                {
                    ActivityId = table.Column<long>(type: "bigint", nullable: false),
                    RecoveryOverride = table.Column<bool>(type: "boolean", nullable: true),
                    D20Roll = table.Column<int>(type: "integer", nullable: true),
                    RolledWithAdvantage = table.Column<bool>(type: "boolean", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityGameData", x => x.ActivityId);
                    table.CheckConstraint("CK_ActivityGameData_D20Roll_Range", "\"D20Roll\" BETWEEN 1 AND 20");
                    table.ForeignKey(
                        name: "FK_ActivityGameData_StravaActivities_ActivityId",
                        column: x => x.ActivityId,
                        principalTable: "StravaActivities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "XpAwards",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CampaignId = table.Column<long>(type: "bigint", nullable: false),
                    ActivityId = table.Column<long>(type: "bigint", nullable: true),
                    Stat = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Source = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AwardDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Xp = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_XpAwards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_XpAwards_Campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "Campaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_XpAwards_StravaActivities_ActivityId",
                        column: x => x.ActivityId,
                        principalTable: "StravaActivities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_XpAwards_ActivityId",
                table: "XpAwards",
                column: "ActivityId");

            migrationBuilder.CreateIndex(
                name: "IX_XpAwards_CampaignId_Stat_Source_ActivityId_AwardDate",
                table: "XpAwards",
                columns: new[] { "CampaignId", "Stat", "Source", "ActivityId", "AwardDate" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActivityGameData");

            migrationBuilder.DropTable(
                name: "XpAwards");
        }
    }
}
