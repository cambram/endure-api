using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Endure.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DropXpConfigPackColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClassBonus",
                table: "XpConfigs");

            migrationBuilder.DropColumn(
                name: "EndXpPerMinute",
                table: "XpConfigs");

            migrationBuilder.DropColumn(
                name: "VrtXpPerMetre",
                table: "XpConfigs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ClassBonus",
                table: "XpConfigs",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "EndXpPerMinute",
                table: "XpConfigs",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "VrtXpPerMetre",
                table: "XpConfigs",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.UpdateData(
                table: "XpConfigs",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ClassBonus", "EndXpPerMinute", "VrtXpPerMetre" },
                values: new object[] { 0.10m, 1m, 0.1m });
        }
    }
}
