using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QLBA.web.Data.Migrations
{
    /// <inheritdoc />
    public partial class TuanAnhStockCount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PhieuKiemKe",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SoPhieu = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    NgayKiemKe = table.Column<DateOnly>(type: "date", nullable: false),
                    KhoId = table.Column<int>(type: "int", nullable: false),
                    NguoiKiem = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    GhiChu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConfirmedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhieuKiemKe", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PhieuKiemKe_Kho_KhoId",
                        column: x => x.KhoId,
                        principalTable: "Kho",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ChiTietKiemKe",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PhieuKiemKeId = table.Column<int>(type: "int", nullable: false),
                    NguyenLieuId = table.Column<int>(type: "int", nullable: false),
                    SoLuongSoSach = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    SoLuongThucTe = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    GiaBinhQuanSnapshot = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTietKiemKe", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChiTietKiemKe_NguyenLieu_NguyenLieuId",
                        column: x => x.NguyenLieuId,
                        principalTable: "NguyenLieu",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChiTietKiemKe_PhieuKiemKe_PhieuKiemKeId",
                        column: x => x.PhieuKiemKeId,
                        principalTable: "PhieuKiemKe",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietKiemKe_NguyenLieuId",
                table: "ChiTietKiemKe",
                column: "NguyenLieuId");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietKiemKe_PhieuKiemKeId_NguyenLieuId",
                table: "ChiTietKiemKe",
                columns: new[] { "PhieuKiemKeId", "NguyenLieuId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhieuKiemKe_KhoId",
                table: "PhieuKiemKe",
                column: "KhoId");

            migrationBuilder.CreateIndex(
                name: "IX_PhieuKiemKe_NgayKiemKe_TrangThai",
                table: "PhieuKiemKe",
                columns: new[] { "NgayKiemKe", "TrangThai" });

            migrationBuilder.CreateIndex(
                name: "IX_PhieuKiemKe_SoPhieu",
                table: "PhieuKiemKe",
                column: "SoPhieu",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChiTietKiemKe");

            migrationBuilder.DropTable(
                name: "PhieuKiemKe");
        }
    }
}
