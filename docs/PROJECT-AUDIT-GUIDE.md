# AquaBill – Hồ sơ Toàn bộ Dự án & Prompt Rà soát, Kiểm tra Lỗi, Nâng cấp Chuyên nghiệp

> **Mục đích tài liệu:** Cung cấp bản đồ toàn bộ mã nguồn, kiến trúc, cơ sở dữ liệu, API, các điểm chưa đồng bộ thực tế và bộ **Prompt chuẩn** để bất kỳ AI Reviewer / Senior Engineer nào đọc vào là có thể rà soát lỗi, phát hiện lỗ hổng, đề xuất cải tiến và nâng cấp **AquaBill** thành một sản phẩm hoàn chỉnh, chuẩn chỉnh ở mức chuyên nghiệp.

---

## 1. TỔNG QUAN DỰ ÁN & CÁCH CHẠY HIỆN TẠI

- **Tên dự án:** AquaBill – Water Billing & Management System
- **Repository:** https://github.com/GaHwi0710/AquaBill
- **Mô hình:** Full-Stack Monorepo (Client – Server 3 lớp hợp nhất trên cổng `5000`)
- **Stack công nghệ:**
  - **Frontend:** React 18, Vite 6, Tailwind CSS 3, React Router v6, Recharts 2, Lucide React (Light Mode Water Blue `#0284C7` / `#0C4A6E`).
  - **Backend:** Node.js 22, Express 4, `mysql2/promise`, `cors`, `dotenv`.
  - **Database:** MySQL 8.0 (`aqua_bill` – 12 bảng) + cơ chế fallback sang `memoryStore` khi MySQL offline.
  - **Testing:** `node --test` (`tests/integration/tariffs-invoices.test.js` – 5/5 pass).
- **Lệnh vận hành từ thư mục gốc (`d:\AqualBill\package.json`):**
  - `npm run install:all`: Cài dependencies cho cả `backend` và `frontend`.
  - `npm run build`: Build React ra `frontend/dist`.
  - `npm start`: Chạy server hợp nhất tại `http://localhost:5000` (phục vụ cả `/api/*` và `frontend/dist`).
  - `npm run dev`: Chạy song song Backend (`5000`) và Vite Dev Server (`5173`, proxy `/api` → `5000`).
  - `npm test`: Chạy integration tests Backend.

---

## 2. BẢN ĐỒ TOÀN BỘ TỆP TRONG DỰ ÁN

### 2.1. Thư mục gốc
- `package.json`: Script điều phối monorepo (`install:all`, `dev`, `build`, `start`, `test`).
- `README.md`: Tài liệu tổng quan dự án, cấu trúc, công thức tính tiền, hướng dẫn cài đặt và phân công nhóm.
- `.gitignore`: Loại trừ `node_modules/`, `.env`, `dist/`, `build/`, `.vscode/`, file log.
- `AquaBill – Báo cáo Chương 1 & 2.docx`: File Word ở thư mục gốc (cần rà soát tránh trùng lặp với `docs/reports/Bao-Cao-AquaBill-Chuong-1-2.docx`).

### 2.2. Backend (`backend/`)
- `backend/package.json`, `backend/.env.example`
- `backend/src/server.js`: Gọi `initDatabase()` rồi khởi chạy Express trên `PORT` (mặc định `5000`).
- `backend/src/app.js`: Cấu hình `cors`, `express.json()`, `/api/health`, mount `coreRoutes`, `tariffRoutes`, `invoiceRoutes`, phục vụ `frontend/dist` + SPA fallback `*`, gắn `errorHandler`.
- `backend/src/config/db.js`: Pool MySQL (`mysql2/promise`), `initDatabase()` kiểm tra kết nối lúc startup (`isDbReady()`), `withTransaction()`.
- `backend/src/config/memoryStore.js`: Dữ liệu mẫu trong bộ nhớ dùng khi `isDbReady() === false`.
- `backend/src/utils/apiResponse.js`: `AppError`, `sendSuccess()`, `sendError()` chuẩn JSON.
- `backend/src/middlewares/errorHandler.js`: Middleware bắt lỗi tập trung (`AppError`, JSON syntax error, 500).
- `backend/src/validators/tariffValidator.js`: Kiểm tra `code`, `name`, `customer_type_id`, `tax_rate`, `env_fee_rate`, ngày hiệu lực và tính liên tục/không chồng chéo của `tiers`.
- `backend/src/validators/invoiceValidator.js`: Kiểm tra tạo hóa đơn (`meter_reading_id`), tính thử (`preview`) và cập nhật trạng thái hợp lệ.
- `backend/src/services/billingIntegrationService.js`: Thuật toán `calculateWaterBill(consumption, tariff)` tính lũy tiến từng bậc + VAT + Phí BVMT.
- `backend/src/models/tariffModel.js`: CRUD `water_tariffs` & `tariff_tiers` (có cả nhánh MySQL Transaction và nhánh `memoryStore`).
- `backend/src/models/invoiceModel.js`: CRUD `invoices` & `invoice_details`, kiểm tra trùng hóa đơn theo `meter_reading_id` (có cả nhánh MySQL Transaction và `memoryStore`).
- `backend/src/services/tariffService.js`, `backend/src/services/invoiceService.js`: Tầng nghiệp vụ (hỗ trợ DI repo để unit/integration test).
- `backend/src/controllers/tariffController.js`, `backend/src/controllers/invoiceController.js`
- `backend/src/routes/tariffRoutes.js`, `backend/src/routes/invoiceRoutes.js`
- `backend/src/routes/coreRoutes.js`: Các route `/api/auth/login`, `/api/customers`, `/api/meters`, `/api/readings`, `/api/payments`, `/api/users`, `/api/reports/dashboard`.

