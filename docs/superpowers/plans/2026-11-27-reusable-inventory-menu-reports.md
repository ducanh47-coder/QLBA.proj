# Reusable Inventory, Menu and Reports Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Bổ sung dashboard bảy ngày, báo cáo tồn kho theo nhóm, kiểm kê kho, gợi ý mua hàng và sao chép bảng giá, đồng thời giữ đúng ranh giới commit giữa ba thành viên.

**Architecture:** ASP.NET Core MVC giữ controller mỏng, service chứa truy vấn và quy tắc nghiệp vụ, ViewModel/Razor chịu trách nhiệm trình bày. Phần Đức Anh được commit trước; phần Tuấn Anh và Cường được thêm sau và chỉ đóng gói handoff.

**Tech Stack:** .NET 10, ASP.NET Core MVC, EF Core 10, SQL Server Express, Identity, Razor, Bootstrap, xUnit, EF Core InMemory.

**Spec:** `docs/superpowers/specs/2026-11-27-reusable-inventory-menu-reports-design.md`

## Global Constraints

- Chỉ một kho đang hoạt động.
- Không quản lý lô chi tiết.
- Chỉ `QuanTri` và `QuanLyBep` được ghi dữ liệu kiểm kê và giá.
- Chỉ commit các file thuộc phần Đức Anh.
- Không commit thay đổi thuộc Tuấn Anh và Cường.
- Không commit database, credential, `bin`, `obj` hoặc `.vs`.
- Mọi POST dùng anti-forgery token.
- Build Release phải có 0 warning và 0 error.

---

### Task 1: Dashboard bảy ngày của Đức Anh

**Files:**
- Create: `QLBA.web/Services/DashboardReportService.cs`
- Modify: `QLBA.web/Models/DashboardViewModel.cs`
- Modify: `QLBA.web/Controllers/HomeController.cs`
- Modify: `QLBA.web/Program.cs`
- Modify: `QLBA.web/Views/Home/Index.cshtml`
- Modify: `QLBA.web/wwwroot/css/site.css`
- Test: `QLBA.Tests/DashboardReportServiceTests.cs`

**Interfaces:**
- Produces: `Task<IReadOnlyList<DashboardDayViewModel>> GetSevenDayTrendAsync(DateOnly endDate, int? donViId, CancellationToken cancellationToken = default)`.
- Produces: `DashboardDayViewModel(DateOnly Date, int PersonnelCount, int BreakfastServings, int LunchServings, int DinnerServings, int ChangeFromPreviousDay)`.

- [ ] **Step 1: Viết test đỏ cho đủ bảy ngày và ngày thiếu dữ liệu**

```csharp
[Fact]
public async Task GetSevenDayTrendAsync_FillsMissingDaysWithZero()
{
    await using var context = CreateContext();
    context.BaoCaoQuanSos.Add(new BaoCaoQuanSo
    {
        Ngay = new DateOnly(2026, 11, 27),
        TongQuanSo = 120,
        SoSuatSang = 100,
        SoSuatTrua = 120,
        SoSuatChieu = 90,
        NguoiBaoCao = "Trực ban",
        TenDonViSnapshot = "Trung tâm",
        NguoiTaoId = "user"
    });
    await context.SaveChangesAsync();

    var result = await new DashboardReportService(context)
        .GetSevenDayTrendAsync(new DateOnly(2026, 11, 27), null);

    Assert.Equal(7, result.Count);
    Assert.Equal(new DateOnly(2026, 11, 21), result[0].Date);
    Assert.Equal(120, result[^1].PersonnelCount);
    Assert.Equal(0, result[^2].PersonnelCount);
}
```

- [ ] **Step 2: Chạy test để xác nhận đỏ**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter DashboardReportServiceTests`

Expected: FAIL vì `DashboardReportService` chưa tồn tại.

- [ ] **Step 3: Cài service truy vấn và tạo đủ bảy ngày**

```csharp
var startDate = endDate.AddDays(-6);
var query = _context.BaoCaoQuanSos.AsNoTracking()
    .Where(x => x.Ngay >= startDate && x.Ngay <= endDate);

if (donViId.HasValue)
{
    query = query.Where(x => x.DonViId == donViId.Value);
}

var rows = await query
    .GroupBy(x => x.Ngay)
    .Select(group => new
    {
        Date = group.Key,
        PersonnelCount = group.Sum(x => x.TongQuanSo),
        Breakfast = group.Sum(x => x.SoSuatSang),
        Lunch = group.Sum(x => x.SoSuatTrua),
        Dinner = group.Sum(x => x.SoSuatChieu)
    })
    .ToListAsync(cancellationToken);
