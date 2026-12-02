# BÁO CÁO KẾT QUẢ BÀI TẬP LỚN – AQUABILL (PHIÊN BẢN WINFORMS .NET 4.8 + SQL SERVER 2022)

> Tài liệu chuẩn hóa để nhóm trực tiếp chuyển sang file Word (`.docx`) theo đúng cấu trúc yêu cầu của giảng viên.

---

## TRANG 1 – TRANG BÌA

- **Tên đề tài:** Xây dựng phần mềm quản lý khách hàng, tiêu thụ và tính tiền nước sạch **AquaBill**
- **Môn học:** Ứng dụng Tin học trong Tài chính – Ngân hàng / Kế toán *(điền đúng tên môn theo lịch học)*
- **Đơn vị:** Trường Đại học Tài chính – Ngân hàng Hà Nội (Viện Công nghệ Thông tin)
- **Lớp:** `D.12.48.02` • **Giảng viên hướng dẫn:** Vũ Minh Tâm *(chỉnh nếu khác)*
- **Nhóm thực hiện:** Nhóm *(điền số nhóm)*
- **Danh sách 5 thành viên:**
  1. Kiều Gia Huy – MSV: `2354800081` *(Nhóm trưởng – Toàn bộ Code & Phụ lục)*
  2. Ngô Gia Huy – MSV: `2354800106` *(Thiết kế ERD 12 bảng & CSDL Phần 2)*
  3. Nguyễn Duy Anh – MSV: `2354800063` *(Đặt bài toán Phần 1 & Phân tích thuật toán Phần 2)*
  4. Nguyễn Trung Đức – MSV: `2354800027` *(Giao diện nửa đầu Phần 3)*
  5. Đinh Tiến Đạt – MSV: `2354800079` *(Giao diện nửa sau Phần 3 & Ghép Word)*

---

## TRANG 2 – BẢNG PHÂN CÔNG NHIỆM VỤ THÀNH VIÊN

| STT | Thành viên (MSV) | Vai trò | Nhiệm vụ chính (Phần 1, 2, 3 & Phụ lục) | Sản phẩm bàn giao |
|---|---|---|---|---|
| 1 | **Kiều Gia Huy** (`2354800081`) | Technical Lead / C# Developer | **Phụ trách toàn bộ phần Code:** Hoàn thiện ứng dụng C# WinForms (`AquaBill.sln`, `DangNhap`, `frmMain`, 12 màn hình, `BillingCalculator`, `CrystalReportService`) và bộ script SQL Server 2022; hỗ trợ nhóm chạy app; làm **Phần Phụ lục** (Link GitHub + trích & giải thích code C#/SQL trọng tâm) | Toàn bộ Source code `AquaBill.sln` + **Phần Phụ lục Code** |
| 2 | **Ngô Gia Huy** (`2354800106`) | Database & ERD (Phần 2 CSDL) | **Đã thiết kế sơ đồ ERD 12 bảng**; chạy `AquaBill_Full_SSMS2022.sql` trên SQL Server 2022 Express (`.\SQLEXPRESS`); viết **Phần 2 – Thiết kế Cơ sở dữ liệu** (đặc tả 12 bảng, khóa chính PK, khóa ngoại FK, 4 SQL Views và `sp_RecordPayment`) | **Sơ đồ ERD 12 bảng** + **Phần 2 (Thiết kế CSDL)** |
| 3 | **Nguyễn Duy Anh** (`2354800063`) | Nghiệp vụ & Thuật toán (Phần 1–2) | Viết toàn bộ **Phần 1: Đặt bài toán** (lý do chọn đề tài, mục tiêu, phạm vi, công nghệ sử dụng, đối tượng sử dụng); viết **Phần 2 – Quy trình nghiệp vụ & Thuật toán** (kèm **Sơ đồ Use Case gọn** + **Flowchart tính tiền nước bậc thang `25 m³ = 166.750 đ`**, không cần vẽ Activity / Architecture / Sequence Diagram) | **Phần 1 (Đặt bài toán)** + **Phần 2 (Use Case, Flowchart & Thuật toán)** |
| 4 | **Nguyễn Trung Đức** (`2354800027`) | Giao diện (Nửa đầu Phần 3) | Chạy `AquaBill.exe`, chụp ảnh & viết quy trình thao tác, kết quả thực hiện cho **nửa đầu Phần 3**: `DangNhap`, `frmMain` & `MenuStrip`, `Dashboard` (3 biểu đồ), `Khách hàng`, `Nhóm KH`, `Đồng hồ nước`, `Ghi chỉ số nước`, `Biểu giá bậc thang` | Bộ ảnh + Nội dung **8 màn hình đầu (Phần 3)** |
| 5 | **Đinh Tiến Đạt** (`2354800079`) | Giao diện (Nửa sau Phần 3) & Ghép Word | Chạy `AquaBill.exe`, chụp ảnh & viết quy trình thao tác, kết quả thực hiện cho **nửa sau Phần 3**: `Hóa đơn & In Crystal Reports`, `Thanh toán`, `Công nợ`, `Báo cáo thống kê`, `Người dùng`, `Cài đặt`, `Đăng xuất & Thoát`; **làm Trang 1 (Bìa chuẩn FBU), Trang 2 (Phân công) và ghép toàn bộ file Báo cáo Word (`.docx`)** | Bộ ảnh + **6 màn hình sau (Phần 3)** + **File Báo cáo Word hoàn chỉnh** |

