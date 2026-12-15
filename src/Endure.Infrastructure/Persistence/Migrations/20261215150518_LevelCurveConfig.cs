using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Endure.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LevelCurveConfig : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "GrowthExponent",
                table: "XpConfigs",
                newName: "SoftCapMultiplier");

            migrationBuilder.RenameColumn(
                name: "BaseMultiplier",
                table: "XpConfigs",
                newName: "LevelCostGrowth");

            migrationBuilder.AddColumn<decimal>(
                name: "LevelCostBase",
                table: "XpConfigs",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LevelCostExponent",
                table: "XpConfigs",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "LevelSoftCap",
                table: "XpConfigs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "XpConfigs",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "LevelCostBase", "LevelCostExponent", "LevelCostGrowth", "LevelSoftCap", "SoftCapMultiplier" },
                values: new object[] { 5m, 2m, 0.03m, 100, 20m });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LevelCostBase",
                table: "XpConfigs");

            migrationBuilder.DropColumn(
                name: "LevelCostExponent",
                table: "XpConfigs");

            migrationBuilder.DropColumn(
                name: "LevelSoftCap",
                table: "XpConfigs");

            migrationBuilder.RenameColumn(
                name: "SoftCapMultiplier",
                table: "XpConfigs",
                newName: "GrowthExponent");

            migrationBuilder.RenameColumn(
                name: "LevelCostGrowth",
                table: "XpConfigs",
                newName: "BaseMultiplier");

            migrationBuilder.UpdateData(
                table: "XpConfigs",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "BaseMultiplier", "GrowthExponent" },
                values: new object[] { 100m, 1.5m });
        }
    }
}
