# Tài liệu Phân tích Nghiệp vụ Hệ thống AquaBill

**Người thực hiện:** Kiều Gia Huy – Technical Deputy (Business API & System Integration)  
**Dự án:** AquaBill – Water Billing & Management System  

---

## 1. Mục tiêu phân tích nghiệp vụ

Tài liệu này mô tả chi tiết các yêu cầu nghiệp vụ, danh sách chức năng, luồng dữ liệu giữa các tầng (Frontend – Backend – Database) và quy trình xử lý từ khâu ghi nhận chỉ số đồng hồ nước đến khi lập hóa đơn, ghi nhận thanh toán và tổng hợp báo cáo trong hệ thống **AquaBill**.

---

## 2. Xác định tác nhân và phân quyền

| Tác nhân (Actor) | Vai trò | Phạm vi nghiệp vụ chính |
|---|---|---|
| **Quản trị viên (Admin)** | Quản trị hệ thống | Quản lý tài khoản, phân quyền (`roles`, `users`), cấu hình hệ thống |
| **Nhân viên quản lý (Manager Staff)** | Quản lý hồ sơ | Quản lý khách hàng (`customers`), đồng hồ nước (`water_meters`) |
| **Nhân viên ghi chỉ số (Meter Reader)** | Ghi nhận tiêu thụ | Tạo/xem kỳ ghi chỉ số (`billing_periods`), ghi nhận chỉ số nước (`meter_readings`) |
| **Nhân viên kế toán (Accountant)** | Tính tiền & Thu ngân | Quản lý biểu giá (`water_tariffs`, `tariff_tiers`), lập hóa đơn (`invoices`), ghi nhận thanh toán (`payments`), theo dõi công nợ |
| **Người quản lý (Executive / Supervisor)** | Giám sát & Báo cáo | Xem Dashboard, thống kê doanh thu, lượng nước tiêu thụ, công nợ |

---

## 3. Yêu cầu chức năng (Functional Requirements)

### 3.1. Nhóm chức năng nền tảng (Ngô Gia Huy phối hợp)
- **FR-01 – Xác thực & Phân quyền:** Đăng nhập, đăng xuất, lấy thông tin tài khoản hiện tại, kiểm tra quyền theo vai trò (RBAC) qua JWT.
- **FR-02 – Quản lý khách hàng:** Thêm, sửa, ngừng hoạt động, tìm kiếm theo mã/tên/SĐT, phân loại khách hàng (`customer_types`: Sinh hoạt, Kinh doanh, Sản xuất, Hành chính sự nghiệp).
- **FR-03 – Quản lý đồng hồ nước:** Thêm đồng hồ mới, gắn đồng hồ vào khách hàng, cập nhật trạng thái (`active`, `broken`, `replaced`, `inactive`), lưu chỉ số ban đầu.
- **FR-04 – Quản lý kỳ ghi chỉ số & Ghi nhận chỉ số:** Tạo kỳ thanh toán (`billing_periods`), ghi chỉ số đầu kỳ/cuối kỳ, kiểm tra `CS_cuối >= CS_đầu`, chống ghi trùng cùng đồng hồ và cùng kỳ.

### 3.2. Nhóm chức năng nghiệp vụ trọng tâm (Kiều Gia Huy & Nguyễn Duy An)
- **FR-05 – Quản lý biểu giá nước:**
  - Tạo mới, cập nhật, ngừng áp dụng biểu giá theo từng nhóm khách hàng (`customer_type_id`).
  - Mỗi biểu giá gồm nhiều bậc tiêu thụ (`tariff_tiers`: `tier_order`, `min_usage`, `max_usage`, `unit_price`).
  - Kiểm tra tính liên tục và không chồng chéo giữa các bậc tiêu thụ, chỉ cho phép 1 biểu giá đang hiệu lực (`active`) tại một thời điểm cho mỗi nhóm khách hàng (hoặc theo khoảng ngày áp dụng `effective_from` – `effective_to`).
- **FR-06 – Tính tiền nước theo bậc thang:**
  - Tự động tính lượng tiêu thụ $Q = CS_{\text{cuối}} - CS_{\text{đầu}}$.
  - Áp dụng thuật toán tính tiền lũy tiến theo từng bậc của biểu giá đang hiệu lực với loại khách hàng tương ứng.
  - Tính thuế VAT (mặc định cấu hình, ví dụ 5%) và phí bảo vệ môi trường / phụ phí (ví dụ 10% hoặc theo cấu hình).
  - Trả về bảng kê chi tiết từng bậc (`invoice_details`) để lưu vết và hiển thị minh bạch trên hóa đơn.
