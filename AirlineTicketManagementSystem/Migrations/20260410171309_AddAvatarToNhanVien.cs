using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirlineTicketManagementSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddAvatarToNhanVien : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Avatar",
                table: "NhanVien",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Avatar",
                table: "NhanVien");
        }
    }
}
