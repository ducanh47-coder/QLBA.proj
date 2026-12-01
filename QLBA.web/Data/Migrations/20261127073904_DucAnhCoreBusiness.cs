using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QLBA.web.Data.Migrations
{
    /// <inheritdoc />
    public partial class DucAnhCoreBusiness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BaoCaoQuanSo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DonViId = table.Column<int>(type: "int", nullable: false),
                    Ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    LoaiBaoCao = table.Column<int>(type: "int", nullable: false),
                    TongQuanSo = table.Column<int>(type: "int", nullable: false),
                    SoHaSiQuan = table.Column<int>(type: "int", nullable: false),
                    SoHocVienSiQuan = table.Column<int>(type: "int", nullable: false),
                    SoSiQuan = table.Column<int>(type: "int", nullable: false),
                    SoQuanNhanChuyenNghiep = table.Column<int>(type: "int", nullable: false),
                    SoKhac = table.Column<int>(type: "int", nullable: false),
                    SoSuatSang = table.Column<int>(type: "int", nullable: false),
                    SoSuatTrua = table.Column<int>(type: "int", nullable: false),
                    SoSuatChieu = table.Column<int>(type: "int", nullable: false),
                    NguoiBaoCao = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CapBac = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ChucVu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TenDonViSnapshot = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NguoiTaoId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BaoCaoQuanSo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BaoCaoQuanSo_DonVi_DonViId",
                        column: x => x.DonViId,
                        principalTable: "DonVi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KyChamCom",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nam = table.Column<int>(type: "int", nullable: false),
                    Thang = table.Column<int>(type: "int", nullable: false),
                    TuNgay = table.Column<DateOnly>(type: "date", nullable: false),
                    DenNgay = table.Column<DateOnly>(type: "date", nullable: false),
                    MucDongCoBanNgay = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LockedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LockedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KyChamCom", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NgayLe",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    TenNgayLe = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    MucTienNgay = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NgayLe", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TieuChuanAn",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaTieuChuan = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenTieuChuan = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    MucTienNgay = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MucDongCoBanNgay = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CaloToiThieu = table.Column<int>(type: "int", nullable: false),
                    CaloToiDa = table.Column<int>(type: "int", nullable: true),
                    HieuLucTu = table.Column<DateOnly>(type: "date", nullable: false),
                    HieuLucDen = table.Column<DateOnly>(type: "date", nullable: true),
                    CanCuPhapLy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TieuChuanAn", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "QuanNhan",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaQuanNhan = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CapBac = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ChucVu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DonViId = table.Column<int>(type: "int", nullable: false),
                    LoaiDoiTuong = table.Column<int>(type: "int", nullable: false),
                    TieuChuanAnId = table.Column<int>(type: "int", nullable: false),
                    DangDongTien = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    NgayVaoDonVi = table.Column<DateOnly>(type: "date", nullable: true),
                    NgayRaDonVi = table.Column<DateOnly>(type: "date", nullable: true),
                    GhiChu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuanNhan", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuanNhan_DonVi_DonViId",
                        column: x => x.DonViId,
                        principalTable: "DonVi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QuanNhan_TieuChuanAn_TieuChuanAnId",
                        column: x => x.TieuChuanAnId,
                        principalTable: "TieuChuanAn",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ChamCom",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KyChamComId = table.Column<int>(type: "int", nullable: false),
                    QuanNhanId = table.Column<int>(type: "int", nullable: false),
                    Ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    Buoi = table.Column<int>(type: "int", nullable: false),
                    CoAn = table.Column<bool>(type: "bit", nullable: false),
                    TienAnApDung = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LyDo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    NguoiCapNhat = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CapNhatLuc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChamCom", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChamCom_KyChamCom_KyChamComId",
                        column: x => x.KyChamComId,
                        principalTable: "KyChamCom",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ChamCom_QuanNhan_QuanNhanId",
                        column: x => x.QuanNhanId,
                        principalTable: "QuanNhan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ThanhToanTienAn",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuanNhanId = table.Column<int>(type: "int", nullable: false),
                    Nam = table.Column<int>(type: "int", nullable: false),
                    Thang = table.Column<int>(type: "int", nullable: false),
                    SoNgayTinhPhi = table.Column<int>(type: "int", nullable: false),
                    MucDongNgay = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SoTienPhaiDong = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SoTienDaDong = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NgayDong = table.Column<DateOnly>(type: "date", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThanhToanTienAn", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ThanhToanTienAn_QuanNhan_QuanNhanId",
                        column: x => x.QuanNhanId,
                        principalTable: "QuanNhan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BaoCaoQuanSo_DonViId_Ngay_LoaiBaoCao",
                table: "BaoCaoQuanSo",
                columns: new[] { "DonViId", "Ngay", "LoaiBaoCao" });

            migrationBuilder.CreateIndex(
                name: "IX_ChamCom_KyChamComId_QuanNhanId_Ngay_Buoi",
                table: "ChamCom",
                columns: new[] { "KyChamComId", "QuanNhanId", "Ngay", "Buoi" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChamCom_Ngay_Buoi",
                table: "ChamCom",
                columns: new[] { "Ngay", "Buoi" });

            migrationBuilder.CreateIndex(
                name: "IX_ChamCom_QuanNhanId",
                table: "ChamCom",
                column: "QuanNhanId");

            migrationBuilder.CreateIndex(
                name: "IX_KyChamCom_Nam_Thang",
                table: "KyChamCom",
                columns: new[] { "Nam", "Thang" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NgayLe_Ngay",
                table: "NgayLe",
                column: "Ngay",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuanNhan_DonViId_IsActive",
                table: "QuanNhan",
                columns: new[] { "DonViId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_QuanNhan_MaQuanNhan",
                table: "QuanNhan",
                column: "MaQuanNhan",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuanNhan_TieuChuanAnId",
                table: "QuanNhan",
                column: "TieuChuanAnId");

            migrationBuilder.CreateIndex(
                name: "IX_ThanhToanTienAn_QuanNhanId_Nam_Thang",
                table: "ThanhToanTienAn",
                columns: new[] { "QuanNhanId", "Nam", "Thang" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TieuChuanAn_MaTieuChuan",
                table: "TieuChuanAn",
                column: "MaTieuChuan",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BaoCaoQuanSo");

            migrationBuilder.DropTable(
                name: "ChamCom");

            migrationBuilder.DropTable(
                name: "NgayLe");

            migrationBuilder.DropTable(
                name: "ThanhToanTienAn");

            migrationBuilder.DropTable(
                name: "KyChamCom");

            migrationBuilder.DropTable(
                name: "QuanNhan");

            migrationBuilder.DropTable(
                name: "TieuChuanAn");
        }
    }
}
