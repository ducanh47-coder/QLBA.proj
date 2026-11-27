# QLBA - Quản lý bếp ăn Quân đội

Phần mềm quản lý bếp ăn phục vụ Trung tâm huấn luyện 125.

## Công nghệ

- ASP.NET Core MVC và Razor View.
- Entity Framework Core Code First.
- ASP.NET Core Identity.
- SQL Server Express.
- Bootstrap 5.

## Chức năng nền tảng đã hoàn thành

- Solution MVC một project, giao diện desktop và mobile dùng chung.
- Kết nối SQL Server qua EF Core.
- Migration khởi tạo database.
- Đăng nhập, đăng xuất, khóa tài khoản khi nhập sai nhiều lần.
- Bốn role: `QuanTri`, `QuanLyBep`, `TrucBanDonVi`, `ChiHuy`.
- Phân quyền theo role và phạm vi đơn vị qua `DonViId`.
- Dữ liệu nền gồm bốn đơn vị và bảy tài khoản kiểm thử.
- Trang cấu hình nền tảng chỉ dành cho `QuanTri` và `QuanLyBep`.
- Trang từ chối truy cập cho tài khoản không đủ quyền.
- Danh mục quân nhân, đối tượng ăn và tiêu chuẩn tiền ăn.
- Khởi tạo tháng chấm cơm, mặc định ăn đủ ba bữa.
- Chấm nhanh theo khoảng ngày, cắt cơm có lý do và lưu thông tin người báo.
- Thanh toán tiền ăn đầu tháng.
- Tính hoàn tiền theo các đợt cắt cơm liên tiếp.
- Báo cáo quân số theo khoảng ngày và báo cáo thu chi tạm tính.

## Chạy project

Yêu cầu máy đã cài:

- Visual Studio có workload **ASP.NET and web development**.
- .NET 10 SDK.
- SQL Server Express với instance `.\SQLEXPRESS`.

Kiểm tra và khởi động SQL Server:

```powershell
Get-Service -Name 'MSSQL$SQLEXPRESS'
Start-Service -Name 'MSSQL$SQLEXPRESS'
```

Restore và build:

```powershell
dotnet restore QLBA.slnx
dotnet build QLBA.slnx
```

Cập nhật database nếu cần:

```powershell
dotnet ef database update --project QLBA.web
```

Chạy kiểm thử nghiệp vụ:

```powershell
dotnet test QLBA.Tests/QLBA.Tests.csproj
```

Chạy ứng dụng:

```powershell
dotnet run --project QLBA.web --launch-profile https
```

Mở `https://localhost:7241`.

Ứng dụng tự chạy migration và seed dữ liệu nền khi khởi động. Database mặc
định có tên `QLBA`, kết nối bằng Windows Authentication.

## Tài khoản kiểm thử

Mật khẩu chung: `Qlba@2026`.

- `admin@qlba.local`: quản trị hệ thống.
- `bep@qlba.local`: quản lý bếp.
- `trucban.trungtam@qlba.local`: trực ban Trung tâm.
- `trucban.vebinh@qlba.local`: trực ban Đại đội vệ binh.
- `trucban.he1@qlba.local`: trực ban Hệ 1.
- `trucban.tb1@qlba.local`: trực ban Tiểu đoàn 1.
- `chihuy@qlba.local`: chỉ huy.

Các tài khoản trên chỉ phục vụ phát triển và demo. Phải đổi mật khẩu trước khi
triển khai thực tế.

## Cấu trúc chính

```text
QLBA.slnx
QLBA.web/
├── Controllers/
├── Data/
│   └── Migrations/
├── Models/
├── Services/
├── Views/
│   ├── Account/
│   ├── Home/
│   ├── Shared/
│   └── System/
└── wwwroot/
```

Quy tắc nghiệp vụ chi tiết nằm tại
`docs/duc-anh-business-rules.md`. Trạng thái bàn giao của phần Đức Anh nằm tại
`docs/duc-anh-handoff.md`.

## Quy ước phân quyền

- `QuanTri`: quản trị kỹ thuật, tài khoản và cấu hình.
- `QuanLyBep`: quản lý dữ liệu và nghiệp vụ bếp.
- `TrucBanDonVi`: gửi dữ liệu thuộc đơn vị được gán trong `DonViId`.
- `ChiHuy`: tra cứu và xem báo cáo.

Không tạo role riêng cho từng đơn vị. Role xác định loại chức năng; `DonViId`
giới hạn dữ liệu mà tài khoản được phép truy cập.

## Kiểm thử nhanh

1. Chưa đăng nhập, mở `/` phải chuyển đến `/Account/Login`.
2. Đăng nhập `admin@qlba.local`, mở `/System` phải xem được cấu hình.
3. Đăng nhập `trucban.tb1@qlba.local`, mở `/System` phải bị từ chối.
4. Thu nhỏ cửa sổ, nút menu phải mở được sidebar.
5. Build phải có `0 Error(s)`.
