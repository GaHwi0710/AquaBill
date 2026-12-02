# Báo cáo Kiểm toán Toàn diện Dự án AquaBill (Comprehensive Audit Report)

**Ngày kiểm toán:** 2026-12-02  
**Phạm vi:** Toàn bộ mã nguồn Backend (`backend/src/`), Database (`database/`), Frontend (`frontend/src/`), Kiểm thử (`tests/`) và Cấu hình vận hành.

---

## 1. Tóm tắt điều hành (Executive Summary)

Hệ thống **AquaBill** đã có nền tảng kiến trúc 3 lớp hợp nhất (`React 18 + Vite 6 + Express 4 + MySQL 8`) và giao diện 12 trang hoàn chỉnh. Tuy nhiên, qua kiểm tra trực tiếp từng tệp mã nguồn, hệ thống đang có **5 vấn đề P0 (Critical)** liên quan đến bảo mật, đồng bộ MySQL và tính toàn vẹn nghiệp vụ; **6 vấn đề P1 (High)** về giao tiếp API, báo cáo thực tế và vòng đời đồng hồ/hóa đơn; **4 vấn đề P2 (Medium)** về hiệu năng bundle, kiểm thử và DevOps; cùng **2 vấn đề P3 (Low)**.

---

## 2. Chi tiết các vấn đề phát hiện (P0 – P3)

### Mức P0 – Critical (Ưu tiên xử lý ngay)

| Mã | Vấn đề | Tệp & Vị trí | Nguyên nhân | Ảnh hưởng | Giải pháp |
|---|---|---|---|---|---|
| **P0-1** | Xác thực & Phân quyền giả lập | `backend/src/routes/coreRoutes.js` (L17-56), tất cả route `/api/*`, `database/seed.sql` (L15-20) | `POST /api/auth/login` không kiểm tra mật khẩu, trả token tĩnh `aquabill-demo-*`; không có JWT verification hay RBAC middleware; `seed.sql` dùng hash giả | Bất kỳ ai đều gọi được mọi API ghi/xóa/tạo hóa đơn/tạo user không cần đăng nhập hợp lệ | Cài `bcryptjs` + `jsonwebtoken`; tạo `authMiddleware.js` (`authenticate` + `authorize(roles)`); cập nhật hash bcrypt thật của `123456` trong `seed.sql` & `memoryStore.js` |
| **P0-2** | Các route trong `coreRoutes.js` bỏ qua MySQL | `backend/src/routes/coreRoutes.js` (L227-446), `tariffModel.js` (L192-233) | `/api/readings`, `GET /api/payments`, `/api/users`, `/api/reports/dashboard` và `tariffModel.update` thiếu nhánh `if (isDbReady())` hoặc `POST /api/payments` tìm hóa đơn từ `store.invoices` | Khi chạy với MySQL thật, các endpoint này đọc/ghi sai nguồn (`memoryStore`) hoặc lỗi `INVOICE_NOT_FOUND` | Viết đầy đủ truy vấn MySQL parameterized + Transaction cho toàn bộ module; đồng bộ `tariffModel.update` cho cả MySQL và `memoryStore` |
| **P0-3** | Hai nguồn tính tiền nước khác nhau | `backend/src/services/billingIntegrationService.js` vs `frontend/src/utils/format.js` (L23-78) | Frontend tự tính lại tiền nước bằng `calculateTieredWaterBill` khi lập hóa đơn và xem trước | Có nguy cơ sai lệch làm tròn hoặc lệch biểu giá giữa UI và Backend | Bắt buộc Frontend gọi `POST /api/invoices/preview` để nhận bảng kê chính thức từ Backend |
| **P0-4** | Thiếu cơ chế đồng hồ quay vòng / hỏng / thay thế | `database/schema.sql` (L93), `coreRoutes.js` (L240), `WaterMetersPage.jsx` | `CHECK (current_reading >= previous_reading)` và validator chặn tuyệt đối `curr < prev`; chưa có bảng/API thay thế đồng hồ | Không thể ghi nhận khi đồng hồ cũ hỏng, thay mới hoặc quay vòng về 0 | Bổ sung `reading_type` (`normal`, `rollover`, `replacement`, `broken_estimate`), `meter_replacements` hoặc bảng lịch sử thay thế đồng hồ và cập nhật logic tính sản lượng |
| **P0-5** | Lỗi logic `tariffModel.findActiveByCustomerType` | `backend/src/models/tariffModel.js` (L94-117) & `invoiceService.js` (L102) | Nhánh `memoryStore` không kiểm tra `effective_from <= targetDate <= effective_to`; `invoiceService` chưa truyền `reading.reading_date` vào `findActiveByCustomerType` | Khi có nhiều biểu giá theo thời điểm, có thể áp nhầm biểu giá không đúng ngày ghi chỉ số | Truyền `reading.reading_date` vào `findActiveByCustomerType` và kiểm tra trùng khoảng ngày hiệu lực khi tạo/cập nhật biểu giá |

---

### Mức P1 – High (Quan trọng)

