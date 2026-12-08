# Hướng dẫn Triển khai, Vận hành & Bảo trì Doanh nghiệp – AquaBill v2.0

Tài liệu này mô tả cấu hình triển khai thực tế, nâng cấp cơ sở dữ liệu an toàn, phân quyền tối thiểu, sao lưu – khôi phục, và các hạng mục **bắt buộc phải hoàn tất / phê duyệt trước khi đưa vào vận hành chính thức (Production)**.

---

## 1. Mô hình triển khai thực tế (1 máy vs Nhiều máy mạng nội bộ LAN)

### 1.1. Mô hình máy đơn (1 máy trạm tại quầy / đánh giá nội bộ)
- Cài SQL Server 2022 Express (`.\SQLEXPRESS`) cùng máy chạy `AquaBill.exe`.
- `App.config` mặc định sử dụng Windows Integrated Security tới `.\SQLEXPRESS` (`AquaBill`).
- Phù hợp đơn vị siêu nhỏ hoặc thử nghiệm cục bộ; không dùng để đồng bộ nhiều quầy thu tiền cùng lúc.

### 1.2. Mô hình nhiều máy trong mạng nội bộ doanh nghiệp (Recommended cho sản xuất)
- **Máy chủ CSDL riêng (Windows Server + SQL Server 2022 Standard/Express):**
  - Mở cổng TCP `1433` chỉ cho phân mạng LAN nghiệp vụ (giới hạn bằng Windows Firewall / VLAN).
  - Cài đặt **chứng thư số TLS** hợp lệ (CA nội bộ hoặc chứng thư tin cậy) trên SQL Server Configuration Manager và bật **Force Encryption**.
  - Áp dụng script phân quyền tối thiểu [database/04_security_least_privilege.sql](../../database/04_security_least_privilege.sql) để tạo role `db_aquabill_app` (cấm `DELETE` trên `audit_logs`, `invoices`, `invoice_details`, `payments`, `meter_readings`, `schema_migrations`).
- **Các máy trạm (`AquaBill.exe`):**
  - **Phương án chuẩn (Khớp `Integrated Security=True` trong `App.config` khi có Active Directory Domain hoặc Windows Auth):**
    - Giữ `Integrated Security=True;Encrypt=True;TrustServerCertificate=False;` (không lưu mật khẩu SQL trong file config).
    - Trên SQL Server, gắn nhóm Windows/Domain vận hành (không thuộc `sysadmin` / `db_owner`) vào role `db_aquabill_app` theo **Cách 1** trong [04_security_least_privilege.sql](../../database/04_security_least_privilege.sql).
    ```xml
    <add name="AquaBillSqlServer"
         connectionString="Data Source=SQL-PROD-01,1433;Initial Catalog=AquaBill;Integrated Security=True;Encrypt=True;TrustServerCertificate=False;Connect Timeout=15;"
         providerName="System.Data.SqlClient" />
    ```
  - **Phương án thay thế (LAN Workgroup không có Domain – dùng SQL Login):**
    - Tạo SQL Login riêng `[aquabill_svc]` gắn vào `db_aquabill_app` theo **Cách 2** trong `04_security_least_privilege.sql`, bỏ `Integrated Security=True` trong `AquaBill.exe.config`, thay bằng `User ID=aquabill_svc;Password=<MẬT_KHẨU_MẠNH>;Encrypt=True;TrustServerCertificate=False;` rồi bật **Mã hóa chuỗi kết nối (DPAPI)** trong `SettingsControl`.
  - Giữ `<add key="AllowRememberPassword" value="false" />` để không lưu thông tin đăng nhập cục bộ trên máy dùng chung.

---

## 2. Quy trình khởi tạo & nâng cấp cơ sở dữ liệu an toàn

### 2.1. Khởi tạo mới hoàn toàn (Fresh Install)
1. Chạy lần lượt bằng SSMS hoặc `sqlcmd`:
   - `database\01_schema_sqlserver.sql` *(Idempotent, không có lệnh `DROP TABLE`)*
   - `database\02_seed_sqlserver.sql` *(Chỉ nạp `roles`, `customer_types`, cấu hình mặc định `system_settings`; KHÔNG tạo tài khoản mật khẩu yếu)*
   - `database\03_procedures_views.sql` *(Tạo Views và `sp_RecordPayment` dùng `SEQUENCE`)*
   - `database\04_security_least_privilege.sql` *(Tạo role `db_aquabill_app` và gán quyền tối thiểu)*
