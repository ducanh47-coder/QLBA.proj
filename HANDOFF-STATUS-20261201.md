# Bàn giao trạng thái dự án QLBA - 01/12/2026

> Cập nhật tại máy Tuấn Anh: xem mục 13 ở cuối file. Các đường dẫn máy Admin,
> commit `c55df15` và checksum tại mục 1–12 là thông tin bàn giao cũ, không phải
> trạng thái Git đã xác nhận trên máy này.

## 1. Mục tiêu đang theo đuổi

- Hoàn thiện phần mềm quản lý bếp ăn QLBA.
- Chỉ commit phần của Nguyễn Lê Đức Anh.
- Không commit trực tiếp phần Dương Tuấn Anh và Trần Quốc Cường.
- Đóng gói riêng source cho Tuấn Anh và Cường để họ chạy, kiểm tra và đưa lên
  branch của mình.
- Sinh dữ liệu vận hành tự nhiên cho giai đoạn `23/11/2026 - 06/12/2026`.

## 2. Đường dẫn

- Workspace: `C:\Users\Admin\Desktop\Proj_QLBA`
- Repo: `C:\Users\Admin\Desktop\Proj_QLBA\QLBA`
- Nhánh hiện tại: `feature/duc-anh-extension`
- Commit Đức Anh hiện tại: `c55df15`
- Thư mục bàn giao: `C:\Users\Admin\Desktop\Proj_QLBA\handoff`

## 3. Cảnh báo tích hợp quan trọng

### 3.1. Commit `c55df15` không phải snapshot độc lập đầy đủ

Commit này chỉ chứa phần Đức Anh và một số file hạ tầng dùng chung. Working
tree vẫn còn các file chưa commit của Tuấn Anh và Cường. Vì vậy:

- Toàn bộ working tree hiện tại build và test thành công.
- Checkout riêng commit `c55df15` sẽ **không build được**.

Đã audit bằng cách tạo source sạch từ đúng commit `c55df15` và chạy test. Các
lỗi chính:

- `AppPolicies` đã bị xóa nhưng controller cũ của kho/thực đơn vẫn tham chiếu.
- `ApplicationDbContext` tham chiếu `PhieuKiemKe` và `ChiTietKiemKe` nhưng các
  model này chưa nằm trong commit.
- Một số service/model mới của Tuấn Anh và Cường vẫn chưa được commit.

**Không được push `c55df15` như một integration base hoàn chỉnh cho đến khi
audit lại một checkout sạch.**

### 3.2. Không xóa hoặc reset working tree

Working tree đang có nhiều thay đổi chưa commit có chủ đích. Không chạy:

```powershell
git reset --hard
git clean -fd
git checkout -- .
```

Các thay đổi này là nguồn để đóng gói và tích hợp phần Tuấn Anh/Cường.

### 3.3. Tuấn Anh có thể chưa có đủ file

Tuấn Anh đã clone repo và nói mới replace mã nguồn trong `QLBA.web`. Như vậy có
thể còn thiếu:

- `QLBA.Tests/*`
- `QLBA.web/Data/Migrations/*`
- `QLBA.web/Models/*`
- `QLBA.web/Services/*`
- `tools/*`
- `QLBA.slnx`

Cần kiểm tra bằng:

```powershell
Test-Path QLBA.slnx
Test-Path QLBA.Tests\StockCountServiceTests.cs
Test-Path QLBA.web\Controllers\StockCountController.cs
Test-Path QLBA.web\Data\Migrations\20261127110929_TuanAnhStockCount.cs
```

Cả bốn kết quả phải là `True`.

## 4. Bằng chứng đã kiểm chứng

### Source kết hợp hiện tại

- Unit test: `73/73` pass.
- Build Release: `0 warning`, `0 error`.
- Visual QA desktop `1440x1000` và mobile `390x844`:
  - Không tràn ngang.
  - Không lỗi console/network.

### Hai gói bàn giao

Đã giải nén chính các ZIP cuối cùng và chạy `KIEM-TRA.bat`:

- Gói Tuấn Anh: `73/73` test pass; build `0 warning`, `0 error`.
- Gói Cường: `73/73` test pass; build `0 warning`, `0 error`.
- Cả hai ZIP không chứa `.git`, `.vs`, `bin`, `obj`, database hoặc file
  credential.

## 5. Gói bàn giao hiện tại

