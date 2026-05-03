using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirlineTicketManagementSystem.Migrations
{
    /// <inheritdoc />
    public partial class RemoveCols_VeKhachHang : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LoaiSuatAn",
                table: "VeKhachHang");

            migrationBuilder.DropColumn(
                name: "PhuPhiHanhLy",
                table: "VeKhachHang");

            migrationBuilder.DropColumn(
                name: "PhuPhiSuatAn",
                table: "VeKhachHang");

            migrationBuilder.AlterColumn<string>(
                name: "TrangThai",
                table: "VeKhachHang",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

            migrationBuilder.AlterColumn<string>(
                name: "TrangThai",
                table: "VeKhachHang",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);
        }
    }
}
