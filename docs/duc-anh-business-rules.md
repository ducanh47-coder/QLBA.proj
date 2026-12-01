# Quy tắc nghiệp vụ phần của Nguyễn Lê Đức Anh

## Phạm vi

- Danh mục tiêu chuẩn ăn.
- Danh mục quân nhân và đơn vị.
- Báo cáo quân số ngày.
- Khởi tạo tháng và chấm cơm từng người, từng ngày, từng bữa.
- Chấm nhanh theo khoảng ngày.
- Báo cắt cơm đột xuất có lý do.
- Thanh toán đầu tháng và tính hoàn tiền không ăn.
- Báo cáo quân số ngày, tuần, tháng.

## Tỷ lệ bữa ăn

- Sáng: 20%.
- Trưa: 40%.
- Chiều: 40%.

## Quy tắc hoàn tiền

- Một ngày được xem là cắt toàn bộ khi cả ba bữa đều không ăn.
- Các ngày cắt toàn bộ liên tiếp tạo thành một đợt.
- Đợt dài dưới 7 ngày: hoàn theo mức tiêu chuẩn được hưởng.
- Đợt dài từ 7 ngày trở lên: hoàn theo mức đóng cơ bản.
- Các đợt không liên tục được tính độc lập.
- Ngày lễ được dùng mức tiền lễ cho đợt dưới 7 ngày và phần cắt lẻ.
- Đợt từ 7 ngày trở lên dùng mức đóng cơ bản theo yêu cầu hiện tại.
- Cắt một hoặc hai bữa trong ngày: hoàn theo tỷ lệ 20/40/40 và mức tiêu chuẩn được hưởng.

## Thay đổi đột xuất trong ngày

- Thay đổi do đơn vị báo vào buổi sáng chỉ được áp dụng từ bữa trưa.
- Mọi thay đổi phải lưu lý do, người cập nhật và thời điểm cập nhật.
- Tài khoản dùng chung của đơn vị phải lưu ảnh chụp họ tên, cấp bậc, chức vụ,
  đơn vị của người trực ban tại thời điểm báo cáo.

## Phạm vi dữ liệu

- `QuanTri` và `QuanLyBep` được quản lý toàn bộ.
- `TrucBanDonVi` chỉ được cập nhật dữ liệu thuộc `DonViId` trong tài khoản.
- `ChiHuy` chỉ được xem báo cáo.

## Giả định cần xác nhận với giảng viên/người dùng

- Một ngày cắt toàn bộ là ngày nghỉ cả ba bữa.
- Ngày lễ nằm trong đợt cắt từ 7 ngày trở lên đang dùng mức đóng cơ bản.
- Tiền ngân sách cấp trên và tiền kho được nhập từ module tài chính/kho của
  các thành viên khác; branch này chưa tự tạo số liệu chi.
