using Microsoft.EntityFrameworkCore;
using QLBA.web.Models;

namespace QLBA.web.Data;

public static class InventoryModelConfiguration
{
    public static void ConfigureInventory(this ModelBuilder builder)
    {
        builder.Entity<DonViTinh>(entity =>
        {
            entity.ToTable("DonViTinh");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.MaDonViTinh).HasMaxLength(20).IsRequired();
            entity.Property(x => x.TenDonViTinh).HasMaxLength(80).IsRequired();
            entity.HasIndex(x => x.MaDonViTinh).IsUnique();
        });

        builder.Entity<NhaCungCap>(entity =>
        {
            entity.ToTable("NhaCungCap");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.MaNhaCungCap).HasMaxLength(30).IsRequired();
            entity.Property(x => x.TenNhaCungCap).HasMaxLength(180).IsRequired();
            entity.Property(x => x.NguoiLienHe).HasMaxLength(100);
            entity.Property(x => x.DienThoai).HasMaxLength(30);
            entity.Property(x => x.DiaChi).HasMaxLength(250);
            entity.HasIndex(x => x.MaNhaCungCap).IsUnique();
        });

        builder.Entity<NguyenLieu>(entity =>
        {
            entity.ToTable("NguyenLieu");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.MaNguyenLieu).HasMaxLength(30).IsRequired();
            entity.Property(x => x.TenNguyenLieu).HasMaxLength(150).IsRequired();
            entity.Property(x => x.NhomNguyenLieu).HasMaxLength(80);
            entity.Property(x => x.SoLuongTon).HasPrecision(18, 3);
            entity.Property(x => x.MucTonToiThieu).HasPrecision(18, 3);
            entity.Property(x => x.DinhMucThang).HasPrecision(18, 3);
            entity.Property(x => x.GiaBinhQuan).HasPrecision(18, 2);
            entity.HasIndex(x => x.MaNguyenLieu).IsUnique();
            entity.HasIndex(x => new { x.NhomNguyenLieu, x.IsActive });

            entity.HasOne(x => x.DonViTinh)
                .WithMany(x => x.NguyenLieus)
                .HasForeignKey(x => x.DonViTinhId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Kho>(entity =>
        {
            entity.ToTable("Kho");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.MaKho).HasMaxLength(30).IsRequired();
            entity.Property(x => x.TenKho).HasMaxLength(150).IsRequired();
            entity.Property(x => x.DiaDiem).HasMaxLength(250);
            entity.HasIndex(x => x.MaKho).IsUnique();
        });

        builder.Entity<VanBanGia>(entity =>
        {
            entity.ToTable("VanBanGia");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SoVanBan).HasMaxLength(60).IsRequired();
            entity.Property(x => x.CoQuanBanHanh).HasMaxLength(180).IsRequired();
            entity.Property(x => x.TieuDe).HasMaxLength(250).IsRequired();
            entity.Property(x => x.GhiChu).HasMaxLength(500);
            entity.HasIndex(x => x.SoVanBan).IsUnique();
            entity.HasIndex(x => new { x.NgayHieuLuc, x.IsActive });
        });

        builder.Entity<GiaHoiDong>(entity =>
        {
            entity.ToTable("GiaHoiDong");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DonGia).HasPrecision(18, 2);
            entity.HasIndex(x => new { x.VanBanGiaId, x.NguyenLieuId }).IsUnique();

            entity.HasOne(x => x.VanBanGia)
                .WithMany(x => x.GiaChiTiets)
                .HasForeignKey(x => x.VanBanGiaId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.NguyenLieu)
                .WithMany(x => x.GiaHoiDongs)
                .HasForeignKey(x => x.NguyenLieuId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CauHinhChiPhiBep>(entity =>
        {
            entity.ToTable("CauHinhChiPhiBep");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TyLeChatDot).HasPrecision(9, 4);
            entity.Property(x => x.TyLeGiaVi).HasPrecision(9, 4);
            entity.Property(x => x.TyLeVeSinh).HasPrecision(9, 4);
            entity.Property(x => x.UpdatedByUserId).HasMaxLength(450);
            entity.Property(x => x.UpdatedByName).HasMaxLength(100);
        });

        builder.Entity<PhieuNhapKho>(entity =>
        {
            entity.ToTable("PhieuNhapKho");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SoPhieu).HasMaxLength(40).IsRequired();
            entity.Property(x => x.NguoiGiao).HasMaxLength(100);
            entity.Property(x => x.NguoiNhan).HasMaxLength(100);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
            entity.HasIndex(x => x.SoPhieu).IsUnique();
            entity.HasIndex(x => new { x.NgayNhap, x.TrangThai });

            entity.HasOne(x => x.NhaCungCap)
                .WithMany(x => x.PhieuNhapKhos)
                .HasForeignKey(x => x.NhaCungCapId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Kho)
                .WithMany(x => x.PhieuNhapKhos)
                .HasForeignKey(x => x.KhoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ChiTietNhapKho>(entity =>
        {
            entity.ToTable("ChiTietNhapKho");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SoLuong).HasPrecision(18, 3);
            entity.Property(x => x.DonGia).HasPrecision(18, 2);
            entity.Ignore(x => x.ThanhTien);

            entity.HasOne(x => x.PhieuNhapKho)
                .WithMany(x => x.ChiTiets)
                .HasForeignKey(x => x.PhieuNhapKhoId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.NguyenLieu)
                .WithMany(x => x.ChiTietNhapKhos)
                .HasForeignKey(x => x.NguyenLieuId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PhieuXuatKho>(entity =>
        {
            entity.ToTable("PhieuXuatKho");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SoPhieu).HasMaxLength(40).IsRequired();
            entity.Property(x => x.NguoiNhan).HasMaxLength(100);
            entity.Property(x => x.MucDich).HasMaxLength(300);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
            entity.HasIndex(x => x.SoPhieu).IsUnique();
            entity.HasIndex(x => new { x.NgayXuat, x.TrangThai });

            entity.HasOne(x => x.Kho)
                .WithMany(x => x.PhieuXuatKhos)
                .HasForeignKey(x => x.KhoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ChiTietXuatKho>(entity =>
        {
            entity.ToTable("ChiTietXuatKho");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SoLuong).HasPrecision(18, 3);
            entity.Property(x => x.DonGiaVon).HasPrecision(18, 2);
            entity.Ignore(x => x.ThanhTien);

            entity.HasOne(x => x.PhieuXuatKho)
                .WithMany(x => x.ChiTiets)
                .HasForeignKey(x => x.PhieuXuatKhoId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.NguyenLieu)
                .WithMany(x => x.ChiTietXuatKhos)
                .HasForeignKey(x => x.NguyenLieuId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PhieuKiemKe>(entity =>
        {
            entity.ToTable("PhieuKiemKe");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SoPhieu).HasMaxLength(40).IsRequired();
            entity.Property(x => x.NguoiKiem).HasMaxLength(100);
            entity.Property(x => x.GhiChu).HasMaxLength(300);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.UpdatedByUserId).HasMaxLength(450);
            entity.Property(x => x.ConfirmedByUserId).HasMaxLength(450);
            entity.HasIndex(x => x.SoPhieu).IsUnique();
            entity.HasIndex(x => new { x.NgayKiemKe, x.TrangThai });

            entity.HasOne(x => x.Kho)
                .WithMany()
                .HasForeignKey(x => x.KhoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ChiTietKiemKe>(entity =>
        {
            entity.ToTable("ChiTietKiemKe");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SoLuongSoSach).HasPrecision(18, 3);
            entity.Property(x => x.SoLuongThucTe).HasPrecision(18, 3);
            entity.Property(x => x.GiaBinhQuanSnapshot).HasPrecision(18, 2);
            entity.Ignore(x => x.ChenhLech);
            entity.Ignore(x => x.GiaTriChenhLech);
            entity.HasIndex(x => new { x.PhieuKiemKeId, x.NguyenLieuId }).IsUnique();

            entity.HasOne(x => x.PhieuKiemKe)
                .WithMany(x => x.ChiTiets)
                .HasForeignKey(x => x.PhieuKiemKeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.NguyenLieu)
                .WithMany()
                .HasForeignKey(x => x.NguyenLieuId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