---

## PHẦN 1: ĐẶT BÀI TOÁN

### 1.1. Lý do chọn đề tài
Tại các đơn vị cấp nước sạch quy mô vừa và nhỏ, việc ghi nhận chỉ số đồng hồ nước theo kỳ, tính tiền nước theo nhiều bậc lũy tiến kèm thuế VAT (5%) và phí bảo vệ môi trường (10%), theo dõi hóa đơn thanh toán một phần hoặc quá hạn thường dễ xảy ra sai sót khi xử lý thủ công bằng sổ sách hoặc Excel rời rạc. Do đó, nhóm xây dựng phần mềm **AquaBill** nhằm tin học hóa khép kín quy trình từ quản lý khách hàng -> đồng hồ -> ghi chỉ số -> lập hóa đơn -> thu tiền -> theo dõi công nợ -> báo cáo thống kê.

### 1.2. Mục tiêu và phạm vi đề tài
- **Mục tiêu:** Xây dựng ứng dụng Desktop ổn định, giao diện thống nhất, dữ liệu lưu trữ tập trung trên **SQL Server 2022 Express**, chống sai lệch công thức tính tiền bậc thang và chống thu trùng/thu vượt công nợ.
- **Công nghệ sử dụng:**
  - Ngôn ngữ & Framework: **C# / .NET Framework 4.8** (Windows Forms).
  - Công cụ phát triển: **Visual Studio Code** (kèm `.vscode/tasks.json` gọi `MSBuild.exe`) hoặc **Visual Studio 2022 Community**.
  - Hệ quản trị CSDL: **Microsoft SQL Server 2022 Express** (`.\SQLEXPRESS`), quản trị bằng **SSMS 2022**.
  - Báo cáo & In ấn: **Crystal Reports 2022 Adapter** (`AquaBillReportDataSet.xsd`, SQL Views + `PrintPreviewDialog` tích hợp).
- **Đối tượng sử dụng (5 vai trò):** Quản trị viên (`admin`), Nhân viên quản lý (`staff`), Nhân viên ghi chỉ số (`reader`), Nhân viên kế toán (`accountant`), Người quản lý (`manager`).

---

## PHẦN 2: PHÂN TÍCH, THIẾT KẾ

