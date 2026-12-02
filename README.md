# AquaBill – Phần mềm Quản lý & Tính tiền Nước Sạch

Đề tài bài tập lớn lớp `D.12.48.02` – Trường Đại học Tài chính – Ngân hàng Hà Nội.

## Công nghệ sử dụng
- **Ngôn ngữ & Giao diện:** C# Windows Forms (.NET Framework 4.8)
- **Cơ sở dữ liệu:** Microsoft SQL Server 2022 Express (`.\SQLEXPRESS`), quản trị bằng SSMS 2022
- **Báo cáo & In ấn:** Crystal Reports 2022 (`AquaBillReportDataSet.xsd` + `CrystalReportService.cs`, kèm xem trước in WinForms)

## Cấu trúc thư mục
- `AquaBill.sln`: Solution chính của ứng dụng
- `src/AquaBill.WinForms/`: Mã nguồn giao diện, xử lý nghiệp vụ và kết nối SQL Server
- `database/`: Bộ script khởi tạo Database `AquaBill` (12 bảng, dữ liệu mẫu, 4 Views, Stored Procedure `sp_RecordPayment`)
- `docs/diagrams/`: Sơ đồ Use Case, ERD 12 bảng và Flowchart tính tiền nước
- `docs/reports/`: Bảng phân công nhiệm vụ nhóm

## Hướng dẫn chạy phần mềm
1. Mở SSMS 2022, kết nối tới `.\SQLEXPRESS`, chạy file `database/AquaBill_Full_SSMS2022.sql` (nếu máy dùng instance mặc định `MSSQLSERVER` thì sửa `Data Source` trong `src/AquaBill.WinForms/App.config` thành `.`).
2. Mở `AquaBill.sln` bằng Visual Studio 2022 (hoặc chạy Task **Build & Run** trong VS Code), nhấn Run để khởi động form `DangNhap`.

## Tài khoản đăng nhập mẫu (Mật khẩu: `123456`)
- `ngogiahuy` – Quản trị viên (`admin`)
- `kieugiahuy` – Nhân viên kế toán (`accountant`)
- `nguyenduyan` – Người quản lý (`manager`)
- `nguyentrungduc` – Nhân viên quản lý (`staff`)
- `dinhtiendat` – Nhân viên ghi chỉ số (`reader`)
