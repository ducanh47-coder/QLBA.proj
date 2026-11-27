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

        public DbSet<DonVi> DonVis => Set<DonVi>();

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
        }
    }
}
