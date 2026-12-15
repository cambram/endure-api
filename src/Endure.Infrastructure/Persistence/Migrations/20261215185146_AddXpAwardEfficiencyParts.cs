using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Endure.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddXpAwardEfficiencyParts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "HeartRateXp",
                table: "XpAwards",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PaceXp",
                table: "XpAwards",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HeartRateXp",
                table: "XpAwards");

            migrationBuilder.DropColumn(
                name: "PaceXp",
                table: "XpAwards");
        }
    }
}
