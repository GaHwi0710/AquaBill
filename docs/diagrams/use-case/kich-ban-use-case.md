# 3.2.3 XÂY DỰNG KỊCH BẢN CA SỬ DỤNG (USE CASE SCENARIOS) – AQUABILL v2.0

Tài liệu đặc tả kịch bản cho 6 ca sử dụng cốt lõi của hệ thống **AquaBill (.NET Framework 4.8 WinForms + SQL Server 2022)**, đã cập nhật đồng bộ với mã nguồn thực tế sau rà soát: phân quyền 3 tầng (Admin > Ban quản lý > 3 Nhân viên chuyên môn), xác thực `PBKDF2-SHA256` kèm khóa chống dò mật khẩu, quy trình **Maker–Checker** thực tế, hủy hiệu lực chỉ số (`is_voided`), cộng dồn thay đồng hồ giữa kỳ và cảnh báo tiêu thụ bất thường `2,5 lần`.

> **Lưu ý pháp lý & chứng từ:** Các bản in hiện tại là **Phiếu báo tiền nước & Bảng kê chi tiết nội bộ**, chưa phát hành hóa đơn điện tử GTGT hợp pháp khi chưa tích hợp nhà cung cấp HĐĐT và chữ ký số thông qua `IEInvoiceProvider`.

---

## Kịch bản 1: Đăng nhập, Khóa tạm & Đổi mật khẩu (`UC1.1`)
- **Tác nhân chính:** Tất cả 5 vai trò (`Quản trị hệ thống`, `Ban quản lý`, `Nhân viên CSKH`, `Nhân viên ghi chỉ số`, `Nhân viên kế toán`).
- **Tiền điều kiện:** Người dùng có tài khoản `status = 'active'` trong `dbo.users`; kết nối SQL Server thông suốt.
- **Luồng sự kiện chính:**
  1. Người dùng mở `DangNhap`, nhập `username` / `password` và nhấn **Đăng nhập**.
  2. Hệ thống gọi `AuthService.Login(username, password, out user, out err)` truy vấn tham số hóa `@username` kèm trạng thái `failed_login_count`, `locked_until`, `must_change_password`.
  3. `PasswordHasher.VerifyPassword` xác thực hàm băm (`PBKDF2-SHA256` 120.000 vòng; nếu là `SHA256:`/`PBKDF2` cũ sẽ tự động nâng cấp lên `PBKDF2-SHA256` sau khi đăng nhập đúng).
  4. Nếu `must_change_password = 1`, hệ thống bắt buộc hiển thị `ChangePasswordDialog` (yêu cầu mật khẩu >= 8 ký tự gồm chữ hoa, chữ thường, chữ số) trước khi mở `frmMain`.
  5. Ghi log kiểm toán vào `dbo.audit_logs` và điều hướng vào màn hình mặc định của vai trò.
- **Luồng phụ / Ngoại lệ:**
  - *Sai thông tin:* Tăng `failed_login_count`; đạt ngưỡng cấu hình (mặc định 5 lần) sẽ tự khóa tạm `locked_until` (mặc định 15 phút). Trả về thông báo thống nhất để tránh dò tên đăng nhập.
  - *Tài khoản `inactive` hoặc đang bị khóa tạm:* Từ chối đăng nhập và ghi `dbo.audit_logs`.
- **Hậu điều kiện:** `AuthService.CurrentUser` được thiết lập; chức năng hiển thị đúng RBAC.

---