2. Quản trị viên tạo tài khoản Admin ban đầu trong `dbo.users` kèm `must_change_password = 1` và mật khẩu mạnh >= 12 ký tự (băm bằng `PBKDF2-SHA256` hoặc đổi ngay ở lần đăng nhập đầu tiên).
3. Chỉ trong môi trường DEV/TEST nội bộ mới dùng [database/dev/99_dev_reset_and_seed.sql](../../database/dev/99_dev_reset_and_seed.sql) (mặc định tự chặn bằng `@ConfirmDevReset = 0`).

### 2.2. Nâng cấp từ lược đồ v1 lên v2 (KHÔNG mất dữ liệu)
> **NGUYÊN TẮC BẮT BUỘC:** Tuyệt đối **không** chạy script reset trên DB đang hoạt động. Thực hiện Backup Full & Verify trước khi chạy migration.

1. Sao lưu đầy đủ và kiểm tra tính toàn vẹn backup (xem mục 3).
2. Kết nối đúng database mục tiêu (`AquaBill`) và chạy lần lượt:
   - `database\migrations\001_baseline_schema.sql`
   - `database\migrations\002_enterprise_hardening.sql` *(bổ sung cột bảo mật đăng nhập, `tax_code`/`citizen_id`, `is_voided` + filtered unique index, `meter_replacements`, Maker–Checker trên `water_tariffs`/`invoices`, `audit_logs`, `system_settings`, `seq_invoice_code`, `seq_payment_tx_code`)*
   - `database\migrations\003_views_and_procedures.sql` *(cập nhật 4 Views & `sp_RecordPayment`)*
3. Xác nhận bảng `dbo.schema_migrations` ghi nhận đủ `001_baseline_schema`, `002_enterprise_hardening`, `003_views_and_procedures`.

---

## 3. Sao lưu, Kiểm thử Khôi phục & Vận hành (Backup / Restore / Logging)

- Tham khảo kịch bản mẫu tại [database/05_backup_restore_sample.sql](../../database/05_backup_restore_sample.sql).
- **Khuyến nghị sản xuất:**
  - Bật `FULL` Recovery Model nếu cần Point-In-Time Restore (PITR).
  - Lập lịch tự động: **Full Backup** hằng đêm (`WITH CHECKSUM`) + **Log Backup** mỗi 15–30 phút (hoặc Differential hằng ngày) + sao chép ra ổ đĩa ngoài / NAS độc lập.
  - Tự động kiểm tra `RESTORE VERIFYONLY` sau mỗi lần sao lưu và **diễn tập khôi phục sang DB thử nghiệm** (`AquaBill_RestoreDrill` + `DBCC CHECKDB`) ít nhất 1 lần/tháng.
- **Nhật ký hệ thống & Kiểm toán:**
  - Nhật ký nghiệp vụ & bảo mật lưu tập trung trên SQL Server tại `dbo.audit_logs` (kèm tên máy trạm, tài khoản, vai trò, hành động, đối tượng và chi tiết xuất Excel).
  - Nhật ký lỗi kỹ thuật cục bộ lưu tại `%LOCALAPPDATA%\AquaBill\logs\aquabill-yyyyMMdd.log`.

---

## 4. SAP Crystal Reports (Tùy chọn) & Đóng gói phát hành (Release / Rollback)