- `C:\Users\Admin\Desktop\Proj_QLBA\handoff\DuongTuanAnh-source.zip`
- SHA-256:
  `0D1190506642CB94B49700DE71CB858C537039FFCEE6F80AB713CCFB5C36277C`

- `C:\Users\Admin\Desktop\Proj_QLBA\handoff\TranQuocCuong-source.zip`
- SHA-256:
  `63E974AB29457DE8B65EE16B32E7453244A096675A3AD7718B5054016B2458EB`

Checksum chính thức:

- `C:\Users\Admin\Desktop\Proj_QLBA\handoff\SHA256SUMS.txt`

Mỗi gói đã có:

- `HUONG-DAN-NGUOI-MOI.md`: hướng dẫn cho người không biết kỹ thuật.
- `KIEM-TRA.bat`: bấm đúp để chạy restore, test và build.
- `CHAY-UNGDUNG.bat`: bấm đúp để chạy ứng dụng.
- `README-BAN-GIAO.md`: phạm vi module và quy trình đưa lên GitHub.

Bản bàn giao cũ được giữ tại:

- `C:\Users\Admin\Desktop\Proj_QLBA\.handoff-old-20261201`

## 6. Dữ liệu đã sinh trong database local

Giai đoạn `23/11/2026 - 06/12/2026`:

- 336 ô chấm cơm.
- 39 lượt cắt cơm có lý do.
- 297 suất ăn thực tế.
- 2 thực đơn tuần.
- 2 bảng kê mua hàng.
- 5 phiếu nhập kho, gồm bản nháp và đã nhập.
- 14 phiếu xuất kho.
- 2 phiếu kiểm kê, gồm nháp và đã xác nhận.
- 56 báo cáo quân số cho 4 đơn vị.
- Tháng 11 đã kết sổ thanh toán cho 5 quân nhân.
- Không có nguyên liệu tồn âm.

Sao lưu database trước khi sinh dữ liệu:

- `C:\Users\Admin\Desktop\Proj_QLBA\database-backups\QLBA-before-natural-range-20261201.bak`

Công cụ seed idempotent:

- `C:\Users\Admin\Desktop\Proj_QLBA\QLBA\tools\QLBA.OperationalSeed`

Lệnh:

```powershell
dotnet run -c Release --project tools\QLBA.OperationalSeed\QLBA.OperationalSeed.csproj
```

## 7. Phần Đức Anh đã commit

Commit `c55df15` gồm:

- Phân quyền data-driven và quản trị hệ thống.
- Chấm cơm tháng, lịch sử đơn vị và khóa theo giờ bữa ăn.
- Thanh toán đầu tháng, hoàn tiền và kết sổ.
- Quân nhân, mã tự sinh và tiêu chuẩn ăn.
- Dashboard biểu đồ.
- Báo cáo quân sô và thu chi.
- Migration hạ tầng `QuanLyBepOverhaul`.
- Test mới của các module trên.

## 8. Phần Tuấn Anh đang chờ tích hợp

Thay đổi chưa commit:

- Giá hội đồng theo nguyên liệu và sao chép bảng giá.
- Nhập kho nháp -> xác nhận.
- Xuất kho nháp -> xác nhận.
- Đề xuất nhập/xuất.
- Kiểm kê kho và điều chỉnh chênh lệch.
- Model, service, controller, view và test liên quan.
- Migration `TuanAnhStockCount`.

## 9. Phần Cường đang chờ tích hợp

Thay đổi chưa commit:

- Thực đơn tuần lọc theo tháng/năm.
- Bố cục ngày/buổi S/T/C.
- Thêm/xóa dòng món.
- Loại món và thứ tự món.
- Bảng kê mua hàng trừ tồn.
- Đề xuất mua hàng.
- Migrations/snapshot liên quan.
- Model, service, controller, view và test liên quan.

## 10. Việc chat mới nên làm theo thứ tự

### Ưu tiên 1: Chốt chiến lược commit

Chọn một trong hai hướng:

1. **Khuyến nghị:** Giữ commit Đức Anh riêng, sau đó tạo một commit tích hợp
   riêng trên branch tổng hợp có đủ các phần Tuấn Anh/Cường. Chỉ commit này được
   dùng làm base build được.
2. Tạo một commit mới bổ sung phần còn thiếu để `c55df15` cộng commit bổ sung
   tạo thành cây build được.

Không sửa lịch sử Git bằng reset hoặc rebase nếu chưa có backup.

