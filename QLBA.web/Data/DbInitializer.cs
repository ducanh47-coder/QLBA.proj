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
            await SeedPersonnelCatalogAsync(context, units);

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

        private static async Task SeedPersonnelCatalogAsync(
            ApplicationDbContext context,
            IReadOnlyDictionary<string, DonVi> units)
        {
            var standards = new[]
            {
                new TieuChuanAn
                {
                    MaTieuChuan = "TC-HOCVIEN",
                    TenTieuChuan = "Học viên hạ sĩ quan",
                    MucTienNgay = 101_000m,
                    MucDongCoBanNgay = 72_000m,
                    CaloToiThieu = 0,
                    HieuLucTu = new DateOnly(2026, 7, 1),
                    CanCuPhapLy = "Thông tư 48/2026/TT-BQP - cấu hình mức áp dụng"
                },
                new TieuChuanAn
                {
                    MaTieuChuan = "TC-COBAN",
                    TenTieuChuan = "Sĩ quan, quân nhân chuyên nghiệp",
                    MucTienNgay = 72_000m,
                    MucDongCoBanNgay = 72_000m,
                    CaloToiThieu = 0,
                    HieuLucTu = new DateOnly(2026, 7, 1),
                    CanCuPhapLy = "Mức đóng cơ bản theo khảo sát nghiệp vụ"
                }
            };

            foreach (var standard in standards)
            {
                if (!await context.TieuChuanAns.AnyAsync(x => x.MaTieuChuan == standard.MaTieuChuan))
                {
                    context.TieuChuanAns.Add(standard);
                }
            }

            await context.SaveChangesAsync();

            var standardByCode = await context.TieuChuanAns
                .ToDictionaryAsync(x => x.MaTieuChuan);

            var personnel = new[]
            {
                new QuanNhan
                {
                    MaQuanNhan = "DEMO-TT-01",
                    HoTen = "Quân nhân mẫu Trung tâm 1",
                    CapBac = "Đại úy",
                    ChucVu = "Nhân viên",
                    DonViId = units["TT"].Id,
                    LoaiDoiTuong = LoaiDoiTuongAn.SiQuan,
                    TieuChuanAnId = standardByCode["TC-COBAN"].Id,
                    DangDongTien = true,
                    NgayVaoDonVi = new DateOnly(2026, 1, 5)
                },
                new QuanNhan
                {
                    MaQuanNhan = "DEMO-TT-02",
                    HoTen = "Quân nhân mẫu Trung tâm 2",
                    CapBac = "Thượng úy",
                    ChucVu = "Nhân viên",
                    DonViId = units["TT"].Id,
                    LoaiDoiTuong = LoaiDoiTuongAn.QuanNhanChuyenNghiep,
                    TieuChuanAnId = standardByCode["TC-COBAN"].Id,
                    DangDongTien = true,
                    NgayVaoDonVi = new DateOnly(2026, 2, 10)
                },
                new QuanNhan
                {
                    MaQuanNhan = "DEMO-VB-01",
                    HoTen = "Quân nhân mẫu Vệ binh 1",
                    CapBac = "Trung úy",
                    ChucVu = "Trung đội trưởng",
                    DonViId = units["DBVB"].Id,
                    LoaiDoiTuong = LoaiDoiTuongAn.SiQuan,
                    TieuChuanAnId = standardByCode["TC-COBAN"].Id,
                    DangDongTien = true,
                    NgayVaoDonVi = new DateOnly(2026, 3, 1)
                },
                new QuanNhan
                {
                    MaQuanNhan = "DEMO-VB-02",
                    HoTen = "Quân nhân mẫu Vệ binh 2",
                    CapBac = "Binh nhất",
                    ChucVu = "Chiến sĩ",
                    DonViId = units["DBVB"].Id,
                    LoaiDoiTuong = LoaiDoiTuongAn.HaSiQuan,
                    TieuChuanAnId = standardByCode["TC-HOCVIEN"].Id,
                    DangDongTien = false,
                    NgayVaoDonVi = new DateOnly(2026, 8, 1)
                },
                new QuanNhan
                {
                    MaQuanNhan = "DEMO-H1-01",
                    HoTen = "Học viên mẫu Hệ 1",
                    CapBac = "Hạ sĩ",
                    ChucVu = "Học viên",
                    DonViId = units["H1"].Id,
                    LoaiDoiTuong = LoaiDoiTuongAn.HocVienSiQuan,
                    TieuChuanAnId = standardByCode["TC-HOCVIEN"].Id,
                    DangDongTien = false,
                    NgayVaoDonVi = new DateOnly(2026, 8, 15)
                },
                new QuanNhan
                {
                    MaQuanNhan = "DEMO-H1-02",
                    HoTen = "Cán bộ mẫu Hệ 1",
                    CapBac = "Đại úy",
                    ChucVu = "Trợ lý",
                    DonViId = units["H1"].Id,
                    LoaiDoiTuong = LoaiDoiTuongAn.SiQuan,
                    TieuChuanAnId = standardByCode["TC-COBAN"].Id,
                    DangDongTien = true,
                    NgayVaoDonVi = new DateOnly(2026, 1, 10)
                },
                new QuanNhan
                {
                    MaQuanNhan = "DEMO-TB1-01",
                    HoTen = "Học viên mẫu Tiểu đoàn 1",
                    CapBac = "Binh nhì",
                    ChucVu = "Học viên",
                    DonViId = units["TB1"].Id,
                    LoaiDoiTuong = LoaiDoiTuongAn.HaSiQuan,
                    TieuChuanAnId = standardByCode["TC-HOCVIEN"].Id,
                    DangDongTien = false,
                    NgayVaoDonVi = new DateOnly(2026, 9, 1)
                },
                new QuanNhan
                {
                    MaQuanNhan = "DEMO-TB1-02",
                    HoTen = "Cán bộ mẫu Tiểu đoàn 1",
                    CapBac = "Thượng úy",
                    ChucVu = "Đại đội trưởng",
                    DonViId = units["TB1"].Id,
                    LoaiDoiTuong = LoaiDoiTuongAn.SiQuan,
                    TieuChuanAnId = standardByCode["TC-COBAN"].Id,
                    DangDongTien = true,
                    NgayVaoDonVi = new DateOnly(2026, 1, 15)
                }
            };

            foreach (var person in personnel)
            {
                if (!await context.QuanNhans.AnyAsync(x => x.MaQuanNhan == person.MaQuanNhan))
                {
                    context.QuanNhans.Add(person);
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