- **Chế độ mặc định (`UseCrystalReports = false`):** Ứng dụng dùng bộ dựng GDI+ (`PrintDocument` / `PrintPreviewDialog`) để xem trước và in 10 mẫu chứng từ nội bộ mà không cần cài SAP Crystal Reports Runtime.
- **Chế độ Crystal Reports (`UseCrystalReports = true`):** Doanh nghiệp cần cài đặt SAP Crystal Reports Runtime đúng kiến trúc CPU (`AnyCPU` / `x86` / `x64`), thiết kế các tệp `.rpt` từ [src/AquaBill.WinForms/Reports/AquaBillReportDataSet.xsd](../../src/AquaBill.WinForms/Reports/AquaBillReportDataSet.xsd) và đặt vào thư mục cấu hình `CrystalReportFolder` (mặc định `Reports\`). Hiện chưa có tệp `.rpt` biên dịch sẵn trong kho mã nguồn.
- **Phiên bản & Kiểm thử trước phát hành:**
  - Phiên bản assembly quản lý tại [src/AquaBill.WinForms/Properties/AssemblyInfo.cs](../../src/AquaBill.WinForms/Properties/AssemblyInfo.cs) (`2.0.0.0`).
  - Trước mỗi đợt phát hành bản cập nhật WinForms:
    1. Chạy `MSBuild.exe AquaBill.sln /t:Rebuild /p:Configuration=Release` (0 errors).
    2. Chạy toàn bộ bộ kiểm thử `tests\AquaBill.Tests\bin\Release\AquaBill.Tests.exe` (mỗi lần chạy tự tạo DB duy nhất `AquaBill_Test_<timestamp>_<id>` và chỉ dọn DB do chính lượt chạy đó tạo, bắt buộc **100% PASS**).
    3. Nếu có bản nâng cấp lược đồ, sao lưu toàn bộ DB + giữ bản thực thi (`AquaBill.exe`, `AquaBill.exe.config`) phiên bản cũ để sẵn sàng **Rollback** ứng dụng nếu phát sinh sự cố giao diện.

---

## 5. Danh sách hạng mục CHẶN Go-Live (Phải hoàn tất trước vận hành chính thức)

| STT | Hạng mục chặn | Trạng thái hiện tại | Đơn vị chịu trách nhiệm |
|---|---|---|---|
| 1 | **Tích hợp nhà cung cấp Hóa đơn điện tử (HĐĐT) & Chữ ký số thật** | Chưa tích hợp. Hệ thống đã gỡ chữ ký giả và đổi bản in thành **Phiếu báo tiền nước nội bộ**, đồng thời chuẩn bị sẵn interface `IEInvoiceProvider` (chặn xuất HĐĐT qua `UnconfiguredEInvoiceProvider`). | Đối tác HĐĐT (VNPT/Viettel/MISA...) + Đội phát triển |
| 2 | **Phê duyệt thuế suất GTGT & phí BVMT theo từng nhóm khách hàng/địa phương** | Đã hỗ trợ cấu hình riêng `tax_rate` & `env_fee_rate` trên từng biểu giá và quy trình Maker–Checker. Tuy nhiên tỷ lệ áp dụng cho từng đối tượng (đặc biệt nước thải công nghiệp theo NĐ 53/2020/NĐ-CP và quy định HĐND tỉnh) cần văn bản phê duyệt chính thức. | **Kế toán trưởng** / Ban tài chính |
| 3 | **Tuân thủ Bảo vệ dữ liệu cá nhân (NĐ 13/2023/NĐ-CP & Luật 91/2025/QH15)** | Hệ thống lưu SĐT, email, địa chỉ, MST/CCCD và ghi log xuất Excel. Doanh nghiệp cần ban hành văn bản thông báo/đồng ý xử lý dữ liệu với khách hàng và hồ sơ Đánh giá tác động theo quy định. | **Pháp chế** / An toàn thông tin |
| 4 | **Hạ tầng SQL Server tập trung, chứng thư TLS & Tài khoản vận hành thật** | Đã có script phân quyền tối thiểu & hướng dẫn backup. Cần cấu hình máy chủ thực tế, cài chứng thư TLS và tạo tài khoản nhân sự mật khẩu mạnh (không dùng dữ liệu/mật khẩu dev). | **Quản trị hệ thống (IT Ops)** |
| 5 | **Kiểm thử chấp nhận người dùng (UAT) & Diễn tập khôi phục DB trên hạ tầng thật** | Cần chạy UAT thực tế trên dữ liệu giả lập đại diện và diễn tập `RESTORE DATABASE` + `DBCC CHECKDB` trước ngày Go-Live. | QA / Vận hành / Nghiệp vụ |
