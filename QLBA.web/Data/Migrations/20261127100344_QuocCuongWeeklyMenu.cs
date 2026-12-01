using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QLBA.web.Data.Migrations
{
    /// <inheritdoc />
    public partial class QuocCuongWeeklyMenu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LoaiMonAn",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaLoaiMon = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenLoaiMon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ThuTu = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoaiMonAn", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ThucDonTuan",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TuNgay = table.Column<DateOnly>(type: "date", nullable: false),
                    DenNgay = table.Column<DateOnly>(type: "date", nullable: false),
                    TenTuan = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    NguoiLapId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LockedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThucDonTuan", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MonAn",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaMon = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenMonAn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    LoaiMonAnId = table.Column<int>(type: "int", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MonAn", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MonAn_LoaiMonAn_LoaiMonAnId",
                        column: x => x.LoaiMonAnId,
                        principalTable: "LoaiMonAn",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DuChiMuaHang",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ThucDonTuanId = table.Column<int>(type: "int", nullable: false),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    NguoiLapId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LockedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DuChiMuaHang", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DuChiMuaHang_ThucDonTuan_ThucDonTuanId",
                        column: x => x.ThucDonTuanId,
                        principalTable: "ThucDonTuan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ThucDonNgay",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ThucDonTuanId = table.Column<int>(type: "int", nullable: false),
                    Ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    LaNgayLe = table.Column<bool>(type: "bit", nullable: false),
                    TenNgayLe = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    MucTienNgay = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThucDonNgay", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ThucDonNgay_ThucDonTuan_ThucDonTuanId",
                        column: x => x.ThucDonTuanId,
                        principalTable: "ThucDonTuan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NguyenLieuMonAn",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MonAnId = table.Column<int>(type: "int", nullable: false),
                    NguyenLieuId = table.Column<int>(type: "int", nullable: false),
                    DinhLuongMotSuat = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NguyenLieuMonAn", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NguyenLieuMonAn_MonAn_MonAnId",
                        column: x => x.MonAnId,
                        principalTable: "MonAn",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_NguyenLieuMonAn_NguyenLieu_NguyenLieuId",
                        column: x => x.NguyenLieuId,
                        principalTable: "NguyenLieu",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ChiTietDuChi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DuChiMuaHangId = table.Column<int>(type: "int", nullable: false),
                    NguyenLieuId = table.Column<int>(type: "int", nullable: false),
                    SoLuongCanMua = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    DonGiaDuKien = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ThieuGia = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTietDuChi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChiTietDuChi_DuChiMuaHang_DuChiMuaHangId",
                        column: x => x.DuChiMuaHangId,
                        principalTable: "DuChiMuaHang",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ChiTietDuChi_NguyenLieu_NguyenLieuId",
                        column: x => x.NguyenLieuId,
                        principalTable: "NguyenLieu",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ThucDonBuoi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ThucDonNgayId = table.Column<int>(type: "int", nullable: false),
                    Buoi = table.Column<int>(type: "int", nullable: false),
                    SoSuatDuKien = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThucDonBuoi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ThucDonBuoi_ThucDonNgay_ThucDonNgayId",
                        column: x => x.ThucDonNgayId,
                        principalTable: "ThucDonNgay",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MonAnTrongBuoi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ThucDonBuoiId = table.Column<int>(type: "int", nullable: false),
                    MonAnId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MonAnTrongBuoi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MonAnTrongBuoi_MonAn_MonAnId",
                        column: x => x.MonAnId,
                        principalTable: "MonAn",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MonAnTrongBuoi_ThucDonBuoi_ThucDonBuoiId",
                        column: x => x.ThucDonBuoiId,
                        principalTable: "ThucDonBuoi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietDuChi_DuChiMuaHangId_NguyenLieuId",
                table: "ChiTietDuChi",
                columns: new[] { "DuChiMuaHangId", "NguyenLieuId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietDuChi_NguyenLieuId",
                table: "ChiTietDuChi",
                column: "NguyenLieuId");

            migrationBuilder.CreateIndex(
                name: "IX_DuChiMuaHang_ThucDonTuanId",
                table: "DuChiMuaHang",
                column: "ThucDonTuanId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoaiMonAn_MaLoaiMon",
                table: "LoaiMonAn",
                column: "MaLoaiMon",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MonAn_LoaiMonAnId_IsActive",
                table: "MonAn",
                columns: new[] { "LoaiMonAnId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_MonAn_MaMon",
                table: "MonAn",
                column: "MaMon",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MonAnTrongBuoi_MonAnId",
                table: "MonAnTrongBuoi",
                column: "MonAnId");

            migrationBuilder.CreateIndex(
                name: "IX_MonAnTrongBuoi_ThucDonBuoiId_MonAnId",
                table: "MonAnTrongBuoi",
                columns: new[] { "ThucDonBuoiId", "MonAnId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NguyenLieuMonAn_MonAnId_NguyenLieuId",
                table: "NguyenLieuMonAn",
                columns: new[] { "MonAnId", "NguyenLieuId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NguyenLieuMonAn_NguyenLieuId",
                table: "NguyenLieuMonAn",
                column: "NguyenLieuId");

            migrationBuilder.CreateIndex(
                name: "IX_ThucDonBuoi_ThucDonNgayId_Buoi",
                table: "ThucDonBuoi",
                columns: new[] { "ThucDonNgayId", "Buoi" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThucDonNgay_ThucDonTuanId_Ngay",
                table: "ThucDonNgay",
                columns: new[] { "ThucDonTuanId", "Ngay" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThucDonTuan_TuNgay",
                table: "ThucDonTuan",
                column: "TuNgay",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChiTietDuChi");

            migrationBuilder.DropTable(
                name: "MonAnTrongBuoi");

            migrationBuilder.DropTable(
                name: "NguyenLieuMonAn");

            migrationBuilder.DropTable(
                name: "DuChiMuaHang");

            migrationBuilder.DropTable(
                name: "ThucDonBuoi");

            migrationBuilder.DropTable(
                name: "MonAn");

            migrationBuilder.DropTable(
                name: "ThucDonNgay");

            migrationBuilder.DropTable(
                name: "LoaiMonAn");

            migrationBuilder.DropTable(
                name: "ThucDonTuan");
        }
    }
}
