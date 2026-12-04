# 3.2.3 XÂY DỰNG KỊCH BẢN CA SỬ DỤNG (USE CASE SCENARIOS) – AQUABILL ERP

Tài liệu đặc tả kịch bản chuẩn cho 6 ca sử dụng cốt lõi của hệ thống **AquaBill (.NET Framework 4.8 WinForms + SQL Server 2022)**, đồng bộ với mô hình phân quyền 3 tầng (Admin 13/13 > Ban quản lý 11/13 > 3 Nhân viên chuyên môn).

---

## Kịch bản 1: Đăng nhập & Xác thực phiên làm việc (`UC1.1`)
- **Tác nhân chính:** Tất cả 5 vai trò (`Quản trị hệ thống`, `Ban quản lý`, `Nhân viên CSKH`, `Nhân viên ghi chỉ số`, `Nhân viên kế toán`).
- **Tiền điều kiện:** Người dùng đã có tài khoản ở trạng thái `active` trong bảng `dbo.users`; ứng dụng kết nối thành công tới SQL Server (`AquaBill`).
- **Luồng sự kiện chính:**
  1. Người dùng mở ứng dụng, màn hình `DangNhap` hiển thị.
  2. Người dùng nhập `username`, `password` và nhấn **Đăng nhập**.
  3. Hệ thống gọi `AuthService.Authenticate(username, password)` truy vấn `dbo.users` kết hợp `dbo.roles` theo tham số hóa `@username`.
  4. `PasswordHasher.Verify()` kiểm tra mật khẩu nhập vào khớp với `password_hash` (SHA256 kèm salt `AquaBill@2026` hoặc PBKDF2).
  5. Hệ thống cập nhật `last_login`, ghi nhận nhật ký hoạt động (`Audit Log`), đóng `DangNhap` và mở `frmMain`.
  6. `frmMain` tự động lọc `MenuStrip`, `Sidebar` và điều hướng tới màn hình mặc định tương ứng với `RoleCode`.
- **Luồng phụ / Ngoại lệ:**
  - *Sai tên đăng nhập hoặc mật khẩu:* Hiển thị thông báo lỗi cụ thể ngay trên form đăng nhập, giữ nguyên phiên ở `DangNhap`.
  - *Tài khoản bị khóa (`status = 'inactive'`):* Từ chối đăng nhập và thông báo *"Tài khoản này đã bị khóa. Vui lòng liên hệ Quản trị hệ thống."*
- **Hậu điều kiện:** `AuthService.CurrentUser` được thiết lập; giao diện chỉ hiển thị đúng phân hệ thuộc quyền của tác nhân.

---

## Kịch bản 2: Quản lý Khách hàng & Thay thế Đồng hồ nước (`UC2.2 – UC2.5`)
- **Tác nhân chính:** `Nhân viên CSKH (staff)`, `Quản trị hệ thống (admin)`.
- **Tiền điều kiện:** Tác nhân đã đăng nhập; danh mục nhóm khách hàng (`SH`, `KD`, `SX`, `HC`) đã tồn tại trong `dbo.customer_types`.
- **Luồng sự kiện chính (Thay đồng hồ giữa kỳ):**
  1. Tác nhân mở màn hình `Đồng hồ nước` (`MetersControl`), chọn đồng hồ đang hoạt động hoặc bị hỏng.
  2. Tác nhân nhấn **Thay đồng hồ**, nhập mã đồng hồ mới, số Serial mới, chỉ số chốt của đồng hồ cũ, chỉ số ban đầu của đồng hồ mới và lý do thay.
  3. Hệ thống gọi `AppRepositories.ReplaceWaterMeter(...)` kiểm tra quyền (`RequireRole("admin", "staff")`) và kiểm tra không trùng `meter_code` / `serial_number`.
  4. Trong một `SqlTransaction`, hệ thống chuyển trạng thái đồng hồ cũ sang `replaced`, cập nhật `last_reading` cuối và tạo bản ghi đồng hồ mới với trạng thái `active`.
  5. Ghi log kiểm toán và tải lại lưới đồng hồ nước.