| Mã | Vấn đề | Tệp & Vị trí | Nguyên nhân | Ảnh hưởng | Giải pháp |
|---|---|---|---|---|---|
| **P1-1** | Frontend nuốt lỗi API & fallback sang mock data sai ngữ cảnh | `frontend/src/services/api.js`, các trang `CustomersPage`, `TariffsPage`, `InvoicesPage`, `PaymentsPage`, `DebtsPage`, `UsersPage` | Khối `try/catch` không phân biệt lỗi mạng với lỗi nghiệp vụ `400/401/403/409/422` | Người dùng nhập sai hoặc bị chặn quyền nhưng giao diện vẫn báo thành công hoặc ghi đè state giả | Tạo `ApiError(message, status, code, details)`, chỉ hiển thị `ErrorState` / thông báo lỗi rõ ràng, xử lý `401` tự động logout |
| **P1-2** | `DashboardPage` và `ReportsPage` còn dùng dữ liệu tĩnh | `frontend/src/pages/DashboardPage.jsx` (L35-46), `ReportsPage.jsx` (L18-23) | `MONTHLY_STATS`, `GROUP_SUMMARY`, `RECENT_ACTIVITIES` import từ `mockData.js` | Biểu đồ và báo cáo không phản ánh dữ liệu thực tế từ Backend | Tạo endpoint `/api/reports/analytics` & mở rộng `/api/reports/dashboard` trả dữ liệu thật từ DB/store kèm bộ lọc thời gian & xuất CSV |
| **P1-3** | `SettingsPage` chỉ lưu state cục bộ | `frontend/src/pages/SettingsPage.jsx` | Chưa có bảng `system_settings` và API `/api/settings` | Cấu hình VAT, phí BVMT, hạn thanh toán bị mất khi tải lại trang | Tạo bảng `system_settings` + `GET/PUT /api/settings` (chỉ `admin` được sửa) |
| **P1-4** | Thiếu trạng thái `draft` / `issued` & quy trình in/xuất hóa đơn | `database/schema.sql` (L145), `InvoicesPage.jsx` | `invoices.status` chỉ có `unpaid/partial/paid/overdue/cancelled` | Chưa hỗ trợ luồng hóa đơn nháp -> phát hành và in biên nhận/hóa đơn | Mở rộng hỗ trợ trạng thái `draft`, `issued` (tương thích `unpaid`), `partial`, `paid`, `overdue`, `cancelled` + chế độ in hóa đơn & biên nhận thanh toán |
| **P1-5** | Thiếu tính năng chi tiết khách hàng, chi tiết đồng hồ, reset mật khẩu & tuổi nợ | `CustomersPage.jsx`, `WaterMetersPage.jsx`, `DebtsPage.jsx`, `UsersPage.jsx` | Chỉ mới có bảng CRUD cơ bản | Thiếu lịch sử hóa đơn/thanh toán trong hồ sơ KH, tuổi nợ quá hạn (0–15, 16–30, >30 ngày) và reset password | Bổ sung trang/drawer chi tiết KH, chi tiết ĐH + lịch sử thay thế, bảng phân tích tuổi nợ và modal reset mật khẩu |
| **P1-6** | Lệch dữ liệu seed giữa SQL và memoryStore | `database/seed.sql` vs `memoryStore.js` | `seed.sql` có 5 KH / 3 HĐ, `memoryStore.js` có 8 KH / 5 HĐ | Kết quả test/demo khác nhau giữa hai chế độ | Đồng bộ đầy đủ dữ liệu mẫu và bổ sung thêm `settings` + `audit_logs` |

---

### Mức P2 – Medium (Tối ưu kỹ thuật & Chất lượng)

| Mã | Vấn đề | Tệp & Vị trí | Giải pháp |
|---|---|---|---|
| **P2-1** | Kích thước bundle Frontend lớn (`747.78 kB`) | `frontend/src/App.jsx`, `frontend/vite.config.js` | Áp dụng `React.lazy` + `Suspense` theo route và `manualChunks` tách `react-vendor`, `recharts-vendor`, `lucide-vendor` |
| **P2-2** | Độ phủ kiểm thử mới chỉ có 5 test cases | `tests/integration/tariffs-invoices.test.js` | Bổ sung bộ test cho Auth/RBAC, Customers, Readings (rollover/replacement/negative/duplicate), Tariffs overlap, Payments (full/partial/overpayment), Reports, Settings |
| **P2-3** | Chưa có ESLint, Prettier, env validation & CI | Root & `backend/`, `frontend/` | Thêm ESLint, Prettier, validate biến môi trường khi khởi động server, và `.github/workflows/ci.yml` |
| **P2-4** | Sidebar chưa thu gọn (collapsible) | `frontend/src/layouts/DashboardLayout.jsx` | Thêm nút thu gọn/mở rộng sidebar trên desktop (`w-64` ↔ `w-20`) |

---

### Mức P3 – Low (Dọn dẹp Repository)

| Mã | Vấn đề | Tệp & Vị trí | Giải pháp |
|---|---|---|---|
| **P3-1** | File Word trùng ở thư mục gốc | `d:\AqualBill\AquaBill – Báo cáo Chương 1 & 2.docx` | Xóa file trùng hoặc di chuyển vào `docs/reports/` để giữ thư mục gốc sạch sẽ |
| **P3-2** | Cần cập nhật `README.md` và tài liệu API | `README.md`, `docs/api/api-spec.md` | Cập nhật đầy đủ hướng dẫn Auth JWT, vai trò RBAC, biến môi trường và quy trình migration |
