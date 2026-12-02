# AquaBill – Phần mềm Quản lý & Tính tiền Nước Sạch

Đề tài bài tập lớn lớp `D.12.48.02` – Viện Công nghệ Thông tin, Trường Đại học Tài chính – Ngân hàng Hà Nội.

## Thành viên thực hiện (Nhóm 5 thành viên)

| STT | Họ và tên | Mã sinh viên | Phần phụ trách |
|---|---|---|---|
| 1 | Kiều Gia Huy | 2354800081 | Lập trình toàn bộ ứng dụng C# WinForms, CSDL & Phụ lục |
| 2 | Ngô Gia Huy | 2354800106 | Thiết kế ERD 12 bảng, chạy SQL Server & Phần 2 (CSDL) |
| 3 | Nguyễn Duy Anh | 2354800063 | Phần 1 (Đặt bài toán), Phần 2 (Use Case, Flowchart & Thuật toán) |
| 4 | Nguyễn Trung Đức | 2354800027 | Nửa đầu Phần 3 (Chụp ảnh & mô tả 8 màn hình đầu) |
| 5 | Đinh Tiến Đạt | 2354800079 | Nửa sau Phần 3 (6 màn hình cuối), Bìa, Phân công & Ghép Word |

## Công nghệ sử dụng

- **Giao diện Desktop:** C# Windows Forms (`.NET Framework 4.8`)
- **Cơ sở dữ liệu:** Microsoft SQL Server 2022 Express (`.\SQLEXPRESS`), quản trị bằng SSMS 2022
- **Kết nối dữ liệu:** ADO.NET (`System.Data.SqlClient`), Transaction và Stored Procedure
- **Báo cáo & In ấn:** Crystal Reports (`AquaBillReportDataSet.xsd`, SQL Views và xem trước in)

## Chức năng chính của hệ thống

1. **Đăng nhập & phân quyền (`DangNhap`, `frmMain`):** Hỗ trợ 5 vai trò (`Quản trị viên`, `Nhân viên quản lý`, `Nhân viên ghi chỉ số`, `Nhân viên kế toán`, `Người quản lý`).
2. **Quản lý danh mục:** Khách hàng, 4 nhóm khách hàng (`Hộ sinh hoạt`, `Kinh doanh dịch vụ`, `Sản xuất công nghiệp`, `Cơ quan hành chính`), đồng hồ nước (hỗ trợ thay thế đồng hồ vẫn giữ lịch sử chỉ số) và biểu giá lũy tiến theo bậc.
3. **Ghi chỉ số & tính tiền bậc thang:** Ghi chỉ số theo kỳ (thường, quay vòng, thay đồng hồ, ước tính), kiểm tra chống ghi trùng kỳ và chống chỉ số âm; tính tiền nước theo từng bậc cộng thuế VAT 5% và phí bảo vệ môi trường 10%.
4. **Lập hóa đơn & thanh toán:** Tạo hóa đơn từ chỉ số đã ghi (chống lập trùng hóa đơn), hỗ trợ thanh toán đủ hoặc một phần qua `sp_RecordPayment` (chặn thu vượt số dư còn lại).
5. **Công nợ & thống kê:** Theo dõi công nợ quá hạn, biểu đồ tổng quan doanh thu/sản lượng trên `DashboardControl`, in hóa đơn và báo cáo doanh thu/công nợ.

## Cấu trúc thư mục

```text
AquaBill/
├── AquaBill.sln
├── database/
│   ├── 01_schema_sqlserver.sql      # Tạo CSDL AquaBill và 12 bảng
│   ├── 02_seed_sqlserver.sql        # Dữ liệu mẫu (5 tài khoản, 8 KH, 4 biểu giá, 5 hóa đơn)
│   ├── 03_procedures_views.sql      # 4 SQL Views và Stored Procedure sp_RecordPayment
│   └── AquaBill_Full_SSMS2022.sql   # File gộp chạy 1 lần trong SSMS 2022
├── docs/
│   ├── diagrams/
│   │   ├── use-case/aquabill-use-case.png
│   │   ├── erd/aquabill-erd-12-tables.png
│   │   └── flowchart/aquabill-flowchart-billing.png
│   └── reports/Bang-Phan-Cong-Nhiem-Vu-Moi.docx
└── src/AquaBill.WinForms/           # Mã nguồn ứng dụng WinForms
```

## Cơ sở dữ liệu (12 bảng SQL Server)

`roles`, `users`, `customer_types`, `customers`, `water_meters`, `billing_periods`, `meter_readings`, `water_tariffs`, `tariff_tiers`, `invoices`, `invoice_details`, `payments`.

## Hướng dẫn cài đặt và chạy phần mềm

### Bước 1: Khởi tạo Database trên SQL Server 2022
1. Mở **SQL Server Management Studio (SSMS 2022)** và kết nối tới `.\SQLEXPRESS`.
2. Mở file [database/AquaBill_Full_SSMS2022.sql](database/AquaBill_Full_SSMS2022.sql) và nhấn **Execute (F5)**.
3. Nếu máy dùng instance mặc định `MSSQLSERVER`, sửa chuỗi kết nối trong [src/AquaBill.WinForms/App.config](src/AquaBill.WinForms/App.config) từ `Data Source=.\SQLEXPRESS` thành `Data Source=.`.

### Bước 2: Mở và chạy ứng dụng
- **Visual Studio 2022:** Mở `AquaBill.sln`, chọn `Start` (`F5`).
- **VS Code:** Mở thư mục project, nhấn `Ctrl + Shift + B` để build và chạy `src\AquaBill.WinForms\bin\Debug\AquaBill.exe` (hoặc dùng `Run Task -> Run AquaBill WinForms`).

## Tài khoản đăng nhập mẫu (Mật khẩu chung: `123456`)

| Tên đăng nhập | Họ và tên | Vai trò |
|---|---|---|
| `ngogiahuy` | Ngô Gia Huy | Quản trị viên (`admin`) |
| `kieugiahuy` | Kiều Gia Huy | Nhân viên kế toán (`accountant`) |
| `nguyenduyan` | Nguyễn Duy An | Người quản lý (`manager`) |
| `nguyentrungduc` | Nguyễn Trung Đức | Nhân viên quản lý (`staff`) |
| `dinhtiendat` | Đinh Tiến Đạt | Nhân viên ghi chỉ số (`reader`) |