```

- [ ] **Step 4: Chạy test dashboard**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter DashboardReportServiceTests`

Expected: PASS.

- [ ] **Step 5: Viết test phạm vi đơn vị**

```csharp
var scoped = await service.GetSevenDayTrendAsync(
    new DateOnly(2026, 11, 27),
    donViId: 2);

Assert.Equal(35, scoped[^1].PersonnelCount);
```

- [ ] **Step 6: Chạy test và cập nhật HomeController**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter DashboardReportServiceTests`

Expected: PASS.

`HomeController` lấy đơn vị từ `User.GetDonViId()` khi
`!User.CanViewAllData()`, gán `DashboardViewModel.SevenDayTrend`, rồi đăng ký
`DashboardReportService` trong `Program.cs`.

- [ ] **Step 7: Dựng phần hiển thị bảy ngày**

`Home/Index.cshtml` có bảng bảy ngày với cột ngày, quân số, sáng, trưa, chiều,
chênh lệch. Thêm `trend-positive`, `trend-negative`, `trend-flat` trong
`site.css`; bảng dùng `mobile-stack-table`.

- [ ] **Step 8: Chạy build và toàn bộ test phần Đức Anh**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter "DashboardReportServiceTests|InventoryReportServiceTests"`

Run: `dotnet build QLBA.slnx -c Release`

Expected: test PASS; build 0 warning, 0 error.

- [ ] **Step 9: Commit riêng phần dashboard của Đức Anh**

```powershell
git add QLBA.web/Services/DashboardReportService.cs QLBA.web/Models/DashboardViewModel.cs QLBA.web/Controllers/HomeController.cs QLBA.web/Program.cs QLBA.web/Views/Home/Index.cshtml QLBA.web/wwwroot/css/site.css QLBA.Tests/DashboardReportServiceTests.cs
git commit -m "feat(reports): add seven-day personnel dashboard"
```

### Task 2: Báo cáo tồn kho theo nhóm của Đức Anh

**Files:**
- Create: `QLBA.web/Services/InventoryReportService.cs`
- Create: `QLBA.web/ViewModels/InventoryReportViewModels.cs`
- Create: `QLBA.web/Views/Reports/Inventory.cshtml`
- Modify: `QLBA.web/Controllers/ReportsController.cs`
- Modify: `QLBA.web/Program.cs`
- Modify: `QLBA.web/Views/Reports/Personnel.cshtml`
- Modify: `QLBA.web/Views/Shared/_Sidebar.cshtml`
- Modify: `QLBA.web/wwwroot/css/site.css`
- Test: `QLBA.Tests/InventoryReportServiceTests.cs`

**Interfaces:**
- Produces: `Task<InventoryGroupReportViewModel> GetAsync(string? groupName, bool lowStockOnly, CancellationToken cancellationToken = default)`.
- Produces: `InventoryGroupRowViewModel.Name`, `IngredientCount`, `LowStockCount`, `TotalValue`, `Ingredients`.

- [ ] **Step 1: Viết test đỏ cho nhóm trống và tổng giá trị**

```csharp
[Fact]
public async Task GetAsync_GroupsBlankCategoryAndSumsStockValue()
{
    await using var context = CreateContext();
    context.NguyenLieus.AddRange(
        new NguyenLieu
        {
            MaNguyenLieu = "A",
            TenNguyenLieu = "Gạo",
            NhomNguyenLieu = null,
            SoLuongTon = 10m,
            GiaBinhQuan = 20_000m,
            IsActive = true
        },
        new NguyenLieu
        {
            MaNguyenLieu = "B",
            TenNguyenLieu = "Muối",
            NhomNguyenLieu = "",
            SoLuongTon = 2m,
            GiaBinhQuan = 5_000m,
            IsActive = true
        });
    await context.SaveChangesAsync();

    var result = await new InventoryReportService(context)
        .GetAsync(null, false);

    var group = Assert.Single(result.Groups);
    Assert.Equal("Chưa phân nhóm", group.Name);
    Assert.Equal(210_000m, group.TotalValue);
}
```

- [ ] **Step 2: Chạy test để xác nhận đỏ**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter InventoryReportServiceTests`

Expected: FAIL vì service và ViewModel chưa tồn tại.

- [ ] **Step 3: Cài service và ViewModel gom nhóm**

```csharp
var normalizedGroup = string.IsNullOrWhiteSpace(groupName)
    ? null
    : groupName.Trim();
