# Hướng dẫn dành cho anh Dương Tuấn Anh

Tài liệu này viết cho người chưa biết lập trình. Chỉ cần làm đúng thứ tự và
không đổi tên thư mục, tệp hoặc các dòng mã có sẵn.

## 1. Cài đặt một lần

Nhờ quản trị viên cài đủ các phần mềm sau:

1. Visual Studio phiên bản hỗ trợ `.NET 10`, có thành phần
   **ASP.NET and web development**.
2. GitHub Desktop.
3. SQL Server Express với tên máy chủ `.\SQLEXPRESS`.

Kiểm tra máy đã cài đúng chưa bằng cách bấm phím Windows, gõ `PowerShell`, mở
PowerShell và dán lần lượt:

```powershell
dotnet --version
Get-Service 'MSSQL$SQLEXPRESS'
```

- `dotnet --version` phải bắt đầu bằng `10.`.
- `Get-Service` phải hiện `Running`.

Nếu chưa có hoặc báo lỗi, chụp màn hình gửi cho nhóm trưởng. Không tự xóa hay
cài đè dữ liệu.

## 2. Tải source được giao

1. Tải tệp `DuongTuanAnh-source.zip` được gửi kèm.
2. Bấm chuột phải vào ZIP, chọn **Extract All**.
3. Chọn nơi giải nén là **Desktop**.
4. Mở thư mục vừa giải nén. Bên trong phải có `QLBA.slnx` và
   `README-BAN-GIAO.md`.

Không bấm chạy trực tiếp bên trong tệp ZIP.

## 3. Kiểm tra source bằng một lần bấm

1. Mở thư mục `DuongTuanAnh`.
2. Bấm đúp tệp `KIEM-TRA.bat`.
3. Đợi cửa sổ màu đen chạy xong. Có thể mất vài phút ở lần đầu.
4. Chỉ tiếp tục khi thấy dòng:

```text
KIEM TRA THANH CONG: 73/73 TEST PASS, BUILD 0 WARNING / 0 ERROR
```

5. Bấm một phím bất kỳ để đóng cửa sổ.

Nếu thấy chữ `THAT BAI`, chụp toàn bộ cửa sổ gửi cho nhóm trưởng. Không tự sửa
mã nguồn.

## 4. Chạy phần mềm

1. Xin quản trị viên mật khẩu khởi tạo. Không ghi mật khẩu vào tệp hoặc gửi
   vào nhóm chat.
2. Bấm đúp `CHAY-UNGDUNG.bat`.
3. Khi cửa sổ hỏi mật khẩu, dán mật khẩu vừa nhận rồi nhấn `Enter`.
4. Đợi trình duyệt tự mở tại `https://localhost:7241`.
5. Nếu trình duyệt chưa tự mở, tự mở địa chỉ trên.
6. Nếu trình duyệt cảnh báo chứng chỉ, chọn **Advanced** rồi
   **Continue to localhost**.
7. Đăng nhập bằng `bep@qlba.local`.
8. Muốn dừng phần mềm, quay lại cửa sổ màu đen và nhấn `Ctrl + C`.

Các màn hình cần mở thử:

- `/StockImport`
- `/StockIssue`
- `/StockCount`
- `/CouncilPrice`
- `/Ingredient`
- `/PurchasePlan`

## 5. Đưa phần kho lên GitHub

Chỉ làm phần này sau khi màn hình kiểm tra ở bước 3 đã thành công.

1. Mở GitHub Desktop.
2. Chọn **File -> Clone repository**.
3. Chọn repository `QLBA.proj` do nhóm trưởng cung cấp.
4. Chọn thư mục lưu repository trên máy.
5. Khi clone xong, bấm **Current Branch -> New Branch**.
6. Nhập chính xác:

```text
feature/tuan-anh-inventory
```

7. Bấm **Create Branch**.
8. Mở thư mục `DuongTuanAnh` đã giải nén.
9. Nhấn `Ctrl + A`, rồi `Ctrl + C` để sao chép toàn bộ nội dung.
10. Mở thư mục repository vừa clone.
11. Nhấn `Ctrl + V` và chọn thay thế các tệp trùng tên.
12. Quay lại GitHub Desktop, nhập mô tả:

```text
feat(inventory): complete Tuan Anh inventory and stock count
```

13. Bấm **Commit to feature/tuan-anh-inventory**.
14. Bấm **Publish branch** hoặc **Push origin**.
15. Chụp màn hình GitHub Desktop sau khi push và gửi cho nhóm trưởng.

Không kéo thả file ZIP vào GitHub. Không chọn nhánh `main`.

## 6. Các lỗi thường gặp

- **Không tìm thấy `dotnet`**: máy chưa cài .NET 10 SDK.
- **Không kết nối SQL Server**: dịch vụ `MSSQL$SQLEXPRESS` chưa chạy hoặc chưa
  cài SQL Server Express.
- **Cổng 7241 đang được dùng**: đóng cửa sổ phần mềm cũ rồi chạy lại.
- **Trình duyệt báo không mở được**: kiểm tra cửa sổ đen có dòng
  `Now listening on`.
- **Không đăng nhập được**: gửi đúng tên tài khoản cho nhóm trưởng; không tự
  đổi mật khẩu trong mã nguồn.

Khi cần hỗ trợ, gửi ảnh chụp toàn bộ cửa sổ lỗi và cho biết đang làm đến bước
nào.
