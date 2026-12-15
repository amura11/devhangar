using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DevHangar.Data.Migrations
{
    /// <inheritdoc />
    public partial class SshKeyCredentials : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PublicKey",
                table: "Credentials",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PublicKey",
                table: "Credentials");
        }
    }
}
