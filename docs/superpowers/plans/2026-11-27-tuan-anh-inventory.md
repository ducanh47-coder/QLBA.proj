# Dương Tuấn Anh Inventory Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hoàn thiện module kho theo văn bản giá hội đồng, xuất kho và đóng gói một solution độc lập cho Dương Tuấn Anh.

**Architecture:** ASP.NET Core MVC dùng EF Core SQL Server. Controller điều phối form, service xử lý giá hội đồng, bình quân gia quyền và chi phí; mọi quy tắc tiền có unit test.

**Tech Stack:** .NET 10, ASP.NET Core MVC, EF Core 10, SQL Server Express, Identity, Razor, Bootstrap, xUnit.

**Spec:** `docs/superpowers/specs/2026-11-27-team-handoff-design.md`

## Global Constraints

- Chỉ một kho đang hoạt động.
- Không quản lý lô chi tiết.
- Đơn giá nhập lấy từ văn bản hội đồng giá có hiệu lực tại ngày nhập.
- Giá vốn xuất kho là bình quân gia quyền.
- Chi phí mặc định: chất đốt 5%, gia vị 3%, vệ sinh 0,35%.
- Ba tỷ lệ chi phí phải sửa được tại `/ExpenseSettings`.
- Không cho xuất vượt tồn hoặc sửa chứng từ đã khóa.
- Chỉ `QuanTri` và `QuanLyBep` được ghi dữ liệu.

---

### Task 1: Domain kho và cấu hình chi phí

**Files:**
- Create: `QLBA.web/Models/DonViTinh.cs`
- Create: `QLBA.web/Models/NhaCungCap.cs`
- Create: `QLBA.web/Models/NguyenLieu.cs`
- Create: `QLBA.web/Models/Kho.cs`
- Create: `QLBA.web/Models/VanBanGia.cs`
- Create: `QLBA.web/Models/GiaHoiDong.cs`
- Create: `QLBA.web/Models/CauHinhChiPhiBep.cs`
- Create: `QLBA.web/Models/PhieuNhapKho.cs`
- Create: `QLBA.web/Models/ChiTietNhapKho.cs`
- Create: `QLBA.web/Models/PhieuXuatKho.cs`
- Create: `QLBA.web/Models/ChiTietXuatKho.cs`
- Create: `QLBA.web/Models/TrangThaiChungTu.cs`
- Modify: `QLBA.web/Data/ApplicationDbContext.cs`
- Modify: `QLBA.web/Data/DbInitializer.cs`

**Interfaces:**
- Produces: `NguyenLieu.SoLuongTon`, `NguyenLieu.GiaBinhQuan`, `NguyenLieu.MucTonToiThieu`.
- Produces: `CauHinhChiPhiBep.TyLeChatDot`, `TyLeGiaVi`, `TyLeVeSinh`.
- Produces: `VanBanGia.NgayHieuLuc`, `GiaHoiDong.NguyenLieuId`, `DonGia`.

- [ ] **Step 1: Tạo model và cấu hình quan hệ**

```csharp
public enum TrangThaiChungTu
{
    Nhap = 0,
    DaKhoa = 1
}

public class ChiTietNhapKho
{
    public int Id { get; set; }
    public int PhieuNhapKhoId { get; set; }
    public PhieuNhapKho? PhieuNhapKho { get; set; }
    public int NguyenLieuId { get; set; }
    public NguyenLieu? NguyenLieu { get; set; }
    public decimal SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public DateOnly? HanSuDung { get; set; }
    public decimal ThanhTien => SoLuong * DonGia;
}
```

Áp dụng `HasPrecision(18, 3)` cho số lượng và `HasPrecision(18, 2)` cho tiền.

- [ ] **Step 2: Build và sửa toàn bộ lỗi model**

Run: `dotnet build QLBA.slnx -c Release`

Expected: `0 Error`.

- [ ] **Step 3: Seed đơn vị tính, kho, cấu hình chi phí và dữ liệu khởi tạo**

