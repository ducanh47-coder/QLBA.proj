# Trần Quốc Cường Weekly Menu Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hoàn thiện thực đơn tuần, công thức món, ngày lễ, bảng kê mua hàng và đóng gói solution độc lập cho Trần Quốc Cường.

**Architecture:** ASP.NET Core MVC dùng nền module kho. Service tổng hợp nguyên liệu từ công thức và số suất; controller quản lý thực đơn; Razor View hỗ trợ lập, khóa và in.

**Tech Stack:** .NET 10, ASP.NET Core MVC, EF Core 10, SQL Server Express, Identity, Razor, Bootstrap, xUnit.

**Spec:** `docs/superpowers/specs/2026-11-27-team-handoff-design.md`

## Global Constraints

- Thực đơn tuần bắt đầu thứ Hai và kết thúc Chủ nhật.
- Một buổi có thể có nhiều món.
- Số suất dự kiến do quản lý bếp xác nhận.
- Ngày lễ cho phép mức tiền trên người và thực đơn riêng.
- Bảng kê dùng giá hội đồng có hiệu lực tại ngày mua dự kiến.
- Thực đơn/bảng kê đã khóa không được sửa.
- Chỉ `QuanTri` và `QuanLyBep` được ghi dữ liệu.
- Bản Cường phải chạy độc lập, gồm cả module kho.

---

### Task 1: Domain món ăn và thực đơn

**Files:**
- Create: `QLBA.web/Models/LoaiMonAn.cs`
- Create: `QLBA.web/Models/MonAn.cs`
- Create: `QLBA.web/Models/NguyenLieuMonAn.cs`
- Create: `QLBA.web/Models/ThucDonTuan.cs`
- Create: `QLBA.web/Models/ThucDonNgay.cs`
- Create: `QLBA.web/Models/ThucDonBuoi.cs`
- Create: `QLBA.web/Models/MonAnTrongBuoi.cs`
- Create: `QLBA.web/Models/DuChiMuaHang.cs`
- Create: `QLBA.web/Models/ChiTietDuChi.cs`
- Modify: `QLBA.web/Data/ApplicationDbContext.cs`
- Modify: `QLBA.web/Data/DbInitializer.cs`

**Interfaces:**
- `MonAn` có `MaMon`, `TenMonAn`, `LoaiMonAnId`, `IsActive`, `NguyenLieus`.
- `NguyenLieuMonAn` có `MonAnId`, `NguyenLieuId`, `DinhLuongMotSuat`.
- `ThucDonBuoi` có `Ngay`, `Buoi`, `SoSuatDuKien`, `MonAns`.
- `ThucDonNgay` có `LaNgayLe`, `MucTienNgay`.
- `DuChiMuaHang` có `ThucDonTuanId`, `TrangThai`, `ChiTiets`.

- [ ] **Step 1: Tạo model với precision số lượng `18,3` và tiền `18,2`**

```csharp
public class NguyenLieuMonAn
{
    public int Id { get; set; }
    public int MonAnId { get; set; }
    public MonAn? MonAn { get; set; }
    public int NguyenLieuId { get; set; }
    public NguyenLieu? NguyenLieu { get; set; }
    public decimal DinhLuongMotSuat { get; set; }
}
```

- [ ] **Step 2: Cấu hình unique index**

Tạo unique `ThucDonTuan.TuNgay`; unique `(MonAnId, NguyenLieuId)` cho công thức;
unique `(ThucDonNgayId, Buoi)`; unique `(ThucDonBuoiId, MonAnId)`.

- [ ] **Step 3: Build**

Run: `dotnet build QLBA.slnx -c Release`

Expected: `0 Error`.

- [ ] **Step 4: Seed loại món, món ăn khởi tạo và công thức**

Seed món trứng chiên, thịt kho, canh rau, rau xào và cơm trắng với định lượng
nguyên liệu mỗi suất.

- [ ] **Step 5: Tạo migration**

Run: `dotnet ef migrations add QuocCuongWeeklyMenu --project QLBA.web --startup-project QLBA.web`

Expected: migration mới không sửa migration cũ.

- [ ] **Step 6: Commit**

```powershell
git add QLBA.web/Models QLBA.web/Data
git commit -m "feat(menu): add weekly menu domain"
```

### Task 2: Tổng hợp bảng kê mua hàng

**Files:**
- Create: `QLBA.web/Services/PurchasePlanCalculator.cs`
- Create: `QLBA.Tests/PurchasePlanCalculatorTests.cs`

**Interfaces:**
- Produces: `IReadOnlyList<PurchaseRequirement> Calculate(IEnumerable<MenuMealInput> meals)`.
- `MenuMealInput(decimal Servings, IEnumerable<RecipeLineInput> Dishes)`.
- `RecipeLineInput(int IngredientId, decimal QuantityPerServing)`.
- `PurchaseRequirement(int IngredientId, decimal Quantity)`.

