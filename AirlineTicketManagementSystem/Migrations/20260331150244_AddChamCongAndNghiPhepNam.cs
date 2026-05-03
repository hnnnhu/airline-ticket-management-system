using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirlineTicketManagementSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddChamCongAndNghiPhepNam : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "GiaTriMoi",
                table: "NhatKyHeThongs",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "GiaTriCu",
                table: "NhatKyHeThongs",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "MaNguoiQuanLy",
                table: "NhanVien",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GhiChu",
                table: "Luong",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "SoLanDiTreVeSom",
                table: "Luong",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "SoNgayCongChuan",
                table: "Luong",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SoNgayDiLam",
                table: "Luong",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SoNgayNghiCoLuong",
                table: "Luong",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SoNgayNghiKhongLuong",
                table: "Luong",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SoNgayVangMat",
                table: "Luong",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TienOT",
                table: "Luong",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TienPhepChuaNghi",
                table: "Luong",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TongGioOT",
                table: "Luong",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AlterColumn<DateTime>(
                name: "NgayKetThuc",
                table: "DonNghiPhep",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<DateTime>(
                name: "NgayBatDau",
                table: "DonNghiPhep",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AddColumn<string>(
                name: "PhanHoiCuaQuanLy",
                table: "DonNghiPhep",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "SoNgayNghi",
                table: "DonNghiPhep",
                type: "decimal(5,1)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "ChamCong",
                columns: table => new
                {
                    MaChamCong = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaNV = table.Column<int>(type: "int", nullable: false),
                    MaDonNghiPhep = table.Column<int>(type: "int", nullable: true),
                    NgayLamViec = table.Column<DateTime>(type: "date", nullable: false),
                    GioVao = table.Column<TimeSpan>(type: "time", nullable: true),
                    GioRa = table.Column<TimeSpan>(type: "time", nullable: true),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    DiaChiIP = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ThietBi = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    SoGioOT = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    HeSoOT = table.Column<decimal>(type: "decimal(4,2)", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChamCong", x => x.MaChamCong);
                    table.ForeignKey(
                        name: "FK_ChamCong_DonNghiPhep_MaDonNghiPhep",
                        column: x => x.MaDonNghiPhep,
                        principalTable: "DonNghiPhep",
                        principalColumn: "MaDonNghiPhep");
                    table.ForeignKey(
                        name: "FK_ChamCong_NhanVien_MaNV",
                        column: x => x.MaNV,
                        principalTable: "NhanVien",
                        principalColumn: "MaNV",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NghiPhepNam",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaNV = table.Column<int>(type: "int", nullable: false),
                    Nam = table.Column<int>(type: "int", nullable: false),
                    SoNgayPhepToiDa = table.Column<int>(type: "int", nullable: false),
                    SoNgayDaSuDung = table.Column<decimal>(type: "decimal(5,1)", nullable: false),
                    SoNgayPhepDaThanhToan = table.Column<decimal>(type: "decimal(5,1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NghiPhepNam", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NghiPhepNam_NhanVien_MaNV",
                        column: x => x.MaNV,
                        principalTable: "NhanVien",
                        principalColumn: "MaNV",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NhanVien_MaNguoiQuanLy",
                table: "NhanVien",
                column: "MaNguoiQuanLy");

            migrationBuilder.CreateIndex(
                name: "IX_ChamCong_MaDonNghiPhep",
                table: "ChamCong",
                column: "MaDonNghiPhep");

            migrationBuilder.CreateIndex(
                name: "IX_ChamCong_MaNV",
                table: "ChamCong",
                column: "MaNV");

            migrationBuilder.CreateIndex(
                name: "IX_NghiPhepNam_MaNV",
                table: "NghiPhepNam",
                column: "MaNV");

            migrationBuilder.AddForeignKey(
                name: "FK_NhanVien_NhanVien_MaNguoiQuanLy",
                table: "NhanVien",
                column: "MaNguoiQuanLy",
                principalTable: "NhanVien",
                principalColumn: "MaNV");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_NhanVien_NhanVien_MaNguoiQuanLy",
                table: "NhanVien");

            migrationBuilder.DropTable(
                name: "ChamCong");

            migrationBuilder.DropTable(
                name: "NghiPhepNam");

            migrationBuilder.DropIndex(
                name: "IX_NhanVien_MaNguoiQuanLy",
                table: "NhanVien");

            migrationBuilder.DropColumn(
                name: "MaNguoiQuanLy",
                table: "NhanVien");

            migrationBuilder.DropColumn(
                name: "GhiChu",
                table: "Luong");

            migrationBuilder.DropColumn(
                name: "SoLanDiTreVeSom",
                table: "Luong");

            migrationBuilder.DropColumn(
                name: "SoNgayCongChuan",
                table: "Luong");

            migrationBuilder.DropColumn(
                name: "SoNgayDiLam",
                table: "Luong");

            migrationBuilder.DropColumn(
                name: "SoNgayNghiCoLuong",
                table: "Luong");

            migrationBuilder.DropColumn(
                name: "SoNgayNghiKhongLuong",
                table: "Luong");

            migrationBuilder.DropColumn(
                name: "SoNgayVangMat",
                table: "Luong");

            migrationBuilder.DropColumn(
                name: "TienOT",
                table: "Luong");

            migrationBuilder.DropColumn(
                name: "TienPhepChuaNghi",
                table: "Luong");

            migrationBuilder.DropColumn(
                name: "TongGioOT",
                table: "Luong");

            migrationBuilder.DropColumn(
                name: "PhanHoiCuaQuanLy",
                table: "DonNghiPhep");

            migrationBuilder.DropColumn(
                name: "SoNgayNghi",
                table: "DonNghiPhep");

            migrationBuilder.AlterColumn<string>(
                name: "GiaTriMoi",
                table: "NhatKyHeThongs",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "GiaTriCu",
                table: "NhatKyHeThongs",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "NgayKetThuc",
                table: "DonNghiPhep",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "date");

            migrationBuilder.AlterColumn<DateTime>(
                name: "NgayBatDau",
                table: "DonNghiPhep",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "date");
        }
    }
}