Seed các đơn vị `kg`, `g`, `lít`, `ml`, `bó`, `quả`, `hộp`; một kho `KHO-TT`;
cấu hình chi phí 5/3/0,35; một văn bản giá, ba nguyên liệu và tồn ban đầu.

- [ ] **Step 4: Tạo migration**

Run: `dotnet ef migrations add TuanAnhInventory --project QLBA.web --startup-project QLBA.web`

Expected: migration nằm trong `QLBA.web/Data/Migrations`.

- [ ] **Step 5: Commit**

```powershell
git add QLBA.web/Models QLBA.web/Data
git commit -m "feat(inventory): add inventory domain"
```

### Task 2: Giá hội đồng và chi phí có kiểm thử

**Files:**
- Create: `QLBA.web/Services/PriceResolutionService.cs`
- Create: `QLBA.web/Services/InventoryCostService.cs`
- Create: `QLBA.Tests/PriceResolutionServiceTests.cs`
- Create: `QLBA.Tests/InventoryCostServiceTests.cs`

**Interfaces:**
- Produces: `Task<decimal> PriceResolutionService.GetPriceAsync(int ingredientId, DateOnly date, CancellationToken cancellationToken = default)`.
- Produces: `InventoryCostResult InventoryCostService.Calculate(decimal issueValue, CauHinhChiPhiBep config)`.
- Produces: `InventoryCostResult(decimal IssueValue, decimal FuelCost, decimal SpiceCost, decimal HygieneCost, decimal TotalCost)`.

- [ ] **Step 1: Viết test đỏ cho giá hiệu lực**

```csharp
[Fact]
public async Task GetPriceAsync_UsesLatestDocumentEffectiveOnDate()
{
    var price = await service.GetPriceAsync(1, new DateOnly(2026, 12, 1));
    Assert.Equal(125_000m, price);
}
```

Tạo hai văn bản giá hiệu lực `01/11/2026` và `01/12/2026`; ngày cần tra phải trả
giá của văn bản tháng 12.

- [ ] **Step 2: Chạy test và xác nhận đỏ**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter PriceResolutionServiceTests`

Expected: FAIL vì service chưa tồn tại.

- [ ] **Step 3: Cài service giá tối thiểu**

Truy vấn `GiaHoiDong` có `NgayHieuLuc <= date`, sắp xếp giảm dần và lấy bản ghi
đầu tiên. Ném `InvalidOperationException` với thông báo tiếng Việt nếu không có.

- [ ] **Step 4: Viết test đỏ cho chi phí**

```csharp
[Fact]
public void Calculate_AddsConfiguredKitchenExpenses()
{
    var config = new CauHinhChiPhiBep
    {
        TyLeChatDot = 5m,
        TyLeGiaVi = 3m,
        TyLeVeSinh = 0.35m
    };

    var result = service.Calculate(10_000_000m, config);

    Assert.Equal(500_000m, result.FuelCost);
    Assert.Equal(300_000m, result.SpiceCost);
    Assert.Equal(35_000m, result.HygieneCost);
    Assert.Equal(10_835_000m, result.TotalCost);
}
```

- [ ] **Step 5: Cài `InventoryCostService` và chạy test**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter InventoryCostServiceTests`

Expected: PASS.

- [ ] **Step 6: Commit**

```powershell
git add QLBA.web/Services QLBA.Tests
git commit -m "feat(inventory): resolve council prices and kitchen costs"
```

### Task 3: Nhập kho, xuất kho và tồn kho

**Files:**
- Create: `QLBA.web/Services/InventoryService.cs`
- Create: `QLBA.Tests/InventoryServiceTests.cs`

**Interfaces:**
- Produces: `Task<PhieuNhapKho> CreateImportAsync(NhapKhoRequest request, CancellationToken cancellationToken = default)`.
- Produces: `Task<PhieuXuatKho> CreateIssueAsync(XuatKhoRequest request, CancellationToken cancellationToken = default)`.
- `NhapKhoRequest` chứa ngày, nhà cung cấp, người giao, người nhận và danh sách `NhapKhoLineRequest`.
- `XuatKhoRequest` chứa ngày, người nhận, mục đích và danh sách `XuatKhoLineRequest`.

