# Sơ đồ Kiến trúc Hệ thống (System Architecture) – AquaBill WinForms

**Người thực hiện:** Ngô Gia Huy – Phân tích & Thiết kế sơ đồ hệ thống

![System Architecture AquaBill](aquabill-architecture.png)

## Phân tầng kiến trúc Desktop 3 lớp

1. **Tầng 1 – Presentation Layer (C# Windows Forms .NET Framework 4.8):**
   - `DangNhap.cs`: Xác thực đăng nhập và kiểm tra kết nối SQL Server 2022 Express.
   - `frmMain.cs`: Giao diện chính gồm `MenuStrip` 5 nhóm, `Sidebar` điều hướng động theo 5 vai trò và thanh trạng thái.
   - `DashboardControl.cs`: 5 thẻ KPI + 3 biểu đồ thống kê (`chartRevenue`, `chartConsumption`, `chartCustomerGroup`).
   - 11 màn hình nghiệp vụ (`CustomersControl`, `CustomerTypesControl`, `MetersControl`, `ReadingsControl`, `TariffsControl`, `InvoicesControl`, `PaymentsControl`, `DebtsControl`, `ReportsControl`, `UsersControl`, `SettingsControl`).
   - `Components`: `ErpControls.cs` & `VectorIcons.cs`.
2. **Tầng 2 – Business Logic & Data Access Layer:**
   - `AuthService.cs` & `PasswordHasher.cs` (`SHA256` / `PBKDF2`).
   - `BillingCalculator.cs`: Thuật toán tính tiền bậc thang + VAT 5% + Phí BVMT 10%.
   - `AppRepositories.cs`: Thao tác CRUD và `SqlTransaction`.
   - `DbHelper.cs`: Kết nối ADO.NET (`System.Data.SqlClient`) với truy vấn tham số hóa.
3. **Tầng 3A – Database (`Microsoft SQL Server 2022 Express`, `.\SQLEXPRESS`):**
   - 12 bảng chuẩn quan hệ, 4 SQL Views (`vw_InvoiceSummary`, `vw_InvoicePrint`, `vw_DebtAging`, `vw_MonthlyRevenue`), Stored Procedure `sp_RecordPayment` và Unique Filtered Index `UX_invoices_active_reading`.
4. **Tầng 3B – Reporting (`Crystal Reports 2022 Adapter`):**
   - `CrystalReportService.cs` + `AquaBillReportDataSet.xsd` cấp dữ liệu cho `rptHoaDonNuoc.rpt`, `rptDoanhThuThang.rpt`, `rptCongNo.rpt`, kèm `PrintPreviewDialog` dự phòng.
