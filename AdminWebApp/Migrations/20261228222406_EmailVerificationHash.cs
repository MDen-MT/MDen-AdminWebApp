using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdminWebApp.Migrations
{
    /// <inheritdoc />
    public partial class EmailVerificationHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EmailVerificationHash",
                table: "Users",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmailVerificationHash",
                table: "Users");
        }
    }
}
