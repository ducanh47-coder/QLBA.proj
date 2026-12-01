# Quản lý bếp ăn Overhaul Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hoàn thiện phân quyền, chấm cơm tháng, thanh toán, thực đơn, kho, báo cáo và danh mục theo yêu cầu ngày 30/11/2026.

**Architecture:** EF Core lưu ma trận quyền và lịch sử đơn vị; Identity phát permission claim; service sở hữu quy tắc khóa bữa, kết sổ, đề xuất và sinh mã; controller mỏng; Razor và JavaScript hiển thị lưới/biểu đồ.

**Tech Stack:** .NET 10, ASP.NET Core MVC, EF Core 10, SQL Server, Identity, Razor, Bootstrap, xUnit, EF Core InMemory.

**Spec:** `docs/superpowers/specs/2026-11-30-quan-ly-bep-overhaul-design.md`

## Global Constraints

- Bảo toàn change dirty và phần handoff hiện có.
- Chỉ commit phần Đức Anh; phần Tuấn Anh/Cường chỉ đóng gói handoff.
- Không commit `.git`, `bin`, `obj`, `.vs`, database, credential.
- Mọi POST có anti-forgery.
- Không hiển thị chức năng ngoài quyền.
- Chỉ báo hoàn thành sau khi chạy lại test, build và visual QA.

---

### Task 1: Ma trận quyền và quản trị hệ thống

**Files:** `Models/QuyenChucNang.cs`, `Models/QuyenVaiTro.cs`, `Models/AppPermissions.cs`, `Services/PermissionService.cs`, `Services/ApplicationUserClaimsPrincipalFactory.cs`, `Controllers/SystemController.cs`, `ViewModels/SystemViewModels.cs`, `Views/System/*.cshtml`, `Views/Shared/_Sidebar.cshtml`, `Program.cs`, `Data/ApplicationDbContext.cs`, `Data/DbInitializer.cs`, `QLBA.Tests/PermissionServiceTests.cs`.

**Interfaces:** `Task<IReadOnlySet<string>> GetPermissionsAsync(string userId)`, `bool HasPermission(this ClaimsPrincipal, string)`, `Task SetRolePermissionAsync(string role, string permission, bool enabled)`.

- [ ] Viết test đỏ cho QuanTri chỉ có quyền hệ thống, QuanLyBep có dữ liệu nghiệp vụ, TrucBanDonVi có chấm cơm báo cáo, ChiHuy chỉ xem.
- [ ] Chạy test để xác nhận đỏ.
- [ ] Thêm bảng quyền, seed ma trận, phát permission claim và policy động.
- [ ] Thêm tạo tài khoản, đổi quyền nhóm, tạo đơn vị trong `/System`.
- [ ] Ẩn menu theo permission; chạy test và build.

### Task 2: Chấm cơm tháng và lịch sử đơn vị

**Files:** `Models/LichSuQuanNhanDonVi.cs`, `Models/LichSuThamGiaAn.cs`, `Services/MealAttendanceService.cs`, `Services/MealEligibilityService.cs`, `Controllers/MealAttendanceController.cs`, `ViewModels/MealAttendanceViewModels.cs`, `Views/MealAttendance/Index.cshtml`, `Views/MealAttendance/_MonthGrid.cshtml`, `wwwroot/js/site.js`, `wwwroot/css/site.css`, tests.

**Interfaces:** `Task<MealMonthGridViewModel> GetMonthGridAsync(int year, int month, int? donViId)`, `Task UpdateMealAsync(UpdateMealRequest request, ReporterSnapshot reporter, int? donViId)`, `MealLockResult GetLock(DateOnly date, BuoiAn meal, DateTime now)`.

- [ ] Viết test đỏ cho mốc 06:00, 11:00, 17:30 và dữ liệu ngày cũ.
- [ ] Viết test đỏ cho tổng ngày, tổng cá nhân và lý do khi bỏ tích.
- [ ] Viết test đỏ cho quân nhân mới/rời đơn vị theo khoảng hiệu lực.
- [ ] Thêm schema, service và endpoint cập nhật một bữa.
- [ ] Dựng lưới tháng, checkbox, modal lý do, tổng ngày và tổng cá nhân.
- [ ] Chạy test và build.

### Task 3: Thanh toán đầu tháng và kết sổ

**Files:** `Models/ThanhToanTienAn.cs`, `Services/PaymentService.cs`, `Services/MealAttendanceService.cs`, `Controllers/PaymentController.cs`, `ViewModels/PaymentViewModels.cs`, `Views/Payment/Index.cshtml`, tests.

**Interfaces:** `Task EnsureMonthlyPaymentsAsync(int year, int month)`, `Task<ThanhToanTienAn> SettleAsync(int paymentId, DateOnly settledDate, string userId)`.

