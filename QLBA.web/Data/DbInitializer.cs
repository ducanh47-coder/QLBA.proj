namespace QLBA.web.Data
{
    using Microsoft.AspNetCore.Identity;
    using Microsoft.EntityFrameworkCore;
    using QLBA.web.Models;

    public static class DbInitializer
    {
        private const string DemoPassword = "Qlba@2026";

        public static async Task InitializeAsync(IServiceProvider services)
        {
            await using var scope = services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            await context.Database.MigrateAsync();

            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            foreach (var roleName in AppRoles.All)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    EnsureSucceeded(
                        await roleManager.CreateAsync(new IdentityRole(roleName)),
                        $"tạo role {roleName}");
                }
            }

            await SeedUnitsAsync(context);

            var units = await context.DonVis.ToDictionaryAsync(x => x.MaDonVi);

            await EnsureUserAsync(
                userManager,
                "admin@qlba.local",
                "Quản trị hệ thống",
                "Quản trị",
                "Quản trị hệ thống",
                null,
                AppRoles.QuanTri);

            await EnsureUserAsync(
                userManager,
                "bep@qlba.local",
                "Quản lý bếp",
                "Đại úy",
                "Quản lý bếp",
                null,
                AppRoles.QuanLyBep);

            await EnsureUserAsync(
                userManager,
                "trucban.trungtam@qlba.local",
                "Trực ban Trung tâm",
                "Thượng úy",
                "Trực ban",
                units["TT"].Id,
                AppRoles.TrucBanDonVi);

            await EnsureUserAsync(
                userManager,
                "trucban.vebinh@qlba.local",
                "Trực ban Đại đội vệ binh",
                "Thượng úy",
                "Trực ban",
                units["DBVB"].Id,
                AppRoles.TrucBanDonVi);

            await EnsureUserAsync(
                userManager,
                "trucban.he1@qlba.local",
                "Trực ban Hệ 1",
                "Thượng úy",
                "Trực ban",
                units["H1"].Id,
                AppRoles.TrucBanDonVi);

            await EnsureUserAsync(
                userManager,
                "trucban.tb1@qlba.local",
                "Trực ban Tiểu đoàn 1",
                "Thượng úy",
                "Trực ban",
                units["TB1"].Id,
                AppRoles.TrucBanDonVi);

            await EnsureUserAsync(
                userManager,
                "chihuy@qlba.local",
                "Chỉ huy Trung tâm",
                "Thượng tá",
                "Chỉ huy",
                null,
                AppRoles.ChiHuy);
        }

        private static async Task SeedUnitsAsync(ApplicationDbContext context)
        {
            var units = new[]
            {
                new DonVi { MaDonVi = "TT", TenDonVi = "Trung tâm huấn luyện 125", CapDonVi = "Trung tâm", ThuTu = 1 },
                new DonVi { MaDonVi = "DBVB", TenDonVi = "Đại đội vệ binh", CapDonVi = "Đại đội", ThuTu = 2 },
                new DonVi { MaDonVi = "H1", TenDonVi = "Hệ 1", CapDonVi = "Hệ", ThuTu = 3 },
                new DonVi { MaDonVi = "TB1", TenDonVi = "Tiểu đoàn 1", CapDonVi = "Tiểu đoàn", ThuTu = 4 }
            };

            foreach (var unit in units)
            {
                if (!await context.DonVis.AnyAsync(x => x.MaDonVi == unit.MaDonVi))
                {
                    context.DonVis.Add(unit);
                }
            }

            await context.SaveChangesAsync();
        }

        private static async Task EnsureUserAsync(
            UserManager<ApplicationUser> userManager,
            string userName,
            string hoTen,
            string capBac,
            string chucVu,
            int? donViId,
            string roleName)
        {
            var user = await userManager.FindByNameAsync(userName);

            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = userName,
                    Email = userName,
                    EmailConfirmed = true,
                    HoTen = hoTen,
                    CapBac = capBac,
                    ChucVu = chucVu,
                    DonViId = donViId,
                    IsActive = true
                };

                EnsureSucceeded(
                    await userManager.CreateAsync(user, DemoPassword),
                    $"tạo tài khoản {userName}");
            }

            if (!await userManager.IsInRoleAsync(user, roleName))
            {
                EnsureSucceeded(
                    await userManager.AddToRoleAsync(user, roleName),
                    $"gán role {roleName} cho {userName}");
            }
        }

        private static void EnsureSucceeded(IdentityResult result, string action)
        {
            if (result.Succeeded)
            {
                return;
            }

            var errors = string.Join("; ", result.Errors.Select(x => $"{x.Code}: {x.Description}"));
            throw new InvalidOperationException($"Không thể {action}. {errors}");
        }
    }
}
