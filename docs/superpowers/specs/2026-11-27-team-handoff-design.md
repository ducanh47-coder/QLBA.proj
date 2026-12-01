# Thiết kế bàn giao module Cường và Tuấn Anh

## Mục tiêu

Hoàn thiện hai module còn lại của hệ thống quản lý bếp ăn và đóng gói thành
hai bản source độc lập để hai thành viên có thể mở bằng Visual Studio, chạy
thử và đưa lên repository GitHub của nhóm.

## Phạm vi bàn giao

Tạo hai thư mục:

```text
handoff/DuongTuanAnh/
handoff/TranQuocCuong/
```

Mỗi thư mục chứa solution `QLBA.slnx`, project web, project test và
`README-BAN-GIAO.md`. Hai thư mục không chứa `.git`, `bin`, `obj`, file cấu
hình cá nhân, mật khẩu hoặc dữ liệu SQL Server.

Bản của Dương Tuấn Anh gồm nền tảng hiện có và module kho. Bản của Trần Quốc
Cường gồm nền tảng, module kho và module thực đơn; điều này giúp cả hai
solution chạy độc lập. Khi đưa lên GitHub, nhánh kho được xử lý trước, nhánh
thực đơn được tạo từ nhánh kho đã cập nhật.

Hai thành viên sẽ clone repository của nhóm, sao chép toàn bộ nội dung thư mục
bàn giao vào thư mục clone, chạy thử bằng Visual Studio rồi commit và push.
README phải mô tả quy trình này bằng các bước dành cho người không chuyên.

## Kiến trúc chung

- Giữ ASP.NET Core MVC một project.
- Dùng EF Core SQL Server và Identity hiện có.
- Quy tắc tính toán nằm trong service độc lập có unit test.
- Controller kiểm tra dữ liệu đầu vào, phân quyền và điều phối service.
- Razor View dùng Bootstrap và các thành phần giao diện sẵn có.
- Mọi thay đổi schema nằm trong migration riêng của từng module.

## Module kho - Dương Tuấn Anh

### Danh mục

- `DonViTinh`: mã, tên, cho phép số lẻ.
- `NhaCungCap`: mã, tên, người liên hệ, điện thoại, địa chỉ, trạng thái.
- `NguyenLieu`: mã, tên, đơn vị tính, nhóm nguyên liệu, mức tồn tối thiểu,
  trạng thái.
- `Kho`: hệ thống chỉ dùng một kho đang hoạt động.

### Nhập kho

- `PhieuNhapKho` lưu ngày nhập, nhà cung cấp, số phiếu, người giao, người
  nhận, trạng thái và người tạo.
- `ChiTietNhapKho` lưu nguyên liệu, số lượng, đơn giá tại thời điểm nhập và
  hạn sử dụng.
- Đơn giá nhập được lấy từ bảng giá của hội đồng giá đang có hiệu lực tại ngày
  nhập; người lập phiếu không tự nhập giá tùy ý.
- Giá được chụp lại vào chi tiết phiếu nhập để bảo toàn chứng từ khi bảng giá
  sau đó thay đổi.
- Tổng tiền phiếu được tính từ số lượng nhân đơn giá.
- Sau khi ghi phiếu, tồn kho tăng và giá bình quân gia quyền của nguyên liệu
  được cập nhật.

### Văn bản giá hội đồng

- `VanBanGia` lưu số văn bản, cơ quan ban hành, ngày ban hành, ngày hiệu lực,
  tiêu đề và trạng thái.
- `GiaHoiDong` lưu đơn giá của từng nguyên liệu trong một văn bản giá.
- Một văn bản có thể thay thế văn bản trước; hệ thống áp dụng văn bản có ngày
  hiệu lực mới nhất không lớn hơn ngày nhập kho.
- Không cho tạo phiếu nhập nếu nguyên liệu chưa có giá hội đồng còn hiệu lực.
- Màn hình `/CouncilPrice` hỗ trợ nhập văn bản, bảng giá và xem lịch sử.

### Xuất kho

- `PhieuXuatKho` lưu ngày xuất, người nhận, mục đích, trạng thái và người tạo.
- `ChiTietXuatKho` lưu nguyên liệu, số lượng và giá vốn bình quân tại thời
  điểm xuất.
- Không cho xuất vượt số lượng tồn.
- Giá trị xuất kho bằng tổng số lượng xuất nhân giá vốn bình quân.

### Hạn sử dụng và cảnh báo

- Không quản lý lô chi tiết.
- Mỗi dòng nhập kho lưu hạn sử dụng.
- Dashboard hiển thị nguyên liệu dưới mức tồn tối thiểu và các lần nhập sắp
  hết hạn trong 30 ngày.

### Chi phí bếp

Tỷ lệ mặc định:

- Chất đốt: 5%.
- Gia vị: 3%.
- Vệ sinh và dụng cụ cấp dưỡng: 0,35%.

Các tỷ lệ này được tính trên tổng giá trị xuất kho trong kỳ. Module cung cấp
service trả về tổng chi phí để báo cáo thu chi sử dụng.