### Ưu tiên 2: Audit checkout sạch

Tạo worktree hoặc thư mục tạm từ branch integration, sau đó chạy:

```powershell
dotnet restore QLBA.slnx
dotnet test QLBA.Tests\QLBA.Tests.csproj -c Release
dotnet build QLBA.slnx -c Release
```

Chỉ coi branch là base bàn giao khi checkout sạch đạt `73/73` và
`0 warning / 0 error`.

### Ưu tiên 3: Xử lý Tuấn Anh

- Xác định chính xác branch hiện tại của Tuấn Anh:

```powershell
git branch --show-current
git status --short
git log -3 --oneline --decorate
```

- Xác nhận đã copy đủ toàn bộ gói, không chỉ `QLBA.web`.
- Chạy `KIEM-TRA.bat`.
- Chỉ stage file thuộc module kho/kiểm kê/giá hội đồng.
- Không dùng `git add .`.
- Commit và push `feature/tuan-anh-inventory`.

### Ưu tiên 4: Xử lý Cường

- Làm tương tự với branch `feature/quoc-cuong-menu`.
- Chỉ stage món, thực đơn, bảng kê và file dùng chung bắt buộc.
- Chạy test/build trước khi push.

### Ưu tiên 5: Tích hợp

- Fetch cả hai branch.
- Merge vào branch tích hợp.
- Giải quyết conflict theo module sở hữu.
- Chạy lại toàn bộ test/build và HTTP smoke test.
- Chỉ sau đó push branch tích hợp.

## 11. Lệnh kiểm tra nhanh trạng thái hiện tại

```powershell
cd "C:\Users\Admin\Desktop\Proj_QLBA\QLBA"
git status --short --branch
git log -3 --oneline --decorate
dotnet test QLBA.Tests\QLBA.Tests.csproj -c Release
dotnet build QLBA.slnx -c Release
```

## 12. Prompt gợi ý để đưa sang chat mới

```text
Đọc file C:\Users\Admin\Desktop\Proj_QLBA\HANDOFF-STATUS-20261201.md và tiếp
tục dự án QLBA.

Ưu tiên:
1. Không làm mất working tree hiện tại.
2. Không push commit c55df15 như base độc lập vì checkout sạch không build.
3. Thiết kế một cây commit/branch tích hợp có thể build sạch, trong đó vẫn giữ
   commit Đức Anh riêng.
4. Hoàn thiện luồng branch cho Tuấn Anh và Cường, chỉ commit đúng phần từng
   người.
5. Chạy lại 73 test, build Release và kiểm tra hai ZIP bàn giao.

Hãy đọc repo, tài liệu trong docs và file bàn giao trước khi sửa.
```

## 13. Tiếp nhận tại máy Tuấn Anh ngày 01/12/2026

### Trạng thái đã đối chiếu

- Workspace hiện tại: `C:\Users\Tuan Anh\Desktop\C#\QLGV\DuAnNhom`.
- Repo có lịch sử thật: `QLBA.proj`, remote
  `https://github.com/ducanh47-coder/QLBA.proj.git`.
- Đã fetch remote. `main` và `origin/main` cùng ở `b01fa62`;
  `origin/feature/duc-anh-core` ở `c0135dd`.
- Remote chưa có `feature/duc-anh-extension`, `feature/tuan-anh-inventory`
  hoặc `feature/quoc-cuong-menu`; không có object `c55df15`.
- Người nhận xác nhận không có URL/nhánh khác chứa commit còn thiếu.
- Giữ nguyên lịch sử và các thay đổi có sẵn. Không tự tạo commit mang tên
  Đức Anh, không commit/push thay phần Tuấn Anh hoặc Cường.
- Đã bổ sung `QLBA.Tests`, `tools`, tài liệu, script chạy và solution đầy đủ
  vào repo `QLBA.proj`. Bốn kiểm tra đủ file ở mục 3.3 đều đạt `True`.
- Backup lịch sử Git và source nằm trong thư mục audit được chỉ ra bởi
  `handoff/latest-audit-path.txt` ở workspace ngoài. ZIP source backup được
  tạo sau khi bổ sung các file còn thiếu; Git bundle giữ lịch sử trước đó.

### Các lỗi đã sửa và kiểm chứng

