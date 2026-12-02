# Tích hợp SAP Crystal Reports 2022 trong AquaBill (.NET Framework 4.8)

## 1. Cấu trúc dữ liệu đã chuẩn bị sẵn
- **SQL Views trong SQL Server 2022 (`database/03_procedures_views.sql`):**
  - `dbo.vw_InvoicePrint` -> nguồn cho mẫu `rptHoaDonNuoc.rpt`
  - `dbo.vw_MonthlyRevenue` -> nguồn cho mẫu `rptDoanhThuThang.rpt`
  - `dbo.vw_DebtAging` -> nguồn cho mẫu `rptCongNo.rpt`
- **Typed XML Schema:** [AquaBillReportDataSet.xsd](AquaBillReportDataSet.xsd) chứa đầy đủ 3 bảng trên để mở thiết kế trực tiếp trong Crystal Report Designer.
- **Adapter mã nguồn:** [CrystalReportService.cs](CrystalReportService.cs) tự động dùng `CrystalDecisions.CrystalReports.Engine` nếu cấu hình `UseCrystalReports=true` và có file `.rpt`, hoặc tự động fallback sang `PrintPreviewDialog` của WinForms để luôn in/xem trước được kể cả trên máy chưa cài Crystal Reports Runtime.

## 2. Các bước kích hoạt Crystal Reports 2022 khi đã cài SAP CR Runtime
1. Cài **SAP Crystal Reports for Visual Studio (SP32+ / CR2022)** và **SAP Crystal Reports Runtime Engine for .NET Framework (64-bit / 32-bit)**.
2. Tạo 3 file mẫu trong thư mục `src/AquaBill.WinForms/Reports/` bằng Crystal Designer (chọn nguồn `ADO.NET (XML)` trỏ tới `AquaBillReportDataSet.xsd` hoặc `OLE DB (SQL Server)` trỏ tới 3 SQL Views):
   - `rptHoaDonNuoc.rpt`
   - `rptDoanhThuThang.rpt`
   - `rptCongNo.rpt`
3. Trong [App.config](../App.config), đổi `<add key="UseCrystalReports" value="true" />`.
4. Copy các file `.rpt` sang thư mục `bin\Debug\Reports\` (hoặc cấu hình `Copy to Output Directory = Always`).