## Kịch bản 2: Quản lý Khách hàng & Thay thế Đồng hồ nước giữa kỳ (`UC2.2 – UC2.5`)
- **Tác nhân chính:** `Nhân viên CSKH (staff)`, `Quản trị hệ thống (admin)`.
- **Tiền điều kiện:** Danh mục nhóm khách hàng (`SH`, `KD`, `SX`, `HC`) đã tồn tại; khách hàng ở trạng thái `active`.
- **Luồng sự kiện chính (Thay đồng hồ giữa kỳ):**
  1. Tác nhân mở `MetersControl`, chọn đồng hồ đang `active` hoặc `broken` cần thay.
  2. Nhấn **Thay đồng hồ**, nhập mã ĐH mới, số Serial mới, chỉ số chốt của ĐH cũ (`>= last_reading`), chỉ số đầu ĐH mới và lý do.
  3. Hệ thống gọi `AppRepositories.ReplaceWaterMeter(...)` trong `SqlTransaction` (`UPDLOCK, ROWLOCK`): kiểm tra khách hàng `active`, kiểm tra không trùng `meter_code`/`serial_number`, tính sản lượng chưa lập HĐ của đồng hồ cũ (`old_unbilled_consumption = old_final - old_last_billed`), đánh dấu ĐH cũ `replaced`, tạo ĐH mới `active` và lưu bản ghi vào `dbo.meter_replacements`.
  4. Ghi `dbo.audit_logs`.
- **Luồng phụ / Ngoại lệ:** Chỉ số chốt ĐH cũ nhỏ hơn chỉ số kỳ trước hoặc mã mới bị trùng → rollback và báo lỗi.
- **Hậu điều kiện:** Sản lượng dở dang trên đồng hồ cũ được bảo toàn để tự động cộng dồn vào lần ghi chỉ số tiếp theo của đồng hồ mới.

---

## Kịch bản 3: Ghi chỉ số định kỳ, Cảnh báo 2,5x & Hủy hiệu lực chỉ số (`UC2.6 – UC2.9`)
- **Tác nhân chính:** `Nhân viên ghi chỉ số (reader)`, `Ban quản lý (manager)`, `Quản trị hệ thống (admin)`.
- **Tiền điều kiện:** Khách hàng `active`; đồng hồ chưa `replaced` (nếu `broken` chỉ cho phép `broken_estimate`); kỳ `MM/yyyy` đang ở trạng thái `open`.
- **Luồng sự kiện chính:**
  1. Tại `ReadingsControl`, chọn kỳ `MM/yyyy`, đồng hồ, loại ghi và nhập chỉ số mới.
  2. Nếu ĐH mới thay có dữ liệu chờ tại `dbo.meter_replacements`, hệ thống tự cộng dồn `replacement_old_consumption` với chế độ `replacement`.
  3. Gọi `BillingCalculator.ComputeConsumption(...)` tính $Q$, đồng thời gọi `AppRepositories.CheckConsumptionAnomaly(...)` so sánh với trung bình tối đa 6 kỳ gần nhất (nếu `enableAnomalyWarning = true` và vượt hệ số `2,5` lần sẽ bật hộp thoại xác nhận).
  4. Trong `SqlTransaction`, kiểm tra kỳ không bị khóa sổ (`closed`), kiểm tra Filtered Unique Index `UX_readings_meter_period_active (WHERE is_voided = 0)` chống trùng kỳ, lưu `dbo.meter_readings` và cập nhật `water_meters.last_reading`.
- **Hủy hiệu lực & ghi lại chỉ số (`VoidReading`):**
  - Khi chứng từ liên quan đã được duyệt hủy (`status = 'cancelled'`), nhân sự có quyền dùng chức năng **Hủy chỉ số** (nhập lý do bắt buộc) để đánh dấu `is_voided = 1` mà vẫn bảo toàn lịch sử, đồng bộ lại `last_reading` của đồng hồ và cho phép ghi lại chỉ số đúng cho chính kỳ đó.

---

