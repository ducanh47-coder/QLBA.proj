# Đức Anh Core Business Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hoàn thiện các module thuộc Nguyễn Lê Đức Anh từ danh mục quân nhân đến chấm cơm, hoàn tiền và báo cáo quân số.

**Architecture:** Giữ ASP.NET Core MVC một project. Dữ liệu nghiệp vụ được lưu bằng EF Core; quy tắc tiền nằm trong service thuần để kiểm thử; controller chịu trách nhiệm xác thực phạm vi đơn vị và hiển thị Razor View.

**Tech Stack:** .NET 10, ASP.NET Core MVC, EF Core SQL Server, Identity, Bootstrap, xUnit.

**Spec:** `docs/duc-anh-business-rules.md`

## Global Constraints

- Role dùng chung; phạm vi dữ liệu xác định bằng `DonViId`.
- Tỷ lệ tiền bữa là 20/40/40.
- Không làm tròn đến từng đồng trong phép tính.
- Không tuyên bố hoàn thành nếu build, test hoặc luồng HTTP chưa đạt.

---

### Task 1: Domain schema, seed và migration

**Files:**
- Create: `QLBA.web/Models/TieuChuanAn.cs`
- Create: `QLBA.web/Models/QuanNhan.cs`
- Create: `QLBA.web/Models/KyChamCom.cs`
- Create: `QLBA.web/Models/ChamCom.cs`
- Create: `QLBA.web/Models/ThanhToanTienAn.cs`
- Create: `QLBA.web/Models/BaoCaoQuanSo.cs`
- Create: `QLBA.web/Models/BuoiAn.cs`
- Create: `QLBA.web/Models/LoaiDoiTuongAn.cs`
- Modify: `QLBA.web/Data/ApplicationDbContext.cs`
- Modify: `QLBA.web/Data/DbInitializer.cs`
- Test: build and migration smoke test

- [x] Viết model và quan hệ EF Core.
- [x] Seed tiêu chuẩn học viên 101.000 VNĐ, mức đóng cơ bản 72.000 VNĐ và hồ sơ quân nhân khởi tạo.
- [x] Tạo migration `DucAnhCoreBusiness`.
- [x] Chạy `dotnet ef database update`.
- [x] Chạy `dotnet build QLBA.slnx` và xác nhận 0 lỗi.

### Task 2: Quy tắc hoàn tiền có kiểm thử

**Files:**
- Create: `QLBA.web/Services/RefundCalculator.cs`
- Create: `QLBA.Tests/RefundCalculatorTests.cs`
- Create: `QLBA.Tests/QLBA.Tests.csproj`
- Modify: `QLBA.slnx`

- [ ] Viết test cho 5 ngày liên tục trả `5 × 101.000`.
- [ ] Chạy test, xác nhận đỏ vì service chưa tồn tại.
- [ ] Viết test cho 9 ngày liên tục trả `9 × 72.000`.
- [ ] Viết test cho hai đợt 4 ngày và 5 ngày trả `9 × 101.000`.
- [ ] Viết test cho cắt một bữa và ngày lễ.
- [ ] Cài đặt service tối thiểu để các test xanh.

### Task 3: Khởi tạo tháng và chấm nhanh

**Files:**
- Create: `QLBA.web/Services/MealAttendanceService.cs`
- Create: `QLBA.Tests/MealAttendanceServiceTests.cs`
- Create: `QLBA.web/ViewModels/AttendanceViewModels.cs`
- Create: `QLBA.web/Controllers/MealAttendanceController.cs`
- Create: `QLBA.web/Views/MealAttendance/Index.cshtml`
- Create: `QLBA.web/Views/MealAttendance/QuickMark.cshtml`

- [ ] Viết test khởi tạo tháng tạo đủ ba bữa mỗi ngày cho quân nhân đang hoạt động.
- [ ] Viết test chấm nhanh chỉ tác động đúng đơn vị và khoảng ngày.
- [ ] Viết test chặn sửa bữa sáng của ngày hiện tại khi báo từ buổi sáng.
- [ ] Cài đặt service và giao diện.
- [ ] Thêm link menu cho quản lý bếp và trực ban.

### Task 4: Danh mục quân nhân và tiêu chuẩn ăn

**Files:**
- Create: `QLBA.web/Controllers/PersonnelController.cs`
- Create: `QLBA.web/ViewModels/PersonnelViewModels.cs`
- Create: `QLBA.web/Views/Personnel/Index.cshtml`
- Create: `QLBA.web/Views/Personnel/Edit.cshtml`
- Create: `QLBA.web/Controllers/MealStandardController.cs`
- Create: `QLBA.web/Views/MealStandard/Index.cshtml`

- [ ] Danh sách quân nhân theo phạm vi đơn vị.
- [ ] Thêm, sửa, vô hiệu hóa quân nhân.
- [ ] Gán đối tượng ăn, mức đóng và tiêu chuẩn hưởng.
- [ ] Hiển thị tiêu chuẩn ăn và xác nhận calo Đạt/Chưa đạt.

### Task 5: Thanh toán không ăn

**Files:**
- Create: `QLBA.web/Services/PaymentService.cs`
- Create: `QLBA.Tests/PaymentServiceTests.cs`
- Create: `QLBA.web/ViewModels/PaymentViewModels.cs`
- Create: `QLBA.web/Controllers/PaymentController.cs`
- Create: `QLBA.web/Views/Payment/Index.cshtml`

- [ ] Tính số tiền phải đóng đầu tháng.
- [ ] Lưu thanh toán theo quân nhân/tháng.
- [ ] Tính hoàn tiền từ kết quả chấm cơm.
- [ ] Hiển thị chi tiết từng đợt cắt.

### Task 6: Báo cáo quân số

**Files:**
- Create: `QLBA.web/ViewModels/PersonnelReportViewModels.cs`
- Create: `QLBA.web/Controllers/ReportsController.cs`
- Create: `QLBA.web/Views/Reports/Personnel.cshtml`
- Modify: `QLBA.web/Views/Shared/_Sidebar.cshtml`

- [ ] Tổng hợp quân số theo ngày, tuần, tháng.
- [ ] Tổng hợp thành phần đối tượng ăn và số suất từng bữa.
- [ ] Lọc theo đơn vị và áp dụng phạm vi dữ liệu.
- [ ] Thêm màn hình báo cáo thu chi nền tảng để module kho nối vào.

### Task 7: Kiểm thử và bàn giao

- [ ] Chạy toàn bộ unit test.
- [ ] Chạy build Release.
- [ ] Kiểm thử HTTP cho quản trị, quản lý bếp, trực ban và chỉ huy.
- [ ] Kiểm tra giao diện desktop/mobile.
- [ ] Commit và push branch `feature/duc-anh-core`.