### 2.1. Quy trình nghiệp vụ tổng thể
1. Thêm/quản lý **Khách hàng** theo 4 nhóm (`Hộ sinh hoạt`, `Kinh doanh dịch vụ`, `Sản xuất công nghiệp`, `Cơ quan hành chính`).
2. Gắn **Đồng hồ nước** cho khách hàng; hỗ trợ thay thế đồng hồ định kỳ/hỏng hóc (`water_meters` trạng thái `replaced` + đồng hồ mới `active`) mà vẫn giữ nguyên lịch sử chỉ số cũ.
3. Tạo **Kỳ ghi chỉ số** và **Ghi chỉ số nước** (`normal`, `rollover`, `replacement`, `broken_estimate`), kiểm tra chống ghi trùng kỳ và chống chỉ số âm.
4. Cấu hình **Biểu giá bậc thang** liên tục (kiểm tra `min_usage` bậc sau = `max_usage` bậc trước).
5. **Lập hóa đơn** từ chỉ số chờ xử lý trong `SqlTransaction`, lưu chi tiết từng bậc vào `invoice_details`, có unique index `UX_invoices_active_reading` ngăn lập trùng hóa đơn trên cùng bản ghi chỉ số.
6. **Ghi nhận thanh toán** qua Stored Procedure `dbo.sp_RecordPayment` (hỗ trợ thanh toán đủ hoặc một phần, tự động đổi trạng thái `partial` / `paid`, chặn thu vượt số dư còn lại).
7. **Theo dõi công nợ** quá hạn (`vw_DebtAging`), **Báo cáo doanh thu** (`vw_MonthlyRevenue`) và in hóa đơn/báo cáo (`vw_InvoicePrint`).

### 2.2. Thiết kế Cơ sở dữ liệu (12 bảng ERD chuẩn trên SQL Server 2022)

1. `roles` – Danh mục 5 vai trò phân quyền
2. `users` – Tài khoản nhân viên (mật khẩu mã hóa `SHA256` / `PBKDF2`)
3. `customer_types` – 4 nhóm khách hàng
4. `customers` – Hồ sơ khách hàng
5. `water_meters` – Đồng hồ nước (`active`, `broken`, `replaced`)
6. `billing_periods` – Kỳ tính tiền (`open`, `closed`)
7. `meter_readings` – Chỉ số tiêu thụ nước theo đồng hồ & kỳ (`UNIQUE (water_meter_id, billing_period_id)`)
8. `water_tariffs` – Biểu giá áp dụng theo nhóm khách hàng
9. `tariff_tiers` – Chi tiết từng bậc tiêu thụ lũy tiến
10. `invoices` – Hóa đơn tiền nước (`draft`, `issued`, `unpaid`, `partial`, `paid`, `overdue`, `cancelled`)
11. `invoice_details` – Chi tiết phân rã tiền nước từng bậc của hóa đơn
12. `payments` – Lịch sử giao dịch thu tiền

**4 SQL Views & Stored Procedure trọng tâm (`database/03_procedures_views.sql`):**
- `vw_InvoiceSummary`, `vw_InvoicePrint` (nguồn cho `rptHoaDonNuoc.rpt`), `vw_DebtAging` (nguồn cho `rptCongNo.rpt`), `vw_MonthlyRevenue` (nguồn cho `rptDoanhThuThang.rpt`), và `dbo.sp_RecordPayment`.

### 2.3. Thuật toán tính tiền nước bậc thang (Ví dụ minh họa thực tế từ Seed Data)
Với hộ sinh hoạt tiêu thụ **25 m³** (Biểu giá `BG-SH-2026`: Bậc 1 `0-10 m³ = 5.000đ`, Bậc 2 `10-20 m³ = 6.000đ`, Bậc 3 `20-30 m³ = 7.000đ`, VAT 5%, Phí BVMT 10%):
- Bậc 1: `10 × 5.000 = 50.000 đ`
- Bậc 2: `10 × 6.000 = 60.000 đ`
- Bậc 3: `5 × 7.000 = 35.000 đ`
- Tiền nước trước thuế: `145.000 đ`
- Thuế VAT (5%): `7.250 đ`
- Phí BVMT (10%): `14.500 đ`
- **Tổng thanh toán:** **`166.750 đ`** *(khớp hóa đơn mẫu `HD-202612-0101` trong SQL Server)*.

