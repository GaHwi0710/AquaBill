# AquaBill – Hệ thống Quản lý & Tính tiền Nước Sạch

**AquaBill** là phần mềm quản lý cấp nước và tính tiền nước bậc thang xây dựng trên nền tảng **.NET Framework 4.8 (C# Windows Forms)**, cơ sở dữ liệu **Microsoft SQL Server 2022 Express (SSMS 2022)**, hỗ trợ in hóa đơn/báo cáo qua **Crystal Reports 2022** và phát triển/chạy trực tiếp bằng **Visual Studio Code** (hoặc Visual Studio 2022 Community).

---

## 1. Công nghệ sử dụng

| Thành phần | Công nghệ / Phần mềm |
|---|---|
| **Giao diện Desktop** | C# Windows Forms (.NET Framework 4.8) |
| **IDE / Trình soạn thảo** | Visual Studio Code (`.vscode/tasks.json`, `.vscode/launch.json`) hoặc Visual Studio 2022 Community (`AquaBill.sln`) |
| **Cơ sở dữ liệu** | Microsoft SQL Server 2022 Express (`.\SQLEXPRESS`), quản trị bằng SSMS 2022 |
| **Kết nối dữ liệu** | ADO.NET (`System.Data.SqlClient`), Transaction & Stored Procedure T-SQL |
| **Báo cáo & In ấn** | SAP Crystal Reports 2022 (`AquaBillReportDataSet.xsd`, SQL Views + `CrystalReportService.cs`, kèm `PrintPreviewDialog` dựng sẵn) |

---

## 2. Cấu trúc thư mục

```text
AquaBill/
├── AquaBill.sln                          # Solution .NET Framework 4.8
├── .vscode/                              # Tasks Build / Init SQL / Run / Test trong VS Code
├── database/
│   ├── 01_schema_sqlserver.sql           # Khởi tạo Database AquaBill & 15 bảng T-SQL
│   ├── 02_seed_sqlserver.sql             # Dữ liệu mẫu (5 tài khoản, 8 KH, 8 ĐH, 4 biểu giá, 5 HĐ)
│   ├── 03_procedures_views.sql           # Views (Crystal Report) & Stored Procedure sp_RecordPayment
│   └── AquaBill_Full_SSMS2022.sql        # Script gộp chạy 1 lần trong SSMS 2022
├── src/AquaBill.WinForms/
│   ├── Data/                             # DbHelper.cs (SqlClient) & PasswordHasher.cs (SHA256 + PBKDF2)
│   ├── Models/                           # Entities ánh xạ 1-1 với SQL Server
│   ├── Services/                         # AuthService, BillingCalculator, AppRepositories
│   ├── Reports/                          # AquaBillReportDataSet.xsd & CrystalReportService.cs
│   └── Forms/                            # LoginForm, MainForm & 11 màn hình nghiệp vụ
├── tests/AquaBill.Verify/                # Bộ kiểm thử tích hợp chạy trực tiếp trên SQL Server 2022
└── docs/                                 # Hướng dẫn cài đặt, sơ đồ nghiệp vụ & báo cáo Word
```

---

## 3. Hướng dẫn chạy nhanh với SSMS 2022 & VS Code

### Bước 1: Tạo Database trên SQL Server 2022 Express
- **Cách 1 (SSMS 2022):** Mở SSMS 2022, kết nối `.\SQLEXPRESS`, mở file [AquaBill_Full_SSMS2022.sql](database/AquaBill_Full_SSMS2022.sql) và nhấn **Execute (F5)**.
- **Cách 2 (Terminal / VS Code):**
  ```powershell
  sqlcmd -S ".\SQLEXPRESS" -E -b -f 65001 -i database\AquaBill_Full_SSMS2022.sql
  ```

### Bước 2: Build & Chạy ứng dụng trong VS Code
1. Mở thư mục `d:\AqualBill` bằng **VS Code**.
2. Kiểm tra chuỗi kết nối trong [App.config](src/AquaBill.WinForms/App.config) (`Data Source=.\SQLEXPRESS;Initial Catalog=AquaBill;Integrated Security=True;`).
3. Nhấn `Ctrl + Shift + B` để chạy Task **Build AquaBill (.NET 4.8)** (dùng `MSBuild.exe` của .NET Framework 4.8), hoặc chạy bằng lệnh:
   ```powershell
   C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe AquaBill.sln /p:Configuration=Debug /m
   .\src\AquaBill.WinForms\bin\Debug\AquaBill.exe
   ```

### Bước 3: Chạy kiểm thử trên SQL Server 2022 thật
```powershell
.\tests\AquaBill.Verify\bin\Debug\AquaBill.Verify.exe
```

---

## 4. Tài khoản đăng nhập mẫu (Mật khẩu chung: `123456`)

| Tên đăng nhập | Họ và tên | Vai trò |
|---|---|---|
| `ngogiahuy` | Ngô Gia Huy | Quản trị viên (`admin`) |
| `kieugiahuy` | Kiều Gia Huy | Nhân viên kế toán (`accountant`) |
| `nguyenduyan` | Nguyễn Duy An | Người quản lý (`manager`) |
| `nguyentrungduc` | Nguyễn Trung Đức | Nhân viên quản lý (`staff`) |
| `dinhtiendat` | Đinh Tiến Đạt | Nhân viên ghi chỉ số (`reader`) |

Chi tiết hướng dẫn Crystal Reports 2022 xem tại [docs/HUONG-DAN-SQL2022-VSCODE-CRYSTAL.md](docs/HUONG-DAN-SQL2022-VSCODE-CRYSTAL.md).