- **FR-07 – Quản lý & Lập hóa đơn:**
  - Lập hóa đơn từ bản ghi chỉ số (`meter_reading_id`) đã hợp lệ và chưa được xuất hóa đơn.
  - Ngăn chặn lập trùng hóa đơn cho cùng một bản ghi chỉ số.
  - Hỗ trợ xem danh sách, lọc theo kỳ/trạng thái/khách hàng, xem chi tiết hóa đơn kèm phân rã từng bậc giá.
  - Cập nhật trạng thái hóa đơn theo quy tắc nghiệp vụ: `unpaid` → `partial` → `paid`, hoặc `overdue`, `cancelled` (không xóa vật lý hóa đơn đã phát sinh).

### 3.3. Nhóm chức năng thanh toán & báo cáo
- **FR-08 – Quản lý thanh toán & Công nợ:** Ghi nhận thanh toán đủ hoặc một phần, tự động cập nhật trạng thái hóa đơn và tính công nợ còn lại (`total_amount - paid_amount`).
- **FR-09 – Thống kê & Báo cáo:** Thống kê doanh thu theo tháng/kỳ, lượng nước tiêu thụ, tổng công nợ, số hóa đơn đã/chưa thanh toán phục vụ Dashboard.

---

## 4. Yêu cầu phi chức năng (Non-Functional Requirements)

1. **Tính toàn vẹn dữ liệu:** Sử dụng Transaction (MySQL) khi lập hóa đơn (tạo `invoices` + `invoice_details` đồng thời) và khi ghi nhận thanh toán (tạo `payments` + cập nhật `invoices.status`).
2. **Tính chính xác tài chính:** Số tiền sử dụng kiểu `DECIMAL(15, 2)` trong Database, tránh sai số dấu phẩy động.
3. **Bảo mật:** Mật khẩu băm bằng `bcrypt`, xác thực API qua `Authorization: Bearer <token>`, kiểm tra quyền theo role trên từng endpoint.
4. **Tính nhất quán API:** Chuẩn hóa định dạng JSON Request/Response, mã lỗi HTTP và thông báo tiếng Việt rõ ràng.
5. **Khả năng mở rộng:** Tách biệt rõ `routes` → `controllers` → `services` → `models` và module thuật toán `billing` độc lập.

---

## 5. Luồng dữ liệu giữa Frontend – Backend – Database

```text
[Frontend: ReactJS + Vite]
        │
        │  1. HTTP Request (JSON + JWT Bearer Token)
        ▼
[Backend: Express.js]
  ├── Auth & Role Middleware    (Xác thực JWT & kiểm tra quyền)
  ├── Validator Middleware      (Kiểm tra dữ liệu đầu vào)
  ├── Controller                (Tiếp nhận req, gọi service, trả res)
  ├── Service / Billing Engine  (Nghiệp vụ biểu giá, tính tiền bậc thang, lập hóa đơn)
  └── Model / Query Layer       (Thực thi SQL có tham số hóa)
        │
        │  2. SQL Queries / Transactions
        ▼
[Database: MySQL (aqua_bill)]
  └── Lưu trữ & đảm bảo khóa ngoại (FK), ràng buộc duy nhất (UNIQUE)
```

---

## 6. Luồng xử lý từ Ghi chỉ số đến Lập hóa đơn

1. **Bước 1:** Nhân viên ghi chỉ số chọn kỳ (`billing_period_id`) và đồng hồ (`water_meter_id`), nhập `current_reading`.
2. **Bước 2:** Hệ thống lấy `previous_reading` từ kỳ trước (hoặc `initial_reading` của đồng hồ nếu là kỳ đầu tiên), kiểm tra `current_reading >= previous_reading` và không âm.
3. **Bước 3:** Lưu bản ghi vào `meter_readings` với `consumption = current_reading - previous_reading`.
4. **Bước 4:** Nhân viên kế toán chọn bản ghi chỉ số chưa xuất hóa đơn để lập hóa đơn (`POST /api/invoices`).
5. **Bước 5:** Backend kiểm tra:
   - Bản ghi chỉ số tồn tại và chưa có hóa đơn hợp lệ (không bị trùng).
   - Lấy thông tin khách hàng (`customer_id`, `customer_type_id`).
   - Tìm biểu giá đang hiệu lực (`water_tariffs` + `tariff_tiers`) cho `customer_type_id` tại thời điểm kỳ ghi chỉ số.
6. **Bước 6:** Gọi **Billing Algorithm** (phối hợp Nguyễn Duy An) tính:
   - Chi tiết tiền nước từng bậc (`tiers_breakdown`).
   - Tiền nước trước thuế (`subtotal`).
   - Thuế VAT (`tax_amount`) và phụ phí (`fee_amount`).
   - Tổng tiền thanh toán (`total_amount`).
7. **Bước 7:** Mở Database Transaction:
   - Insert vào `invoices` (trạng thái `unpaid`, `paid_amount = 0`).
   - Insert các dòng chi tiết bậc vào `invoice_details`.
   - Commit Transaction và trả về hóa đơn hoàn chỉnh cho Frontend.
