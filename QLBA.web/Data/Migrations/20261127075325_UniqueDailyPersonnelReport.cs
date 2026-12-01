using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QLBA.web.Data.Migrations
{
    /// <inheritdoc />
    public partial class UniqueDailyPersonnelReport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BaoCaoQuanSo_DonViId_Ngay_LoaiBaoCao",
                table: "BaoCaoQuanSo");

            migrationBuilder.CreateIndex(
                name: "IX_BaoCaoQuanSo_DonViId_Ngay_LoaiBaoCao",
                table: "BaoCaoQuanSo",
                columns: new[] { "DonViId", "Ngay", "LoaiBaoCao" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BaoCaoQuanSo_DonViId_Ngay_LoaiBaoCao",
                table: "BaoCaoQuanSo");

            migrationBuilder.CreateIndex(
                name: "IX_BaoCaoQuanSo_DonViId_Ngay_LoaiBaoCao",
                table: "BaoCaoQuanSo",
                columns: new[] { "DonViId", "Ngay", "LoaiBaoCao" });
        }
    }
}
