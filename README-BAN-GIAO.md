# Bàn giao module kho - Dương Tuấn Anh

Source được đóng gói ngày 01/12/2026 từ solution QLBA tích hợp. Gói có thể chạy
độc lập và đã gồm nền tảng, phân quyền, dashboard, chấm cơm, kho và thực đơn.

Nếu chưa quen với máy tính hoặc lập trình, mở
`HUONG-DAN-NGUOI-MOI.md`, sau đó bấm đúp `KIEM-TRA.bat` và
`CHAY-UNGDUNG.bat`.

## Phần kho đã hoàn thiện

- Danh mục nhà cung cấp, nguyên liệu, đơn vị tính và định mức gia vị tháng.
- Bảng giá hội đồng hiện hành theo từng nguyên liệu.
- Phiếu nhập kho hai bước `Lưu nháp` -> `Xác nhận nhập kho`.
- Phiếu xuất kho hai bước `Lưu nháp` -> `Xác nhận xuất kho`.
- Đề xuất nhập theo mức tồn tối thiểu; gia vị được bổ sung theo tháng.
- Đề xuất xuất theo thực đơn ngày, công thức món và số suất ăn thực tế.
- Kiểm kê kho nháp, xác nhận điều chỉnh tồn và lưu lịch sử.
- Sao chép bảng giá hội đồng kỳ trước.
- Danh sách phiếu có STT, mã phiếu, tổng giá, trạng thái, chi tiết và in phiếu.
- Phân quyền data-driven; chức năng không được cấp quyền sẽ không hiển thị.
- Dashboard biểu đồ và giao diện login desktop/mobile đã hoàn thiện.

## Dữ liệu kèm theo

- 69 nguyên liệu có giá thị trường tham khảo.
- 69 món ăn và công thức định lượng theo suất.
- Thực đơn hai tuần: `23/11/2026 - 29/11/2026` và
  `30/11/2026 - 06/12/2026`.
- Công cụ tái tạo dữ liệu mẫu cho `23/11/2026 - 06/12/2026`, gồm chấm cơm,
  báo cáo quân số, phiếu nhập/xuất, kiểm kê và bảng kê mua hàng.
- Giá và định lượng chỉ dùng để kiểm thử; phải đối chiếu báo giá, hóa đơn thực
  tế trước khi vận hành chính thức.

## Kiểm chứng bàn giao

- Unit test hiện tại: `92/92` pass.
- Build Release: `0 warning`, `0 error`.
- Không chứa `.git`, `bin`, `obj`, `.vs`, database hoặc thông tin đăng nhập.
- Đây là source working tree tích hợp. Commit `c55df15` của bàn giao cũ chưa
  có trên remote đã kiểm tra; không coi gói này là checkout của commit đó.
- Xem mục 13 của `HANDOFF-STATUS-20261201.md` để biết trạng thái tiếp nhận.

## Chạy và kiểm tra

```powershell
dotnet restore QLBA.slnx
dotnet test QLBA.Tests/QLBA.Tests.csproj -c Release
dotnet build QLBA.slnx -c Release
dotnet run --project QLBA.web
```

Mật khẩu khởi tạo do quản trị viên bàn giao riêng. Không đưa mật khẩu, token
hoặc file cấu hình cá nhân vào commit.

Màn hình chính:

- `/Inventory`
- `/StockImport`
- `/StockIssue`
- `/StockCount`
- `/CouncilPrice`
- `/Ingredient`
- `/PurchasePlan`
- `/MealAttendance`
- `/Reports/Personnel`

Nếu cần tái tạo dữ liệu vận hành trên database hiện tại:

```powershell
dotnet run -c Release --project tools/QLBA.OperationalSeed/QLBA.OperationalSeed.csproj
```

Công cụ seed là idempotent trong phạm vi `23/11/2026 - 06/12/2026`.
Gói source không chứa database; cần chạy công cụ này để tái tạo dữ liệu.
Nếu đã có dữ liệu vận hành, sao lưu database trước khi chạy công cụ.

## Quy trình đưa lên branch

1. Clone repository chung.
2. Tạo và chuyển sang nhánh `feature/tuan-anh-inventory`.
3. Sao chép toàn bộ nội dung thư mục bàn giao vào thư mục repository.
4. Mở `QLBA.slnx`, chạy test và build.
5. Commit riêng phần kho/kiểm kê/giá hội đồng và push nhánh của Tuấn Anh.
6. Không commit lẫn thay đổi của Đức Anh hoặc Cường.