var items = await _context.NguyenLieus.AsNoTracking()
    .Include(x => x.DonViTinh)
    .Where(x => x.IsActive)
    .OrderBy(x => x.NhomNguyenLieu)
    .ThenBy(x => x.TenNguyenLieu)
    .ToListAsync(cancellationToken);
```

- [ ] **Step 4: Chạy test tồn kho**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter InventoryReportServiceTests`

Expected: PASS.

- [ ] **Step 5: Viết test lọc dưới mức tối thiểu**

```csharp
var result = await service.GetAsync(null, lowStockOnly: true);

Assert.All(
    result.Groups.SelectMany(x => x.Ingredients),
    item => Assert.True(item.IsLowStock));
```

- [ ] **Step 6: Thêm action và giao diện báo cáo**

`ReportsController.Inventory(string? groupName, bool lowStockOnly)` gọi service.
View có bộ lọc nhóm, checkbox chỉ hiện mặt hàng yếu, thẻ tổng, bảng theo nhóm
và trạng thái.

- [ ] **Step 7: Thêm liên kết báo cáo**

`Personnel.cshtml` có nút `Báo cáo tồn kho`.
`_Sidebar.cshtml` giữ `Reports` active cho cả `Personnel`, `Finance`, `Inventory`.

- [ ] **Step 8: Chạy kiểm thử và build**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj`

Run: `dotnet build QLBA.slnx -c Release`

Expected: tất cả test PASS; build 0 warning, 0 error.

- [ ] **Step 9: Commit riêng phần báo cáo tồn kho của Đức Anh**

```powershell
git add QLBA.web/Services/InventoryReportService.cs QLBA.web/ViewModels/InventoryReportViewModels.cs QLBA.web/Views/Reports/Inventory.cshtml QLBA.web/Controllers/ReportsController.cs QLBA.web/Program.cs QLBA.web/Views/Reports/Personnel.cshtml QLBA.web/Views/Shared/_Sidebar.cshtml QLBA.web/wwwroot/css/site.css QLBA.Tests/InventoryReportServiceTests.cs
git commit -m "feat(reports): add inventory grouped report"
```

### Task 3: Kiểm kê kho của Tuấn Anh, không commit

**Files:**
- Create: `QLBA.web/Models/PhieuKiemKe.cs`
- Create: `QLBA.web/Models/ChiTietKiemKe.cs`
- Create: `QLBA.web/Models/TrangThaiKiemKe.cs`
- Create: `QLBA.web/Services/StockCountService.cs`
- Create: `QLBA.web/ViewModels/StockCountViewModels.cs`
- Create: `QLBA.web/Controllers/StockCountController.cs`
- Create: `QLBA.web/Views/StockCount/Index.cshtml`
- Create: `QLBA.web/Views/StockCount/Create.cshtml`
- Create: `QLBA.web/Views/StockCount/Edit.cshtml`
- Create: `QLBA.web/Views/StockCount/Details.cshtml`
- Modify: `QLBA.web/Data/ApplicationDbContext.cs`
- Modify: `QLBA.web/Data/InventoryModelConfiguration.cs`
- Modify: `QLBA.web/Program.cs`
- Modify: `QLBA.web/Views/Shared/_Sidebar.cshtml`
- Create: migration stock count
- Test: `QLBA.Tests/StockCountServiceTests.cs`

**Interfaces:**
- Produces: `CreateDraftAsync(CreateStockCountRequest, string, CancellationToken)`.
- Produces: `UpdateDraftAsync(int, IReadOnlyCollection<StockCountLineRequest>, string, CancellationToken)`.
- Produces: `ConfirmAsync(int, string, CancellationToken)`.
- Produces: `PhieuKiemKe.ChenhLech`, `PhieuKiemKe.TongChenhLechTang`, `PhieuKiemKe.TongChenhLechGiam`.

- [ ] **Step 1: Viết test đỏ phiếu nháp không đổi tồn**

```csharp
[Fact]
public async Task CreateDraftAsync_DoesNotChangeCurrentStock()
{
    await using var context = await SeedAsync(quantity: 10m);
    var service = new StockCountService(context);

    await service.CreateDraftAsync(
        new CreateStockCountRequest(
            new DateOnly(2026, 11, 27),
            "Thủ kho",
            null,
            [new StockCountLineRequest(1, 8m)]),
        "user");

    Assert.Equal(10m, (await context.NguyenLieus.SingleAsync()).SoLuongTon);
}
```

- [ ] **Step 2: Chạy test để xác nhận đỏ**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter StockCountServiceTests`

Expected: FAIL vì model/service chưa tồn tại.

- [ ] **Step 3: Tạo model, cấu hình EF và service tạo nháp**