### 2.4. Bộ 3 sơ đồ cốt lõi đưa vào báo cáo Word (Tối ưu cho bài tập WinForms năm 4)
1. **ERD – Sơ đồ thực thể liên kết (12 bảng SQL Server 2022) *(Bắt buộc)*:** [`aquabill-erd-12-tables.png`](../diagrams/erd/aquabill-erd-12-tables.png) ([mô tả chi tiết](../diagrams/erd/erd-12-tables.md))
2. **Flowchart – Lưu đồ thuật toán tính tiền nước bậc thang (`25 m³ = 166.750 đ`) *(Rất nên có)*:** [`aquabill-flowchart-billing.png`](../diagrams/flowchart/aquabill-flowchart-billing.png) ([mô tả chi tiết](../diagrams/flowchart/flowchart-billing.md))
3. **Use Case Diagram – Sơ đồ ca sử dụng *(Khuyến nghị đưa vào đầu Phần 2)*:** [`aquabill-use-case.png`](../diagrams/use-case/aquabill-use-case.png) ([mô tả chi tiết](../diagrams/use-case/use-case-diagram.md))

> **Lưu ý tinh gọn:** Không đưa *Sequence Diagram*, *Activity Diagram* và *System Architecture Diagram* vào Word để tránh rườm rà (2 hình dự phòng [`aquabill-activity-billing.png`](../diagrams/activity/aquabill-activity-billing.png) và [`aquabill-architecture.png`](../diagrams/architecture/aquabill-architecture.png) vẫn lưu sẵn trong repo nếu nhóm muốn tham khảo thêm).

---

## PHẦN 3: CÀI ĐẶT PHẦN MỀM (TRÌNH TỰ CÁC FORM & DANH SÁCH ẢNH CẦN CHỤP)

Sinh viên chạy `.\src\AquaBill.WinForms\bin\Release\AquaBill.exe` và chụp lại màn hình theo đúng thứ tự sau để chèn vào Word:

1. **Khởi chạy `Program.Main()` -> Form `DangNhap`**
   - Chụp ảnh 1: Form `DangNhap` khi vừa mở (hiển thị trạng thái `SQL Server 2022 Express: Đã kết nối (AquaBill)`).
   - Chụp ảnh 2: Thông báo lỗi khi nhập sai mật khẩu (chứng minh không cho vào `frmMain`).
2. **Giao diện chính `frmMain` & `MenuStrip`**
   - Chụp ảnh 3: Màn hình chính sau khi đăng nhập thành công bằng `ngogiahuy`, thấy rõ `MenuStrip` (`Hệ thống`, `Quản lý`, `Nghiệp vụ`, `Thống kê - Báo cáo`, `Trợ giúp`), Sidebar trái, thanh thông tin tài khoản + nút **Đăng xuất** và nút **Thoát**, cùng `DashboardControl` hiển thị 5 thẻ KPI + bảng doanh thu + nhật ký.
3. **Nhóm Quản lý (`CustomersControl`, `MetersControl`, `TariffsControl`)**
   - Chụp ảnh 4: Màn hình Khách hàng + hộp thoại Thêm/Sửa khách hàng.
   - Chụp ảnh 5: Màn hình Đồng hồ nước + chức năng Sửa / Thay thế đồng hồ.
   - Chụp ảnh 6: Màn hình Biểu giá bậc thang + kết quả Mô phỏng tính thử `25 m³ = 166.750 đ`.
4. **Nhóm Nghiệp vụ (`ReadingsControl`, `InvoicesControl`, `PaymentsControl`, `DebtsControl`)**
   - Chụp ảnh 7: Màn hình Ghi chỉ số nước + form ghi chỉ số mới.
   - Chụp ảnh 8: Màn hình Hóa đơn + form Lập hóa đơn có khung xem trước chi tiết từng bậc + cửa sổ **Xem & In Hóa đơn**.
   - Chụp ảnh 9: Màn hình Thanh toán + hộp thoại Ghi nhận thanh toán (thu một phần / đủ).
   - Chụp ảnh 10: Màn hình Công nợ quá hạn + thông báo thu nợ nhanh.
