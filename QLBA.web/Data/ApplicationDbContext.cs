namespace QLBA.web.Data
{
    using Microsoft.AspNetCore.Identity;
    using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore;
    using QLBA.web.Models;

    public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole, string>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<QuyenVaiTro> QuyenVaiTros => Set<QuyenVaiTro>();

        public DbSet<DonVi> DonVis => Set<DonVi>();

        public DbSet<TieuChuanAn> TieuChuanAns => Set<TieuChuanAn>();

        public DbSet<QuanNhan> QuanNhans => Set<QuanNhan>();

        public DbSet<LichSuQuanNhanDonVi> LichSuQuanNhanDonVis => Set<LichSuQuanNhanDonVi>();

        public DbSet<NgayLe> NgayLes => Set<NgayLe>();

        public DbSet<KyChamCom> KyChamComs => Set<KyChamCom>();

        public DbSet<ChamCom> ChamComs => Set<ChamCom>();

        public DbSet<ThanhToanTienAn> ThanhToanTienAns => Set<ThanhToanTienAn>();

        public DbSet<BaoCaoQuanSo> BaoCaoQuanSos => Set<BaoCaoQuanSo>();

        public DbSet<DonViTinh> DonViTinhs => Set<DonViTinh>();

        public DbSet<NhaCungCap> NhaCungCaps => Set<NhaCungCap>();

        public DbSet<NguyenLieu> NguyenLieus => Set<NguyenLieu>();

        public DbSet<Kho> Khos => Set<Kho>();

        public DbSet<VanBanGia> VanBanGias => Set<VanBanGia>();

        public DbSet<GiaHoiDong> GiaHoiDongs => Set<GiaHoiDong>();

        public DbSet<CauHinhChiPhiBep> CauHinhChiPhiBeps => Set<CauHinhChiPhiBep>();

        public DbSet<PhieuNhapKho> PhieuNhapKhos => Set<PhieuNhapKho>();

        public DbSet<ChiTietNhapKho> ChiTietNhapKhos => Set<ChiTietNhapKho>();

        public DbSet<PhieuXuatKho> PhieuXuatKhos => Set<PhieuXuatKho>();

        public DbSet<ChiTietXuatKho> ChiTietXuatKhos => Set<ChiTietXuatKho>();

        public DbSet<PhieuKiemKe> PhieuKiemKes => Set<PhieuKiemKe>();

        public DbSet<ChiTietKiemKe> ChiTietKiemKes => Set<ChiTietKiemKe>();

        public DbSet<LoaiMonAn> LoaiMonAns => Set<LoaiMonAn>();

        public DbSet<MonAn> MonAns => Set<MonAn>();

        public DbSet<NguyenLieuMonAn> NguyenLieuMonAns => Set<NguyenLieuMonAn>();

        public DbSet<ThucDonTuan> ThucDonTuans => Set<ThucDonTuan>();

        public DbSet<ThucDonNgay> ThucDonNgays => Set<ThucDonNgay>();

        public DbSet<ThucDonBuoi> ThucDonBuois => Set<ThucDonBuoi>();

        public DbSet<MonAnTrongBuoi> MonAnTrongBuois => Set<MonAnTrongBuoi>();

        public DbSet<DuChiMuaHang> DuChiMuaHangs => Set<DuChiMuaHang>();

        public DbSet<ChiTietDuChi> ChiTietDuChis => Set<ChiTietDuChi>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<DonVi>(entity =>
            {
                entity.ToTable("DonVi");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.MaDonVi).HasMaxLength(30).IsRequired();
                entity.Property(x => x.TenDonVi).HasMaxLength(150).IsRequired();
                entity.Property(x => x.CapDonVi).HasMaxLength(50).IsRequired();
                entity.HasIndex(x => x.MaDonVi).IsUnique();
            });

            builder.Entity<ApplicationUser>(entity =>
            {
                entity.ToTable("NguoiDung");
                entity.Property(x => x.HoTen).HasMaxLength(100).IsRequired();
                entity.Property(x => x.CapBac).HasMaxLength(50);
                entity.Property(x => x.ChucVu).HasMaxLength(100);

                entity.HasOne(x => x.DonVi)
                    .WithMany(x => x.NguoiDungs)
                    .HasForeignKey(x => x.DonViId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<QuyenVaiTro>(entity =>
            {
                entity.ToTable("QuyenVaiTro");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.RoleName).HasMaxLength(100).IsRequired();
                entity.Property(x => x.PermissionCode).HasMaxLength(100).IsRequired();
                entity.Property(x => x.UpdatedByUserId).HasMaxLength(450);
                entity.HasIndex(x => new { x.RoleName, x.PermissionCode }).IsUnique();
            });

            builder.Entity<TieuChuanAn>(entity =>
            {
                entity.ToTable("TieuChuanAn");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.MaTieuChuan).HasMaxLength(30).IsRequired();
                entity.Property(x => x.TenTieuChuan).HasMaxLength(150).IsRequired();
                entity.Property(x => x.MucTienNgay).HasPrecision(18, 2);
                entity.Property(x => x.MucDongCoBanNgay).HasPrecision(18, 2);
                entity.Property(x => x.CanCuPhapLy).HasMaxLength(200);
                entity.HasIndex(x => x.MaTieuChuan).IsUnique();
            });

            builder.Entity<QuanNhan>(entity =>
            {
                entity.ToTable("QuanNhan");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.MaQuanNhan).HasMaxLength(30).IsRequired();
                entity.Property(x => x.HoTen).HasMaxLength(100).IsRequired();
                entity.Property(x => x.CapBac).HasMaxLength(50);
                entity.Property(x => x.ChucVu).HasMaxLength(100);
                entity.Property(x => x.GhiChu).HasMaxLength(300);
                entity.HasIndex(x => x.MaQuanNhan).IsUnique();
                entity.HasIndex(x => new { x.DonViId, x.IsActive });

                entity.HasOne(x => x.DonVi)
                    .WithMany(x => x.QuanNhans)
                    .HasForeignKey(x => x.DonViId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.TieuChuanAn)
                    .WithMany(x => x.QuanNhans)
                    .HasForeignKey(x => x.TieuChuanAnId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<LichSuQuanNhanDonVi>(entity =>
            {
                entity.ToTable("LichSuQuanNhanDonVi");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.LyDo).HasMaxLength(300);
                entity.HasIndex(x => new { x.QuanNhanId, x.TuThoiDiem });
                entity.HasIndex(x => new { x.DonViId, x.TuThoiDiem, x.DenThoiDiem });

                entity.HasOne(x => x.QuanNhan)
                    .WithMany(x => x.LichSuDonVis)
                    .HasForeignKey(x => x.QuanNhanId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.DonVi)
                    .WithMany()
                    .HasForeignKey(x => x.DonViId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<NgayLe>(entity =>
            {
                entity.ToTable("NgayLe");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.TenNgayLe).HasMaxLength(150).IsRequired();
                entity.Property(x => x.MucTienNgay).HasPrecision(18, 2);
                entity.HasIndex(x => x.Ngay).IsUnique();
            });

            builder.Entity<KyChamCom>(entity =>
            {
                entity.ToTable("KyChamCom");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.MucDongCoBanNgay).HasPrecision(18, 2);
                entity.Property(x => x.LockedByUserId).HasMaxLength(450);
                entity.HasIndex(x => new { x.Nam, x.Thang }).IsUnique();
            });

            builder.Entity<ChamCom>(entity =>
            {
                entity.ToTable("ChamCom");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.TienAnApDung).HasPrecision(18, 2);
                entity.Property(x => x.LyDo).HasMaxLength(300);
                entity.Property(x => x.NguoiCapNhat).HasMaxLength(150);
                entity.Property(x => x.NguoiBaoCaoHoTen).HasMaxLength(100);
                entity.Property(x => x.NguoiBaoCaoCapBac).HasMaxLength(50);
                entity.Property(x => x.NguoiBaoCaoChucVu).HasMaxLength(100);
                entity.Property(x => x.NguoiBaoCaoDonVi).HasMaxLength(150);
                entity.HasIndex(x => new { x.KyChamComId, x.QuanNhanId, x.Ngay, x.Buoi })
                    .IsUnique();
                entity.HasIndex(x => new { x.Ngay, x.Buoi });

                entity.HasOne(x => x.KyChamCom)
                    .WithMany(x => x.ChamComs)
                    .HasForeignKey(x => x.KyChamComId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.QuanNhan)
                    .WithMany(x => x.ChamComs)
                    .HasForeignKey(x => x.QuanNhanId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<ThanhToanTienAn>(entity =>
            {
                entity.ToTable("ThanhToanTienAn");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.MucDongNgay).HasPrecision(18, 2);
                entity.Property(x => x.SoTienPhaiDong).HasPrecision(18, 2);
                entity.Property(x => x.SoTienDaDong).HasPrecision(18, 2);
                entity.Property(x => x.SoTienHoan).HasPrecision(18, 2);
                entity.Property(x => x.NguoiKetSoId).HasMaxLength(450);
                entity.Property(x => x.GhiChu).HasMaxLength(300);
                entity.HasIndex(x => new { x.QuanNhanId, x.Nam, x.Thang }).IsUnique();

                entity.HasOne(x => x.QuanNhan)
                    .WithMany(x => x.ThanhToanTienAns)
                    .HasForeignKey(x => x.QuanNhanId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<BaoCaoQuanSo>(entity =>
            {
                entity.ToTable("BaoCaoQuanSo");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.NguoiBaoCao).HasMaxLength(100).IsRequired();
                entity.Property(x => x.CapBac).HasMaxLength(50);
                entity.Property(x => x.ChucVu).HasMaxLength(100);
                entity.Property(x => x.TenDonViSnapshot).HasMaxLength(150).IsRequired();
                entity.Property(x => x.NguoiTaoId).HasMaxLength(450).IsRequired();
                entity.Property(x => x.GhiChu).HasMaxLength(300);
                entity.HasIndex(x => new { x.DonViId, x.Ngay, x.LoaiBaoCao }).IsUnique();

                entity.HasOne(x => x.DonVi)
                    .WithMany(x => x.BaoCaoQuanSos)
                    .HasForeignKey(x => x.DonViId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.ConfigureInventory();
            builder.ConfigureWeeklyMenu();
        }
    }
}
