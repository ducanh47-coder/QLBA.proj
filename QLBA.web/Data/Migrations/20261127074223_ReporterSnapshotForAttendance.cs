using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QLBA.web.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReporterSnapshotForAttendance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NguoiBaoCaoCapBac",
                table: "ChamCom",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NguoiBaoCaoChucVu",
                table: "ChamCom",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NguoiBaoCaoDonVi",
                table: "ChamCom",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NguoiBaoCaoHoTen",
                table: "ChamCom",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NguoiBaoCaoCapBac",
                table: "ChamCom");

            migrationBuilder.DropColumn(
                name: "NguoiBaoCaoChucVu",
                table: "ChamCom");

            migrationBuilder.DropColumn(
                name: "NguoiBaoCaoDonVi",
                table: "ChamCom");

            migrationBuilder.DropColumn(
                name: "NguoiBaoCaoHoTen",
                table: "ChamCom");
        }
    }
}