Số phiếu dùng `KK-yyyyMMdd-NNN`; chi tiết lưu snapshot tồn sổ và số thực tế;
toàn bộ nằm trong transaction.

- [ ] **Step 4: Viết test xác nhận điều chỉnh**

```csharp
var document = await service.CreateDraftAsync(request, "user");
await service.ConfirmAsync(document.Id, "user");

var ingredient = await context.NguyenLieus.SingleAsync();
Assert.Equal(8m, ingredient.SoLuongTon);
Assert.Equal(TrangThaiKiemKe.DaXacNhan, document.TrangThai);
Assert.NotNull(document.ConfirmedAt);
```

- [ ] **Step 5: Cài xác nhận và chặn xác nhận lần hai**

`ConfirmAsync` kiểm tra trạng thái, cập nhật `SoLuongTon`, đặt người/thời điểm
xác nhận và lưu transaction. Phiếu đã xác nhận ném
`InvalidOperationException("Phiếu kiểm kê đã được xác nhận.")`.

- [ ] **Step 6: Chạy test kiểm kê**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter StockCountServiceTests`

Expected: PASS.

- [ ] **Step 7: Tạo giao diện kiểm kê**

Index hiển thị số phiếu, ngày, trạng thái, tổng lệch tăng/giảm.
Create/Edit hiển thị bảng nguyên liệu, đơn vị, tồn sổ, số thực tế.
Details khóa nhập và có nút `Xác nhận điều chỉnh`.

- [ ] **Step 8: Tạo migration và kiểm thử**

Run: `dotnet ef migrations add TuanAnhStockCount --project QLBA.web --startup-project QLBA.web`

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj`

Run: `dotnet build QLBA.slnx -c Release`

Expected: migration tạo mới; test PASS; build 0 warning, 0 error.

- [ ] **Step 9: Giữ thay đổi ngoài commit**

Không chạy `git add` hoặc `git commit` cho bất kỳ đường dẫn Task 3.

### Task 4: Sao chép bảng giá hội đồng của Tuấn Anh, không commit

**Files:**
- Modify: `QLBA.web/ViewModels/InventoryCatalogViewModels.cs`
- Modify: `QLBA.web/Controllers/CouncilPriceController.cs`
- Modify: `QLBA.web/Views/CouncilPrice/Index.cshtml`
- Modify: `QLBA.web/Views/CouncilPrice/Edit.cshtml`
- Modify: `QLBA.web/wwwroot/css/site.css`
- Test: controller-independent copy behavior through existing validation

**Interfaces:**
- Produces: route `/CouncilPrice/Copy/{id}`.
- Produces: hidden `SourceDocumentId` trong `CouncilPriceEditViewModel`.

- [ ] **Step 1: Thêm action Copy nạp dữ liệu nguồn**

GET `Copy(int id)` trả `CouncilPriceEditViewModel`:

```csharp
Id = 0,
SourceDocumentId = source.Id,
SoVanBan = $"{source.SoVanBan}-COPY",
CoQuanBanHanh = source.CoQuanBanHanh,
NgayBanHanh = today,
NgayHieuLuc = today,
TieuDe = $"Sao chép {source.TieuDe}",
Lines = source.GiaChiTiets.Select(...)
```

- [ ] **Step 2: Hiển thị thao tác sao chép**

`CouncilPrice/Index.cshtml` thêm nút `Sao chép` cho từng dòng.

- [ ] **Step 3: Giữ nguyên POST hiện có**

POST `Edit` nhận các dòng đã nạp, chạy lại toàn bộ validation trùng số văn bản,
ngày hiệu lực và đơn giá, rồi tạo `VanBanGia` mới. Không sửa văn bản nguồn.