- [ ] Viết test đỏ tự tạo khoản đã đóng đủ khi tạo tháng.
- [ ] Viết test đỏ chặn kết sổ trước cuối tháng.
- [ ] Viết test đỏ cho phép kết sổ khi quân nhân đã rời đơn vị.
- [ ] Thêm trường kết sổ, UI xác nhận và chạy test/build.

### Task 4: Thực đơn tuần và loại món

**Files:** `Models/LoaiMonAn.cs`, `Services/WeeklyMenuService.cs`, `Controllers/WeeklyMenuController.cs`, `Controllers/DishTypeController.cs`, `ViewModels/WeeklyMenuViewModels.cs`, `ViewModels/DishViewModels.cs`, `Views/WeeklyMenu/*.cshtml`, `Views/DishType/*.cshtml`, tests.

**Interfaces:** `CreateWeekAsync` tự gắn món gợi ý; `WeeklyMenuMealViewModel.SelectedDishIds` giữ tương thích.

- [ ] Viết test đỏ lọc thực đơn theo tháng/năm.
- [ ] Viết test đỏ số món gợi ý theo từng buổi và cơm tẻ cả ba buổi.
- [ ] Thêm nhóm buổi cho loại món.
- [ ] Dựng bố cục ngày dọc, buổi dọc, dòng món thêm/xóa bằng JavaScript.
- [ ] Chạy test/build.

### Task 5: Nháp/xác nhận nhập kho, xuất kho và bảng kê

**Files:** `Services/InventoryService.cs`, `Services/StockDocumentSuggestionService.cs`, `Controllers/StockImportController.cs`, `Controllers/StockIssueController.cs`, `Controllers/PurchasePlanController.cs`, `ViewModels/StockDocumentViewModels.cs`, `Views/StockImport/*.cshtml`, `Views/StockIssue/*.cshtml`, `Views/PurchasePlan/*.cshtml`, `Services/PurchasePlanService.cs`, tests.

**Interfaces:** `CreateImportDraftAsync`, `ConfirmImportAsync`, `CreateIssueDraftAsync`, `ConfirmIssueAsync`, `GetImportSuggestionsAsync`, `GetIssueSuggestionsAsync(DateOnly date)`.

- [ ] Viết test đỏ bản nháp không đổi tồn và xác nhận chỉ đổi tồn một lần.
- [ ] Viết test đỏ đề xuất gia vị tháng.
- [ ] Viết test đỏ đề xuất xuất theo thực đơn và suất ăn.
- [ ] Cập nhật controller, form, danh sách, chi tiết và in phiếu.
- [ ] Chuyển bảng kê sang Nghiệp vụ, thêm tạo lại khi chưa khóa.
- [ ] Chạy test/build.

### Task 6: Dashboard, báo cáo và giá hội đồng

**Files:** `Views/Home/Index.cshtml`, `wwwroot/css/site.css`, `Controllers/ReportsController.cs`, `Views/Reports/Personnel.cshtml`, `Controllers/CouncilPriceController.cs`, `ViewModels/InventoryCatalogViewModels.cs`, `Views/CouncilPrice/Index.cshtml`, tests.

**Interfaces:** `DashboardDayViewModel` giữ nguyên; báo cáo có dòng `Tổng cộng`; giá có danh sách hiện hành theo nguyên liệu.

- [ ] Thêm biểu đồ cột 7 ngày có bảng dữ liệu và nhãn ARIA.
- [ ] Thêm dòng tổng hợp chung, bỏ liên kết tồn kho nhóm.
- [ ] Thêm bảng giá cập nhật theo nguyên liệu.
- [ ] Chạy test/build.

### Task 7: Quân nhân, tiêu chuẩn ăn và danh mục món

**Files:** `Services/PersonnelCodeService.cs`, `Services/MealAttendanceService.cs`, `Controllers/PersonnelController.cs`, `Controllers/MealStandardController.cs`, `ViewModels/PersonnelViewModels.cs`, `ViewModels/MealStandardViewModels.cs`, `Views/Personnel/Edit.cshtml`, `Views/MealStandard/*.cshtml`, `Views/DishType/Index.cshtml`, `Data/DbInitializer.cs`, tests.

**Interfaces:** `Task<string> GenerateAsync(int donViId)`, `MealStandardController.Create`.

- [ ] Viết test đỏ mã tự sinh theo đơn vị và tiền tố TĐ.
- [ ] Viết test đỏ tạo tiêu chuẩn ăn mới.
- [ ] Cập nhật giao diện mã auto, tiền VNĐ không thập phân, cột loại món.
- [ ] Chạy test/build.

### Task 8: Migration, QA và bàn giao

**Files:** migration mới, `README.md`, handoff, `handoff/SHA256SUMS.txt`.

- [ ] Tạo và áp dụng migration cục bộ.
- [ ] Chạy toàn bộ test và build Release.
- [ ] Render desktop/mobile các route chính; kiểm tra console/network.
- [ ] Chỉ commit file Đức Anh; đóng gói phần Tuấn Anh/Cường thành ZIP.
- [ ] Giải nén ZIP, test và build độc lập.