- [ ] **Step 1: Viết test đỏ cho bình quân gia quyền**

```csharp
[Fact]
public async Task CreateImportAsync_RecomputesWeightedAveragePrice()
{
    await SeedStockAsync(quantity: 10m, averagePrice: 100_000m);
    await CreateImportAsync(quantity: 10m, unitPrice: 200_000m);

    var ingredient = await ReloadIngredientAsync();
    Assert.Equal(20m, ingredient.SoLuongTon);
    Assert.Equal(150_000m, ingredient.GiaBinhQuan);
}
```

- [ ] **Step 2: Viết test đỏ chặn xuất vượt tồn**

```csharp
[Fact]
public async Task CreateIssueAsync_RejectsQuantityAboveStock()
{
    await SeedStockAsync(quantity: 2m, averagePrice: 100_000m);

    var action = () => CreateIssueAsync(quantity: 3m);

    await Assert.ThrowsAsync<InvalidOperationException>(action);
}
```

- [ ] **Step 3: Chạy test để xác nhận đỏ**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter InventoryServiceTests`

Expected: FAIL vì service chưa có.

- [ ] **Step 4: Cài đặt nhập và xuất kho trong một transaction**

Nhập kho lấy đơn giá qua `PriceResolutionService`, cộng tồn, cập nhật bình quân.
Xuất kho dùng giá bình quân hiện tại, trừ tồn, lưu giá vốn vào chi tiết.
Nếu bất kỳ dòng nào lỗi thì rollback toàn bộ transaction.

- [ ] **Step 5: Chạy toàn bộ test**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj`

Expected: tất cả test PASS.

- [ ] **Step 6: Commit**

```powershell
git add QLBA.web/Services/InventoryService.cs QLBA.Tests/InventoryServiceTests.cs
git commit -m "feat(inventory): add stock import and issue services"
```

### Task 4: Danh mục và cấu hình

**Files:**
- Create: `QLBA.web/ViewModels/InventoryCatalogViewModels.cs`
- Create: `QLBA.web/Controllers/SupplierController.cs`
- Create: `QLBA.web/Controllers/IngredientController.cs`
- Create: `QLBA.web/Controllers/CouncilPriceController.cs`
- Create: `QLBA.web/Controllers/ExpenseSettingsController.cs`
- Create: `QLBA.web/Views/Supplier/Index.cshtml`
- Create: `QLBA.web/Views/Supplier/Edit.cshtml`
- Create: `QLBA.web/Views/Ingredient/Index.cshtml`
- Create: `QLBA.web/Views/Ingredient/Edit.cshtml`
- Create: `QLBA.web/Views/CouncilPrice/Index.cshtml`
- Create: `QLBA.web/Views/CouncilPrice/Edit.cshtml`
- Create: `QLBA.web/Views/ExpenseSettings/Index.cshtml`

**Interfaces:**
- Consumes: entity models từ Task 1.
- Produces: route `/Supplier`, `/Ingredient`, `/CouncilPrice`, `/ExpenseSettings`.

- [ ] **Step 1: Viết controller theo pattern `[Authorize(Policy = AppPolicies.CanManageData)]`**

GET danh sách trả ViewModel; GET `Edit(id)` trả form; POST kiểm tra
`ModelState`, lưu và dùng `TempData["SuccessMessage"]`.

- [ ] **Step 2: Tạo Razor View dùng `content-card`, `page-heading`, `app-table`**

Form cấu hình chi phí có ba ô số, quyền quản lý, hiển thị người và thời điểm
cập nhật gần nhất.

- [ ] **Step 3: Build**

Run: `dotnet build QLBA.slnx -c Release`

Expected: `0 Warning`, `0 Error`.

- [ ] **Step 4: Commit**

```powershell
git add QLBA.web/Controllers QLBA.web/ViewModels QLBA.web/Views
git commit -m "feat(inventory): add price and catalog screens"
```

### Task 5: Phiếu nhập, phiếu xuất và dashboard

