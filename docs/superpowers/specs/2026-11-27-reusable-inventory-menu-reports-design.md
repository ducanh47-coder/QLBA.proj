# Thiết kế bổ sung kho, thực đơn và báo cáo

## Mục tiêu

Bổ sung bốn năng lực còn thiếu trên nền QLBA hiện có:

1. Dashboard bảy ngày gần nhất.
2. Báo cáo tồn kho theo nhóm nguyên liệu.
3. Kiểm kê kho và điều chỉnh chênh lệch.
4. Gợi ý mua hàng từ nhu cầu thực đơn trừ tồn kho.
5. Sao chép bảng giá hội đồng kỳ trước.

## Ranh giới bàn giao

- Phần dashboard bảy ngày và báo cáo tồn kho thuộc Đức Anh, được kiểm thử và
  commit.
- Phần kiểm kê kho, sao chép bảng giá thuộc Tuấn Anh; mã nguồn được tạo trong
  working tree và đóng gói handoff, không commit.
- Phần gợi ý mua hàng thuộc Cường; mã nguồn được tạo trong working tree và
  đóng gói handoff, không commit.
- Không đưa `.git`, `bin`, `obj`, database, credential hoặc cấu hình cá nhân
  vào gói handoff.

## Dashboard bảy ngày

- Lấy bảy ngày kết thúc tại ngày hiện tại theo `TimeProvider`.
- Dữ liệu nguồn là `BaoCaoQuanSo` loại `ThuongXuyen`.
- Mỗi ngày hiển thị tổng quân số, tổng suất sáng, trưa và chiều.
- Ngày không có báo cáo vẫn xuất hiện với giá trị 0 và trạng thái `Chưa báo`.
- Người xem toàn bộ dữ liệu thấy toàn bộ đơn vị; tài khoản bị giới hạn chỉ
  thấy đơn vị trong claim `DonViId`.
- Xu hướng tổng quân số của ngày hiện tại là chênh lệch so với ngày có dữ liệu
  liền trước gần nhất trong chuỗi bảy ngày.

## Báo cáo tồn kho theo nhóm

- Route `/Reports/Inventory`.
- Nhóm trống được gom vào `Chưa phân nhóm`.
- Mỗi dòng nguyên liệu hiển thị tồn hiện tại, đơn vị, giá bình quân, giá trị
  tồn và trạng thái dưới mức tối thiểu.
- Mỗi nhóm cộng số mặt hàng, số mặt hàng dưới mức tối thiểu và tổng giá trị.
- Có bộ lọc nhóm và lọc chỉ hiện mặt hàng dưới mức tối thiểu.
- Báo cáo phản ánh tồn hiện tại của mô hình một kho, không giả lập tồn lịch sử
  vì module chưa lưu snapshot theo ngày.

## Kiểm kê kho

- `PhieuKiemKe` lưu số phiếu `KK-yyyyMMdd-NNN`, ngày kiểm kê, người kiểm,
  ghi chú, trạng thái, người tạo và thời điểm xác nhận.
- `ChiTietKiemKe` lưu số lượng sổ sách tại lúc lập và số lượng thực tế.
- Chênh lệch được tính bằng `SoLuongThucTe - SoLuongSoSach`.
- Tạo và sửa phiếu chỉ làm thay đổi phiếu, chưa thay đổi `NguyenLieu.SoLuongTon`.
- Xác nhận phiếu cập nhật tồn kho đúng bằng số lượng thực tế trong một
  transaction.
- Phiếu đã xác nhận không được sửa hoặc xác nhận lần hai.
- Số lượng thực tế không được âm; mỗi nguyên liệu chỉ xuất hiện một lần.

## Gợi ý mua hàng

- Giữ nguyên `ChiTietDuChi.SoLuongCanMua` là tổng nhu cầu.
- Số lượng đề xuất mua bằng `max(0, nhu cầu - tồn hiện tại)`.
- Hiển thị trạng thái `Đủ tồn`, `Cần mua thêm` hoặc `Thiếu giá`.
- Khi nhu cầu bằng tồn, trạng thái là `Đủ tồn`.
- Không thay đổi schema thực đơn.

## Sao chép bảng giá

- Trang danh sách văn bản giá có thao tác `Sao chép`.
- Form sao chép nạp toàn bộ nguyên liệu và đơn giá từ văn bản nguồn.
- Người dùng phải nhập số văn bản mới, ngày ban hành và ngày hiệu lực.
- Hệ thống vẫn kiểm tra trùng số văn bản, ngày hiệu lực và đơn giá như luồng
  thêm văn bản hiện có.
- Văn bản nguồn không bị sửa.

## Phân quyền và lỗi

- `QuanTri` và `QuanLyBep` được tạo, sửa, xác nhận kiểm kê và sao chép giá.
- Các role có `CanViewReports` được xem dashboard và báo cáo tồn kho.
- Không tìm thấy dữ liệu trả `404`.
- Lỗi nghiệp vụ hiển thị bằng tiếng Việt trên form hoặc `TempData`.
- Mọi POST dùng anti-forgery token.

## Kiểm thử

- Unit test dashboard điền đủ bảy ngày và giữ ngày thiếu dữ liệu bằng 0.
- Unit test dashboard áp dụng phạm vi `DonViId`.
- Unit test báo cáo gom nhóm trống và tính tổng giá trị.
- Unit test báo cáo lọc mặt hàng dưới mức tối thiểu.
- Unit test tạo phiếu kiểm kê không đổi tồn.
- Unit test xác nhận kiểm kê cập nhật đúng chênh lệch.
- Unit test không sửa phiếu đã xác nhận.
- Unit test gợi ý mua hàng không trả số âm và dùng đúng tồn kho.
- Toàn bộ test pass; build Release 0 warning, 0 error.
- Render `/`, `/Reports/Inventory`, `/StockCount`, `/CouncilPrice/Edit/1` và
  `/PurchasePlan/Details/1` ở desktop và mobile.

## Giả định

- Mô hình vẫn dùng một kho và không quản lý lô chi tiết.
- Báo cáo tồn kho theo nhóm là ảnh chụp hiện tại.
- Việc điều chỉnh kiểm kê không sửa giá bình quân.
- Nhu cầu mua hàng lấy theo bảng kê đã tổng hợp; tồn kho lấy tại thời điểm xem.
