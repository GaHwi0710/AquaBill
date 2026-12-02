# Kết quả Kiểm thử Toàn hệ thống AquaBill

**Lệnh chạy:** `npm test` (từ thư mục gốc `d:\AqualBill`, sử dụng `node --test`)  
**Bộ kiểm thử:**
- [full-system.test.js](file:///d:/AqualBill/tests/integration/full-system.test.js) (6 nhóm kịch bản toàn hệ thống)
- [tariffs-invoices.test.js](file:///d:/AqualBill/tests/integration/tariffs-invoices.test.js) (5 kịch bản nghiệp vụ Biểu giá & Hóa đơn)

---

## Tổng hợp kết quả (11/11 PASS)

| STT | Nhóm kiểm thử | Nội dung đã kiểm chứng | Kết quả |
|---|---|---|---|
| 1 | Authentication & JWT | Chặn thiếu token (`401`), sai mật khẩu (`401`), đăng nhập hợp lệ cấp JWT chuẩn 3 phần & `/api/auth/me` | **PASS** |
| 2 | RBAC Authorization | Vai trò `reader` gọi `POST /api/invoices` (`403`); vai trò `accountant` gọi `PUT /api/settings` (`403`) | **PASS** |
| 3 | Customers & Water Meters | Tạo KH, chặn trùng mã KH (`409`), tạo đồng hồ, ghi chỉ số quay vòng (`35 m³`), thay thế đồng hồ bảo toàn lịch sử (`status: replaced`) | **PASS** |
| 4 | Meter Readings | Chặn chỉ số âm / `CS_cuối < CS_đầu` (`400 NEGATIVE_CONSUMPTION`), chặn ghi trùng kỳ (`409`) | **PASS** |
| 5 | Invoices & Payments | Hóa đơn `draft` → chặn thu tiền nháp (`400`) → phát hành (`issued`) → thu một phần (`partial`) → chặn thu vượt nợ (`400 OVERPAYMENT`) → thu đủ (`paid`) → chặn thu trùng (`409`) | **PASS** |
| 6 | Reports & Settings | `/api/reports/dashboard`, `/api/reports/analytics` (kèm `debtAging`), `admin` cập nhật `/api/settings` | **PASS** |
| 7–11 | Tariff & Billing Engine | Chặn bậc giá hở/chồng chéo (`400`), tạo biểu giá 4 bậc, tính thử 25 m³ (`166.750 đ`), lập hóa đơn chống trùng (`409`), tiêu thụ `0 m³` | **PASS** |

**Lưu ý phạm vi:** Các test trên chạy trực tiếp qua HTTP trên Express `createApp()` sử dụng `memoryStore` đồng bộ (vì MySQL Server trên máy hiện chưa khởi chạy). Nhánh SQL trong MySQL đã được đồng bộ hóa đầy đủ qua parameterized queries và `withTransaction`.