**Files:**
- Create: `QLBA.web/ViewModels/StockDocumentViewModels.cs`
- Create: `QLBA.web/ViewModels/InventoryViewModels.cs`
- Create: `QLBA.web/Controllers/StockImportController.cs`
- Create: `QLBA.web/Controllers/StockIssueController.cs`
- Create: `QLBA.web/Controllers/InventoryController.cs`
- Create: `QLBA.web/Views/StockImport/Index.cshtml`
- Create: `QLBA.web/Views/StockImport/Create.cshtml`
- Create: `QLBA.web/Views/StockImport/Details.cshtml`
- Create: `QLBA.web/Views/StockIssue/Index.cshtml`
- Create: `QLBA.web/Views/StockIssue/Create.cshtml`
- Create: `QLBA.web/Views/StockIssue/Details.cshtml`
- Create: `QLBA.web/Views/Inventory/Index.cshtml`

**Interfaces:**
- Consumes: `InventoryService`, `InventoryCostService`.
- Produces: khóa chứng từ bằng POST `Lock(id)`.
- Produces: chứng từ khóa có nút `In phiếu` mở chế độ `window.print()`.

- [ ] **Step 1: Tạo action danh sách, tạo, chi tiết, khóa**

`Create` POST gọi service; bắt `InvalidOperationException` và hiển thị lỗi trên
form. `Lock` kiểm tra quyền, đổi trạng thái và không cho tạo lại.

- [ ] **Step 2: Tạo giao diện nhập nhiều dòng**

Dùng ba dòng mặc định, nút JavaScript thêm dòng, mỗi dòng chọn nguyên liệu,
nhập số lượng và hạn sử dụng. Giá hiển thị theo văn bản hội đồng sau khi chọn
ngày.

- [ ] **Step 3: Tạo dashboard**

Hiển thị tổng giá trị tồn, số nguyên liệu dưới mức tối thiểu, các lần nhập hết
hạn trong 30 ngày và tổng chi phí xuất kho tháng hiện tại.

- [ ] **Step 4: Chạy build và kiểm tra route**

Run: `dotnet build QLBA.slnx -c Release`

Expected: `0 Error`.

- [ ] **Step 5: Commit**

```powershell
git add QLBA.web QLBA.Tests
git commit -m "feat(inventory): add stock documents and dashboard"
```

### Task 6: Bàn giao và kiểm thử cuối

**Files:**
- Create: `handoff/DuongTuanAnh/README-BAN-GIAO.md`
- Create: `handoff/DuongTuanAnh/QLBA.slnx`
- Create: `handoff/DuongTuanAnh/QLBA.web/**`
- Create: `handoff/DuongTuanAnh/QLBA.Tests/**`
- Modify: `QLBA.web/Views/Shared/_Sidebar.cshtml`

- [ ] **Step 1: Thêm menu Kho, giá hội đồng và cấu hình chi phí**

Hiển thị cho role quản trị và quản lý bếp.

- [ ] **Step 2: Chạy test và build Release**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj -c Release`

Run: `dotnet build QLBA.slnx -c Release`

Expected: test PASS; build `0 Warning`, `0 Error`.

- [ ] **Step 3: Chạy ứng dụng và kiểm tra HTTP**

Đăng nhập `bep@qlba.local`; kiểm tra `/Inventory`, `/CouncilPrice`,
`/ExpenseSettings`, `/Supplier`, `/Ingredient`, `/StockImport`, `/StockIssue`.

- [ ] **Step 4: Tạo bản bàn giao**

Sao chép source nhưng loại `.git`, `bin`, `obj`, `.vs`, file SQL/user local.

- [ ] **Step 5: Viết README theo đúng quy trình**

README gồm: cài .NET 10 và Visual Studio; clone repo; copy toàn bộ nội dung thư
mục bàn giao vào thư mục clone; mở `QLBA.slnx`; chạy database; đăng nhập; mở
GitHub Desktop; commit; push `feature/tuan-anh-inventory`; báo lại người tích hợp.

- [ ] **Step 6: Commit**

```powershell
git add handoff/DuongTuanAnh QLBA.web/Views/Shared/_Sidebar.cshtml
git commit -m "feat(inventory): package Tuan Anh handoff"
```