### 2.3. Database (`database/`)
- `database/schema.sql`: 12 bảng (`roles`, `users`, `customer_types`, `customers`, `water_meters`, `billing_periods`, `meter_readings`, `water_tariffs`, `tariff_tiers`, `invoices`, `invoice_details`, `payments`), PK, FK, `UNIQUE`, `CHECK`, Index.
- `database/seed.sql`: Dữ liệu mẫu khởi tạo ban đầu.
- `database/queries.sql`: Các câu truy vấn báo cáo doanh thu, công nợ, chỉ số chưa xuất hóa đơn.
- `database/README.md`: Hướng dẫn import vào MySQL Workbench.

### 2.4. Frontend (`frontend/src/`)
- `index.html`, `tailwind.config.js`, `postcss.config.js`, `vite.config.js`, `src/index.css`, `src/main.jsx`, `src/App.jsx`
- `src/components/ui/`: `Badge.jsx`, `Button.jsx`, `Card.jsx`, `Input.jsx`, `Modal.jsx`, `Pagination.jsx`, `StateViews.jsx`.
- `src/components/shared/`: `DataTable.jsx`, `PageHeader.jsx`, `StatCard.jsx`, `StatusBadge.jsx`.
- `src/layouts/DashboardLayout.jsx`: Sidebar phân 4 nhóm cố định + Mobile drawer + Header breadcrumb/search/notifications/user.
- `src/context/`: `AuthContext.jsx`, `ToastContext.jsx`.
- `src/hooks/useDataTable.js`: Search + Filter + Pagination state.
- `src/services/api.js`: Fetch wrapper (`/api/*`) cho auth, customers, meters, readings, tariffs, invoices, payments, users, reports.
- `src/utils/format.js`: `formatCurrency`, `formatVolume`, `formatDate`, `calculateTieredWaterBill`.
- `src/data/mockData.js`: Dữ liệu fallback phía client.
- `src/pages/` (12 trang): `LoginPage.jsx`, `DashboardPage.jsx`, `CustomersPage.jsx`, `WaterMetersPage.jsx`, `MeterReadingsPage.jsx`, `TariffsPage.jsx`, `InvoicesPage.jsx`, `PaymentsPage.jsx`, `DebtsPage.jsx`, `ReportsPage.jsx`, `UsersPage.jsx`, `SettingsPage.jsx`.

### 2.5. Tài liệu, Sơ đồ & Kiểm thử (`docs/`, `tests/`)
- `docs/requirements/`: `business-analysis.md`, `Tai-Lieu-Phan-Tich-Nghiep-Vu-AquaBill.docx`
- `docs/diagrams/`: Use Case (`.md`, `.drawio`, `.png`), Activity (`.md`, `.drawio`, `.png`), Architecture (`.png`)
- `docs/api/`: `api-spec.md`, `frontend-backend-integration.md`, `AquaBill-Tariffs-Invoices.postman_collection.json`
- `docs/reports/`: `chuong-1-tong-quan-de-tai.md`, `chuong-2-khao-sat-va-phan-tich-yeu-cau.md`, `Bao-Cao-AquaBill-Chuong-1-2.docx`, `Bang-Phan-Cong-Nhiem-Vu-Moi.docx`, `CLAUDE-PROMPT-BAO-CAO-CHUONG-1-2.md`
- `tests/`: `integration/tariffs-invoices.test.js`, `test-results/api-test-results.md`

---

