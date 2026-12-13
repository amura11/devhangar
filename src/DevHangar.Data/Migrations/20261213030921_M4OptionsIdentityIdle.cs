using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DevHangar.Data.Migrations
{
    /// <inheritdoc />
    public partial class M4OptionsIdentityIdle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AutoStart",
                table: "Workspaces",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "GitUserEmail",
                table: "Workspaces",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GitUserName",
                table: "Workspaces",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdleStopMinutes",
                table: "Workspaces",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Reason",
                table: "Operations",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AutoStart",
                table: "Workspaces");

            migrationBuilder.DropColumn(
                name: "GitUserEmail",
                table: "Workspaces");

            migrationBuilder.DropColumn(
                name: "GitUserName",
                table: "Workspaces");

            migrationBuilder.DropColumn(
                name: "IdleStopMinutes",
                table: "Workspaces");

            migrationBuilder.DropColumn(
                name: "Reason",
                table: "Operations");
        }
    }
}
