# PROMPT VIẾT BÁO CÁO WORD – AQUABILL (WINFORMS .NET 4.8 + SQL SERVER 2022)

Bạn là giảng viên hướng dẫn và chuyên gia phân tích thiết kế hệ thống quản lý doanh nghiệp bằng **C# Windows Forms (.NET Framework 4.8)** và **SQL Server 2022**.

Hãy dựa vào tài liệu [BAO-CAO-TONG-HOP-WINFORMS-SQL2022.md](./BAO-CAO-TONG-HOP-WINFORMS-SQL2022.md) và mã nguồn thực tế trong repo `AquaBill` để biên soạn hoàn chỉnh **Báo cáo Kết quả Bài tập lớn** bằng tiếng Việt chuẩn mực học thuật.

## Thông số kỹ thuật bắt buộc bám sát (KHÔNG suy diễn sang Web/MySQL)
1. **Kiến trúc:** Desktop Application – **C# Windows Forms (.NET Framework 4.8)**, mở/biên dịch bằng **Visual Studio Code (`MSBuild.exe`)** hoặc **Visual Studio 2022 Community**.
2. **CSDL:** **Microsoft SQL Server 2022 Express (`.\SQLEXPRESS`)**, quản trị qua **SSMS 2022**, tổng **12 bảng** (`roles`, `users`, `customer_types`, `customers`, `water_meters`, `billing_periods`, `meter_readings`, `water_tariffs`, `tariff_tiers`, `invoices`, `invoice_details`, `payments`), **4 SQL Views** (`vw_InvoiceSummary`, `vw_InvoicePrint`, `vw_DebtAging`, `vw_MonthlyRevenue`) và **Stored Procedure** `sp_RecordPayment`.
3. **Báo cáo & In ấn:** `CrystalReportService.cs` + `AquaBillReportDataSet.xsd` chuẩn bị cho **Crystal Reports 2022** kèm `PrintPreviewDialog` dựng sẵn.
4. **Cấu trúc Form theo đề bài:**
   - `Program.Main()` -> `Application.Run(new DangNhap());`
   - Form `DangNhap` (`Name = "DangNhap"`)
   - Form `frmMain` (`Name = "frmMain"`) với `MenuStrip` (`Hệ thống`, `Quản lý`, `Nghiệp vụ`, `Thống kê - Báo cáo`, `Trợ giúp`), nút `Thoát` (`this.Close()`), mục `Hệ thống -> Thoát` (`this.Close()`) và `Đăng xuất`
   - 12 màn hình chức năng nhúng gọn trong `frmMain` (`DashboardControl`, `CustomersControl`, `CustomerTypesControl`, `MetersControl`, `ReadingsControl`, `TariffsControl`, `InvoicesControl`, `PaymentsControl`, `DebtsControl`, `ReportsControl`, `UsersControl`, `SettingsControl`).

## Cấu trúc đầu ra yêu cầu
- **Trang 1:** Tên đề tài, lớp `D.12.48.02`, nhóm thực hiện, danh sách 5 thành viên kèm MSV.
- **Trang 2:** Bảng phân công nhiệm vụ 5 thành viên (`Kiều Gia Huy - 2354800081`, `Ngô Gia Huy - 2354800106`, `Nguyễn Duy Anh - 2354800063`, `Nguyễn Trung Đức - 2354800027`, `Đinh Tiến Đạt - 2354800079`).
- **Phần 1:** Đặt bài toán.
- **Phần 2:** Phân tích, thiết kế (chèn 5 sơ đồ PNG sẵn có trong `docs/diagrams/`: Use Case `aquabill-use-case.png`, Activity `aquabill-activity-billing.png`, ERD 12 bảng `aquabill-erd-12-tables.png`, System Architecture `aquabill-architecture.png`, Flowchart tính tiền `aquabill-flowchart-billing.png`; **không** vẽ Sequence Diagram; trình bày 12 bảng CSDL và thuật toán bậc thang `25 m³ = 166.750 đ`).
- **Phần 3:** Cài đặt phần mềm (mô tả quy trình thao tác từng Form, chèn vị trí `[Chèn ảnh chụp màn hình ...]` tương ứng).
- **Phần Phụ lục:** Trích dẫn chính xác code C# (`Program.cs`, `DangNhap.cs`, `frmMain.cs`, `DbHelper.cs`, `BillingCalculator.cs`) và T-SQL (`sp_RecordPayment`).