- [ ] **Step 1: Viết test đỏ cho nhiều món, nhiều buổi**

```csharp
[Fact]
public void Calculate_AggregatesIngredientsAcrossMeals()
{
    var meals = new[]
    {
        new MenuMealInput(10, new[] { new RecipeLineInput(1, 0.2m) }),
        new MenuMealInput(20, new[] { new RecipeLineInput(1, 0.1m) })
    };

    var result = service.Calculate(meals);

    Assert.Equal(4m, result.Single(x => x.IngredientId == 1).Quantity);
}
```

- [ ] **Step 2: Chạy test để xác nhận đỏ**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter PurchasePlanCalculatorTests`

Expected: FAIL vì service chưa có.

- [ ] **Step 3: Cài đặt công thức**

Với mỗi buổi, cộng `Servings * QuantityPerServing`; gom tất cả buổi theo
`IngredientId`.

- [ ] **Step 4: Viết test số suất bằng 0 và chạy test**

Số suất bằng 0 không tạo yêu cầu và không gây chia cho 0.

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter PurchasePlanCalculatorTests`

Expected: PASS.

- [ ] **Step 5: Commit**

```powershell
git add QLBA.web/Services/PurchasePlanCalculator.cs QLBA.Tests/PurchasePlanCalculatorTests.cs
git commit -m "feat(menu): calculate purchase requirements"
```

### Task 3: Danh mục món ăn và công thức

**Files:**
- Create: `QLBA.web/ViewModels/DishViewModels.cs`
- Create: `QLBA.web/Controllers/DishTypeController.cs`
- Create: `QLBA.web/Controllers/DishController.cs`
- Create: `QLBA.web/Views/DishType/Index.cshtml`
- Create: `QLBA.web/Views/DishType/Edit.cshtml`
- Create: `QLBA.web/Views/Dish/Index.cshtml`
- Create: `QLBA.web/Views/Dish/Edit.cshtml`

**Interfaces:**
- Consumes: `LoaiMonAn`, `MonAn`, `NguyenLieuMonAn`.
- Produces: route `/DishType`, `/Dish`.

- [ ] **Step 1: Tạo action danh sách/thêm/sửa cho loại món**

Không xóa cứng; đổi `IsActive`. Nếu loại món đang được dùng, chỉ cho vô hiệu
hóa.

- [ ] **Step 2: Tạo form món ăn có nhiều dòng công thức**

Mỗi dòng chọn nguyên liệu từ module kho và nhập `DinhLuongMotSuat`. Dùng
JavaScript thêm/xóa dòng.

- [ ] **Step 3: Build**

Run: `dotnet build QLBA.slnx -c Release`

Expected: `0 Error`.

- [ ] **Step 4: Commit**

```powershell
git add QLBA.web/Controllers QLBA.web/ViewModels QLBA.web/Views
git commit -m "feat(menu): add dish catalog and recipes"
```

### Task 4: Lập và sửa thực đơn tuần

**Files:**
- Create: `QLBA.web/Services/WeeklyMenuService.cs`
- Create: `QLBA.web/ViewModels/WeeklyMenuViewModels.cs`
- Create: `QLBA.web/Controllers/WeeklyMenuController.cs`
- Create: `QLBA.web/Views/WeeklyMenu/Index.cshtml`
- Create: `QLBA.web/Views/WeeklyMenu/Create.cshtml`
- Create: `QLBA.web/Views/WeeklyMenu/Edit.cshtml`
- Create: `QLBA.web/Views/WeeklyMenu/Print.cshtml`
- Create: `QLBA.Tests/WeeklyMenuServiceTests.cs`

**Interfaces:**
- Produces: `Task<ThucDonTuan> CreateWeekAsync(DateOnly weekStart, string userId)`.
- Produces: `Task UpdateWeekAsync(UpdateWeeklyMenuRequest request, string userId)`.
- Produces: `Task LockWeekAsync(int id, string userId)`.
- `UpdateWeeklyMenuRequest` chứa `ThucDonTuanId` và danh sách `UpdateMenuDayRequest`.

- [ ] **Step 1: Viết test đỏ tạo đủ 7 ngày và 3 buổi**

```csharp
[Fact]
public async Task CreateWeekAsync_CreatesSevenDaysAndThreeMeals()
{
    var week = await service.CreateWeekAsync(new DateOnly(2026, 11, 30), "user");
    Assert.Equal(new DateOnly(2026, 11, 30), week.TuNgay);
    Assert.Equal(new DateOnly(2026, 12, 6), week.DenNgay);
    Assert.Equal(7, week.Ngays.Count);
    Assert.All(week.Ngays, day => Assert.Equal(3, day.Buois.Count));
}
```

