using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Endure.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignContentPackAndRaceDemands : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContentPackId",
                table: "Campaigns",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Dictionary<string, decimal>>(
                name: "RaceDemands",
                table: "Campaigns",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'{}'::jsonb");

            migrationBuilder.Sql(
                """
                UPDATE "Campaigns"
                SET "ContentPackId" = 'trail-running',
                    "RaceDemands" = jsonb_build_object('DistanceKm', "RaceDistanceKm", 'ElevationGainM', "RaceElevationGainM");
                """);

            migrationBuilder.DropCheckConstraint(
                name: "CK_Campaigns_RaceDistanceKm_Positive",
                table: "Campaigns");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Campaigns_RaceElevationGainM_NonNegative",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "RaceDistanceKm",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "RaceElevationGainM",
                table: "Campaigns");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "RaceDistanceKm",
                table: "Campaigns",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "RaceElevationGainM",
                table: "Campaigns",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(
                """
                UPDATE "Campaigns"
                SET "RaceDistanceKm" = ("RaceDemands" ->> 'DistanceKm')::numeric,
                    "RaceElevationGainM" = ("RaceDemands" ->> 'ElevationGainM')::integer;
                """);


            migrationBuilder.AddCheckConstraint(
                name: "CK_Campaigns_RaceDistanceKm_Positive",
                table: "Campaigns",
                sql: "\"RaceDistanceKm\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Campaigns_RaceElevationGainM_NonNegative",
                table: "Campaigns",
                sql: "\"RaceElevationGainM\" >= 0");

            migrationBuilder.DropColumn(
                name: "ContentPackId",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "RaceDemands",
                table: "Campaigns");
        }
    }
}
