using Microsoft.EntityFrameworkCore;
using QLBA.web.Models;

namespace QLBA.web.Data;

public static class WeeklyMenuModelConfiguration
{
    public static void ConfigureWeeklyMenu(this ModelBuilder builder)
    {
        builder.Entity<LoaiMonAn>(entity =>
        {
            entity.ToTable("LoaiMonAn");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.MaLoaiMon).HasMaxLength(30).IsRequired();
            entity.Property(x => x.TenLoaiMon).HasMaxLength(100).IsRequired();
            entity.Property(x => x.NhomMon)
                .HasMaxLength(30)
                .HasDefaultValue("Cả ngày")
                .IsRequired();
            entity.HasIndex(x => x.MaLoaiMon).IsUnique();
        });

        builder.Entity<MonAn>(entity =>
        {
            entity.ToTable("MonAn");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.MaMon).HasMaxLength(30).IsRequired();
            entity.Property(x => x.TenMonAn).HasMaxLength(150).IsRequired();
            entity.Property(x => x.GhiChu).HasMaxLength(300);
            entity.HasIndex(x => x.MaMon).IsUnique();
            entity.HasIndex(x => new { x.LoaiMonAnId, x.IsActive });

            entity.HasOne(x => x.LoaiMonAn)
                .WithMany(x => x.MonAns)
                .HasForeignKey(x => x.LoaiMonAnId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<NguyenLieuMonAn>(entity =>
        {
            entity.ToTable("NguyenLieuMonAn");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DinhLuongMotSuat).HasPrecision(18, 3);
            entity.HasIndex(x => new { x.MonAnId, x.NguyenLieuId }).IsUnique();

            entity.HasOne(x => x.MonAn)
                .WithMany(x => x.NguyenLieuMonAns)
                .HasForeignKey(x => x.MonAnId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.NguyenLieu)
                .WithMany(x => x.NguyenLieuMonAns)
                .HasForeignKey(x => x.NguyenLieuId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ThucDonTuan>(entity =>
        {
            entity.ToTable("ThucDonTuan");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TenTuan).HasMaxLength(150);
            entity.Property(x => x.NguoiLapId).HasMaxLength(450).IsRequired();
            entity.HasIndex(x => x.TuNgay).IsUnique();
        });

        builder.Entity<ThucDonNgay>(entity =>
        {
            entity.ToTable("ThucDonNgay");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TenNgayLe).HasMaxLength(150);
            entity.Property(x => x.MucTienNgay).HasPrecision(18, 2);
            entity.HasIndex(x => new { x.ThucDonTuanId, x.Ngay }).IsUnique();

            entity.HasOne(x => x.ThucDonTuan)
                .WithMany(x => x.Ngays)
                .HasForeignKey(x => x.ThucDonTuanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ThucDonBuoi>(entity =>
        {
            entity.ToTable("ThucDonBuoi");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SoSuatDuKien).HasPrecision(18, 3);
            entity.HasIndex(x => new { x.ThucDonNgayId, x.Buoi }).IsUnique();

            entity.HasOne(x => x.ThucDonNgay)
                .WithMany(x => x.Buois)
                .HasForeignKey(x => x.ThucDonNgayId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MonAnTrongBuoi>(entity =>
        {
            entity.ToTable("MonAnTrongBuoi");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.ThucDonBuoiId, x.ThuTu });
            entity.HasIndex(x => new { x.ThucDonBuoiId, x.MonAnId }).IsUnique();

            entity.HasOne(x => x.ThucDonBuoi)
                .WithMany(x => x.MonAns)
                .HasForeignKey(x => x.ThucDonBuoiId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.MonAn)
                .WithMany(x => x.MonAnTrongBuois)
                .HasForeignKey(x => x.MonAnId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<DuChiMuaHang>(entity =>
        {
            entity.ToTable("DuChiMuaHang");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.NguoiLapId).HasMaxLength(450).IsRequired();
            entity.HasIndex(x => x.ThucDonTuanId).IsUnique();

            entity.HasOne(x => x.ThucDonTuan)
                .WithMany(x => x.DuChiMuaHangs)
                .HasForeignKey(x => x.ThucDonTuanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ChiTietDuChi>(entity =>
        {
            entity.ToTable("ChiTietDuChi");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SoLuongCanMua).HasPrecision(18, 3);
            entity.Property(x => x.DonGiaDuKien).HasPrecision(18, 2);
            entity.Ignore(x => x.ThanhTien);
            entity.HasIndex(x => new { x.DuChiMuaHangId, x.NguyenLieuId }).IsUnique();

            entity.HasOne(x => x.DuChiMuaHang)
                .WithMany(x => x.ChiTiets)
                .HasForeignKey(x => x.DuChiMuaHangId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.NguyenLieu)
                .WithMany(x => x.ChiTietDuChis)
                .HasForeignKey(x => x.NguyenLieuId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
