using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QLBA.web.Data.Migrations
{
    /// <inheritdoc />
    public partial class QuanLyBepOverhaul : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "DaKetSo",
                table: "ThanhToanTienAn",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "NgayKetSo",
                table: "ThanhToanTienAn",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NguoiKetSoId",
                table: "ThanhToanTienAn",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SoTienHoan",
                table: "ThanhToanTienAn",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DinhMucThang",
                table: "NguyenLieu",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NhomMon",
                table: "LoaiMonAn",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Cả ngày");

            migrationBuilder.CreateTable(
                name: "LichSuQuanNhanDonVi",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuanNhanId = table.Column<int>(type: "int", nullable: false),
                    DonViId = table.Column<int>(type: "int", nullable: false),
                    TuThoiDiem = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DenThoiDiem = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LyDo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichSuQuanNhanDonVi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LichSuQuanNhanDonVi_DonVi_DonViId",
                        column: x => x.DonViId,
                        principalTable: "DonVi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LichSuQuanNhanDonVi_QuanNhan_QuanNhanId",
                        column: x => x.QuanNhanId,
                        principalTable: "QuanNhan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QuyenVaiTro",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PermissionCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuyenVaiTro", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LichSuQuanNhanDonVi_DonViId_TuThoiDiem_DenThoiDiem",
                table: "LichSuQuanNhanDonVi",
                columns: new[] { "DonViId", "TuThoiDiem", "DenThoiDiem" });

            migrationBuilder.CreateIndex(
                name: "IX_LichSuQuanNhanDonVi_QuanNhanId_TuThoiDiem",
                table: "LichSuQuanNhanDonVi",
                columns: new[] { "QuanNhanId", "TuThoiDiem" });

            migrationBuilder.CreateIndex(
                name: "IX_QuyenVaiTro_RoleName_PermissionCode",
                table: "QuyenVaiTro",
                columns: new[] { "RoleName", "PermissionCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LichSuQuanNhanDonVi");

            migrationBuilder.DropTable(
                name: "QuyenVaiTro");

            migrationBuilder.DropColumn(
                name: "DaKetSo",
                table: "ThanhToanTienAn");

            migrationBuilder.DropColumn(
                name: "NgayKetSo",
                table: "ThanhToanTienAn");

            migrationBuilder.DropColumn(
                name: "NguoiKetSoId",
                table: "ThanhToanTienAn");

            migrationBuilder.DropColumn(
                name: "SoTienHoan",
                table: "ThanhToanTienAn");

            migrationBuilder.DropColumn(
                name: "DinhMucThang",
                table: "NguyenLieu");

            migrationBuilder.DropColumn(
                name: "NhomMon",
                table: "LoaiMonAn");
        }
    }
}
