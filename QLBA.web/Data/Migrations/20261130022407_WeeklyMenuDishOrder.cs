using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QLBA.web.Data.Migrations
{
    /// <inheritdoc />
    public partial class WeeklyMenuDishOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ThuTu",
                table: "MonAnTrongBuoi",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_MonAnTrongBuoi_ThucDonBuoiId_ThuTu",
                table: "MonAnTrongBuoi",
                columns: new[] { "ThucDonBuoiId", "ThuTu" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MonAnTrongBuoi_ThucDonBuoiId_ThuTu",
                table: "MonAnTrongBuoi");

            migrationBuilder.DropColumn(
                name: "ThuTu",
                table: "MonAnTrongBuoi");
        }
    }
}
