using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Endure.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RebalanceStatRates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "XpConfigs",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ConXpPerWeek", "StrXpPerMinute", "WisXpPerRecoveryDay", "WisXpPerRestDay", "WisXpPerTaperWeek" },
                values: new object[] { 75, 3m, 25, 60, 250 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "XpConfigs",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ConXpPerWeek", "StrXpPerMinute", "WisXpPerRecoveryDay", "WisXpPerRestDay", "WisXpPerTaperWeek" },
                values: new object[] { 50, 2m, 10, 25, 100 });
        }
    }
}
