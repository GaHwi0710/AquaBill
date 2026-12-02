# Hướng dẫn vận hành AquaBill với SQL Server 2022 Express, SSMS 2022, VS Code & Crystal Reports 2022

## 1. Thiết lập SQL Server 2022 Express & SSMS 2022

1. Mở **SQL Server Management Studio 2022 (SSMS 2022)**, đăng nhập bằng Server name: `.\SQLEXPRESS` (Windows Authentication).
2. Mở file `database\AquaBill_Full_SSMS2022.sql` (hoặc chạy lần lượt `01_schema_sqlserver.sql` -> `02_seed_sqlserver.sql` -> `03_procedures_views.sql`).
3. Nhấn **Execute (F5)** để tạo cơ sở dữ liệu `AquaBill` với 12 bảng, 4 SQL Views (`vw_InvoiceSummary`, `vw_InvoicePrint`, `vw_DebtAging`, `vw_MonthlyRevenue`) và Stored Procedure `sp_RecordPayment`.

> Lưu ý: Nếu máy bạn dùng instance mặc định `MSSQLSERVER` thay vì `SQLEXPRESS`, sửa `Data Source=.\SQLEXPRESS` thành `Data Source=.` trong `src\AquaBill.WinForms\App.config`.

---

## 2. Mở, Build và Chạy bằng VS Code (không cần Visual Studio 2022 Community)

Project đã cấu hình sẵn `.vscode\tasks.json` và `.vscode\launch.json`:

1. Cài extension khuyến nghị trong VS Code: **C#** (`ms-dotnettools.csharp`) và **SQL Server (mssql)** (`ms-mssql.mssql`).
2. Dùng `Terminal -> Run Task...` (hoặc `Ctrl + Shift + B`):
   - **Build AquaBill (.NET 4.8):** biên dịch toàn bộ `AquaBill.sln` bằng `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe`.
   - **Init SQL Server 2022 DB (SQLEXPRESS):** chạy lại script SQL khởi tạo database mẫu.
   - **Run AquaBill WinForms:** mở phần mềm desktop `AquaBill.exe`.
   - **Run AquaBill SQL Server Verification:** chạy 19 test tích hợp trực tiếp trên SQL Server 2022 thật.

---

## 3. Tích hợp SAP Crystal Reports 2022

Hiện tại mã nguồn đã chuẩn bị sẵn toàn bộ tầng dữ liệu và adapter:
- **XSD Schema chuẩn:** `src\AquaBill.WinForms\Reports\AquaBillReportDataSet.xsd`
- **SQL Views tương ứng:** `dbo.vw_InvoicePrint`, `dbo.vw_MonthlyRevenue`, `dbo.vw_DebtAging`
- **Cơ chế Adapter (`CrystalReportService.cs`):**
  - Khi máy chưa cài Crystal Reports Runtime (`UseCrystalReports=false` trong `App.config`), nút **Xem & In HĐ**, **In Báo cáo Doanh thu**, **In Báo cáo Công nợ** dùng `PrintPreviewDialog` dựng sẵn của WinForms để xem trước và in ngay không bị lỗi thiếu DLL.
  - Khi cài **SAP Crystal Reports 2022 Runtime / Designer**, thiết kế 3 file `rptHoaDonNuoc.rpt`, `rptDoanhThuThang.rpt`, `rptCongNo.rpt` gắn với `AquaBillReportDataSet.xsd`, chép vào thư mục `Reports\` cạnh file `.exe` và đổi `UseCrystalReports` thành `true` trong `App.config`.