Quản trị viên hoặc quản lý bếp được sửa các tỷ lệ tại
`/ExpenseSettings`. Cấu hình lưu người cập nhật và thời điểm cập nhật; lịch sử
báo cáo vẫn dùng tỷ lệ đã áp dụng khi báo cáo được lập.

### Màn hình

- `/Inventory`: tổng quan tồn kho và cảnh báo.
- `/CouncilPrice`: văn bản giá và bảng giá của hội đồng giá.
- `/ExpenseSettings`: cấu hình tỷ lệ chất đốt, gia vị và vệ sinh.
- `/Supplier`: danh mục nhà cung cấp.
- `/Ingredient`: danh mục nguyên liệu.
- `/StockImport`: danh sách, tạo, xem, khóa và in phiếu nhập.
- `/StockIssue`: danh sách, tạo, xem, khóa và in phiếu xuất.

## Module thực đơn - Trần Quốc Cường

### Danh mục món ăn

- `LoaiMonAn`: món chính, món mặn, món xào, canh, rau, tráng miệng.
- `MonAn`: mã món, tên món, loại món và trạng thái.
- `NguyenLieuMonAn`: định lượng nguyên liệu cho một suất của món.

### Thực đơn tuần

- `ThucDonTuan` có tuần bắt đầu là thứ Hai, tuần kết thúc là Chủ nhật, trạng
  thái nháp/khóa và người lập.
- `ThucDonNgay` đại diện cho một ngày trong tuần.
- `ThucDonBuoi` đại diện cho sáng, trưa hoặc chiều.
- `MonAnTrongBuoi` cho phép chọn nhiều món trong cùng một buổi.
- Mỗi buổi lưu số suất dự kiến; giao diện gợi ý số suất từ dữ liệu chấm cơm
  nếu đã có, đồng thời cho quản lý sửa.
- Ngày lễ được đánh dấu trên `ThucDonNgay`; có thể nhập mức tiền trên một
  người và thay đổi danh sách món riêng cho ngày đó.
- Thực đơn đã khóa không được sửa và có thể in.

### Dự chi và bảng kê mua hàng

- `DuChiMuaHang` thuộc một tuần thực đơn.
- Nhu cầu từng nguyên liệu bằng tổng định lượng món ăn nhân số suất dự kiến.
- Giá dự kiến lấy từ giá hội đồng có hiệu lực tại ngày mua dự kiến; nếu chưa
  có giá thì để bằng 0 và hiển thị cảnh báo.
- `ChiTietDuChi` lưu số lượng cần mua, đơn vị, giá dự kiến và thành tiền.
- Bảng kê có thể xem, khóa và in nhưng giữ đơn giản, không tạo đơn mua hàng.

### Màn hình

- `/Dish`: danh mục món ăn và công thức.
- `/DishType`: danh mục loại món.
- `/WeeklyMenu`: danh sách thực đơn tuần.
- `/WeeklyMenu/Create`: lập tuần mới.
- `/WeeklyMenu/Edit`: chọn món, số suất, ngày lễ và khóa thực đơn.
- `/PurchasePlan`: xem và in bảng kê mua hàng.

## Phân quyền

- `QuanTri` và `QuanLyBep` được xem và quản lý toàn bộ dữ liệu hai module.
- Các role còn lại không được tạo hoặc sửa phiếu kho, thực đơn và dự chi.
- Chỉ người có quyền quản lý mới được khóa dữ liệu.
- Mọi action ghi dữ liệu dùng anti-forgery token ở cấp form.

## Xử lý lỗi

- Không tìm thấy dữ liệu trả `404`.
- Dữ liệu không hợp lệ dùng `ModelState` và thông báo tiếng Việt.
- Xuất vượt tồn kho, sửa dữ liệu đã khóa và tạo trùng tuần/thực đơn trả lỗi
  nghiệp vụ rõ ràng.
- Xóa cứng không được hỗ trợ; danh mục dùng trạng thái hoạt động.

## Kiểm thử

- Unit test giá bình quân gia quyền và giá trị xuất kho.
- Unit test chặn xuất vượt tồn.
- Unit test cộng các khoản chất đốt, gia vị và vệ sinh.
- Unit test tổng hợp nguyên liệu từ nhiều món và nhiều buổi.
- Unit test ngày lễ và mức tiền riêng.
- Unit test không sửa thực đơn hoặc phiếu đã khóa.
- Build Release không cảnh báo.
- Chạy toàn bộ test.
- Chạy ứng dụng, đăng nhập và kiểm tra các route chính.
- Kiểm tra giao diện desktop và mobile.

## Giả định được chốt

- Một kho duy nhất và không quản lý lô.
- Giá vốn dùng bình quân gia quyền sau mỗi lần nhập.
- Gia vị dùng 3% theo yêu cầu nghiệp vụ ban đầu; cả ba tỷ lệ chi phí được
  chỉnh trong màn hình cấu hình.
- Đơn giá mua là giá của văn bản hội đồng giá có hiệu lực tại ngày nhập.
- Số suất dự kiến do quản lý bếp xác nhận, không tự chốt thay dữ liệu chấm
  cơm.
- Thực đơn được lập trước tuần áp dụng nhưng hệ thống cho phép chọn bất kỳ
  tuần nào trong tương lai gần để kiểm tra vận hành.