## 3. CÁC ĐIỂM CẦN LƯU Ý / CẢI THIỆN ĐÃ GHI NHẬN TRONG MÃ NGUỒN HIỆN TẠI

Khi rà soát mã nguồn thực tế, có **6 nhóm vấn đề kỹ thuật** cần AI kiểm tra sâu và nâng cấp nếu muốn đưa dự án lên chuẩn Production:

1. **Bảo mật & Xác thực (`coreRoutes.js`, `AuthContext.jsx`):**
   - `POST /api/auth/login` hiện trả về token giả lập `aquabill-demo-<username>`, chưa kiểm tra `password` bằng `bcrypt`, chưa ký JWT thật bằng `jsonwebtoken` và chưa có middleware `authenticate` + `authorize(roles)` bảo vệ các endpoint nhạy cảm (`/api/tariffs`, `/api/invoices`, `/api/users`).
2. **Đồng bộ nhánh MySQL trong `coreRoutes.js`:**
   - Các module `tariffs`, `invoices`, `customers`, `meters` (GET/POST/PUT) và `payments` (POST) đã có xử lý `if (isDbReady())` cho MySQL.
   - Tuy nhiên, `/api/readings` (`GET/POST/PUT/DELETE`), `/api/payments` (`GET`), `/api/users` (`GET/POST/PUT`) và `/api/reports/dashboard` (`GET`) trong `coreRoutes.js` hiện **chỉ đọc/ghi `memoryStore`** — chưa có nhánh query MySQL khi `isDbReady() === true`.
3. **Thiếu API thật cho Báo cáo & Cài đặt (`ReportsPage.jsx`, `SettingsPage.jsx`, `DashboardPage.jsx`):**
   - `ReportsPage.jsx` đang dùng `MONTHLY_STATS` và `GROUP_SUMMARY` tĩnh từ `mockData.js`; `SettingsPage.jsx` chỉ lưu state cục bộ trên trình duyệt; `DashboardPage.jsx` lấy KPI từ `/api/reports/dashboard` nhưng biểu đồ 6 tháng và hoạt động gần đây vẫn đọc dữ liệu mẫu.
4. **Hiệu năng & Tối ưu Bundle Frontend:**
   - Khi chạy `vite build`, bundle JS chính hiện ~`747.78 kB` (> 500 kB) vì import tĩnh toàn bộ 12 trang và thư viện `recharts` vào một chunk. Cần áp dụng `React.lazy` + `Suspense` (code-splitting theo route) và `manualChunks` trong `vite.config.js`.
5. **Nhất quán dữ liệu & Validation biên:**
   - `database/seed.sql` đang khởi tạo 5 khách hàng và 3 hóa đơn, trong khi `memoryStore.js` và `mockData.js` có 8 khách hàng và 5 hóa đơn.
   - Chưa có cơ chế thay thế đồng hồ giữa kỳ hoặc xử lý ngoại lệ đồng hồ quay vòng/hỏng trong API ghi chỉ số (`coreRoutes.js`).
   - Trên Frontend, một số trang dùng fallback `catch {}` âm thầm khi API lỗi; cần phân biệt rõ giữa *lỗi nghiệp vụ (400/409/422)* (phải hiện thông báo lỗi thật) với *mất kết nối server* (mới fallback).
6. **Vệ sinh Repository & Quy chuẩn chuyên nghiệp:**
   - Có file `AquaBill – Báo cáo Chương 1 & 2.docx` nằm ở thư mục gốc bên cạnh `docs/reports/Bao-Cao-AquaBill-Chuong-1-2.docx`.
   - Chưa có ESLint / Prettier config ở cấp dự án, chưa có GitHub Actions CI tự động chạy `npm run build` + `npm test`.

---

## 4. PROMPT CHUẨN ĐỂ AI RÀ SOÁT, TÌM LỖI & NÂNG CẤP TOÀN BỘ PROJECT

> **Copy toàn bộ khung Prompt dưới đây đưa cho AI (Claude / Gemini / Cursor / Codex) khi mở workspace `AquaBill`:**

