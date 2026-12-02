# Hướng dẫn thiết lập Cơ sở dữ liệu (MySQL)

## 1. Khởi tạo Database & Bảng dữ liệu
Mở **MySQL Workbench** (hoặc MySQL CLI) và chạy lần lượt:
1. [schema.sql](file:///d:/AqualBill/database/schema.sql) — Tạo database `aqua_bill` và 12 bảng dữ liệu chuẩn hóa.
2. [seed.sql](file:///d:/AqualBill/database/seed.sql) — Nạp dữ liệu mẫu (5 tài khoản, 4 nhóm khách hàng, 5 khách hàng, 5 đồng hồ, biểu giá bậc thang, chỉ số nước, hóa đơn và thanh toán).
3. [queries.sql](file:///d:/AqualBill/database/queries.sql) — Các câu truy vấn mẫu phục vụ báo cáo doanh thu, công nợ và đối soát.

## 2. Cấu hình kết nối với Backend
Sao chép `backend/.env.example` thành `backend/.env` và điền thông tin MySQL của bạn:
```env
PORT=5000
DB_HOST=localhost
DB_PORT=3306
DB_USER=root
DB_PASSWORD=your_password
DB_NAME=aqua_bill
```
