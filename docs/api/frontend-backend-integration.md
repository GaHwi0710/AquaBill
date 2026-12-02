# Hướng dẫn Tích hợp Frontend – Backend (AquaBill)

**Người thực hiện:** Kiều Gia Huy – Technical Deputy  
**Phối hợp:** Nguyễn Trung Đức (Frontend), Ngô Gia Huy (Backend/DB), Nguyễn Duy An (Billing Algorithm)

---

## 1. Cấu hình kết nối API phía Frontend (`frontend/src/services/api.js`)

Frontend sử dụng Axios (hoặc Fetch wrapper) trỏ về `VITE_API_URL` (mặc định `http://localhost:5000/api`):

```javascript
import axios from 'axios';

const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL || 'http://localhost:5000/api',
  headers: { 'Content-Type': 'application/json' },
});

api.interceptors.request.use((config) => {
  const token = localStorage.getItem('aquabill_token');
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

export default api;
```

---

## 2. Service gợi ý cho Module Biểu giá & Hóa đơn

### `tariffService.js`
- `getTariffs(params)` → `GET /tariffs`
- `getTariffById(id)` → `GET /tariffs/:id`
- `createTariff(payload)` → `POST /tariffs`
- `updateTariff(id, payload)` → `PUT /tariffs/:id`
- `deactivateTariff(id)` → `DELETE /tariffs/:id`

### `invoiceService.js`
- `getInvoices(params)` → `GET /invoices`
- `getInvoiceById(id)` → `GET /invoices/:id`
- `getInvoicesByCustomer(customerId)` → `GET /invoices/customer/:id`
- `previewInvoice(payload)` → `POST /invoices/preview`
- `createInvoice(payload)` → `POST /invoices`
- `updateInvoice(id, payload)` → `PUT /invoices/:id`

---

## 3. Bảng ánh xạ trạng thái hiển thị (UI Mapping)

| Trạng thái Backend (`status`) | Nhãn Tiếng Việt | Màu Badge gợi ý |
|---|---|---|
| `unpaid` | Chưa thanh toán | Vàng / Cam (`amber`) |
| `partial` | Thanh toán một phần | Xanh dương (`blue`) |
| `paid` | Đã thanh toán | Xanh lá (`emerald`) |
| `overdue` | Quá hạn | Đỏ (`red`) |
| `cancelled` | Đã hủy | Xám (`slate`) |

---

## 4. Checklist kiểm tra đồng bộ trước khi Merge

1. **Khớp tên trường JSON:** Frontend và Backend dùng thống nhất `snake_case` cho payload/response DB (`customer_type_id`, `meter_reading_id`, `water_amount`, `total_amount`).
2. **Định dạng tiền tệ:** Backend trả về số nguyên/thập phân (`number`), Frontend format hiển thị `new Intl.NumberFormat('vi-VN').format(amount) + ' đ'`.
3. **Xử lý lỗi thống nhất:** Khi API trả về `4xx/5xx`, Frontend đọc `error.response?.data?.message` để hiển thị Toast thông báo cho người dùng.
4. **Chống thao tác trùng:** Nút "Lập hóa đơn" trên UI cần disable khi đang gọi `POST /api/invoices` và ẩn đối với chỉ số đã có `invoice_id`.
