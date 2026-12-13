using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Endure.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStravaActivities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StravaActivities",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false),
                    AppUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SportType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    WorkoutType = table.Column<int>(type: "integer", nullable: true),
                    Distance = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    MovingTime = table.Column<int>(type: "integer", nullable: false),
                    ElapsedTime = table.Column<int>(type: "integer", nullable: false),
                    TotalElevationGain = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    StartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StartDateLocal = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Timezone = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    UtcOffset = table.Column<int>(type: "integer", nullable: true),
                    ExternalId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    UploadId = table.Column<long>(type: "bigint", nullable: true),
                    DeviceName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    AverageSpeed = table.Column<decimal>(type: "numeric(8,3)", precision: 8, scale: 3, nullable: true),
                    MaxSpeed = table.Column<decimal>(type: "numeric(8,3)", precision: 8, scale: 3, nullable: true),
                    HasHeartrate = table.Column<bool>(type: "boolean", nullable: false),
                    AverageHeartrate = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true),
                    MaxHeartrate = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true),
                    AverageWatts = table.Column<decimal>(type: "numeric(7,1)", precision: 7, scale: 1, nullable: true),
                    SufferScore = table.Column<int>(type: "integer", nullable: true),
                    FetchedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StravaActivities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StravaActivities_AppUsers_AppUserId",
                        column: x => x.AppUserId,
                        principalTable: "AppUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StravaActivities_AppUserId_StartDate",
                table: "StravaActivities",
                columns: new[] { "AppUserId", "StartDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StravaActivities");
        }
    }
}
