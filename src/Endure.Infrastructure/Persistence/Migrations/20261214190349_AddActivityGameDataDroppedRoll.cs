using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Endure.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddActivityGameDataDroppedRoll : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "D20DroppedRoll",
                table: "ActivityGameData",
                type: "integer",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ActivityGameData_D20DroppedRoll_Range",
                table: "ActivityGameData",
                sql: "\"D20DroppedRoll\" BETWEEN 1 AND 20");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ActivityGameData_D20DroppedRoll_Range",
                table: "ActivityGameData");

            migrationBuilder.DropColumn(
                name: "D20DroppedRoll",
                table: "ActivityGameData");
        }
    }
}
