using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProjectBrain.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDefaultItemType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Items_Status",
                schema: "dbo",
                table: "Items");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Items_Type",
                schema: "dbo",
                table: "Items");

            migrationBuilder.AlterColumn<string>(
                name: "Type",
                schema: "dbo",
                table: "Items",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "idea",
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Items_Status",
                schema: "dbo",
                table: "Items",
                sql: "[Status] IN ('captured', 'backlog', 'in-progress', 'done')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Items_Type",
                schema: "dbo",
                table: "Items",
                sql: "[Type] IN ('idea', 'bug', 'research', 'refactor', 'feature')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Items_Status",
                schema: "dbo",
                table: "Items");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Items_Type",
                schema: "dbo",
                table: "Items");

            migrationBuilder.AlterColumn<string>(
                name: "Type",
                schema: "dbo",
                table: "Items",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldDefaultValue: "idea");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Items_Status",
                schema: "dbo",
                table: "Items",
                sql: "Status IN ('captured', 'backlog', 'in-progress', 'done')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Items_Type",
                schema: "dbo",
                table: "Items",
                sql: "Type IN ('idea', 'bug', 'research', 'refactor', 'feature')");
        }
    }
}
