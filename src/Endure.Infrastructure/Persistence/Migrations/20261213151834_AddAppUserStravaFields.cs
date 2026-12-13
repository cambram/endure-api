using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Endure.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAppUserStravaFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "StravaAccessToken",
                table: "AppUsers",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "StravaAthleteId",
                table: "AppUsers",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StravaRefreshToken",
                table: "AppUsers",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StravaScope",
                table: "AppUsers",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StravaTokenExpiresAtUtc",
                table: "AppUsers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_StravaAthleteId",
                table: "AppUsers",
                column: "StravaAthleteId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AppUsers_StravaAthleteId",
                table: "AppUsers");

            migrationBuilder.DropColumn(
                name: "StravaAccessToken",
                table: "AppUsers");

            migrationBuilder.DropColumn(
                name: "StravaAthleteId",
                table: "AppUsers");

            migrationBuilder.DropColumn(
                name: "StravaRefreshToken",
                table: "AppUsers");

            migrationBuilder.DropColumn(
                name: "StravaScope",
                table: "AppUsers");

            migrationBuilder.DropColumn(
                name: "StravaTokenExpiresAtUtc",
                table: "AppUsers");
        }
    }
}
