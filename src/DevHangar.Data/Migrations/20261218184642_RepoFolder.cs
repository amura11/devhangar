using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DevHangar.Data.Migrations
{
    /// <inheritdoc />
    public partial class RepoFolder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RepoFolder",
                table: "Workspaces",
                type: "TEXT",
                nullable: false,
                defaultValue: "repo");

            migrationBuilder.AddColumn<string>(
                name: "NewRepoFolder",
                table: "Operations",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RepoFolder",
                table: "Workspaces");

            migrationBuilder.DropColumn(
                name: "NewRepoFolder",
                table: "Operations");
        }
    }
}
