# AquaBill – Phần mềm Quản lý Khách hàng & Tính tiền Nước Sạch

Đồ tài bài tập lớn môn **Ứng dụng Tin học trong Tài chính – Ngân hàng / Kế toán** – Lớp `D.12.48.02` – Viện Công nghệ Thông tin, Trường Đại học Tài chính – Ngân hàng Hà Nội.

**AquaBill** là ứng dụng Desktop xây dựng bằng **C# Windows Forms (.NET Framework 4.8)** kết nối **Microsoft SQL Server 2022 Express**, giúp tin học hóa trọn vẹn quy trình nghiệp vụ tại đơn vị cấp nước sạch: quản lý khách hàng, đồng hồ nước, ghi chỉ số theo kỳ, tính tiền nước theo biểu giá bậc thang lũy tiến, lập hóa đơn, ghi nhận thanh toán, theo dõi công nợ quá hạn và in báo cáo.

---

## Mục lục
1. [Thành viên thực hiện & Phân công nhiệm vụ](#1-thành-viên-thực-hiện--phân-công-nhiệm-vụ)
2. [Công nghệ sử dụng](#2-công-nghệ-sử-dụng)
3. [Các chức năng & Màn hình của hệ thống](#3-các-chức-năng--màn-hình-của-hệ-thống)
4. [Quy trình nghiệp vụ & Thuật toán tính tiền nước bậc thang](#4-quy-trình-nghiệp-vụ--thuật-toán-tính-tiền-nước-bậc-thang)
5. [Thiết kế Cơ sở dữ liệu (12 bảng SQL Server 2022)](#5-thiết-kế-cơ-sở-dữ-liệu-12-bảng-sql-server-2022)
6. [Sơ đồ phân tích & thiết kế hệ thống](#6-sơ-đồ-phân-tích--thiết-kế-hệ-thống)
7. [Cấu trúc thư mục mã nguồn](#7-cấu-trúc-thư-mục-mã-nguồn)
8. [Hướng dẫn cài đặt & chạy từ A đến Z](#8-hướng-dẫn-cài-đặt--chạy-từ-a-đến-z)
9. [Tài khoản đăng nhập mẫu](#9-tài-khoản-đăng-nhập-mẫu)

---

## 1. Thành viên thực hiện & Phân công nhiệm vụ

| STT | Họ và tên | Mã sinh viên | Nhiệm vụ chính | Phần báo cáo phụ trách |
|---|---|---|---|---|
| 1 | **Kiều Gia Huy** | `2354800081` | Lập trình toàn bộ ứng dụng C# WinForms & cơ sở dữ liệu SQL Server; hỗ trợ nhóm chạy phần mềm | **Phần Phụ lục** (Link GitHub + giải thích code chính) |
| 2 | **Ngô Gia Huy** | `2354800106` | Thiết kế sơ đồ ERD 12 bảng; chạy CSDL trên SQL Server 2022 Express | **Phần 2 – CSDL** (Hình ERD + mô tả 12 bảng, khóa chính/ngoại) |
| 3 | **Nguyễn Duy Anh** | `2354800063` | Phân tích nghiệp vụ và thuật toán tính tiền nước bậc thang (`25 m³ = 166.750 đ`) | **Phần 1** (Đặt bài toán) + **Phần 2** (Use Case, Flowchart & Thuật toán) |
| 4 | **Nguyễn Trung Đức** | `2354800027` | Chạy phần mềm, chụp ảnh và viết hướng dẫn **8 màn hình đầu** (*Đăng nhập → Biểu giá nước*) | **Nửa đầu Phần 3** (Cài đặt phần mềm) |
| 5 | **Đinh Tiến Đạt** | `2354800079` | Chụp ảnh và viết hướng dẫn **6 màn hình cuối** (*Hóa đơn → Thoát*); làm bìa và ghép Word | **Nửa sau Phần 3** + **Trang bìa, Bảng phân công & Ghép file Word** |

---

## 2. Công nghệ sử dụng

| Thành phần | Công nghệ / Phiên bản | Vai trò |
|---|---|---|
| **Ngôn ngữ & UI** | C# / Windows Forms (`.NET Framework 4.8`) | Giao diện Desktop chạy trực tiếp trên Windows |
| **Cơ sở dữ liệu** | Microsoft SQL Server 2022 Express (`.\SQLEXPRESS`) | Lưu trữ tập trung 12 bảng, 4 Views, Stored Procedure |
| **Công cụ quản trị DB** | SQL Server Management Studio (SSMS 2022) | Chạy script khởi tạo, kiểm tra dữ liệu và câu truy vấn |
| **Kết nối dữ liệu** | ADO.NET (`System.Data.SqlClient`) | Truy vấn tham số hóa (`SqlParameter`), `SqlTransaction` |
| **Báo cáo & In ấn** | SAP Crystal Reports (`AquaBillReportDataSet.xsd`, `CrystalReportService.cs`) | In hóa đơn chi tiết bậc, báo cáo doanh thu & công nợ (kèm `PrintPreviewDialog` dựng sẵn) |
| **Môi trường lập trình** | Visual Studio 2022 / Visual Studio Code (`MSBuild.exe`) | Biên dịch `AquaBill.sln` và chạy ứng dụng |

---

## 3. Các chức năng & Màn hình của hệ thống

Ứng dụng khởi chạy từ `Program.Main()` → Form `DangNhap` → Form chính `frmMain` (gồm thanh `MenuStrip` 5 nhóm: **Hệ thống**, **Quản lý**, **Nghiệp vụ**, **Thống kê - Báo cáo**, **Trợ giúp** và Sidebar điều hướng).

### Danh sách 14 thành phần giao diện (`src/AquaBill.WinForms/Forms/`)
1. **`DangNhap.cs`:** Đăng nhập tài khoản (kiểm tra mật khẩu băm `SHA256` / `PBKDF2`), hiển thị trạng thái kết nối SQL Server 2022.
2. **`frmMain.cs`:** Khung giao diện chính chứa `MenuStrip`, Sidebar thu gọn/mở rộng, thông tin người dùng đang đăng nhập, nút **Đăng xuất** và nút **Thoát**. Mục *Người dùng và phân quyền* & *Cài đặt hệ thống* chỉ hiển thị đối với vai trò `admin`.
3. **`DashboardControl.cs`:** Hiển thị 5 thẻ KPI tổng quan và 3 biểu đồ thống kê (`chartRevenue`, `chartConsumption`, `chartCustomerGroup`) cùng danh sách hóa đơn gần đây, công nợ quá hạn, giao dịch thanh toán và nhật ký hoạt động.
4. **`CustomersControl.cs`:** Thêm, sửa, tìm kiếm, lọc và chuyển trạng thái (`active` / `inactive`) hồ sơ khách hàng.
5. **`CustomerTypesControl.cs`:** Quản lý 4 nhóm khách hàng (`SH` – Hộ sinh hoạt, `KD` – Kinh doanh dịch vụ, `SX` – Sản xuất công nghiệp, `HC` – Cơ quan hành chính).
6. **`MetersControl.cs`:** Quản lý đồng hồ nước theo khách hàng (`active`, `broken`, `replaced`) và nghiệp vụ **Thay thế đồng hồ** (chuyển đồng hồ cũ sang `replaced` và tạo đồng hồ mới vẫn giữ nguyên lịch sử chỉ số cũ).
7. **`ReadingsControl.cs`:** Ghi nhận chỉ số nước theo kỳ tính tiền (`normal`, `rollover` – quay vòng đồng hồ, `replacement`, `broken_estimate`), tự động chặn ghi trùng kỳ và chặn chỉ số âm với loại ghi thường.
8. **`TariffsControl.cs`:** Thiết lập biểu giá bậc thang theo từng nhóm khách hàng, kiểm tra tính liên tục giữa các bậc (`min_usage` bậc sau = `max_usage` bậc trước) và **Mô phỏng tính tiền thử** trực tiếp trên giao diện.
9. **`InvoicesControl.cs`:** Chọn bản ghi chỉ số chưa lập hóa đơn, xem trước chi tiết từng bậc, lập hóa đơn trong `SqlTransaction` (chống lập trùng bằng Filtered Unique Index `UX_invoices_active_reading`), hỗ trợ hủy hóa đơn nháp/chưa thu tiền và mở bản in hóa đơn.
10. **`PaymentsControl.cs`:** Ghi nhận thu tiền theo từng hóa đơn (`cash` – tiền mặt, `bank_transfer` – chuyển khoản, `e_wallet` – ví điện tử), hỗ trợ thanh toán đủ hoặc một phần qua `dbo.sp_RecordPayment`.
11. **`DebtsControl.cs`:** Theo dõi danh sách hóa đơn còn nợ / quá hạn từ View `vw_DebtAging` (số ngày quá hạn, dư nợ còn lại) và hỗ trợ thu nợ nhanh.
12. **`ReportsControl.cs`:** Thống kê sản lượng nước tiêu thụ, doanh thu theo kỳ và xuất xem trước báo cáo qua `CrystalReportService`.
13. **`UsersControl.cs`:** *(Chỉ `admin`)* Quản lý tài khoản nhân viên, gán 5 vai trò phân quyền, khóa/mở khóa và đặt lại mật khẩu.
14. **`SettingsControl.cs`:** *(Chỉ `admin`)* Cấu hình thông tin đơn vị cấp nước (`companyName`, `taxCode`, `hotline`, `address`), tỷ lệ VAT mặc định (`5%`), phí BVMT (`10%`), hạn thanh toán (`15 ngày`) và ngưỡng cảnh báo tiêu thụ bất thường (`2.5x`) lưu vào `App.config`.

---

## 4. Quy trình nghiệp vụ & Thuật toán tính tiền nước bậc thang

### 4.1. Luồng nghiệp vụ tổng thể
1. Tiếp nhận **Khách hàng** (`customers`) thuộc một trong 4 nhóm (`customer_types`) → Gắn **Đồng hồ nước** (`water_meters`).
2. Mở **Kỳ ghi chỉ số** (`billing_periods`) → Nhân viên ghi **Chỉ số nước** (`meter_readings`), tính lượng tiêu thụ $Q$.
3. Kế toán chọn chỉ số chờ xử lý → Hệ thống lấy biểu giá hiệu lực (`water_tariffs` + `tariff_tiers`) chạy `BillingCalculator` → Ghi đồng thời `invoices` và `invoice_details` trong `SqlTransaction`.
4. Phát hành & in hóa đơn (`vw_InvoicePrint`) → Ghi nhận **Thanh toán** (`payments`) qua `sp_RecordPayment` → Tự động chuyển trạng thái hóa đơn sang `partial` (trả một phần) hoặc `paid` (trả đủ 100%).

### 4.2. Công thức & Ví dụ minh họa thực tế (`25 m³ = 166.750 đ`)
Dữ liệu mẫu hóa đơn **`HD-202612-0101`** (Khách hàng `KH-001` – Nguyễn Văn An, nhóm `Hộ sinh hoạt`, áp dụng biểu giá `BG-SH-2026` gồm thuế VAT **5%** và phí BVMT **10%**):
- Chỉ số đầu kỳ: `1.250 m³` | Chỉ số cuối kỳ: `1.275 m³` → Lượng nước tiêu thụ **$Q = 1.275 - 1.250 = 25\text{ m}^3$**.
- Phân bổ qua các bậc lũy tiến:
  - **Bậc 1** (`0 - 10 m³`): `10 × 5.000` = **`50.000 đ`**
  - **Bậc 2** (`Trên 10 - 20 m³`): `10 × 6.000` = **`60.000 đ`**
  - **Bậc 3** (`Trên 20 - 30 m³`): `5 × 7.000` = **`35.000 đ`**
  - **Bậc 4** (`Trên 30 m³`): `0 × 8.000` = **`0 đ`**
- Tiền nước trước thuế ($T_{\text{nước}}$): `50.000 + 60.000 + 35.000 = 145.000 đ`
- Thuế GTGT / VAT (5%): `145.000 × 5% = 7.250 đ`
- Phí bảo vệ môi trường (10%): `145.000 × 10% = 14.500 đ`
- **Tổng tiền thanh toán:** `145.000 + 7.250 + 14.500` = **`166.750 đ`**

---

## 5. Thiết kế Cơ sở dữ liệu (12 bảng SQL Server 2022)

CSDL `AquaBill` được chuẩn hóa gồm **12 bảng**, **4 SQL Views** và **1 Stored Procedure**:

| STT | Tên bảng | Ý nghĩa | Khóa & Ràng buộc chính |
|---|---|---|---|
| 1 | `roles` | Danh mục 5 vai trò phân quyền | `PK id`, `UQ role_code` |
| 2 | `users` | Tài khoản nhân viên sử dụng phần mềm | `PK id`, `UQ username`, `UQ email`, `FK role_id -> roles(id)` |
| 3 | `customer_types` | 4 nhóm khách hàng (`SH`, `KD`, `SX`, `HC`) | `PK id`, `UQ type_code` |
| 4 | `customers` | Hồ sơ khách hàng | `PK id`, `UQ customer_code`, `FK customer_type_id -> customer_types(id)` |
| 5 | `water_meters` | Đồng hồ nước lắp đặt cho khách hàng | `PK id`, `UQ meter_code`, `UQ serial_number`, `FK customer_id -> customers(id)` |
| 6 | `billing_periods` | Kỳ ghi chỉ số & tính tiền hàng tháng | `PK id`, `UQ period_code`, `CK status IN ('open','closed')` |
| 7 | `meter_readings` | Chỉ số đầu kỳ, cuối kỳ và sản lượng tiêu thụ | `PK id`, `UQ (water_meter_id, billing_period_id)`, `FK water_meter_id`, `FK billing_period_id`, `FK recorded_by`, `CK consumption >= 0` |
| 8 | `water_tariffs` | Biểu giá nước áp dụng theo nhóm khách hàng | `PK id`, `UQ tariff_code`, `FK customer_type_id`, `tax_rate = 0.05`, `env_fee_rate = 0.10` |
| 9 | `tariff_tiers` | Chi tiết từng bậc định mức & đơn giá | `PK id`, `UQ (tariff_id, tier_order)`, `FK tariff_id -> water_tariffs(id) ON DELETE CASCADE` |
| 10 | `invoices` | Hóa đơn tiền nước (`draft`, `issued`, `unpaid`, `partial`, `paid`, `overdue`, `cancelled`) | `PK id`, `UQ invoice_code`, Filtered Unique Index `UX_invoices_active_reading`, `FK customer_id`, `FK meter_reading_id`, `FK billing_period_id`, `FK tariff_id` |
| 11 | `invoice_details` | Bảng phân rã tiền nước chi tiết theo từng bậc của hóa đơn | `PK id`, `FK invoice_id -> invoices(id) ON DELETE CASCADE` |
| 12 | `payments` | Lịch sử giao dịch thu tiền hóa đơn | `PK id`, `UQ transaction_code`, `FK invoice_id -> invoices(id)`, `FK collected_by -> users(id)`, `CK amount > 0` |

### Views & Stored Procedure (`database/03_procedures_views.sql`)
- `dbo.vw_InvoiceSummary`: Tổng hợp thông tin hóa đơn, khách hàng, kỳ và số tiền còn lại (`remaining_amount`).
- `dbo.vw_InvoicePrint`: Kết xuất chi tiết hóa đơn kèm từng dòng bậc giá để in (`rptHoaDonNuoc.rpt` / `PrintPreviewDialog`).
- `dbo.vw_DebtAging`: Thống kê các hóa đơn chưa thanh toán đủ (`remaining_amount > 0`) và số ngày quá hạn (`overdue_days`) cho `rptCongNo.rpt`.
- `dbo.vw_MonthlyRevenue`: Tổng hợp sản lượng tiêu thụ, tổng tiền phát hành, đã thu và dư nợ theo kỳ & nhóm khách hàng cho `rptDoanhThuThang.rpt`.
- `dbo.sp_RecordPayment`: Ghi nhận thanh toán có khóa hàng (`UPDLOCK, ROWLOCK`) trong `TRANSACTION`, chặn thu quá số dư còn lại và tự động cập nhật trạng thái `partial` / `paid`.

---

## 6. Sơ đồ phân tích & thiết kế hệ thống

### 6.1. Sơ đồ Ca sử dụng (Use Case Diagram)
![Sơ đồ Ca sử dụng AquaBill](docs/diagrams/use-case/aquabill-use-case.png)

### 6.2. Sơ đồ Thực thể Liên kết (ERD – 12 bảng SQL Server)
![Sơ đồ ERD 12 bảng AquaBill](docs/diagrams/erd/aquabill-erd-12-tables.png)

### 6.3. Lưu đồ thuật toán tính tiền nước bậc thang (`25 m³ = 166.750 đ`)
![Lưu đồ thuật toán tính tiền nước](docs/diagrams/flowchart/aquabill-flowchart-billing.png)

---

## 7. Cấu trúc thư mục mã nguồn

```text
AquaBill/
├── AquaBill.sln
├── .vscode/
│   ├── extensions.json
│   ├── launch.json
│   └── tasks.json
├── database/
│   ├── 01_schema_sqlserver.sql
│   ├── 02_seed_sqlserver.sql
│   ├── 03_procedures_views.sql
│   └── AquaBill_Full_SSMS2022.sql
├── docs/
│   ├── diagrams/
│   │   ├── erd/aquabill-erd-12-tables.png
│   │   ├── flowchart/aquabill-flowchart-billing.png
│   │   └── use-case/aquabill-use-case.png
│   └── reports/
│       └── Bang-Phan-Cong-Nhiem-Vu-Moi.docx
└── src/
    └── AquaBill.WinForms/
        ├── App.config
        ├── AquaBill.WinForms.csproj
        ├── Program.cs
        ├── Components/
        │   ├── ErpControls.cs
        │   └── VectorIcons.cs
        ├── Data/
        │   ├── DbHelper.cs
        │   └── PasswordHasher.cs
        ├── Models/
        │   └── Entities.cs
        ├── Services/
        │   ├── AppRepositories.cs
        │   ├── AuthService.cs
        │   └── BillingCalculator.cs
        ├── Reports/
        │   ├── AquaBillReportDataSet.xsd
        │   └── CrystalReportService.cs
        └── Forms/
            ├── DangNhap.cs
            ├── frmMain.cs
            ├── DashboardControl.cs
            ├── CustomersControl.cs
            ├── CustomerTypesControl.cs
            ├── MetersControl.cs
            ├── ReadingsControl.cs
            ├── TariffsControl.cs
            ├── InvoicesControl.cs
            ├── PaymentsControl.cs
            ├── DebtsControl.cs
            ├── ReportsControl.cs
            ├── UsersControl.cs
            ├── SettingsControl.cs
            └── UiTheme.cs
```

---

## 8. Hướng dẫn cài đặt & chạy từ A đến Z

### Bước 1: Yêu cầu môi trường
- Hệ điều hành Windows 10 / 11, đã cài **.NET Framework 4.8**.
- **Microsoft SQL Server 2022 Express** (`.\SQLEXPRESS`) và **SSMS 2022**.
- **Visual Studio 2022** (hoặc **Visual Studio Code** dùng `MSBuild.exe` của `.NET Framework 4.8`).

### Bước 2: Khởi tạo Database mẫu trên SQL Server 2022
- **Cách 1 (SSMS 2022):**
  1. Mở SSMS 2022, kết nối Server name: `.\SQLEXPRESS` (Windows Authentication).
  2. Mở file [database/AquaBill_Full_SSMS2022.sql](database/AquaBill_Full_SSMS2022.sql) và bấm **Execute (F5)** để tạo CSDL `AquaBill` gồm 12 bảng, dữ liệu mẫu, 4 Views và `sp_RecordPayment`.
- **Cách 2 (Terminal / PowerShell):**
  ```powershell
  sqlcmd -S ".\SQLEXPRESS" -E -b -f 65001 -i database\AquaBill_Full_SSMS2022.sql
  ```
- *(Lưu ý: Nếu SQL Server trên máy dùng instance mặc định `MSSQLSERVER`, mở [src/AquaBill.WinForms/App.config](src/AquaBill.WinForms/App.config) và đổi `Data Source=.\SQLEXPRESS` thành `Data Source=.`.)*

### Bước 3: Biên dịch và chạy ứng dụng
- **Mở bằng Visual Studio 2022:** Mở file `AquaBill.sln`, chọn cấu hình `Debug` hoặc `Release` rồi nhấn **`F5`** (`Start`).
- **Mở bằng Visual Studio Code:**
  1. Mở thư mục `d:\AqualBill` trong VS Code.
  2. Nhấn **`Ctrl + Shift + B`** để chạy Task `Build AquaBill (.NET 4.8)` (hoặc chạy trực tiếp bằng lệnh bên dưới):
     ```powershell
     C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe AquaBill.sln /p:Configuration=Debug /m
     .\src\AquaBill.WinForms\bin\Debug\AquaBill.exe
     ```

### Bước 4: Cấu hình in Crystal Reports 2022 (Tùy chọn)
- Mặc định trong `App.config`, `UseCrystalReports` đặt là `false`: ứng dụng sử dụng sẵn `PrintPreviewDialog` của WinForms để xem trước và in trực tiếp mà không cần cài thêm Crystal Reports Runtime.
- Khi máy đã cài **SAP Crystal Reports 2022 Runtime / Designer**: thiết kế 3 mẫu `rptHoaDonNuoc.rpt`, `rptDoanhThuThang.rpt`, `rptCongNo.rpt` trỏ tới [src/AquaBill.WinForms/Reports/AquaBillReportDataSet.xsd](src/AquaBill.WinForms/Reports/AquaBillReportDataSet.xsd), đặt vào thư mục `Reports\` cạnh file `.exe` và sửa `<add key="UseCrystalReports" value="true" />` trong `App.config`.

---

## 9. Tài khoản đăng nhập mẫu

Tất cả tài khoản dữ liệu mẫu đều dùng mật khẩu chung **`123456`** (lưu bằng hàm băm `SHA256` kèm salt trong `dbo.users`):

| Tên đăng nhập | Họ và tên | Vai trò | Quyền thao tác chính |
|---|---|---|---|
| `kieugiahuy` | Kiều Gia Huy | `admin` (Quản trị viên) | Toàn quyền toàn bộ chức năng + Người dùng & Cài đặt hệ thống |
| `ngogiahuy` | Ngô Gia Huy | `accountant` (Nhân viên kế toán) | Quản lý biểu giá, lập hóa đơn, thanh toán, công nợ và báo cáo |
| `nguyenduyan` | Nguyễn Duy An | `manager` (Người quản lý) | Xem Dashboard, thống kê doanh thu và báo cáo tổng hợp |
| `nguyentrungduc` | Nguyễn Trung Đức | `staff` (Nhân viên quản lý) | Quản lý khách hàng, nhóm khách hàng, đồng hồ nước và chỉ số |
| `dinhtiendat` | Đinh Tiến Đạt | `reader` (Nhân viên ghi chỉ số) | Xem danh sách đồng hồ và ghi chỉ số tiêu thụ hàng kỳ |
