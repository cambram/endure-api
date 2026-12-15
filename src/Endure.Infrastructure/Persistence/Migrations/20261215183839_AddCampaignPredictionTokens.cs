﻿using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Endure.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignPredictionTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PredictionTokens",
                table: "Campaigns",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.Sql(
                """
                UPDATE "Campaigns"
                SET "RaceDemands" = jsonb_set(
                    "RaceDemands",
                    '{PredictedRaceTimeMin}',
                    to_jsonb(round(6 * ("RaceDemands" ->> 'DistanceKm')::numeric + 0.06 * ("RaceDemands" ->> 'ElevationGainM')::numeric)))
                WHERE "ContentPackId" = 'trail-running'
                  AND NOT ("RaceDemands" ? 'PredictedRaceTimeMin');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PredictionTokens",
                table: "Campaigns");
        }
    }
}
