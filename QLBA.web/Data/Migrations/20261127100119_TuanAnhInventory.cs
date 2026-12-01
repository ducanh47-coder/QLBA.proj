using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QLBA.web.Data.Migrations
{
    /// <inheritdoc />
    public partial class TuanAnhInventory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CauHinhChiPhiBep",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TyLeChatDot = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    TyLeGiaVi = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    TyLeVeSinh = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UpdatedByName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CauHinhChiPhiBep", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DonViTinh",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaDonViTinh = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TenDonViTinh = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ChoPhepSoLe = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DonViTinh", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Kho",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaKho = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenKho = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DiaDiem = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kho", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NhaCungCap",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaNhaCungCap = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenNhaCungCap = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    NguoiLienHe = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DienThoai = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    DiaChi = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhaCungCap", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VanBanGia",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SoVanBan = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    CoQuanBanHanh = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    NgayBanHanh = table.Column<DateOnly>(type: "date", nullable: false),
                    NgayHieuLuc = table.Column<DateOnly>(type: "date", nullable: false),
                    TieuDe = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VanBanGia", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NguyenLieu",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaNguyenLieu = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenNguyenLieu = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NhomNguyenLieu = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    DonViTinhId = table.Column<int>(type: "int", nullable: false),
                    SoLuongTon = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    MucTonToiThieu = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    GiaBinhQuan = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NguyenLieu", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NguyenLieu_DonViTinh_DonViTinhId",
                        column: x => x.DonViTinhId,
                        principalTable: "DonViTinh",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PhieuXuatKho",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SoPhieu = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    NgayXuat = table.Column<DateOnly>(type: "date", nullable: false),
                    KhoId = table.Column<int>(type: "int", nullable: false),
                    NguoiNhan = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MucDich = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LockedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhieuXuatKho", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PhieuXuatKho_Kho_KhoId",
                        column: x => x.KhoId,
                        principalTable: "Kho",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PhieuNhapKho",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SoPhieu = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    NgayNhap = table.Column<DateOnly>(type: "date", nullable: false),
                    NhaCungCapId = table.Column<int>(type: "int", nullable: false),
                    KhoId = table.Column<int>(type: "int", nullable: false),
                    NguoiGiao = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NguoiNhan = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LockedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhieuNhapKho", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PhieuNhapKho_Kho_KhoId",
                        column: x => x.KhoId,
                        principalTable: "Kho",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PhieuNhapKho_NhaCungCap_NhaCungCapId",
                        column: x => x.NhaCungCapId,
                        principalTable: "NhaCungCap",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GiaHoiDong",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VanBanGiaId = table.Column<int>(type: "int", nullable: false),
                    NguyenLieuId = table.Column<int>(type: "int", nullable: false),
                    DonGia = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GiaHoiDong", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GiaHoiDong_NguyenLieu_NguyenLieuId",
                        column: x => x.NguyenLieuId,
                        principalTable: "NguyenLieu",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GiaHoiDong_VanBanGia_VanBanGiaId",
                        column: x => x.VanBanGiaId,
                        principalTable: "VanBanGia",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChiTietXuatKho",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PhieuXuatKhoId = table.Column<int>(type: "int", nullable: false),
                    NguyenLieuId = table.Column<int>(type: "int", nullable: false),
                    SoLuong = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    DonGiaVon = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTietXuatKho", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChiTietXuatKho_NguyenLieu_NguyenLieuId",
                        column: x => x.NguyenLieuId,
                        principalTable: "NguyenLieu",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChiTietXuatKho_PhieuXuatKho_PhieuXuatKhoId",
                        column: x => x.PhieuXuatKhoId,
                        principalTable: "PhieuXuatKho",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChiTietNhapKho",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PhieuNhapKhoId = table.Column<int>(type: "int", nullable: false),
                    NguyenLieuId = table.Column<int>(type: "int", nullable: false),
                    SoLuong = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    DonGia = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    HanSuDung = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTietNhapKho", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChiTietNhapKho_NguyenLieu_NguyenLieuId",
                        column: x => x.NguyenLieuId,
                        principalTable: "NguyenLieu",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChiTietNhapKho_PhieuNhapKho_PhieuNhapKhoId",
                        column: x => x.PhieuNhapKhoId,
                        principalTable: "PhieuNhapKho",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietNhapKho_NguyenLieuId",
                table: "ChiTietNhapKho",
                column: "NguyenLieuId");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietNhapKho_PhieuNhapKhoId",
                table: "ChiTietNhapKho",
                column: "PhieuNhapKhoId");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietXuatKho_NguyenLieuId",
                table: "ChiTietXuatKho",
                column: "NguyenLieuId");

            migrationBuilder.CreateIndex(
                name: "IX_ChiTietXuatKho_PhieuXuatKhoId",
                table: "ChiTietXuatKho",
                column: "PhieuXuatKhoId");

            migrationBuilder.CreateIndex(
                name: "IX_DonViTinh_MaDonViTinh",
                table: "DonViTinh",
                column: "MaDonViTinh",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GiaHoiDong_NguyenLieuId",
                table: "GiaHoiDong",
                column: "NguyenLieuId");

            migrationBuilder.CreateIndex(
                name: "IX_GiaHoiDong_VanBanGiaId_NguyenLieuId",
                table: "GiaHoiDong",
                columns: new[] { "VanBanGiaId", "NguyenLieuId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kho_MaKho",
                table: "Kho",
                column: "MaKho",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NguyenLieu_DonViTinhId",
                table: "NguyenLieu",
                column: "DonViTinhId");

            migrationBuilder.CreateIndex(
                name: "IX_NguyenLieu_MaNguyenLieu",
                table: "NguyenLieu",
                column: "MaNguyenLieu",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NguyenLieu_NhomNguyenLieu_IsActive",
                table: "NguyenLieu",
                columns: new[] { "NhomNguyenLieu", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_NhaCungCap_MaNhaCungCap",
                table: "NhaCungCap",
                column: "MaNhaCungCap",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhieuNhapKho_KhoId",
                table: "PhieuNhapKho",
                column: "KhoId");

            migrationBuilder.CreateIndex(
                name: "IX_PhieuNhapKho_NgayNhap_TrangThai",
                table: "PhieuNhapKho",
                columns: new[] { "NgayNhap", "TrangThai" });

            migrationBuilder.CreateIndex(
                name: "IX_PhieuNhapKho_NhaCungCapId",
                table: "PhieuNhapKho",
                column: "NhaCungCapId");

            migrationBuilder.CreateIndex(
                name: "IX_PhieuNhapKho_SoPhieu",
                table: "PhieuNhapKho",
                column: "SoPhieu",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhieuXuatKho_KhoId",
                table: "PhieuXuatKho",
                column: "KhoId");

            migrationBuilder.CreateIndex(
                name: "IX_PhieuXuatKho_NgayXuat_TrangThai",
                table: "PhieuXuatKho",
                columns: new[] { "NgayXuat", "TrangThai" });

            migrationBuilder.CreateIndex(
                name: "IX_PhieuXuatKho_SoPhieu",
                table: "PhieuXuatKho",
                column: "SoPhieu",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VanBanGia_NgayHieuLuc_IsActive",
                table: "VanBanGia",
                columns: new[] { "NgayHieuLuc", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_VanBanGia_SoVanBan",
                table: "VanBanGia",
                column: "SoVanBan",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CauHinhChiPhiBep");

            migrationBuilder.DropTable(
                name: "ChiTietNhapKho");

            migrationBuilder.DropTable(
                name: "ChiTietXuatKho");

            migrationBuilder.DropTable(
                name: "GiaHoiDong");

            migrationBuilder.DropTable(
                name: "PhieuNhapKho");

            migrationBuilder.DropTable(
                name: "PhieuXuatKho");

            migrationBuilder.DropTable(
                name: "NguyenLieu");

            migrationBuilder.DropTable(
                name: "VanBanGia");

            migrationBuilder.DropTable(
                name: "NhaCungCap");

            migrationBuilder.DropTable(
                name: "Kho");

            migrationBuilder.DropTable(
                name: "DonViTinh");
        }
    }
}