- [ ] **Step 4: Chạy kiểm thử và build**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj`

Run: `dotnet build QLBA.slnx -c Release`

Expected: test PASS; build 0 warning, 0 error.

- [ ] **Step 5: Giữ thay đổi ngoài commit**

Không chạy `git add` hoặc `git commit` cho bất kỳ đường dẫn Task 4.

### Task 5: Gợi ý mua hàng của Cường, không commit

**Files:**
- Create: `QLBA.web/Services/StockPurchaseRecommendationService.cs`
- Create: `QLBA.web/ViewModels/PurchasePlanDetailsViewModels.cs`
- Modify: `QLBA.web/Controllers/PurchasePlanController.cs`
- Modify: `QLBA.web/Views/PurchasePlan/Details.cshtml`
- Modify: `QLBA.web/Views/PurchasePlan/Print.cshtml`
- Test: `QLBA.Tests/StockPurchaseRecommendationServiceTests.cs`

**Interfaces:**
- Produces: `IReadOnlyList<StockPurchaseRecommendation> Calculate(IEnumerable<PurchaseRequirement> requirements, IReadOnlyDictionary<int, decimal> currentStock)`.
- Produces: `StockPurchaseRecommendation(int IngredientId, decimal RequiredQuantity, decimal CurrentStock, decimal RecommendedQuantity)`.

- [ ] **Step 1: Viết test đỏ nhu cầu trừ tồn**

```csharp
[Fact]
public void Calculate_SubtractsStockAndNeverReturnsNegative()
{
    var service = new StockPurchaseRecommendationService();
    var result = service.Calculate(
        [new PurchaseRequirement(1, 10m), new PurchaseRequirement(2, 2m)],
        new Dictionary<int, decimal> { [1] = 3m, [2] = 5m });

    Assert.Equal(7m, result.Single(x => x.IngredientId == 1).RecommendedQuantity);
    Assert.Equal(0m, result.Single(x => x.IngredientId == 2).RecommendedQuantity);
}
```

- [ ] **Step 2: Chạy test để xác nhận đỏ**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter StockPurchaseRecommendationServiceTests`

Expected: FAIL vì service chưa tồn tại.

- [ ] **Step 3: Cài phép tính gợi ý**

```csharp
var stock = currentStock.GetValueOrDefault(requirement.IngredientId);
var recommended = Math.Max(0m, requirement.Quantity - stock);
```

- [ ] **Step 4: Chạy test**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj --filter StockPurchaseRecommendationServiceTests`

Expected: PASS.

- [ ] **Step 5: Nạp tồn kho vào Details**

Controller đọc id nguyên liệu từ `plan.ChiTiets`, truy vấn
`NguyenLieus.SoLuongTon`, gọi service, tạo ViewModel gồm plan và gợi ý.

- [ ] **Step 6: Cập nhật Details và Print**

Details hiển thị nhu cầu, tồn, đề xuất mua, thành tiền dự kiến và trạng thái.
Print giữ các cột nhu cầu và đề xuất mua nhưng bỏ nút tương tác.

- [ ] **Step 7: Chạy kiểm thử và build**

Run: `dotnet test QLBA.Tests/QLBA.Tests.csproj`

Run: `dotnet build QLBA.slnx -c Release`

Expected: test PASS; build 0 warning, 0 error.

- [ ] **Step 8: Giữ thay đổi ngoài commit**

Không chạy `git add` hoặc `git commit` cho bất kỳ đường dẫn Task 5.

### Task 6: Đóng gói handoff Tuấn Anh và Cường

**Files:**
- Modify: `handoff/DuongTuanAnh/**`
- Modify: `handoff/TranQuocCuong/**`
- Modify: `handoff/DuongTuanAnh-source.zip`
- Modify: `handoff/TranQuocCuong-source.zip`
- Modify: `handoff/SHA256SUMS.txt`

**Interfaces:**
- Consumes: source tree sau Task 3, Task 4 và Task 5.
- Produces: hai solution độc lập, ZIP và checksum mới.

- [ ] **Step 1: Đồng bộ source handoff**

Tuấn Anh nhận nền tảng + kho + kiểm kê + sao chép giá.
Cường nhận toàn bộ các phần trên + thực đơn + gợi ý mua hàng.

- [ ] **Step 2: Cập nhật README bàn giao**

Mô tả route mới, dữ liệu khởi tạo và quy trình commit branch tương ứng.

- [ ] **Step 3: Nén lại hai gói**

Loại `.git`, `bin`, `obj`, `.vs`, database và file cấu hình cá nhân.

- [ ] **Step 4: Tính lại SHA-256**

Run:

```powershell
Get-FileHash .\DuongTuanAnh-source.zip -Algorithm SHA256
Get-FileHash .\TranQuocCuong-source.zip -Algorithm SHA256
```

Expected: giá trị mới khớp `SHA256SUMS.txt`.

- [ ] **Step 5: Xác minh đóng gói**

Giải nén tạm mỗi ZIP vào `%TEMP%`, chạy:

```powershell
dotnet test QLBA.Tests/QLBA.Tests.csproj -c Release
dotnet build QLBA.slnx -c Release
```

Expected: test PASS; build 0 warning, 0 error.

- [ ] **Step 6: Xác nhận Git chỉ chứa commit Đức Anh**

Run: `git status --short`

Expected: thay đổi Tuấn Anh, Cường, handoff và tài liệu kế hoạch vẫn chưa
được commit.