## Kịch bản 4: Biểu giá linh hoạt, Tính tiền bậc thang & Phiếu báo nội bộ (`UC3.1 – UC3.3`)
- **Tác nhân chính:** `Nhân viên kế toán (accountant)`, `Ban quản lý (manager)`, `Quản trị hệ thống (admin)`.
- **Tiền điều kiện:** Đã có bản ghi chỉ số hợp lệ (`is_voided = 0`) chưa gắn chứng từ hiệu lực; nhóm KH có biểu giá `status = 'active'`, `approval_status = 'approved'` và ngày ghi nằm trong `[effective_from, effective_to]`.
- **Luồng sự kiện chính:**
  1. Kế toán soạn biểu giá (1–6 bậc, tùy chỉnh VAT, phí BVMT riêng theo nhóm KH và ngày hiệu lực) tại `TariffsControl` (`CreateTariff`, chặn chồng lấn thời gian hiệu lực). Trạng thái khởi tạo là `pending` khi Maker–Checker bật.
  2. Quản lý/Admin khác tài khoản người lập thực hiện **Phê duyệt** (`ApproveTariff`, cấm tự duyệt).
  3. Tại `InvoicesControl`, chọn chỉ số chờ xử lý, xem trước chi tiết qua `BillingCalculator.CalculateWaterBill()`, lập chứng từ trong `SqlTransaction` (sinh mã tuần tự qua `dbo.seq_invoice_code`).
  4. Mở **Xem & In** (`CrystalReportService`): xuất **Phiếu báo tiền nước & Bảng kê chi tiết (Tài liệu nội bộ)** có cảnh báo rõ chưa ký số/chưa tích hợp HĐĐT.
- **Luồng phụ / Ngoại lệ:** Không có biểu giá đã duyệt phù hợp ngày ghi chỉ số → hệ thống chặn lập chứng từ thay vì tự lấy nhầm biểu giá hết hạn.

---

## Kịch bản 5: Thu tiền đồng thời an toàn & Quá hạn (`UC3.4`)
- **Tác nhân chính:** `Nhân viên kế toán (accountant)`, `Quản trị hệ thống (admin)`.
- **Tiền điều kiện:** Chứng từ ở trạng thái cho phép thu (`issued`, `unpaid`, `partial`, `overdue`) và không ở trạng thái `approval_status = 'cancel_pending'`.
- **Luồng sự kiện chính:**
  1. Tại `PaymentsControl` hoặc `DebtsControl`, chọn chứng từ còn dư nợ, nhập số tiền thu và phương thức thanh toán.
  2. Gọi `dbo.sp_RecordPayment`: khóa dòng với `WITH (UPDLOCK, ROWLOCK)`, kiểm tra `cancel_pending`, kiểm tra `0 < amount <= remaining_amount`.
  3. Sinh mã giao dịch không trùng qua `NEXT VALUE FOR dbo.seq_payment_tx_code`, thêm dòng `dbo.payments`, cập nhật `paid_amount` và trạng thái `partial`/`paid`.
  4. Hỗ trợ in **Biên lai thu tiền (Mẫu 06-TT)** và **Phiếu thu (Mẫu 01-TT)**; hỗ trợ **Đóng sổ kỳ** và **Rà soát quá hạn** (`MarkOverdueInvoices`).

---

## Kịch bản 6: Kiểm soát Maker–Checker 2 lớp cho Hủy chứng từ (`UC3.7 – UC3.10`)
- **Tác nhân chính:** `Nhân viên kế toán (accountant)` (Maker), `Ban quản lý (manager)` / `Admin` (Checker).
- **Luồng sự kiện chính:**
  1. Khi phát hiện chứng từ lập sai chưa phát sinh thanh toán (`paid_amount = 0`), Kế toán bấm **Đề nghị hủy** (`RequestInvoiceCancel`), nhập lý do hủy → `approval_status = 'cancel_pending'`.
  2. Trong thời gian `cancel_pending`, `sp_RecordPayment` chặn mọi giao dịch thu tiền trên chứng từ đó.
  3. Quản lý hoặc Admin (khác `cancel_requested_by`) kiểm tra tại `InvoicesControl`, bấm **Duyệt hủy** để chấp thuận (`ApproveInvoiceCancel` cập nhật nguyên tử trong `SqlTransaction` `WHERE paid_amount = 0 AND status = @expected`) hoặc từ chối (`RejectInvoiceCancel`).
- **Luồng phụ / Ngoại lệ:**
  - Người gửi yêu cầu cố tình tự phê duyệt → hệ thống từ chối (*"Người gửi yêu cầu hủy không được tự phê duyệt hủy chính chứng từ này"*).
  - Giao dịch thu tiền vừa hoàn tất ngay trước lúc duyệt hủy → câu lệnh `UPDATE ... WHERE paid_amount = 0` và khóa `UPDLOCK` chặn hủy sai lệch sổ quỹ.
