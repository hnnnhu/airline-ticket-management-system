using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirlineTicketManagementSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddPromotionUsageLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SoLanDaSuDung",
                table: "ChuongTrinhKhuyenMai",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TongGioiHan",
                table: "ChuongTrinhKhuyenMai",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SoLanDaSuDung",
                table: "ChuongTrinhKhuyenMai");

            migrationBuilder.DropColumn(
                name: "TongGioiHan",
                table: "ChuongTrinhKhuyenMai");
        }
    }
}