- [ ] **Step 2: Chạy test để xác nhận đỏ và cài service tối thiểu**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter WeeklyMenuServiceTests`

Expected trước khi code: FAIL; sau khi code: PASS.

- [ ] **Step 3: Viết test tuần bắt đầu phải là thứ Hai**

Nếu truyền thứ Ba, service ném `ArgumentException` với thông báo
`Tuần thực đơn phải bắt đầu vào thứ Hai.`

- [ ] **Step 4: Cài cập nhật món, số suất, ngày lễ và khóa**

Cập nhật xóa/ghép các dòng món trong transaction. Nếu `TrangThai = DaKhoa`,
ném `InvalidOperationException`.

- [ ] **Step 5: Tạo giao diện lập thực đơn**

Form chọn tuần, ngày lễ, mức tiền, số suất từng buổi và nhiều món cho từng
buổi. Nút khóa và link in xuất hiện đúng trạng thái.

- [ ] **Step 6: Commit**

```powershell
git add QLBA.web QLBA.Tests
git commit -m "feat(menu): add weekly menu workflow"
```

### Task 5: Bảng kê mua hàng và dự chi

**Files:**
- Create: `QLBA.web/Services/PurchasePlanService.cs`
- Create: `QLBA.web/ViewModels/PurchasePlanViewModels.cs`
- Create: `QLBA.web/Controllers/PurchasePlanController.cs`
- Create: `QLBA.web/Views/PurchasePlan/Index.cshtml`
- Create: `QLBA.web/Views/PurchasePlan/Details.cshtml`
- Create: `QLBA.web/Views/PurchasePlan/Print.cshtml`
- Create: `QLBA.Tests/PurchasePlanServiceTests.cs`

**Interfaces:**
- Produces: `Task<DuChiMuaHang> GenerateAsync(int weeklyMenuId, string userId)`.
- Produces: `Task LockAsync(int purchasePlanId, string userId)`.
- Consumes: `PurchasePlanCalculator` và `PriceResolutionService`.

- [ ] **Step 1: Viết test đỏ tạo bảng kê từ thực đơn**

Thực đơn hai buổi, mỗi buổi một món dùng cùng nguyên liệu. Kỳ vọng số lượng
bằng tổng định lượng nhân số suất; đơn giá lấy theo văn bản hội đồng.

- [ ] **Step 2: Cài service tổng hợp**

Đọc món của tất cả buổi, tạo `MenuMealInput`, gọi calculator, tra giá theo
ngày tương ứng và lưu `ChiTietDuChi`.

- [ ] **Step 3: Viết test thiếu giá**

Không có giá hội đồng thì đơn giá bằng 0, `ThanhTien` bằng 0 và ViewModel đặt
`HasMissingPrice = true`.

- [ ] **Step 4: Tạo giao diện xem, khóa và in**

Details hiển thị cảnh báo thiếu giá, tổng tiền và nút in. Chứng từ đã khóa
không có nút tạo lại.

- [ ] **Step 5: Chạy test**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj -c Release`

Expected: tất cả test PASS.

- [ ] **Step 6: Commit**

```powershell
git add QLBA.web QLBA.Tests
git commit -m "feat(menu): add purchase plan and cost estimate"
```

### Task 6: Bàn giao và kiểm thử cuối

**Files:**
- Create: `handoff/TranQuocCuong/README-BAN-GIAO.md`
- Create: `handoff/TranQuocCuong/QLBA.slnx`
- Create: `handoff/TranQuocCuong/QLBA.web/**`
- Create: `handoff/TranQuocCuong/QLBA.Tests/**`
- Modify: `QLBA.web/Views/Shared/_Sidebar.cshtml`

- [ ] **Step 1: Thêm menu món ăn, thực đơn tuần và bảng kê**

Hiển thị cho role quản trị và quản lý bếp.

- [ ] **Step 2: Chạy test và build Release**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj -c Release`

Run: `dotnet build QLBA.slnx -c Release`

Expected: test PASS; build `0 Warning`, `0 Error`.

- [ ] **Step 3: Chạy và kiểm tra route**

Đăng nhập `bep@qlba.local`; kiểm tra `/DishType`, `/Dish`, `/WeeklyMenu`,
`/PurchasePlan`.

- [ ] **Step 4: Tạo bản bàn giao**

Sao chép toàn bộ solution đã gồm module kho và thực đơn, loại `.git`, `bin`,
`obj`, `.vs`, file SQL/user local.

- [ ] **Step 5: Viết README**

README gồm: clone repository; copy nội dung thư mục bàn giao vào thư mục clone;
mở `QLBA.slnx`; chạy thử; mở GitHub Desktop; commit; push
`feature/quoc-cuong-menu`; gửi thông báo cho người tích hợp.

- [ ] **Step 6: Commit**

```powershell
git add handoff/TranQuocCuong QLBA.web/Views/Shared/_Sidebar.cshtml
git commit -m "feat(menu): package Cuong handoff"
```
