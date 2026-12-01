namespace QLBA.web.Data
{
    using Microsoft.AspNetCore.Identity;
    using Microsoft.EntityFrameworkCore;
    using QLBA.web.Models;
    using QLBA.web.Services;

    public static class DbInitializer
    {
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

            await new PermissionService(context).EnsureDefaultsAsync();

            await SeedUnitsAsync(context);

            var units = await context.DonVis.ToDictionaryAsync(x => x.MaDonVi);
            await SeedPersonnelCatalogAsync(context, units);
            await SeedInventoryCatalogAsync(context);
            await SeedCompleteWeeklyMenuCatalogAsync(context);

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
                    CanCuPhapLy = "Mức tạm áp dụng của đơn vị; TT48/2026 áp dụng riêng cho đối tượng bay"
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

            standards = standards.Concat(OperationalMealCatalog.MealStandards.Select(x =>
                new TieuChuanAn
                {
                    MaTieuChuan = x.Code,
                    TenTieuChuan = x.Name,
                    MucTienNgay = x.DailyAmount,
                    MucDongCoBanNgay = 0m,
                    CaloToiThieu = x.Calories,
                    CaloToiDa = x.Calories,
                    HieuLucTu = new DateOnly(2026, 7, 1),
                    CanCuPhapLy = x.LegalBasis,
                    IsActive = true
                })).ToArray();

            foreach (var standard in standards)
            {
                var existing = await context.TieuChuanAns
                    .SingleOrDefaultAsync(x => x.MaTieuChuan == standard.MaTieuChuan);
                if (existing is null)
                {
                    context.TieuChuanAns.Add(standard);
                }
                else
                {
                    existing.TenTieuChuan = standard.TenTieuChuan;
                    existing.MucTienNgay = standard.MucTienNgay;
                    existing.MucDongCoBanNgay = standard.MucDongCoBanNgay;
                    existing.CaloToiThieu = standard.CaloToiThieu;
                    existing.CaloToiDa = standard.CaloToiDa;
                    existing.CanCuPhapLy = standard.CanCuPhapLy;
                    existing.IsActive = standard.IsActive;
                }
            }

            await context.SaveChangesAsync();

            var standardByCode = await context.TieuChuanAns
                .ToDictionaryAsync(x => x.MaTieuChuan);

            var personnel = new[]
            {
                new QuanNhan
                {
                    MaQuanNhan = "TT-001",
                    HoTen = "Nguyễn Văn Hùng",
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
                    MaQuanNhan = "TT-002",
                    HoTen = "Trần Minh Quân",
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
                    MaQuanNhan = "ĐĐVB-001",
                    HoTen = "Lê Đức Thắng",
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
                    MaQuanNhan = "ĐĐVB-002",
                    HoTen = "Phạm Văn Nam",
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
                    MaQuanNhan = "H1-001",
                    HoTen = "Hoàng Anh Tuấn",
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
                    MaQuanNhan = "H1-002",
                    HoTen = "Đỗ Quang Huy",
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
                    MaQuanNhan = "TĐ-001",
                    HoTen = "Vũ Văn Khánh",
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
                    MaQuanNhan = "TĐ-002",
                    HoTen = "Bùi Minh Đức",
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
                var existing = await context.QuanNhans
                    .SingleOrDefaultAsync(x => x.MaQuanNhan == person.MaQuanNhan);
                if (existing is null)
                {
                    context.QuanNhans.Add(person);
                }
            }

            await context.SaveChangesAsync();

            var peopleWithoutHistory = await context.QuanNhans
                .Where(x => !context.LichSuQuanNhanDonVis.Any(y => y.QuanNhanId == x.Id))
                .ToListAsync();
            foreach (var person in peopleWithoutHistory)
            {
                var start = person.NgayVaoDonVi ?? DateOnly.FromDateTime(DateTime.Today);
                context.LichSuQuanNhanDonVis.Add(new LichSuQuanNhanDonVi
                {
                    QuanNhanId = person.Id,
                    DonViId = person.DonViId,
                    TuThoiDiem = start.ToDateTime(new TimeOnly(6, 0)),
                    LyDo = "Khởi tạo lịch sử đơn vị"
                });
            }

            await context.SaveChangesAsync();
        }

        private static async Task SeedInventoryCatalogAsync(ApplicationDbContext context)
        {
            var measurementUnits = new[]
            {
                new DonViTinh { MaDonViTinh = "KG", TenDonViTinh = "Ki-lô-gam", ChoPhepSoLe = true },
                new DonViTinh { MaDonViTinh = "G", TenDonViTinh = "Gam", ChoPhepSoLe = true },
                new DonViTinh { MaDonViTinh = "LIT", TenDonViTinh = "Lít", ChoPhepSoLe = true },
                new DonViTinh { MaDonViTinh = "ML", TenDonViTinh = "Mi-li-lít", ChoPhepSoLe = true },
                new DonViTinh { MaDonViTinh = "BO", TenDonViTinh = "Bó", ChoPhepSoLe = false },
                new DonViTinh { MaDonViTinh = "QUA", TenDonViTinh = "Quả", ChoPhepSoLe = false },
                new DonViTinh { MaDonViTinh = "HOP", TenDonViTinh = "Hộp", ChoPhepSoLe = false }
            };

            foreach (var unit in measurementUnits)
            {
                if (!await context.DonViTinhs.AnyAsync(x => x.MaDonViTinh == unit.MaDonViTinh))
                {
                    context.DonViTinhs.Add(unit);
                }
            }

            await context.SaveChangesAsync();

            var units = await context.DonViTinhs.ToDictionaryAsync(x => x.MaDonViTinh);

            if (!await context.Khos.AnyAsync(x => x.MaKho == "KHO-TT"))
            {
                context.Khos.Add(new Kho
                {
                    MaKho = "KHO-TT",
                    TenKho = "Kho lương thực trung tâm",
                    DiaDiem = "Khu nhà bếp Trung tâm huấn luyện 125",
                    IsActive = true
                });
            }

            var suppliers = new[]
            {
                new NhaCungCap
                {
                    MaNhaCungCap = "NCC-001",
                    TenNhaCungCap = "Công ty Lương thực Miền Bắc",
                    NguoiLienHe = "Nguyễn Văn An",
                    DienThoai = "0900000001",
                    DiaChi = "Trung tâm huấn luyện 125"
                },
                new NhaCungCap
                {
                    MaNhaCungCap = "NCC-002",
                    TenNhaCungCap = "Công ty Thực phẩm An Phú",
                    NguoiLienHe = "Trần Thị Bình",
                    DienThoai = "0900000002",
                    DiaChi = "Khu vực Trung tâm huấn luyện 125"
                }
            };

            foreach (var supplier in suppliers)
            {
                var existing = await context.NhaCungCaps
                    .SingleOrDefaultAsync(x => x.MaNhaCungCap == supplier.MaNhaCungCap);
                if (existing is null)
                {
                    context.NhaCungCaps.Add(supplier);
                }
            }

            var existingIngredients = await context.NguyenLieus
                .ToDictionaryAsync(x => x.MaNguyenLieu);

            foreach (var definition in OperationalMealCatalog.Ingredients)
            {
                if (existingIngredients.TryGetValue(definition.Code, out var ingredient))
                {
                    ingredient.TenNguyenLieu = definition.Name;
                    ingredient.NhomNguyenLieu = definition.Group;
                    ingredient.DonViTinhId = units[definition.UnitCode].Id;
                    ingredient.MucTonToiThieu = definition.MinimumStock;
                    ingredient.DinhMucThang = definition.MonthlyQuota;
                    ingredient.IsActive = true;
                    if (ingredient.GiaBinhQuan <= 0m)
                    {
                        ingredient.GiaBinhQuan = definition.MarketPrice;
                    }
                    continue;
                }

                var added = new NguyenLieu
                {
                    MaNguyenLieu = definition.Code,
                    TenNguyenLieu = definition.Name,
                    NhomNguyenLieu = definition.Group,
                    DonViTinhId = units[definition.UnitCode].Id,
                    SoLuongTon = Math.Max(
                        definition.MinimumStock,
                        definition.MinimumStock * 1.5m),
                    MucTonToiThieu = definition.MinimumStock,
                    DinhMucThang = definition.MonthlyQuota,
                    GiaBinhQuan = definition.MarketPrice,
                    IsActive = true
                };
                context.NguyenLieus.Add(added);
                existingIngredients[definition.Code] = added;
            }

            if (existingIngredients.TryGetValue("NL-RAU", out var replacedRau)
                && existingIngredients.ContainsKey("NL-RAU-MUONG"))
            {
                replacedRau.IsActive = false;
            }

            await context.SaveChangesAsync();

            if (!await context.CauHinhChiPhiBeps.AnyAsync())
            {
                context.CauHinhChiPhiBeps.Add(new CauHinhChiPhiBep
                {
                    TyLeChatDot = 5m,
                    TyLeGiaVi = 3m,
                    TyLeVeSinh = 0.35m,
                    UpdatedByName = "Khởi tạo hệ thống",
                    UpdatedAt = DateTime.UtcNow
                });
                await context.SaveChangesAsync();
            }

            var marketDocument = await context.VanBanGias
                .Include(x => x.GiaChiTiets)
                .SingleOrDefaultAsync(x => x.SoVanBan == OperationalMealCatalog.MarketPriceDocumentNumber);
            if (marketDocument is null)
            {
                marketDocument = new VanBanGia
                {
                    SoVanBan = OperationalMealCatalog.MarketPriceDocumentNumber
                };
                context.VanBanGias.Add(marketDocument);
            }
            else
            {
                context.GiaHoiDongs.RemoveRange(marketDocument.GiaChiTiets);
                marketDocument.GiaChiTiets.Clear();
            }

            marketDocument.CoQuanBanHanh = "Khảo sát giá thị trường khu vực đơn vị";
            marketDocument.NgayBanHanh = OperationalMealCatalog.EffectiveDate;
            marketDocument.NgayHieuLuc = OperationalMealCatalog.EffectiveDate;
            marketDocument.TieuDe = "Bảng giá thị trường tham khảo phục vụ xây dựng thực đơn";
            marketDocument.GhiChu =
                "Giá tham khảo ngày 30/11/2026, cần đối chiếu hóa đơn và báo giá thực tế trước khi chốt.";
            marketDocument.IsActive = true;

            foreach (var definition in OperationalMealCatalog.Ingredients)
            {
                marketDocument.GiaChiTiets.Add(new GiaHoiDong
                {
                    NguyenLieuId = existingIngredients[definition.Code].Id,
                    DonGia = definition.MarketPrice
                });
            }

            await context.SaveChangesAsync();
        }

        private static async Task SeedWeeklyMenuCatalogAsync(ApplicationDbContext context)
        {
            var mealTypes = new[]
            {
                new LoaiMonAn { MaLoaiMon = "MON-CHINH", TenLoaiMon = "Món chính", NhomMon = "Cả ngày", ThuTu = 1 },
                new LoaiMonAn { MaLoaiMon = "MON-MAN", TenLoaiMon = "Món mặn", NhomMon = "Cả ngày", ThuTu = 2 },
                new LoaiMonAn { MaLoaiMon = "MON-XAO", TenLoaiMon = "Món xào", NhomMon = "Cả ngày", ThuTu = 3 },
                new LoaiMonAn { MaLoaiMon = "CANH", TenLoaiMon = "Món canh", NhomMon = "Cả ngày", ThuTu = 4 },
                new LoaiMonAn { MaLoaiMon = "RAU", TenLoaiMon = "Món rau", NhomMon = "Cả ngày", ThuTu = 5 },
                new LoaiMonAn { MaLoaiMon = "TRANG-MIENG", TenLoaiMon = "Tráng miệng", NhomMon = "Trưa, chiều", ThuTu = 6 }
            };

            foreach (var type in mealTypes)
            {
                if (!await context.LoaiMonAns.AnyAsync(x => x.MaLoaiMon == type.MaLoaiMon))
                {
                    context.LoaiMonAns.Add(type);
                }
            }

            await context.SaveChangesAsync();

            var types = await context.LoaiMonAns.ToDictionaryAsync(x => x.MaLoaiMon);
            var ingredients = await context.NguyenLieus
                .Where(x =>
                    x.MaNguyenLieu == "NL-GAO"
                    || x.MaNguyenLieu == "NL-THIT"
                    || x.MaNguyenLieu == "NL-RAU"
                    || x.MaNguyenLieu == "NL-TRUNG")
                .ToDictionaryAsync(x => x.MaNguyenLieu);

            var dishes = new[]
            {
                new MonAn
                {
                    MaMon = "MA-COM",
                    TenMonAn = "Cơm trắng",
                    LoaiMonAnId = types["MON-CHINH"].Id,
                    NguyenLieuMonAns =
                    [
                        new NguyenLieuMonAn
                        {
                            NguyenLieuId = ingredients["NL-GAO"].Id,
                            DinhLuongMotSuat = 0.15m
                        }
                    ]
                },
                new MonAn
                {
                    MaMon = "MA-THIT-KHO",
                    TenMonAn = "Thịt lợn kho",
                    LoaiMonAnId = types["MON-MAN"].Id,
                    NguyenLieuMonAns =
                    [
                        new NguyenLieuMonAn
                        {
                            NguyenLieuId = ingredients["NL-THIT"].Id,
                            DinhLuongMotSuat = 0.12m
                        }
                    ]
                },
                new MonAn
                {
                    MaMon = "MA-TRUNG-CHIEN",
                    TenMonAn = "Trứng gà chiên",
                    LoaiMonAnId = types["MON-MAN"].Id,
                    NguyenLieuMonAns =
                    [
                        new NguyenLieuMonAn
                        {
                            NguyenLieuId = ingredients["NL-TRUNG"].Id,
                            DinhLuongMotSuat = 1m
                        }
                    ]
                },
                new MonAn
                {
                    MaMon = "MA-CANH-RAU",
                    TenMonAn = "Canh rau muống",
                    LoaiMonAnId = types["CANH"].Id,
                    NguyenLieuMonAns =
                    [
                        new NguyenLieuMonAn
                        {
                            NguyenLieuId = ingredients["NL-RAU"].Id,
                            DinhLuongMotSuat = 0.08m
                        }
                    ]
                },
                new MonAn
                {
                    MaMon = "MA-RAU-XAO",
                    TenMonAn = "Rau muống xào",
                    LoaiMonAnId = types["MON-XAO"].Id,
                    NguyenLieuMonAns =
                    [
                        new NguyenLieuMonAn
                        {
                            NguyenLieuId = ingredients["NL-RAU"].Id,
                            DinhLuongMotSuat = 0.1m
                        }
                    ]
                },
                new MonAn
                {
                    MaMon = "MA-THIT-RIM",
                    TenMonAn = "Thịt lợn rim",
                    LoaiMonAnId = types["MON-MAN"].Id,
                    NguyenLieuMonAns =
                    [
                        new NguyenLieuMonAn
                        {
                            NguyenLieuId = ingredients["NL-THIT"].Id,
                            DinhLuongMotSuat = 0.11m
                        }
                    ]
                },
                new MonAn
                {
                    MaMon = "MA-TRUNG-HAP",
                    TenMonAn = "Trứng hấp",
                    LoaiMonAnId = types["MON-MAN"].Id,
                    NguyenLieuMonAns =
                    [
                        new NguyenLieuMonAn
                        {
                            NguyenLieuId = ingredients["NL-TRUNG"].Id,
                            DinhLuongMotSuat = 0.8m
                        }
                    ]
                },
                new MonAn
                {
                    MaMon = "MA-RAU-LUOC",
                    TenMonAn = "Rau muống luộc",
                    LoaiMonAnId = types["RAU"].Id,
                    NguyenLieuMonAns =
                    [
                        new NguyenLieuMonAn
                        {
                            NguyenLieuId = ingredients["NL-RAU"].Id,
                            DinhLuongMotSuat = 0.09m
                        }
                    ]
                },
                new MonAn
                {
                    MaMon = "MA-TRAI-CAY",
                    TenMonAn = "Trái cây tráng miệng",
                    LoaiMonAnId = types["TRANG-MIENG"].Id,
                    NguyenLieuMonAns =
                    [
                        new NguyenLieuMonAn
                        {
                            NguyenLieuId = ingredients["NL-TRUNG"].Id,
                            DinhLuongMotSuat = 0.2m
                        }
                    ]
                }
            };

            foreach (var dish in dishes)
            {
                if (!await context.MonAns.AnyAsync(x => x.MaMon == dish.MaMon))
                {
                    context.MonAns.Add(dish);
                }
            }

            await context.SaveChangesAsync();

            var weekStart = new DateOnly(2026, 11, 30);
            if (await context.ThucDonTuans.AnyAsync(x => x.TuNgay == weekStart))
            {
                return;
            }

            var dishByCode = await context.MonAns
                .Where(x => x.MaMon.StartsWith("MA-"))
                .ToDictionaryAsync(x => x.MaMon);
            var week = new ThucDonTuan
            {
                TuNgay = weekStart,
                DenNgay = weekStart.AddDays(6),
                TenTuan = "Thực đơn tuần 30/11 - 06/12/2026",
                TrangThai = TrangThaiThucDon.Nhap,
                NguoiLapId = "seed",
                CreatedAt = DateTime.UtcNow
            };

            for (var offset = 0; offset < 7; offset++)
            {
                var day = new ThucDonNgay { Ngay = weekStart.AddDays(offset) };
                day.Buois.Add(CreateMenuMeal(
                    BuoiAn.Sang,
                    125m,
                    dishByCode["MA-TRUNG-CHIEN"]));
                day.Buois.Add(CreateMenuMeal(
                    BuoiAn.Trua,
                    125m,
                    dishByCode["MA-COM"],
                    dishByCode["MA-THIT-KHO"],
                    dishByCode["MA-CANH-RAU"]));
                day.Buois.Add(CreateMenuMeal(
                    BuoiAn.Chieu,
                    125m,
                    dishByCode["MA-COM"],
                    dishByCode["MA-THIT-KHO"],
                    dishByCode["MA-RAU-XAO"]));
                week.Ngays.Add(day);
            }

            context.ThucDonTuans.Add(week);
            await context.SaveChangesAsync();
        }

        private static async Task SeedCompleteWeeklyMenuCatalogAsync(
            ApplicationDbContext context)
        {
            var mealTypes = new[]
            {
                new LoaiMonAn { MaLoaiMon = "MON-CHINH", TenLoaiMon = "Món chính", NhomMon = "Cả ngày", ThuTu = 1 },
                new LoaiMonAn { MaLoaiMon = "MON-MAN", TenLoaiMon = "Món mặn", NhomMon = "Cả ngày", ThuTu = 2 },
                new LoaiMonAn { MaLoaiMon = "MON-XAO", TenLoaiMon = "Món xào", NhomMon = "Cả ngày", ThuTu = 3 },
                new LoaiMonAn { MaLoaiMon = "CANH", TenLoaiMon = "Món canh", NhomMon = "Cả ngày", ThuTu = 4 },
                new LoaiMonAn { MaLoaiMon = "RAU", TenLoaiMon = "Món rau", NhomMon = "Cả ngày", ThuTu = 5 },
                new LoaiMonAn { MaLoaiMon = "TRANG-MIENG", TenLoaiMon = "Tráng miệng", NhomMon = "Trưa, chiều", ThuTu = 6 }
            };

            foreach (var type in mealTypes)
            {
                var existingType = await context.LoaiMonAns
                    .SingleOrDefaultAsync(x => x.MaLoaiMon == type.MaLoaiMon);
                if (existingType is null)
                {
                    context.LoaiMonAns.Add(type);
                }
                else
                {
                    existingType.TenLoaiMon = type.TenLoaiMon;
                    existingType.NhomMon = type.NhomMon;
                    existingType.ThuTu = type.ThuTu;
                    existingType.IsActive = true;
                }
            }

            await context.SaveChangesAsync();
            var types = await context.LoaiMonAns.ToDictionaryAsync(x => x.MaLoaiMon);
            var ingredients = await context.NguyenLieus
                .ToDictionaryAsync(x => x.MaNguyenLieu);
            var activePersonnelCount = await context.QuanNhans
                .CountAsync(x => x.IsActive);
            var existingDishes = await context.MonAns
                .Include(x => x.NguyenLieuMonAns)
                .ToDictionaryAsync(x => x.MaMon);

            foreach (var definition in OperationalMealCatalog.Dishes)
            {
                if (!existingDishes.TryGetValue(definition.Code, out var dish))
                {
                    dish = new MonAn { MaMon = definition.Code };
                    context.MonAns.Add(dish);
                    existingDishes[definition.Code] = dish;
                }
                else
                {
                    context.NguyenLieuMonAns.RemoveRange(dish.NguyenLieuMonAns);
                    dish.NguyenLieuMonAns.Clear();
                }

                dish.TenMonAn = definition.Name;
                dish.LoaiMonAnId = types[definition.CategoryCode].Id;
                dish.IsActive = true;
                foreach (var recipe in definition.Recipe)
                {
                    dish.NguyenLieuMonAns.Add(new NguyenLieuMonAn
                    {
                        NguyenLieuId = ingredients[recipe.IngredientCode].Id,
                        DinhLuongMotSuat = recipe.QuantityPerServing
                    });
                }
            }

            var catalogDishCodes = OperationalMealCatalog.Dishes
                .Select(x => x.Code)
                .ToHashSet(StringComparer.Ordinal);
            var replacedSeedDishes = await context.MonAns
                .Where(x => x.MaMon.StartsWith("MA-"))
                .ToListAsync();
            foreach (var dish in replacedSeedDishes.Where(x => !catalogDishCodes.Contains(x.MaMon)))
            {
                dish.IsActive = false;
            }

            await context.SaveChangesAsync();

            var dishByCode = await context.MonAns
                .Where(x => OperationalMealCatalog.Dishes.Select(d => d.Code).Contains(x.MaMon))
                .ToDictionaryAsync(x => x.MaMon);
            var weekStart = OperationalMealCatalog.EffectiveDate;
            var week = await context.ThucDonTuans
                .Include(x => x.Ngays)
                    .ThenInclude(x => x.Buois)
                        .ThenInclude(x => x.MonAns)
                .SingleOrDefaultAsync(x => x.TuNgay == weekStart);
            if (week is null)
            {
                week = new ThucDonTuan
                {
                    TuNgay = weekStart,
                    DenNgay = weekStart.AddDays(6),
                    TrangThai = TrangThaiThucDon.Nhap,
                    NguoiLapId = "system",
                    CreatedAt = DateTime.UtcNow
                };
                context.ThucDonTuans.Add(week);
            }

            week.TenTuan = "Thực đơn tuần 30/11 - 06/12/2026";
            foreach (var catalogDay in OperationalMealCatalog.WeekDays)
            {
                var date = weekStart.AddDays(((int)catalogDay.Day + 6) % 7);
                var day = week.Ngays.SingleOrDefault(x => x.Ngay == date);
                if (day is null)
                {
                    day = new ThucDonNgay { Ngay = date };
                    week.Ngays.Add(day);
                }

                foreach (var catalogMeal in catalogDay.Meals)
                {
                    var meal = day.Buois.SingleOrDefault(x => x.Buoi == catalogMeal.Meal);
                    if (meal is null)
                    {
                        meal = new ThucDonBuoi
                        {
                            Buoi = catalogMeal.Meal,
                            SoSuatDuKien = activePersonnelCount
                        };
                        day.Buois.Add(meal);
                    }

                    if (meal.SoSuatDuKien <= 0m)
                    {
                        meal.SoSuatDuKien = activePersonnelCount;
                    }

                    context.MonAnTrongBuois.RemoveRange(meal.MonAns);
                    meal.MonAns.Clear();
                    var order = 0;
                    foreach (var dishCode in catalogMeal.DishCodes)
                    {
                        meal.MonAns.Add(new MonAnTrongBuoi
                        {
                            MonAnId = dishByCode[dishCode].Id,
                            ThuTu = order++
                        });
                    }
                }
            }

            var invalidDays = week.Ngays
                .Where(x => x.Ngay < weekStart || x.Ngay > weekStart.AddDays(6))
                .ToList();
            context.ThucDonNgays.RemoveRange(invalidDays);

            await context.SaveChangesAsync();
        }

        private static ThucDonBuoi CreateMenuMeal(
            BuoiAn meal,
            decimal servings,
            params MonAn[] dishes)
        {
            var entity = new ThucDonBuoi
            {
                Buoi = meal,
                SoSuatDuKien = servings
            };

            foreach (var dish in dishes)
            {
                entity.MonAns.Add(new MonAnTrongBuoi { MonAnId = dish.Id });
            }

            return entity;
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
                var initialPassword =
                    Environment.GetEnvironmentVariable("QLBA_INITIAL_PASSWORD");
                if (string.IsNullOrWhiteSpace(initialPassword))
                {
                    throw new InvalidOperationException(
                        "Chưa cấu hình QLBA_INITIAL_PASSWORD để tạo tài khoản vận hành ban đầu.");
                }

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
                    await userManager.CreateAsync(user, initialPassword),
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