5. **Thống kê – Báo cáo & Hệ thống (`ReportsControl`, `UsersControl`, `SettingsControl`)**
   - Chụp ảnh 11: Màn hình Báo cáo doanh thu & bản xem trước in ấn Crystal Report Adapter.
   - Chụp ảnh 12: Màn hình Quản lý người dùng & Cài đặt hệ thống (chỉ `admin` mới thấy).
6. **Đăng xuất & Thoát chương trình**
   - Chụp ảnh 13: Mở menu `Hệ thống` thấy mục `Đăng xuất` và mục cuối cùng `Thoát`, kèm hộp thoại `Trợ giúp`.

---

## PHẦN PHỤ LỤC: MỘT SỐ ĐOẠN CODE QUAN TRỌNG

### A. Điểm khởi chạy `Main()` ([Program.cs](../../src/AquaBill.WinForms/Program.cs))
```csharp
[STAThread]
private static void Main()
{
    Application.EnableVisualStyles();
    Application.SetCompatibleTextRenderingDefault(false);
    Application.Run(new DangNhap());
}
```

### B. Kết nối SQL Server 2022 qua ADO.NET ([DbHelper.cs](../../src/AquaBill.WinForms/Data/DbHelper.cs))
```csharp
public static SqlConnection CreateConnection()
{
    SqlConnection conn = new SqlConnection(GetConnectionString());
    conn.Open();
    return conn;
}
```

### C. Thuật toán tính tiền nước bậc thang ([BillingCalculator.cs](../../src/AquaBill.WinForms/Services/BillingCalculator.cs))
```csharp
foreach (TariffTier tier in sorted)
{
    if (remaining <= 0m) break;
    decimal capacity = tier.MaxUsage.HasValue
        ? Math.Max(0m, tier.MaxUsage.Value - tier.MinUsage)
        : decimal.MaxValue;
    decimal qty = Math.Min(remaining, capacity);
    if (qty > 0m)
    {
        decimal amt = Math.Round(qty * tier.UnitPrice, 0, MidpointRounding.AwayFromZero);
        waterAmount += amt;
        remaining -= qty;
        details.Add(new InvoiceDetail { TierOrder = tier.TierOrder, RangeLabel = label, Quantity = qty, UnitPrice = tier.UnitPrice, Amount = amt });
    }
}
decimal taxAmount = Math.Round(waterAmount * tariff.TaxRate, 0, MidpointRounding.AwayFromZero);
decimal envFeeAmount = Math.Round(waterAmount * tariff.EnvFeeRate, 0, MidpointRounding.AwayFromZero);
decimal totalAmount = waterAmount + taxAmount + envFeeAmount;
```

### D. Lối thoát & Đăng xuất trên `frmMain` ([frmMain.cs](../../src/AquaBill.WinForms/Forms/frmMain.cs))
```csharp
ToolStripMenuItem mnuExit = new ToolStripMenuItem("Thoát");
mnuExit.Click += delegate { this.Close(); };

private void PerformLogout()
{
    AuthService.Logout();
    IsLoggingOut = true;
    this.Close();
}
```

### E. Stored Procedure ghi nhận thanh toán an toàn ([03_procedures_views.sql](../../database/03_procedures_views.sql))
```sql
CREATE OR ALTER PROCEDURE dbo.sp_RecordPayment
    @invoice_id INT, @amount DECIMAL(18,2), @payment_method VARCHAR(30),
    @collected_by INT = NULL, @note NVARCHAR(255) = NULL, @transaction_code VARCHAR(40) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    -- Khóa dòng hóa đơn kiểm tra số dư còn lại, chống thu vượt nợ và tự cập nhật paid/partial
    ...
    COMMIT TRANSACTION;
END
```