- **Luồng phụ / Ngoại lệ:** Mã đồng hồ mới hoặc Serial đã tồn tại → hệ thống rollback giao dịch và báo lỗi chi tiết.
- **Hậu điều kiện:** Dữ liệu lịch sử chỉ số đồng hồ cũ được bảo toàn; đồng hồ mới sẵn sàng ghi chỉ số kỳ tiếp theo.

---

## Kịch bản 3: Ghi chỉ số nước định kỳ (`UC2.6 – UC2.9`)
- **Tác nhân chính:** `Nhân viên ghi chỉ số (reader)`, `Quản trị hệ thống (admin)`.
- **Tiền điều kiện:** Khách hàng có đồng hồ ở trạng thái `active`; kỳ ghi chỉ số `MM/yyyy` đang `open` (hoặc chưa tồn tại để hệ thống tự mở).
- **Luồng sự kiện chính:**
  1. Tác nhân mở màn hình `Ghi chỉ số nước` (`ReadingsControl`), nhấn **Ghi chỉ số** (hoặc **Nhập Excel**).
  2. Chọn kỳ (`MM/yyyy`), chọn đồng hồ nước, chọn chế độ ghi (`normal`, `rollover`, `replacement`, `broken_estimate`) và nhập chỉ số mới.
  3. Hệ thống gọi `BillingCalculator.ComputeConsumption(...)` để tính sản lượng $Q$ theo đúng chế độ đã chọn.
  4. Nếu $Q$ vượt ngưỡng cảnh báo bất thường (mặc định `>= 2.5` lần sản lượng trung bình trước đó trong `App.config`), hệ thống hiện cảnh báo xác nhận trước khi lưu.
  5. Hệ thống kiểm tra ràng buộc `UQ_meter_period` chống ghi trùng kỳ, lưu bản ghi vào `dbo.meter_readings` và cập nhật `last_reading` vào `dbo.water_meters` trong `SqlTransaction`.
- **Luồng phụ / Ngoại lệ:**
  - *Đồng hồ đã ghi trong kỳ:* Báo lỗi trùng kỳ, không cho ghi đè.
  - *Chỉ số cuối < chỉ số đầu ở chế độ `normal`:* Chặn lưu và yêu cầu kiểm tra lại hoặc chọn chế độ `rollover` / `replacement`.
- **Hậu điều kiện:** Bản ghi chỉ số mới ở trạng thái *Chờ lập HĐ* (`Invoiced = false`).

---

## Kịch bản 4: Tính tiền bậc thang, Lập & Phát hành Hóa đơn (`UC3.1 – UC3.3`)
- **Tác nhân chính:** `Nhân viên kế toán (accountant)`, `Quản trị hệ thống (admin)`.
- **Tiền điều kiện:** Đã có bản ghi chỉ số chưa lập hóa đơn; nhóm khách hàng của đồng hồ có biểu giá `water_tariffs` ở trạng thái `active`.
- **Luồng sự kiện chính:**
  1. Tác nhân mở `Hóa đơn tiền nước` (`InvoicesControl`), nhấn **Lập HĐ** và chọn bản ghi chỉ số chờ lập hóa đơn.
  2. Hệ thống gọi `AppRepositories.PreviewInvoiceForReading()` và `BillingCalculator.CalculateWaterBill()` để tự động phân bổ sản lượng qua các bậc giá, tính tiền nước trước thuế, VAT (5%) và phí BVMT (10%).
  3. Tác nhân kiểm tra bảng mô phỏng chi tiết từng bậc, chọn trạng thái khởi tạo (`issued` hoặc `draft`), hạn thanh toán và bấm lưu.
  4. Hệ thống chạy `SqlTransaction`: kiểm tra Filtered Unique Index `UX_invoices_active_reading` (chống lập trùng 2 hóa đơn cho cùng 1 bản ghi chỉ số), lưu `dbo.invoices` và chi tiết bậc giá vào `dbo.invoice_details`.
  5. Tác nhân nhấn **Xem & In** để xuất hóa đơn qua `CrystalReportService`.
