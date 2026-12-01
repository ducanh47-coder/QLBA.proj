# Bàn giao phần Nguyễn Lê Đức Anh

## Đã hoàn thành

- Danh mục quân nhân và tiêu chuẩn ăn.
- Khởi tạo kỳ chấm cơm tháng với ba bữa mặc định cho mỗi quân nhân.
- Chấm nhanh theo một khoảng ngày.
- Cắt cơm và cho ăn lại theo từng bữa.
- Lưu lý do, thời điểm, họ tên, cấp bậc, chức vụ và đơn vị người báo.
- Chặn thay đổi bữa sáng của ngày hiện tại khi thao tác trước 12 giờ.
- Phân quyền và lọc dữ liệu theo đơn vị.
- Ghi nhận tiền ăn đầu tháng cho đối tượng đóng tiền.
- Tính hoàn tiền cho các đợt cắt cơm dưới 7 ngày, từ 7 ngày và nhiều đợt rời.
- Giao báo cáo quân số thường xuyên/đột xuất và tổng hợp theo khoảng ngày.
- Báo cáo thu chi tạm tính từ tiền đóng và tiền hoàn.
- Unit test cho tỷ lệ bữa ăn, hoàn tiền, chấm cơm, phạm vi đơn vị và thanh toán.
- Visual QA desktop/mobile cho các màn hình mới.

### Bổ sung 30/11/2026

- Ma trận quyền theo bốn nhóm tài khoản; menu và trang đều kiểm tra permission.
- Quản trị hệ thống chỉ được tạo tài khoản, phân quyền và tạo đơn vị.
- Lưới chấm cơm tháng S/T/C, tổng theo ngày và cá nhân, khóa theo mốc bữa ăn.
- Lịch sử đơn vị của quân nhân; quân nhân mới bắt đầu từ bữa kế tiếp, quân nhân
  rời danh sách được cắt từ bữa kế tiếp và giữ dữ liệu cũ.
- Thanh toán tự động đầu tháng và kết sổ cuối tháng/rời danh sách.
- Dashboard biểu đồ, báo cáo quân số có tổng hợp chung.
- Mã quân nhân tự sinh theo đơn vị; tiểu đoàn dùng tiền tố `TĐ`.
- Tạo tiêu chuẩn ăn mới và định dạng tiền `72.000 VNĐ`.
- Bộ dữ liệu khởi tạo có 68 nguyên liệu, 69 món/công thức và thực đơn đủ bảy ngày.
- Bổ sung hai tiêu chuẩn tham chiếu Thông tư 48/2026/TT-BQP với năng lượng
  4.630 và 4.860 kcal/ngày; tiền ăn là giá ước tính từ định lượng chuẩn và giá
  thị trường tham khảo.
- Hồ sơ quân nhân khởi tạo dùng họ tên vận hành và mã tự sinh theo đơn vị.

## Hợp đồng bàn giao cho module kho

Module kho cần cung cấp tổng chi phí xuất kho theo tháng, bao gồm:

- Giá trị nguyên liệu đã xuất.
- Chất đốt 5%.
- Gia vị 3%.
- Vệ sinh và dụng cụ cấp dưỡng 0,35%.

Báo cáo thu chi hiện có trường `PendingExpenseTotal`. Khi module kho hoàn
thiện, gán giá trị chi thực tế vào trường này và cộng thêm nguồn ngân sách
trên cấp để tính chênh lệch cuối tháng.

## Việc còn phụ thuộc dữ liệu thực

- Ngưỡng năng lượng chính xác theo từng tiêu chuẩn.
- Bảng mức tiền cho các đối tượng đặc biệt.
- Mẫu phiếu in và danh sách người ký.
- Quy tắc ngày lễ nằm trong đợt cắt từ 7 ngày trở lên.
