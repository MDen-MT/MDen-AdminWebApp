using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdminWebApp.Migrations
{
    /// <inheritdoc />
    public partial class TimeOfLastActivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TimeOfLastLogin",
                table: "Users",
                newName: "TimeOfLastActivity");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TimeOfLastActivity",
                table: "Users",
                newName: "TimeOfLastLogin");
        }
    }
}