- **Luồng phụ / Ngoại lệ:**
  - *Chưa có biểu giá hiệu lực hoặc bản ghi đã được lập hóa đơn (chưa hủy):* Hệ thống chặn lập và thông báo lỗi.
- **Hậu điều kiện:** Hóa đơn được tạo thành công kèm chi tiết bậc giá lưu vết bất biến (dù sau này biểu giá đổi cũng không làm sai hóa đơn cũ).

---

## Kịch bản 5: Thu tiền thanh toán & Theo dõi Công nợ quá hạn (`UC3.4`)
- **Tác nhân chính:** `Nhân viên kế toán (accountant)`, `Quản trị hệ thống (admin)`.
- **Tiền điều kiện:** Tồn tại hóa đơn chưa thanh toán đủ (`issued`, `unpaid`, `partial`, `overdue`) với `total_amount - paid_amount > 0`.
- **Luồng sự kiện chính:**
  1. Tác nhân mở `Thanh toán` (`PaymentsControl`) hoặc `Công nợ quá hạn` (`DebtsControl`), chọn hóa đơn cần thu.
  2. Nhập số tiền thu (có thể thu đủ 100% hoặc thu một phần), chọn phương thức (`cash`, `bank_transfer`, `e_wallet`) và ghi chú.
  3. Hệ thống gọi Stored Procedure `dbo.sp_RecordPayment`.
  4. `sp_RecordPayment` khóa dòng hóa đơn bằng `WITH (UPDLOCK, ROWLOCK)`, xác thực `amount > 0` và `amount <= remaining_amount`.
  5. Thêm giao dịch vào `dbo.payments` (tự sinh mã `GD-YYYYMM-xxx`), cộng dồn `paid_amount` và tự động cập nhật trạng thái hóa đơn thành `paid` (nếu đủ) hoặc `partial` (nếu còn dư nợ).
- **Luồng phụ / Ngoại lệ:** Nhập số tiền lớn hơn số dư còn nợ hoặc thu hóa đơn đã `paid` / `cancelled` → Stored Procedure báo lỗi và rollback giao dịch.
- **Hậu điều kiện:** Lịch sử thu tiền và dư nợ công nợ được cập nhật chính xác theo thời gian thực.

---

## Kịch bản 6: Kiểm soát Maker-Checker & Giám sát điều hành (`UC3.7 – UC3.10`)
- **Tác nhân chính:** `Ban quản lý (manager)`, `Quản trị hệ thống (admin)`.
- **Tiền điều kiện:** Đã đăng nhập với quyền `manager` (11/13 màn hình) hoặc `admin` (13/13 màn hình).
- **Luồng sự kiện chính:**
  1. Tác nhân mở `Dashboard` (`DashboardControl`) để theo dõi 5 thẻ KPI, 3 biểu đồ (Doanh thu, Sản lượng, Cơ cấu nhóm KH) và Nhật ký hoạt động toàn hệ thống.
  2. Khi cần điều chỉnh chính sách giá: vào `Biểu giá bậc thang` (`TariffsControl`), chọn biểu giá và bấm **Duyệt / Ngưng áp dụng** (`ToggleTariffStatus`).
  3. Khi có hóa đơn lập sai chưa phát sinh thanh toán (`paid_amount = 0`): vào `Hóa đơn tiền nước` (`InvoicesControl`), chọn hóa đơn và bấm **Duyệt hủy HĐ** (`UpdateInvoiceStatus` → `cancelled`).
  4. Mở `Thống kê doanh thu` (`ReportsControl`) hoặc `Báo cáo Crystal Reports` (`CrystalReportsControl`) để lọc số liệu, xuất Excel/CSV hoặc in báo cáo tổng hợp.
- **Luồng phụ / Ngoại lệ:**
  - *Cố hủy hóa đơn đã có giao dịch thu tiền (`paid_amount > 0`) hoặc đã `paid`:* Hệ thống từ chối để bảo toàn sổ sách kế toán.
- **Hậu điều kiện:** Chỉ Ban quản lý hoặc Admin mới kích hoạt/ngưng biểu giá và duyệt hủy hóa đơn, đảm bảo chuẩn kiểm soát chéo **Maker-Checker**.
