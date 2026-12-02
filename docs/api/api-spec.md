# Quy ước API & Đặc tả Nghiệp vụ Biểu giá – Hóa đơn

**Người thực hiện:** Kiều Gia Huy – Technical Deputy  
**Phạm vi:** Chuẩn hóa giao tiếp RESTful API cho toàn hệ thống AquaBill và đặc tả chi tiết module `/api/tariffs`, `/api/invoices`.

---

## 1. Quy ước chung (API Convention)

### 1.1. Base URL & Headers
- **Base URL:** `http://localhost:5000/api`
- **Content-Type:** `application/json`
- **Authentication:** `Authorization: Bearer <jwt_token>`

### 1.2. Cấu trúc Response chuẩn

**Thành công:**
```json
{
  "success": true,
  "message": "Mô tả kết quả",
  "data": { },
  "meta": {
    "page": 1,
    "limit": 10,
    "total": 45
  }
}
```
*(Trường `meta` chỉ xuất hiện ở các API danh sách có phân trang).*

**Thất bại:**
```json
{
  "success": false,
  "message": "Thông báo lỗi hiển thị cho người dùng",
  "error": {
    "code": "VALIDATION_ERROR",
    "details": [
      { "field": "tiers", "message": "Các bậc tiêu thụ không được chồng chéo" }
    ]
  }
}
```

### 1.3. Quy ước HTTP Status Code
| Code | Ý nghĩa | Khi nào sử dụng |
|---|---|---|
| `200` | OK | Lấy dữ liệu, cập nhật, xóa mềm thành công |
| `201` | Created | Tạo mới biểu giá, hóa đơn thành công |
| `400` | Bad Request | Dữ liệu đầu vào sai định dạng hoặc vi phạm rule |
| `401` | Unauthorized | Thiếu hoặc sai JWT token |
| `403` | Forbidden | Không đủ quyền (role) thực hiện thao tác |
| `404` | Not Found | Không tìm thấy bản ghi theo ID |
| `409` | Conflict | Trùng lặp nghiệp vụ (ví dụ: chỉ số đã có hóa đơn) |
| `422` | Unprocessable Entity | Thiếu điều kiện nghiệp vụ (chưa có biểu giá hiệu lực) |
| `500` | Internal Server Error | Lỗi hệ thống / Database |

---

## 2. API Quản lý Biểu giá nước (`/api/tariffs`)

### 2.1. `GET /api/tariffs` – Lấy danh sách biểu giá
- **Query params:** `customer_type_id`, `status` (`active` | `inactive`), `page`, `limit`.
- **Response `200`:** Danh sách biểu giá kèm danh sách các bậc (`tiers`).

### 2.2. `GET /api/tariffs/:id` – Chi tiết một biểu giá
- **Response `200`:** Thông tin biểu giá và mảng `tiers` sắp xếp theo `tier_order` tăng dần.

### 2.3. `POST /api/tariffs` – Thêm biểu giá mới
- **Body mẫu:**
```json
{
  "code": "BG-SH-2026",
  "name": "Biểu giá nước sinh hoạt 2026",
  "customer_type_id": 1,
  "tax_rate": 0.05,
  "env_fee_rate": 0.10,
  "effective_from": "2026-01-01",
  "effective_to": null,
  "status": "active",
  "tiers": [
    { "tier_order": 1, "min_usage": 0, "max_usage": 10, "unit_price": 5000 },
    { "tier_order": 2, "min_usage": 10, "max_usage": 20, "unit_price": 6000 },
    { "tier_order": 3, "min_usage": 20, "max_usage": 30, "unit_price": 7000 },
    { "tier_order": 4, "min_usage": 30, "max_usage": null, "unit_price": 8000 }
  ]
}
```
- **Validation:**
  - `tiers` phải có ít nhất 1 bậc, `tier_order` liên tục từ `1`.
  - Bậc đầu tiên bắt đầu từ `min_usage = 0`.
  - Bậc kế tiếp có `min_usage === prev.max_usage` (liên tục, không hở, không chồng chéo).
  - Chỉ bậc cuối cùng được phép có `max_usage = null` (vô hạn).

### 2.4. `PUT /api/tariffs/:id` – Cập nhật biểu giá
- Cập nhật thông tin chung và danh sách bậc (nếu biểu giá chưa khóa).

### 2.5. `DELETE /api/tariffs/:id` – Ngừng áp dụng biểu giá
- Chuyển `status` thành `inactive` (xóa mềm để bảo toàn lịch sử hóa đơn cũ).

---

## 3. API Quản lý Hóa đơn (`/api/invoices`)

### 3.1. `GET /api/invoices` – Danh sách hóa đơn
- **Query params:** `status` (`unpaid` | `partial` | `paid` | `overdue` | `cancelled`), `billing_period_id`, `customer_id`, `search`, `page`, `limit`.

### 3.2. `GET /api/invoices/:id` – Chi tiết hóa đơn
- Trả về đầy đủ thông tin hóa đơn, thông tin khách hàng, đồng hồ, chỉ số (`previous_reading`, `current_reading`, `consumption`), bảng phân rã từng bậc (`details`) và số tiền còn nợ (`remaining_amount`).

### 3.3. `GET /api/invoices/customer/:id` – Hóa đơn theo khách hàng
- Lấy lịch sử hóa đơn của một khách hàng cụ thể.

### 3.4. `POST /api/invoices/preview` – Tính thử tiền nước (Preview)
- Cho phép Frontend xem trước bảng tính tiền bậc thang từ `meter_reading_id` (hoặc `consumption` + `customer_type_id`) trước khi bấm lưu hóa đơn.

### 3.5. `POST /api/invoices` – Lập hóa đơn chính thức
- **Body mẫu:**
```json
{
  "meter_reading_id": 12,
  "due_date": "2026-12-20",
  "note": "Hóa đơn tiền nước tháng 12/2026"
}
```
- **Response `201`:**
```json
{
  "success": true,
  "message": "Lập hóa đơn thành công",
  "data": {
    "id": 101,
    "invoice_code": "HD-202612-0101",
    "customer_id": 5,
    "meter_reading_id": 12,
    "billing_period_id": 3,
    "previous_reading": 1250,
    "current_reading": 1275,
    "consumption": 25,
    "water_amount": 145000,
    "tax_amount": 7250,
    "env_fee_amount": 14500,
    "total_amount": 166750,
    "paid_amount": 0,
    "remaining_amount": 166750,
    "status": "unpaid",
    "details": [
      { "tier_order": 1, "range_label": "0 - 10 m³", "quantity": 10, "unit_price": 5000, "amount": 50000 },
      { "tier_order": 2, "range_label": "Trên 10 - 20 m³", "quantity": 10, "unit_price": 6000, "amount": 60000 },
      { "tier_order": 3, "range_label": "Trên 20 - 30 m³", "quantity": 5, "unit_price": 7000, "amount": 35000 }
    ]
  }
}
```

### 3.6. `PUT /api/invoices/:id` – Cập nhật hóa đơn theo quy tắc
- Chỉ cho phép cập nhật `due_date`, `note`, hoặc chuyển trạng thái sang `cancelled` (khi `paid_amount === 0`), hoặc `overdue`.
- Không cho phép sửa trực tiếp số tiền của hóa đơn đã phát hành nhằm đảm bảo tính toàn vẹn tài chính.
