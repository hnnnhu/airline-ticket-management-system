using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirlineTicketManagementSystem.Migrations
{
    /// <inheritdoc />
    public partial class RepairHangDichVuRelation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_KhoVe_HangDichVu_MaHangDichVu",
                table: "KhoVe");

            migrationBuilder.DropForeignKey(
                name: "FK_VeKhachHang_KhachHang_MaKhachHang",
                table: "VeKhachHang");

            migrationBuilder.AlterColumn<int>(
                name: "MaKhachHang",
                table: "VeKhachHang",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "HangDichVuMaHangDichVu",
                table: "Ve",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "MaKH",
                table: "HoaDon",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateIndex(
                name: "IX_Ve_HangDichVuMaHangDichVu",
                table: "Ve",
                column: "HangDichVuMaHangDichVu");

            migrationBuilder.AddForeignKey(
                name: "FK_KhoVe_HangDichVu_MaHangDichVu",
                table: "KhoVe",
                column: "MaHangDichVu",
                principalTable: "HangDichVu",
                principalColumn: "MaHangDichVu",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Ve_HangDichVu_HangDichVuMaHangDichVu",
                table: "Ve",
                column: "HangDichVuMaHangDichVu",
                principalTable: "HangDichVu",
                principalColumn: "MaHangDichVu");

            migrationBuilder.AddForeignKey(
                name: "FK_VeKhachHang_KhachHang_MaKhachHang",
                table: "VeKhachHang",
                column: "MaKhachHang",
                principalTable: "KhachHang",
                principalColumn: "MaKH");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_KhoVe_HangDichVu_MaHangDichVu",
                table: "KhoVe");

            migrationBuilder.DropForeignKey(
                name: "FK_Ve_HangDichVu_HangDichVuMaHangDichVu",
                table: "Ve");

            migrationBuilder.DropForeignKey(
                name: "FK_VeKhachHang_KhachHang_MaKhachHang",
                table: "VeKhachHang");

            migrationBuilder.DropIndex(
                name: "IX_Ve_HangDichVuMaHangDichVu",
                table: "Ve");

            migrationBuilder.DropColumn(
                name: "HangDichVuMaHangDichVu",
                table: "Ve");

            migrationBuilder.AlterColumn<int>(
                name: "MaKhachHang",
                table: "VeKhachHang",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "MaKH",
                table: "HoaDon",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_KhoVe_HangDichVu_MaHangDichVu",
                table: "KhoVe",
                column: "MaHangDichVu",
                principalTable: "HangDichVu",
                principalColumn: "MaHangDichVu",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_VeKhachHang_KhachHang_MaKhachHang",
                table: "VeKhachHang",
                column: "MaKhachHang",
                principalTable: "KhachHang",
                principalColumn: "MaKH",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
