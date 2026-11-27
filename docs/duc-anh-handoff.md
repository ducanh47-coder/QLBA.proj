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

## Hợp đồng bàn giao cho module kho

Module kho cần cung cấp tổng chi phí xuất kho theo tháng, bao gồm:

- Giá trị nguyên liệu đã xuất.
- Chất đốt 5%.
- Gia vị 7%.
- Vệ sinh và dụng cụ cấp dưỡng 0,35%.

Báo cáo thu chi hiện có trường `PendingExpenseTotal`. Khi module kho hoàn
thiện, gán giá trị chi thực tế vào trường này và cộng thêm nguồn ngân sách
trên cấp để tính chênh lệch cuối tháng.

## Việc còn phụ thuộc dữ liệu thực

- Ngưỡng năng lượng chính xác theo từng tiêu chuẩn.
- Bảng mức tiền cho các đối tượng đặc biệt.
- Mẫu phiếu in và danh sách người ký.
- Quy tắc ngày lễ nằm trong đợt cắt từ 7 ngày trở lên.
