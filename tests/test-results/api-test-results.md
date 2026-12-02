# Kết quả Kiểm thử API Nghiệp vụ & Tích hợp (Biểu giá – Tính tiền – Hóa đơn)

**Người thực hiện:** Kiều Gia Huy – Technical Deputy  
**Tệp kiểm thử:** [tariffs-invoices.test.js](file:///d:/AqualBill/tests/integration/tariffs-invoices.test.js)  
**Lệnh chạy:** `npm test` (trong thư mục `backend/`, sử dụng `node --test`)

---

## Tổng hợp kết quả

| STT | Trường hợp kiểm thử | API Endpoint | Kết quả |
|---|---|---|---|
| 1 | Từ chối biểu giá có bậc tiêu thụ không liên tục | `POST /api/tariffs` | **PASS** (HTTP `400`, `VALIDATION_ERROR`) |
| 2 | Tạo biểu giá bậc thang hợp lệ & truy vấn danh sách | `POST /api/tariffs`, `GET /api/tariffs` | **PASS** (HTTP `201` & `200`, đủ 4 bậc) |
| 3 | Tính thử tiền nước 25 m³ theo biểu giá bậc thang + thuế 5% + phí BVMT 10% | `POST /api/invoices/preview` | **PASS** (`water_amount: 145000`, `total_amount: 166750`) |
| 4 | Lập hóa đơn & chặn lập trùng cho cùng bản ghi chỉ số | `POST /api/invoices` | **PASS** (Lần 1 `201`, lần 2 `409 DUPLICATE_INVOICE`) |
| 5 | Xử lý trường hợp không tiêu thụ nước (0 m³) | `POST /api/invoices` | **PASS** (`consumption: 0`, `total_amount: 0`) |

**Tổng kết:** 5/5 test cases đạt yêu cầu (`pass: 5, fail: 0`).
