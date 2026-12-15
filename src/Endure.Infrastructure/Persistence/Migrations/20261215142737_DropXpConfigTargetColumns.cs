using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Endure.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DropXpConfigTargetColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MountainGoatThresholdMPerKm",
                table: "XpConfigs");

            migrationBuilder.DropColumn(
                name: "ReadinessBrackets",
                table: "XpConfigs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "MountainGoatThresholdMPerKm",
                table: "XpConfigs",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ReadinessBrackets",
                table: "XpConfigs",
                type: "jsonb",
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "XpConfigs",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "MountainGoatThresholdMPerKm", "ReadinessBrackets" },
                values: new object[] { 30m, "[{\"overKm\":0,\"targetShare\":1.00},{\"overKm\":21,\"targetShare\":0.75},{\"overKm\":42.2,\"targetShare\":0.60},{\"overKm\":60,\"targetShare\":0.45},{\"overKm\":100,\"targetShare\":0.35}]" });
        }
    }
}
