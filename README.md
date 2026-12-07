# AquaBill – Phần mềm Quản lý Khách hàng & Tính tiền Nước Sạch

Đề tài bài tập lớn học phần **Ứng dụng Tin học trong Tài chính – Ngân hàng** – Lớp `D12.48.02` – Ngành Công nghệ Thông tin, Trường Đại học Tài chính – Ngân hàng Hà Nội.  
Giảng viên hướng dẫn: **Vũ Bá Anh**.

**AquaBill** là ứng dụng Desktop xây dựng bằng **C# Windows Forms (.NET Framework 4.8)** kết nối **Microsoft SQL Server 2022 Express** qua ADO.NET (`System.Data.SqlClient`), giúp tin học hóa trọn vẹn quy trình nghiệp vụ tại đơn vị cấp nước sạch: quản lý nhóm khách hàng và hồ sơ khách hàng, quản lý vòng đời đồng hồ nước, ghi chỉ số theo kỳ (4 chế độ), tính tiền nước theo biểu giá bậc thang lũy tiến, lập và phát hành hóa đơn, ghi nhận thanh toán, theo dõi công nợ quá hạn, thống kê doanh thu và in ấn chứng từ/báo cáo với giao diện tông màu nước biển (Water Blue) đồng bộ.

---

## Mục lục
1. [Thành viên thực hiện & Phân công nhiệm vụ](#1-thành-viên-thực-hiện--phân-công-nhiệm-vụ)
2. [Công nghệ sử dụng](#2-công-nghệ-sử-dụng)
3. [Các chức năng & Màn hình của hệ thống](#3-các-chức-năng--màn-hình-của-hệ-thống)
4. [Quy trình nghiệp vụ & Thuật toán tính tiền nước bậc thang](#4-quy-trình-nghiệp-vụ--thuật-toán-tính-tiền-nước-bậc-thang)
5. [Thiết kế Cơ sở dữ liệu (12 bảng SQL Server 2022)](#5-thiết-kế-cơ-sở-dữ-liệu-12-bảng-sql-server-2022)
6. [Sơ đồ phân tích & thiết kế hệ thống (Chuẩn theo Báo cáo)](#6-sơ-đồ-phân-tích--thiết-kế-hệ-thống-chuẩn-theo-báo-cáo)
7. [Cấu trúc thư mục mã nguồn](#7-cấu-trúc-thư-mục-mã-nguồn)
8. [Hướng dẫn cài đặt & chạy từ A đến Z](#8-hướng-dẫn-cài-đặt--chạy-từ-a-đến-z)
9. [Tài khoản đăng nhập mẫu](#9-tài-khoản-đăng-nhập-mẫu)

---

## 1. Thành viên thực hiện & Phân công nhiệm vụ

Nhóm thực hiện gồm 05 thành viên, mỗi thành viên đảm nhiệm một vai trò (tác nhân) độc lập trong hệ thống AquaBill:

| STT | Họ và tên | Mã sinh viên | Vai trò phần mềm (Actor) | Chức năng phần mềm phụ trách | Phần báo cáo & sơ đồ phụ trách |
|---|---|---|---|---|---|
| 1 | **Kiều Gia Huy** *(Nhóm trưởng)* | `2354800081` | **Quản trị hệ thống** (`admin` / `kieugiahuy`) | Toàn quyền 13 mục điều hướng; Quản lý tài khoản & phân quyền 5 vai trò (`UsersControl`); Cấu hình hệ thống VAT/BVMT/DPAPI (`SettingsControl`); Trung tâm Báo cáo & In ấn 10 mẫu chứng từ | Kiến trúc C# WinForms & SQL Server; **Phần 1** (Đặt bài toán 1.1–1.4); **Phần 3** (Cài đặt); **Phụ lục** (PL.1, PL.2); Vẽ **Biểu đồ triển khai** |
| 2 | **Ngô Gia Huy** | `2354800106` | **Nhân viên kế toán** (`accountant` / `ngogiahuy`) | Biểu giá bậc thang & tính thử (`TariffsControl`); Lập, phát hành & in hóa đơn GTGT (`InvoicesControl`); Thu tiền, in Biên lai `06-TT` & Phiếu thu `01-TT` (`PaymentsControl`); Theo dõi công nợ & in giấy báo nợ (`DebtsControl`); Báo cáo doanh thu & bảng kê GTGT 5% | Thiết kế CSDL 12 bảng, 4 Views & `sp_RecordPayment`; **Phần 2 – mục 2.2** (Thiết kế CSDL & ERD 12 bảng); Vẽ **Biểu đồ lớp phân tích** |
| 3 | **Nguyễn Trung Đức** | `2354800027` | **Nhân viên CSKH** (`staff` / `nguyentrungduc`) | Quản lý 4 nhóm khách hàng (`CustomerTypesControl`); Hồ sơ khách hàng, nhập/xuất Excel, in Phiếu đăng ký & Hợp đồng cấp nước (`CustomersControl`); Quản lý vòng đời đồng hồ: gắn mới, sửa, thay thế (`MetersControl`) | Kiểm thử luồng khách hàng, đồng hồ & mẫu phiếu/hợp đồng; **Phần 2 – mục 2.1** (Biểu đồ hoạt động) & mục Thiết kế giao diện |
| 4 | **Đinh Tiến Đạt** | `2354800079` | **Nhân viên ghi chỉ số** (`reader` / `dinhtiendat`) | Ghi chỉ số định kỳ 4 chế độ (`ReadingsControl`); Nhập/xuất Excel, xóa chỉ số chưa lập HĐ & in Sổ ghi chỉ số đồng hồ nước | Kiểm thử ghi chỉ số đa chế độ & Sổ ghi chỉ số; **Phần 2 – mục 2.1** (Kịch bản & Biểu đồ tuần tự) + **Phụ lục PL.3** |
| 5 | **Nguyễn Duy Anh** | `2354800063` | **Ban quản lý** (`manager` / `nguyenduyanh`) | Giám sát vận hành qua Dashboard KPI, 3 biểu đồ & nhật ký hoạt động (`DashboardControl`); Xem báo cáo tổng hợp; Bật/ngưng biểu giá & Hủy hóa đơn chưa thanh toán | **Phần 2 – mục 2.1** (Use Case tổng quát, phân rã UC, Lưu đồ thuật toán, Lớp phân tích); Vẽ **Biểu đồ lớp thiết kế** |

---

## 2. Công nghệ sử dụng

| Thành phần | Công nghệ / Phiên bản | Vai trò |
|---|---|---|
| **Ngôn ngữ & UI** | C# / Windows Forms (`.NET Framework 4.8`) | Giao diện Desktop chủ đề màu nước (`UiTheme.cs`, `ErpControls.cs`, `VectorIcons.cs`), biểu đồ `System.Windows.Forms.DataVisualization` |
| **Cơ sở dữ liệu** | Microsoft SQL Server 2022 Express (`.\SQLEXPRESS`) | Lưu trữ tập trung 12 bảng chuẩn hóa, 4 SQL Views, Stored Procedure `dbo.sp_RecordPayment` |
| **Quản trị DB** | SQL Server Management Studio (SSMS 2022) / `sqlcmd` | Chạy script khởi tạo, nạp dữ liệu mẫu và kiểm tra truy vấn |
| **Kết nối dữ liệu** | ADO.NET (`System.Data.SqlClient`) | Truy vấn tham số hóa (`SqlParameter`), giao dịch an toàn (`SqlTransaction`), bảo vệ chuỗi kết nối bằng DPAPI |
| **Nhập / Xuất Excel** | `ExcelService.cs` (OpenXML thuần) | Nhập/xuất tệp `.xlsx` & `.csv` trực tiếp không cần cài Microsoft Office |
| **Báo cáo & In ấn** | `CrystalReportService.cs` (`PrintDocument` / `PrintPreviewDialog` & tùy chọn SAP Crystal Reports 2022) | Xem trước trực tiếp và in **10 mẫu chứng từ/báo cáo** chuẩn NĐ 70/2025/NĐ-CP, TT 32/2025/TT-BTC, TT 99/2025/TT-BTC, TT 80/2021/TT-BTC và NĐ 53/2020/NĐ-CP |
| **Môi trường lập trình** | Visual Studio 2022 / VS Code (`MSBuild.exe`) | Biên dịch `AquaBill.sln` và chạy ứng dụng |

---

## 3. Các chức năng & Màn hình của hệ thống

Ứng dụng khởi chạy từ `Program.Main()` → Form `DangNhap` → Form chính `frmMain` (gồm thanh `MenuStrip` 5 nhóm: **Hệ thống**, **Quản lý**, **Nghiệp vụ**, **Thống kê - Báo cáo**, **Trợ giúp** và Sidebar điều hướng phân quyền theo vai trò).

### Danh sách 14 màn hình & thành phần giao diện (`src/AquaBill.WinForms/Forms/`)
1. **`DangNhap.cs`:** Đăng nhập tài khoản (kiểm tra mật khẩu băm `SHA256` / `PBKDF2` qua `PasswordHasher`), tùy chọn hiển thị mật khẩu và hiển thị trạng thái kết nối SQL Server 2022.
2. **`frmMain.cs`:** Khung giao diện chính mở ở chế độ phóng to (tối thiểu `1180 × 720`), chứa `MenuStrip`, Sidebar thu gọn/mở rộng, thông tin người dùng đang đăng nhập, nút **Đăng xuất** và nút **Thoát**. Mục *Người dùng & Phân quyền* và *Cài đặt hệ thống* chỉ hiển thị cho vai trò `admin`.
3. **`DashboardControl.cs`:** Hiển thị 5 thẻ KPI tổng quan (*Khách hàng hoạt động*, *Đồng hồ đang sử dụng*, *Tổng doanh thu đã thu*, *Công nợ phải thu*, *HĐ chưa thu / Quá hạn*), 3 biểu đồ thống kê (`chartRevenue`, `chartConsumption`, `chartCustomerGroup`), tab danh sách hóa đơn gần đây / quá hạn / thanh toán mới nhất và nhật ký hoạt động.
4. **`CustomersControl.cs`:** Thêm, sửa, tìm kiếm, lọc trạng thái, khóa/mở hồ sơ khách hàng, nhập/xuất Excel, in **Phiếu đăng ký sử dụng nước sạch** và **Hợp đồng dịch vụ cấp nước**.
5. **`CustomerTypesControl.cs`:** Quản lý 4 nhóm khách hàng (`SH` – Hộ sinh hoạt, `KD` – Kinh doanh dịch vụ, `SX` – Sản xuất công nghiệp, `HC` – Cơ quan hành chính).
6. **`MetersControl.cs`:** Quản lý đồng hồ nước theo khách hàng (`active`, `broken`, `replaced`) và nghiệp vụ **Thay thế đồng hồ** trong `SqlTransaction` (chuyển đồng hồ cũ sang `replaced` và tạo đồng hồ mới vẫn giữ nguyên lịch sử chỉ số cũ).
7. **`ReadingsControl.cs`:** Ghi nhận chỉ số nước theo kỳ `MM/yyyy` với 4 chế độ (`normal`, `rollover` – quay vòng đồng hồ, `replacement` – thay đồng hồ, `broken_estimate` – ước tính hỏng), tự động chặn ghi trùng kỳ, chặn chỉ số âm/ngược với loại ghi thường, tính thử sản lượng tạm tính, hỗ trợ nhập/xuất Excel, xóa bản ghi chưa lập HĐ và in **Sổ ghi chỉ số**.
8. **`TariffsControl.cs`:** Thiết lập biểu giá bậc thang theo từng nhóm khách hàng (có lối tắt tạo biểu giá 3 bậc chuẩn), kiểm tra tính liên tục giữa các bậc (`min_usage` bậc sau = `max_usage` bậc trước), bật/ngưng áp dụng và **Mô phỏng tính tiền thử** trực tiếp trên giao diện.
9. **`InvoicesControl.cs`:** Chọn bản ghi chỉ số chưa lập hóa đơn, xem trước chi tiết từng bậc, lập hóa đơn trong `SqlTransaction` (chống lập trùng bằng Filtered Unique Index `UX_invoices_active_reading`), phát hành hóa đơn nháp, hủy hóa đơn chưa thanh toán (`admin` / `manager`), xuất Excel và mở bản in hóa đơn.
10. **`PaymentsControl.cs`:** Ghi nhận thu tiền theo từng hóa đơn (`cash` – tiền mặt, `bank_transfer` – chuyển khoản, `e_wallet` – ví điện tử), hỗ trợ thanh toán đủ hoặc một phần qua `dbo.sp_RecordPayment`, in **Biên lai thu tiền (Mẫu số 06-TT)** và **Phiếu thu (Mẫu số 01-TT)** theo Thông tư 99/2025/TT-BTC.
11. **`DebtsControl.cs`:** Theo dõi danh sách hóa đơn còn nợ / quá hạn từ View `vw_DebtAging` (số ngày quá hạn, phân nhóm tuổi nợ), thu nợ nhanh, xuất Excel/CSV, in **Giấy báo nợ** và **Báo cáo công nợ**.
12. **`ReportsControl.cs`:** Thống kê sản lượng nước tiêu thụ, tiền nước, VAT, phí BVMT, tỷ lệ thu hồi theo kỳ & nhóm khách hàng và xuất Excel/CSV.
13. **`CrystalReportsControl.cs`:** Trung tâm Báo cáo & In ấn trực tiếp tích hợp `PrintPreviewControl` với đầy đủ **10 mẫu chứng từ và báo cáo** chuẩn hóa mới nhất (Hóa đơn GTGT tiền nước NĐ 70/2025 & TT 32/2025/TT-BTC, Báo cáo doanh thu & sản lượng, Báo cáo công nợ TK 131 Mẫu S31-DN theo TT 99/2025/TT-BTC, Bảng kê bán ra Mẫu 01-1/GTGT theo TT 80/2021/TT-BTC, Sổ ghi chỉ số đồng hồ nước, Phiếu đăng ký cấp nước, Hợp đồng dịch vụ cấp nước Luật 19/2023/QH15 & NĐ 117/2007, Biên lai thu tiền Mẫu 06-TT, Giấy báo nợ quá hạn, Phiếu thu Mẫu 01-TT theo TT 99/2025/TT-BTC).
14. **`UsersControl.cs` & `SettingsControl.cs`:** *(Chỉ `admin`)* Quản lý tài khoản nhân viên, gán 5 vai trò, khóa/mở khóa, đặt lại mật khẩu; cấu hình đơn vị cấp nước, VAT mặc định (`5%`), phí BVMT mặc định (`10%`), hạn thanh toán (`15 ngày`), hệ số ngưỡng (`2.5`) và mã hóa chuỗi kết nối bằng DPAPI.

---

## 4. Quy trình nghiệp vụ & Thuật toán tính tiền nước bậc thang

### 4.1. Luồng nghiệp vụ 6 bước tổng thể
1. Tiếp nhận **Khách hàng** (`customers`) thuộc 1 trong 4 nhóm (`customer_types`) → In phiếu đăng ký / hợp đồng và gắn **Đồng hồ nước** (`water_meters`).
2. Mở **Kỳ tính tiền** (`billing_periods`) → Nhân viên ghi **Chỉ số nước** (`meter_readings`), tính sản lượng tiêu thụ $Q$.
3. Áp biểu giá hiệu lực (`water_tariffs` + `tariff_tiers`) qua `BillingCalculator` → Tính tiền nước lũy tiến theo từng bậc, thuế VAT và phí BVMT.
4. Kế toán lập & phát hành hóa đơn (`invoices` + `invoice_details`) trong `SqlTransaction`.
5. Ghi nhận **Thanh toán** (`payments`) qua `dbo.sp_RecordPayment` → Tự động chuyển trạng thái hóa đơn sang `partial` (trả một phần) hoặc `paid` (trả đủ 100%); theo dõi công nợ quá hạn trên `vw_DebtAging`.
6. Tổng hợp số liệu trên Dashboard (`DashboardControl`), thống kê doanh thu (`ReportsControl`) và in 10 mẫu chứng từ (`CrystalReportsControl`).

### 4.2. Công thức & Ví dụ đối chiếu chuẩn (`25 m³ = 166.750 đ`)
Dữ liệu mẫu hóa đơn **`HD-202612-0101`** (Khách hàng `KH-001` – Nguyễn Văn An, nhóm `Hộ sinh hoạt`, áp dụng biểu giá mẫu `BG-SH-2026` gồm thuế VAT **5%** và phí BVMT **10%**):
- Chỉ số đầu kỳ: `1.250 m³` | Chỉ số cuối kỳ: `1.275 m³` → Lượng nước tiêu thụ **$Q = 1.275 - 1.250 = 25\text{ m}^3$**.
- Phân bổ qua các bậc lũy tiến:
  - **Bậc 1** (`0 – 10 m³`): `10 × 5.000` = **`50.000 đ`**
  - **Bậc 2** (`Trên 10 – 20 m³`): `10 × 6.000` = **`60.000 đ`**
  - **Bậc 3** (`Trên 20 – 30 m³`): `5 × 7.000` = **`35.000 đ`**
  - **Bậc 4** (`Trên 30 m³`): `0 × 8.000` = **`0 đ`**
- Tiền nước trước thuế ($T$): `50.000 + 60.000 + 35.000 = 145.000 đ`
- Thuế GTGT / VAT (5%): `145.000 × 5% = 7.250 đ`
- Phí bảo vệ môi trường (10%): `145.000 × 10% = 14.500 đ`
- **Tổng tiền thanh toán:** `145.000 + 7.250 + 14.500` = **`166.750 đ`**

---

## 5. Thiết kế Cơ sở dữ liệu (12 bảng SQL Server 2022)

CSDL `AquaBill` được chuẩn hóa gồm **12 bảng**, **4 SQL Views** và **1 Stored Procedure**:

| STT | Tên bảng SQL | Tên trong báo cáo & ERD | Ý nghĩa | Khóa & Ràng buộc chính |
|---|---|---|---|---|
| 1 | `roles` | `VaiTro` | Danh mục 5 vai trò phân quyền | `PK id`, `UQ role_code` |
| 2 | `users` | `NguoiDung` | Tài khoản nhân viên sử dụng phần mềm | `PK id`, `UQ username`, `UQ email`, `FK role_id -> roles(id)` |
| 3 | `customer_types` | `LoaiKhachHang` | 4 nhóm khách hàng (`SH`, `KD`, `SX`, `HC`) | `PK id`, `UQ type_code` |
| 4 | `customers` | `KhachHang` | Hồ sơ khách hàng | `PK id`, `UQ customer_code`, `FK customer_type_id -> customer_types(id)` |
| 5 | `water_meters` | `DongHoNuoc` | Đồng hồ nước lắp đặt cho khách hàng | `PK id`, `UQ meter_code`, `UQ serial_number`, `FK customer_id -> customers(id)` |
| 6 | `billing_periods` | `KyTinhTien` | Kỳ ghi chỉ số & tính tiền hàng tháng | `PK id`, `UQ period_code`, `CK status IN ('open','closed')` |
| 7 | `meter_readings` | `ChiSoDongHo` | Chỉ số đầu kỳ, cuối kỳ và sản lượng tiêu thụ | `PK id`, `UQ (water_meter_id, billing_period_id)`, `FK water_meter_id`, `FK billing_period_id`, `FK recorded_by`, `CK consumption >= 0` |
| 8 | `water_tariffs` | `BieuGiaNuoc` | Biểu giá nước áp dụng theo nhóm khách hàng | `PK id`, `UQ tariff_code`, `FK customer_type_id`, `tax_rate = 0.05`, `env_fee_rate = 0.10` |
| 9 | `tariff_tiers` | `BacGia` | Chi tiết từng bậc định mức & đơn giá | `PK id`, `UQ (tariff_id, tier_order)`, `FK tariff_id -> water_tariffs(id) ON DELETE CASCADE` |
| 10 | `invoices` | `HoaDon` | Hóa đơn tiền nước (`draft`, `issued`, `unpaid`, `partial`, `paid`, `overdue`, `cancelled`) | `PK id`, `UQ invoice_code`, Filtered Unique Index `UX_invoices_active_reading`, `FK customer_id`, `FK meter_reading_id`, `FK billing_period_id`, `FK tariff_id` |
| 11 | `invoice_details` | `ChiTietHoaDon` | Bảng phân rã tiền nước chi tiết theo từng bậc của hóa đơn | `PK id`, `FK invoice_id -> invoices(id) ON DELETE CASCADE` |
| 12 | `payments` | `ThanhToan` | Lịch sử giao dịch thu tiền hóa đơn | `PK id`, `UQ transaction_code`, `FK invoice_id -> invoices(id)`, `FK collected_by -> users(id)`, `CK amount > 0` |

### Views & Stored Procedure (`database/03_procedures_views.sql`)
- `dbo.vw_InvoiceSummary`: Tổng hợp thông tin hóa đơn, khách hàng, kỳ và số tiền còn lại (`remaining_amount`).
- `dbo.vw_InvoicePrint`: Kết xuất chi tiết hóa đơn kèm từng dòng bậc giá để in (`rptHoaDonNuoc.rpt` / `PrintPreviewDialog`).
- `dbo.vw_DebtAging`: Thống kê các hóa đơn chưa thanh toán đủ (`remaining_amount > 0`) và số ngày quá hạn (`overdue_days`) cho `rptCongNo.rpt`.
- `dbo.vw_MonthlyRevenue`: Tổng hợp sản lượng tiêu thụ, tổng tiền phát hành, đã thu và dư nợ theo kỳ & nhóm khách hàng cho `rptDoanhThuThang.rpt`.
- `dbo.sp_RecordPayment`: Ghi nhận thanh toán có khóa hàng (`UPDLOCK, ROWLOCK`) trong `TRANSACTION`, chặn thu quá số dư còn lại và tự động cập nhật trạng thái `partial` / `paid`.

---

## 6. Sơ đồ phân tích & thiết kế hệ thống (Chuẩn theo Báo cáo)

Toàn bộ các sơ đồ dưới đây được trích xuất đồng bộ từ báo cáo **BaoCao_AquaBill.docx** (53 sơ đồ phân tích & thiết kế chuẩn hóa).

### 6.1. Sơ đồ Ca sử dụng tổng quát (Use Case Diagram – Hình 2.1)
![Biểu đồ Use Case tổng quát AquaBill](docs/diagrams/use-case/aquabill-use-case.png)

### 6.2. Phân rã Ca sử dụng (7 sơ đồ UC con – Hình 2.2 đến Hình 2.8)
- Chi tiết 6 kịch bản Use Case xem tại: [docs/diagrams/use-case/kich-ban-use-case.md](docs/diagrams/use-case/kich-ban-use-case.md)

<details>
<summary><strong>Xem đầy đủ 7 sơ đồ Phân rã Use Case từ báo cáo</strong></summary>

#### Hình 2.2: Phân rã UC Quản lý khách hàng
![Phân rã UC Quản lý khách hàng](docs/diagrams/use-case/uc-01-phan-ra-khach-hang.png)

#### Hình 2.3: Phân rã UC Quản lý đồng hồ nước
![Phân rã UC Quản lý đồng hồ nước](docs/diagrams/use-case/uc-02-phan-ra-dong-ho-nuoc.png)

#### Hình 2.4: Phân rã UC Quản lý Biểu giá
![Phân rã UC Quản lý Biểu giá](docs/diagrams/use-case/uc-03-phan-ra-bieu-gia.png)

#### Hình 2.5: Phân rã UC Ghi chỉ số
![Phân rã UC Ghi chỉ số](docs/diagrams/use-case/uc-04-phan-ra-ghi-chi-so.png)

#### Hình 2.6: Phân rã UC Quản lý hóa đơn
![Phân rã UC Quản lý hóa đơn](docs/diagrams/use-case/uc-05-phan-ra-hoa-don.png)

#### Hình 2.7: Phân rã UC Quản lý người dùng và phân quyền
![Phân rã UC Quản lý người dùng và phân quyền](docs/diagrams/use-case/uc-06-phan-ra-nguoi-dung-phan-quyen.png)

#### Hình 2.8: Phân rã UC Quản lý nhóm khách hàng
![Phân rã UC Quản lý nhóm khách hàng](docs/diagrams/use-case/uc-07-phan-ra-nhom-khach-hang.png)

</details>

### 6.3. Biểu đồ Tuần tự (Sequence Diagrams – Hình 2.9 đến 2.17 & Phụ lục PL.1–PL.4)

![Biểu đồ tuần tự UC Ghi chỉ số nước](docs/diagrams/sequence/seq-06-ghi-chi-so-nuoc.png)
![Biểu đồ tuần tự UC Quản lý hóa đơn](docs/diagrams/sequence/seq-07-quan-ly-hoa-don.png)

<details>
<summary><strong>Xem toàn bộ 13 Biểu đồ Tuần tự (9 biểu đồ chính & 4 biểu đồ phụ lục)</strong></summary>

#### 1. Biểu đồ tuần tự UC Quản lý người dùng (Hình 2.9)
![Biểu đồ tuần tự UC Quản lý người dùng](docs/diagrams/sequence/seq-01-quan-ly-nguoi-dung.png)

#### 2. Biểu đồ tuần tự UC Quản lý nhóm khách hàng (Hình 2.10)
![Biểu đồ tuần tự UC Quản lý nhóm khách hàng](docs/diagrams/sequence/seq-02-quan-ly-nhom-khach-hang.png)

#### 3. Biểu đồ tuần tự UC Quản lý khách hàng (Hình 2.11)
![Biểu đồ tuần tự UC Quản lý khách hàng](docs/diagrams/sequence/seq-03-quan-ly-khach-hang.png)

#### 4. Biểu đồ tuần tự UC Quản lý đồng hồ nước (Hình 2.12)
![Biểu đồ tuần tự UC Quản lý đồng hồ nước](docs/diagrams/sequence/seq-04-quan-ly-dong-ho-nuoc.png)

#### 5. Biểu đồ tuần tự UC Quản lý biểu giá (Hình 2.13)
![Biểu đồ tuần tự UC Quản lý biểu giá](docs/diagrams/sequence/seq-05-quan-ly-bieu-gia.png)

#### 6. Biểu đồ tuần tự UC Ghi chỉ số nước (Hình 2.14)
![Biểu đồ tuần tự UC Ghi chỉ số nước](docs/diagrams/sequence/seq-06-ghi-chi-so-nuoc.png)

#### 7. Biểu đồ tuần tự UC Quản lý hóa đơn (Hình 2.15)
![Biểu đồ tuần tự UC Quản lý hóa đơn](docs/diagrams/sequence/seq-07-quan-ly-hoa-don.png)

#### 8. Biểu đồ tuần tự UC Ghi nhận thanh toán (Hình 2.16)
![Biểu đồ tuần tự UC Ghi nhận thanh toán](docs/diagrams/sequence/seq-08-ghi-nhan-thanh-toan.png)

#### 9. Biểu đồ tuần tự UC Thống kê & báo cáo doanh thu (Hình 2.17)
![Biểu đồ tuần tự UC Thống kê & báo cáo doanh thu](docs/diagrams/sequence/seq-09-thong-ke-bao-cao-doanh-thu.png)

#### PL.1. Biểu đồ tuần tự UC Quản lý hệ thống (Hình PL.1)
![Biểu đồ tuần tự UC Quản lý hệ thống](docs/diagrams/sequence/seq-pl01-quan-ly-he-thong.png)

#### PL.2. Biểu đồ tuần tự UC Quản lý công nợ (Hình PL.2)
![Biểu đồ tuần tự UC Quản lý công nợ](docs/diagrams/sequence/seq-pl02-quan-ly-cong-no.png)

#### PL.3. Biểu đồ tuần tự UC Duyệt biểu giá (Hình PL.3)
![Biểu đồ tuần tự UC Duyệt biểu giá](docs/diagrams/sequence/seq-pl03-duyet-bieu-gia.png)

#### PL.4. Biểu đồ tuần tự UC Duyệt hủy hóa đơn (Hình PL.4)
![Biểu đồ tuần tự UC Duyệt hủy hóa đơn](docs/diagrams/sequence/seq-pl04-duyet-huy-hoa-don.png)

</details>

### 6.4. Biểu đồ Hoạt động theo Swimlanes (Activity Diagrams – 27 biểu đồ, Hình 2.18 đến 2.44)

![Biểu đồ hoạt động UC Đăng nhập](docs/diagrams/activity/act-01-dang-nhap.png)

<details>
<summary><strong>Xem đầy đủ 27 Biểu đồ Hoạt động theo 5 nhóm nghiệp vụ</strong></summary>

#### Nhóm 1: Truy cập & Quản trị hệ thống
- **UC Đăng nhập (Hình 2.18):**  
  ![UC Đăng nhập](docs/diagrams/activity/act-01-dang-nhap.png)
- **UC Quản lý hệ thống (Hình 2.19):**  
  ![UC Quản lý hệ thống](docs/diagrams/activity/act-02-quan-ly-he-thong.png)
- **UC Thêm tài khoản (Hình 2.20):**  
  ![UC Thêm tài khoản](docs/diagrams/activity/act-03-them-tai-khoan.png)
- **UC Sửa tài khoản (Hình 2.21):**  
  ![UC Sửa tài khoản](docs/diagrams/activity/act-04-sua-tai-khoan.png)
- **UC Khóa / mở khóa tài khoản (Hình 2.22):**  
  ![UC Khóa mở tài khoản](docs/diagrams/activity/act-05-khoa-mo-tai-khoan.png)
- **UC Gán vai trò cho tài khoản (Hình 2.23):**  
  ![UC Gán vai trò](docs/diagrams/activity/act-06-gan-vai-tro.png)

#### Nhóm 2: Khách hàng & Đồng hồ
- **UC Thêm nhóm khách hàng (Hình 2.24):**  
  ![UC Thêm nhóm khách hàng](docs/diagrams/activity/act-07-them-nhom-khach-hang.png)
- **UC Sửa nhóm khách hàng (Hình 2.25):**  
  ![UC Sửa nhóm khách hàng](docs/diagrams/activity/act-08-sua-nhom-khach-hang.png)
- **UC Thêm khách hàng (Hình 2.26):**  
  ![UC Thêm khách hàng](docs/diagrams/activity/act-09-them-khach-hang.png)
- **UC Sửa khách hàng (Hình 2.27):**  
  ![UC Sửa khách hàng](docs/diagrams/activity/act-10-sua-khach-hang.png)
- **UC Mở thông tin khách hàng (Hình 2.28):**  
  ![UC Mở thông tin khách hàng](docs/diagrams/activity/act-11-mo-thong-tin-khach-hang.png)
- **UC Khóa thông tin khách hàng (Hình 2.29):**  
  ![UC Khóa thông tin khách hàng](docs/diagrams/activity/act-12-khoa-thong-tin-khach-hang.png)
- **UC Gắn đồng hồ mới (Hình 2.30):**  
  ![UC Gắn đồng hồ mới](docs/diagrams/activity/act-13-gan-dong-ho-moi.png)
- **UC Chỉnh sửa thông tin đồng hồ (Hình 2.31):**  
  ![UC Chỉnh sửa đồng hồ](docs/diagrams/activity/act-14-chinh-sua-dong-ho.png)
- **UC Thay thế đồng hồ giữa kỳ (Hình 2.32):**  
  ![UC Thay thế đồng hồ](docs/diagrams/activity/act-15-thay-the-dong-ho.png)

#### Nhóm 3: Ghi chỉ số nước
- **UC Ghi chỉ số mới (Hình 2.33):**  
  ![UC Ghi chỉ số mới](docs/diagrams/activity/act-16-ghi-chi-so-moi.png)
- **UC Xóa chỉ số (Hình 2.34):**  
  ![UC Xóa chỉ số](docs/diagrams/activity/act-17-xoa-chi-so.png)

#### Nhóm 4: Biểu giá, Hóa đơn, Thanh toán & Công nợ
- **UC Soạn biểu giá mới (Hình 2.35):**  
  ![UC Soạn biểu giá mới](docs/diagrams/activity/act-18-soan-bieu-gia-moi.png)
- **UC Mô phỏng tính thử (Hình 2.36):**  
  ![UC Mô phỏng tính thử](docs/diagrams/activity/act-19-mo-phong-tinh-thu.png)
- **UC Duyệt biểu giá (Hình 2.37):**  
  ![UC Duyệt biểu giá](docs/diagrams/activity/act-20-duyet-bieu-gia.png)
- **UC Lập hóa đơn theo chỉ số (Hình 2.38):**  
  ![UC Lập hóa đơn theo chỉ số](docs/diagrams/activity/act-21-lap-hoa-don-theo-chi-so.png)
- **UC Phát hành hóa đơn (Hình 2.39):**  
  ![UC Phát hành hóa đơn](docs/diagrams/activity/act-22-phat-hanh-hoa-don.png)
- **UC In / xem trước hóa đơn (Hình 2.40):**  
  ![UC In xem trước hóa đơn](docs/diagrams/activity/act-23-in-xem-truoc-hoa-don.png)
- **UC Duyệt hủy hóa đơn (Hình 2.41):**  
  ![UC Duyệt hủy hóa đơn](docs/diagrams/activity/act-24-duyet-huy-hoa-don.png)
- **UC Ghi nhận thanh toán (Hình 2.42):**  
  ![UC Ghi nhận thanh toán](docs/diagrams/activity/act-25-ghi-nhan-thanh-toan.png)
- **UC Quản lý công nợ (Hình 2.43):**  
  ![UC Quản lý công nợ](docs/diagrams/activity/act-26-quan-ly-cong-no.png)

#### Nhóm 5: Thống kê & Báo cáo
- **UC Thống kê & báo cáo doanh thu (Hình 2.44):**  
  ![UC Thống kê báo cáo doanh thu](docs/diagrams/activity/act-27-thong-ke-bao-cao-doanh-thu.png)

</details>

### 6.5. Lưu đồ thuật toán tính tiền nước bậc thang (Hình 2.45)
![Lưu đồ thuật toán tính tiền nước bậc thang](docs/diagrams/flowchart/aquabill-flowchart-billing.png)

### 6.6. Biểu đồ Lớp phân tích & Biểu đồ Lớp thiết kế (Hình 2.46 & Hình 2.47)
![Biểu đồ Lớp phân tích AquaBill](docs/diagrams/class/aquabill-analysis-class.png)
![Biểu đồ Lớp thiết kế AquaBill](docs/diagrams/class/aquabill-design-class.png)

### 6.7. Sơ đồ Thực thể Liên kết (ERD – 12 bảng chuẩn – Hình 2.48)
![Sơ đồ ERD 12 bảng AquaBill](docs/diagrams/erd/aquabill-erd-12-tables.png)

### 6.8. Biểu đồ Triển khai vật lý (Deployment Diagram – Hình 2.50)
![Biểu đồ Triển khai AquaBill](docs/diagrams/deployment/aquabill-deployment.png)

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
│   │   ├── activity/                 # 27 biểu đồ hoạt động từ báo cáo (act-01 .. act-27)
│   │   ├── class/
│   │   │   ├── aquabill-analysis-class.png
│   │   │   └── aquabill-design-class.png
│   │   ├── deployment/
│   │   │   ├── aquabill-deployment.drawio
│   │   │   └── aquabill-deployment.png
│   │   ├── erd/
│   │   │   └── aquabill-erd-12-tables.png
│   │   ├── flowchart/
│   │   │   └── aquabill-flowchart-billing.png
│   │   ├── sequence/                 # 13 biểu đồ tuần tự từ báo cáo (seq-01..09 & seq-pl01..04)
│   │   └── use-case/
│   │       ├── aquabill-use-case.png
│   │       ├── kich-ban-use-case.md
│   │       └── uc-01..07-phan-ra-*.png
│   ├── reports/
│   │   ├── Bang-Phan-Cong-Nhiem-Vu-Moi.docx
│   │   └── bang-phan-cong-nhiem-vu.png
│   └── templates/                    # 10 mẫu chứng từ AquaBill (PNG) & biểu mẫu tham chiếu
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
        │   ├── BillingCalculator.cs
        │   └── ExcelService.cs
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
            ├── CrystalReportsControl.cs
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
- **Mở bằng Visual Studio Code / PowerShell:**
  ```powershell
  C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe AquaBill.sln /p:Configuration=Debug /m
  .\src\AquaBill.WinForms\bin\Debug\AquaBill.exe
  ```

### Bước 4: Cấu hình in Crystal Reports 2022 (Tùy chọn)
- Mặc định trong `App.config`, `UseCrystalReports` đặt là `false`: ứng dụng sử dụng sẵn `PrintPreviewControl` / `PrintPreviewDialog` của WinForms để xem trước và in trực tiếp 10 mẫu chứng từ mà không cần cài thêm Crystal Reports Runtime.
- Khi máy đã cài **SAP Crystal Reports 2022 Runtime / Designer**: thiết kế các mẫu `.rpt` trỏ tới [src/AquaBill.WinForms/Reports/AquaBillReportDataSet.xsd](src/AquaBill.WinForms/Reports/AquaBillReportDataSet.xsd), đặt vào thư mục `Reports\` cạnh file `.exe` và sửa `<add key="UseCrystalReports" value="true" />` trong `App.config`.

---

## 9. Tài khoản đăng nhập mẫu

Tất cả tài khoản dữ liệu mẫu đều dùng mật khẩu chung **`123456`** (lưu bằng hàm băm `SHA256` kèm salt trong `dbo.users`; mật khẩu tạo mới/đặt lại dùng `PBKDF2`):

| Tên đăng nhập | Họ và tên | Vai trò (Actor) | Quyền thao tác chính (RBAC) |
|---|---|---|---|
| `kieugiahuy` | Kiều Gia Huy | `admin` (**Quản trị hệ thống**) | **Toàn quyền (13/13 màn hình)**: Toàn bộ thao tác nghiệp vụ + Người dùng & Phân quyền + Cài đặt hệ thống (DPAPI) |
| `ngogiahuy` | Ngô Gia Huy | `accountant` (**Nhân viên kế toán**) | Biểu giá & Tính thử, Lập/Phát hành hóa đơn, Thu tiền, Thu nợ quá hạn, Thống kê & In báo cáo tài chính |
| `nguyenduyanh` | Nguyễn Duy Anh | `manager` (**Ban quản lý**) | **11/13 màn hình (dưới Admin)**: Giám sát Dashboard KPI, xem toàn bộ nghiệp vụ, Bật/Ngưng biểu giá, Hủy HĐ chưa thu & Báo cáo |
| `nguyentrungduc` | Nguyễn Trung Đức | `staff` (**Nhân viên CSKH**) | Quản lý nhóm khách hàng, Hồ sơ khách hàng (Thêm/Sửa/Khóa/Nhập Excel, In phiếu ĐK & Hợp đồng) & Lắp đặt/Thay thế đồng hồ nước |
| `dinhtiendat` | Đinh Tiến Đạt | `reader` (**Nhân viên ghi chỉ số**) | Ghi chỉ số nước định kỳ (Thường/Quay vòng/Thay thế/Ước tính), Xóa chỉ số chưa lập HĐ, Nhập Excel & In sổ chỉ số |