- Phân quyền cập nhật ô chấm cơm, giới hạn đơn vị và kỳ không tồn tại.
- Ô chấm cơm khi quân nhân chưa có lịch sử đơn vị; chuyển hướng giữ tháng.
- Trang in phiếu nhập/xuất dùng đúng view `Details`.
- Phiếu cập nhật tồn ngay được khóa; xác nhận lại không cập nhật tồn lần hai.
- Phiếu xuất lấy giá vốn tại lúc xác nhận, kiểm tra đủ mọi dòng trước khi
  thay đổi tồn; khóa nháp thực hiện đúng nghiệp vụ xác nhận.
- Danh mục phân biệt quyền xem và quyền sửa; ẩn nút sửa khi chỉ được xem.
- Thanh toán hiển thị số tiền đã ghi nhận và số hoàn đã kết sổ.
- Kiểm tra tháng/năm đầu vào; script kiểm tra không cố định số lượng test.
- `global.json` cho phép SDK preview đang có trên máy.
- Giữ gợi ý mật khẩu mẫu trên trang đăng nhập theo yêu cầu người nhận.
- Công cụ seed tự khởi tạo các kỳ cần thiết khi database mới hoàn toàn.

### Bằng chứng mới

- Bộ test hiện tại có **92 bài**, đã đạt 92/92 trên repo đầy đủ.
- Build Release bản chính, repo và công cụ seed đã đạt 0 warning / 0 error.
- Seed hai lần trên database kiểm tra riêng
  `QLBA_HandoffAudit_20261201_090028`: cùng 336 ô, 39 lượt cắt, 2 tuần,
  2 bảng kê, 5 phiếu nhập, 14 phiếu xuất, 2 kiểm kê, 56 báo cáo,
  5 khoản tháng 11 đã kết sổ. Kiểm tra tồn âm được lưu cùng log audit.
- 25 HTTP smoke check đạt: đăng nhập, các trang nghiệp vụ, in phiếu,
  quản trị và từ chối trực ban truy cập `/System`.
- Mật khẩu kiểm tra sinh ngẫu nhiên trong bộ nhớ, không ghi vào gói source.
- Chưa chạy visual QA desktop/mobile trong lần tiếp nhận này.
- Các ZIP mới nằm trong `handoff/release-20261201`, kèm `SHA256SUMS.txt`
  và `SOURCE-MANIFEST.json`. Chạy `KIEM-TRA.bat --no-pause` sau khi giải nén
  để kiểm chứng source sạch; bằng chứng nằm trong thư mục audit.
- Đây là kiểm tra source sạch giải nén từ ZIP, **chưa phải audit checkout
  sạch của một commit tích hợp**.

### Chiến lược tích hợp và phần còn chờ

1. Giữ `c0135dd` trên nhánh Đức Anh đã có; không giả định nó tương đương
   `c55df15`. Giữ bundle và source backup để đối chiếu khi có đủ lịch sử.
2. Dùng `SOURCE-MANIFEST.json` phân loại file kho, thực đơn và file dùng chung.
   File dùng chung cần cả nhóm review; không stage tất cả working tree.
3. Khi nhánh Đức Anh mới được cung cấp, tích hợp phần nền tảng trước, rồi để
   Tuấn Anh/Cường commit module trên nhánh riêng theo đúng người sở hữu.
4. Merge trên nhánh tích hợp riêng và audit checkout sạch đúng commit đó
   trước khi push hoặc tuyên bố đây là integration base.
5. Chưa tích hợp theo đầy đủ nhánh thành viên khi thiếu nhánh nguồn.
   Không dùng checksum ZIP cũ ở mục 5 để kiểm chứng các ZIP mới.

## 14. Commit tích hợp theo yêu cầu người nhận

- Người nhận yêu cầu tạo commit sau khi kiểm chứng bàn giao.
- Tạo nhánh riêng `integration/handoff-20261201` từ lịch sử local hiện có,
  lưu snapshot source đã kết hợp; không thay thế commit `c55df15` còn thiếu.
- Stage theo danh sách source cụ thể; không đưa database, ZIP, log, bin/obj
  hoặc cấu hình cá nhân vào commit.
- Nhánh `main` và các nhánh thành viên được giữ nguyên. Việc phân chia commit
  gốc cho từng thành viên vẫn cần đối chiếu khi có đủ nhánh nguồn.
- Kiểm tra lại source xuất từ đúng commit mới trước khi coi snapshot này
  là bản tích hợp đã kiểm chứng. Mã commit và kết quả báo lại trong chat.
