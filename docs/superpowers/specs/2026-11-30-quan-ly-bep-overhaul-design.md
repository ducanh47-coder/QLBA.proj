# Thiết kế tổng thể nghiệp vụ quản lý bếp ăn

## Mục tiêu

Hoàn thiện các luồng nghiệp vụ theo yêu cầu ngày 30/11/2026, giữ dữ liệu cũ,
không đưa SQL thô hoặc mã nguồn cũ vào hệ thống. Hệ thống dùng ASP.NET Core
MVC, EF Core, Identity và SQL Server hiện có.

## Ranh giới dữ liệu

- Quản trị hệ thống chỉ quản lý tài khoản, nhóm quyền, đơn vị và quyền chức
  năng. Tài khoản `QuanTri` không có quyền ghi dữ liệu nghiệp vụ.
- `QuanLyBep` quản lý toàn bộ dữ liệu nghiệp vụ.
- `TrucBanDonVi` xem và cập nhật chấm cơm, báo cáo trong đơn vị được gán.
- `ChiHuy` chỉ xem dashboard và báo cáo.
- Quyền chức năng được lưu theo cặp nhóm tài khoản - mã quyền. Menu và
  controller dùng cùng một nguồn quyền; chức năng không có quyền không được
  render.

## Ma trận quyền mặc định

| Chức năng | QuanTri | QuanLyBep | TrucBanDonVi | ChiHuy |
| --- | --- | --- | --- | --- |
| Quản trị hệ thống | Có | Không | Không | Không |
| Dashboard | Không | Có | Có | Có |
| Chấm cơm | Không | Có | Có | Không |
| Thanh toán | Không | Có | Không | Không |
| Thực đơn tuần | Không | Có | Không | Không |
| Kho, nhập, xuất, kiểm kê | Không | Có | Không | Không |
| Bảng kê mua hàng | Không | Có | Không | Không |
| Danh mục quân nhân, tiêu chuẩn, nguyên liệu, món | Không | Có | Không | Không |
| Báo cáo quân số và thu chi | Không | Có | Có | Có |

Quản trị hệ thống có thể bật/tắt từng quyền, trừ quyền quản trị hệ thống của
chính nhóm `QuanTri`.

## Chấm cơm tháng

- Mỗi kỳ tháng lưu một dòng cho mỗi quân nhân, ngày và bữa.
- Màn hình tháng là lưới quân nhân theo hàng, ngày theo cột; mỗi ngày có ba ô
  S/T/C. Mỗi hàng có tổng S/T/C và toàn kỳ.
- Khi tạo tháng, toàn bộ quân nhân đủ điều kiện được mặc định ăn. Tạo lại
  không nhân đôi dữ liệu.
- Bữa đã qua mốc bị khóa: sáng 06:00, trưa 11:00, chiều 17:30 theo
  `TimeProvider`. Mọi ngày trước hôm nay đều khóa.
- Bỏ tích bắt buộc lý do. Tích lại xóa lý do và ghi nhận người cập nhật.
- Lịch sử đơn vị lưu khoảng hiệu lực theo thời điểm. Quân nhân rời đơn vị chỉ
  hiện ô trước thời điểm rời; quân nhân mới chỉ hiện từ bữa kế tiếp sau thời
  điểm thêm vào danh sách.
- Tổng cuối mỗi ngày và tổng cá nhân được tính từ trạng thái `CoAn`.

## Thanh toán không ăn

- Khi tạo kỳ tháng, quân nhân thuộc đối tượng đóng tiền được tạo bản ghi thanh
  toán đã đóng đủ cho cả tháng.
- Kết sổ chỉ mở sau ngày cuối tháng.
- Quân nhân rời danh sách được kết sổ trong tháng tại thời điểm rời.
- Kết sổ lưu số tiền hoàn, thời điểm và người kết sổ; thao tác lặp lại là lỗi.

## Thực đơn tuần

- Danh sách thực đơn lọc theo tháng/năm.
- Trang mở thực đơn xếp ngày từ trên xuống. Mỗi ngày có cột trái chứa thứ,
  ngày tháng; cột phải chứa ba buổi S/T/C.
- Mỗi buổi có nhiều dòng món, nút thêm/xóa dòng. Khi tạo tuần, hệ thống đề
  xuất cơm tẻ cho cả ba buổi; sáng thêm 1 mặn, 1 rau, 1 canh; trưa và chiều
  thêm 3 mặn, 2 rau, 1 canh, 1 tráng miệng.
- Loại món có STT, mã, tên loại và nhóm buổi Sáng/Trưa/Chiều. Dữ liệu cũ
  không có nhóm buổi được hiểu là dùng cho cả ba buổi.

## Kho

- Phiếu nhập và xuất đều có bản nháp và xác nhận. Bản nháp không đổi tồn;
  xác nhận mới cập nhật tồn và giá bình quân.
- Danh sách phiếu hiển thị STT, mã, tổng giá, trạng thái và chi tiết.
- Đề xuất nhập dựa trên mức tồn tối thiểu. Gia vị có định mức tháng được đề
  xuất đủ cho tháng khi tạo phiếu đầu tháng.
- Đề xuất xuất dựa trên thực đơn ngày, công thức món và số suất ăn thực tế,
  giới hạn theo tồn hiện tại.
- Bảng kê mua hàng thuộc nhóm Nghiệp vụ, tạo lại được khi chưa khóa; nhu cầu
  trừ tồn hiện tại để ra lượng mua đề xuất.

## Dashboard và báo cáo

- Dashboard có biểu đồ cột cho suất ăn 7 ngày, vẫn có bảng số liệu và thuộc
  tính ARIA.
- Báo cáo quân số giữ tổng theo đơn vị và thêm dòng tổng hợp chung.
- Báo cáo thu chi tháng dùng tiền đóng, hoàn trả và chi phí kho đã xác nhận.
- Không hiển thị chức năng tồn kho theo nhóm.

## Danh mục

- Mã quân nhân tự sinh khi tạo mới theo đơn vị; tiểu đoàn dùng tiền tố `TĐ`.
- Đơn vị và tiêu chuẩn ăn lấy từ danh mục đang hoạt động.
- Tiêu chuẩn ăn có thao tác tạo mới; tiền hiển thị nhóm hàng nghìn bằng dấu
  chấm và hậu tố VNĐ.

## Kiểm thử

- Mỗi quy tắc có unit test chạy thật với EF Core InMemory; controller được
  kiểm tra qua service và render.
- POST đều có anti-forgery. Dữ liệu ngoài phạm vi trả 403 hoặc 404.
- Toàn bộ test pass, build Release không warning/error.
- Visual QA các route chính ở desktop 1440x1000 và mobile 390x844.

## Giả định

- Một kho đang hoạt động.
- Không quản lý lô chi tiết; tồn là số tổng hợp.
- Giờ bữa ăn cố định theo yêu cầu và dùng múi giờ của máy chủ ứng dụng.
- Định mức gia vị tháng là cấu hình trên nguyên liệu; nếu chưa nhập, hệ thống
  dùng mức tồn tối thiểu.