```markdown
Bạn là **Principal Full-Stack Architect, Security Auditor và Senior UI/UX Engineer**.

Tôi đã đính kèm tài liệu tổng quan dự án **AquaBill – Water Billing & Management System** (`docs/PROJECT-AUDIT-GUIDE.md`). Hãy đọc trực tiếp mã nguồn thực tế trong workspace (không đoán mò, chỉ kết luận dựa trên code bạn đã đọc và kết quả lệnh bạn đã chạy) để thực hiện một cuộc **rà soát toàn diện (Full Codebase Audit)** và lập kế hoạch nâng cấp dự án lên mức hoàn chỉnh, chuyên nghiệp nhất.

### NHIỆM VỤ CỦA BẠN GỒM 4 BƯỚC:

#### BƯỚC 1: Rà soát lỗi & lỗ hổng thực tế theo 7 tiêu chí
Kiểm tra lần lượt từng mảng và chỉ rõ **tệp nào, dòng nào, lỗi gì, mức độ nghiêm trọng (Critical / High / Medium / Low)**:
1. **Kiến trúc & Đồng bộ Database (`backend/src/routes/coreRoutes.js`, `models/*.js`, `database/schema.sql`, `database/seed.sql`):**
   - Kiểm tra mọi endpoint xem khi bật MySQL (`isDbReady() === true`) có endpoint nào đang bỏ sót nhánh MySQL hoặc sai tên cột so với `schema.sql` không?
   - Kiểm tra đồng bộ dữ liệu mẫu giữa `seed.sql`, `memoryStore.js` và `mockData.js`.
   - Kiểm tra xử lý Transaction, race condition khi lập hóa đơn trùng hoặc thanh toán đồng thời.
2. **Bảo mật & Phân quyền (`Auth`, `JWT`, `RBAC`, `Validation`, `CORS`):**
   - Kiểm tra lỗ hổng xác thực (`POST /api/auth/login`), mật khẩu plaintext/bcrypt, thiếu middleware kiểm tra JWT và phân quyền theo 5 vai trò (`admin`, `staff`, `reader`, `accountant`, `manager`).
   - Kiểm tra SQL injection, validation đầu vào (`req.body`, `req.params`, `req.query`), xử lý lỗi không lộ stack trace.
3. **Logic nghiệp vụ tính tiền nước (`billingIntegrationService.js`, `tariffValidator.js`, `invoiceService.js`, `format.js`):**
   - Đối chiếu logic tính tiền giữa Backend và Frontend xem có sai lệch làm tròn, bậc biên (`10`, `20`, `30`), thuế VAT, phí BVMT, hoặc `0 m³` không.
   - Kiểm tra quy tắc hủy hóa đơn, cập nhật hóa đơn quá hạn (`overdue`), thay thế đồng hồ nước.
4. **Frontend UI/UX, State & Error Handling (`frontend/src/**`):**
   - Kiểm tra xem các trang (`CustomersPage`, `WaterMetersPage`, `MeterReadingsPage`, `TariffsPage`, `InvoicesPage`, `PaymentsPage`, `DebtsPage`, `ReportsPage`, `UsersPage`, `SettingsPage`, `DashboardPage`) có trang nào đang nuốt lỗi `4xx/5xx` từ Backend hoặc dùng dữ liệu tĩnh thay vì dữ liệu thật không.
   - Kiểm tra tính nhất quán Design System Water Blue (`#0284C7`, `#0C4A6E`, `#F8FAFC`), `tabular-nums`, trạng thái Loading/Empty/Error, accessibility và responsive trên mobile/tablet.
5. **Hiệu năng & Build (`vite.config.js`, `App.jsx`):**
   - Xử lý cảnh báo chunk > 500 kB bằng `React.lazy`, `Suspense` và cấu hình tách chunk.
6. **Kiểm thử (`tests/`):**
   - Đánh giá độ phủ test hiện tại và bổ sung test cho `coreRoutes`, `billingIntegrationService`, thanh toán một phần/đủ, RBAC và edge cases.
7. **Chất lượng code & DevOps (`.gitignore`, `README.md`, ESLint, Prettier, CI):**
   - Phát hiện file rác/trùng lặp trong repo, đề xuất ESLint/Prettier và workflow GitHub Actions tự động chạy test + build.

#### BƯỚC 2: Xuất Báo cáo Rà soát có cấu trúc
Trình bày rõ ràng bảng phân loại theo mức độ ưu tiên:
- **P0 (Phải sửa ngay – lỗi logic/DB/bảo mật)**
- **P1 (Quan trọng – đồng bộ API, error handling, báo cáo thật)**
- **P2 (Tối ưu chuyên nghiệp – code splitting, lint, CI, dọn repo)**

#### BƯỚC 3: Thực thi sửa lỗi & nâng cấp (khi tôi xác nhận)
Sau khi tôi duyệt danh sách P0/P1/P2, hãy sửa code sạch sẽ từng phần, không phá vỡ các chức năng đang chạy ổn, và chạy lại:
- `npm run build`
- `npm test`
- Kiểm thử luồng E2E đầy đủ để xác nhận toàn bộ đạt 100%.
```
