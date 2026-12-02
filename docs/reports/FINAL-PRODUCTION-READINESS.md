# AquaBill – Final Production Readiness Review

**Ngày đánh giá:** 02/12/2026  
**Vai trò thực hiện:** QA Lead, Security Auditor & Principal Software Architect (Independent Review)  
**Repository / Commit tham chiếu:** `d:\AqualBill` (`main` @ `8b197d0`)  
**Kết luận tổng thể:** **READY FOR LOCAL STAGING / IN-MEMORY DEMO — NOT YET FULL PRODUCTION READY**

> [!IMPORTANT]
> **Giới hạn môi trường kiểm thử (Disclosure):**  
> Tại thời điểm đánh giá, máy chủ **MySQL 8.0 không chạy** trên `localhost:3306` (`Test-NetConnection -Port 3306` trả về `False`) và chưa có file cấu hình `backend/.env`. Do đó, toàn bộ kiểm thử API thực tế (`npm test` và script kiểm tra 25 kịch bản `qa_audit_runner.js`) chạy trên chế độ **`memoryStore` (in-memory)**. Phần **SQL/MySQL thực thi trực tiếp** và **E2E trên trình duyệt thực tế / responsive visual check** (`1440px`, `1280px`, `768px`, `390px`) mới dừng ở mức **đọc mã nguồn tĩnh + kiểm tra build Vite**, **chưa được thực thi end-to-end live** và được ghi rõ là điều kiện chặn trước khi go-live production.

---

## 1. Tóm tắt kết quả kiểm chứng thực tế (Verification Commands)

| Kiểm tra | Lệnh thực thi | Kết quả quan sát thực tế | Trạng thái |
| --- | --- | --- | --- |
| **Backend Integration Suite** | `npm test` (`node --test ../tests/integration/*.test.js`) | `tests 11`, `suites 2`, `pass 11`, `fail 0`, `skipped 0`, `3379.7ms` (chế độ `memoryStore`) | **PASS (In-Memory)** |
| **Live 25-Case Functional & Security Probe** | `node qa_audit_runner.js` (chạy HTTP server thực tế qua `createApp()`) | `25/25` kịch bản pass (`TC-00` → `TC-14`), exit code `0` (chế độ `memoryStore`) | **PASS (In-Memory)** |
| **Frontend Production Build** | `npm run build` (`vite v6.4.6`) | `2023 modules transformed`, build `22.76s`, entry `index-D462428w.js` `27.46 kB` (gzip `8.69 kB`), tách chunk theo route + vendor | **PASS** |
| **MySQL Server Connectivity** | `Test-NetConnection -ComputerName localhost -Port 3306` | `False` (không có MySQL daemon lắng nghe) | **NOT TESTED LIVE** |
| **Environment Config (`backend/.env`)** | `Test-Path backend/.env` | `False` (`env.js` fallback ephemeral `JWT_SECRET`) | **MISSING FOR PROD** |
| **Browser E2E / Responsive Layout** | Chưa cài Playwright/Cypress & chưa chạy headless browser | Chưa kiểm thử render DOM/CSS trực tiếp trên 4 viewport | **NOT TESTED LIVE** |

---

## 2. Ma trận kiểm thử chi tiết 14 phân hệ & phi chức năng

Tất cả các test case API/nghiệp vụ dưới đây được kiểm chứng trực tiếp bằng HTTP request thật tới `createApp()` trong `qa_audit_runner.js` và `npm test` (trên `memoryStore`), kết hợp đọc mã nguồn frontend/database để đối chiếu.

| ID | Phân hệ / Hạng mục | Kịch bản kiểm thử (Success & Failure) | Expected Result | Actual Result (Observed) | Pass / Fail |
| --- | --- | --- | --- | --- | --- |
| `TC-00` | **Frontend SPA Serving** | `GET /` khi serve production bundle / app shell | HTTP `200`, HTML chứa `<title>` AquaBill | HTTP `200 & title=true`; `vite build` thành công `2023 modules` | **PASS** |
| `TC-00B` | **Error Handling (Malformed JSON)** | Gửi JSON lỗi cú pháp vào endpoint API | HTTP `400` với error code chuẩn, không crash server | HTTP `400`, code `INVALID_JSON` | **PASS** |
| `TC-01A` | **1. Auth – Sai mật khẩu** | `POST /api/auth/login` với password sai | HTTP `401`, không cấp token | HTTP `401`, code `INVALID_CREDENTIALS` | **PASS** |
| `TC-01B` | **1. Auth – Token thiếu / không hợp lệ** | Truy cập API bảo vệ không có `Authorization: Bearer` | HTTP `401 Unauthorized` | Pass trong `tests/integration` (`ok 1 - rejects missing token (401)`) | **PASS** |
| `TC-01C` | **1. Auth – Đăng nhập 5 vai trò & Logout** | Login cả 5 role (`admin`, `staff`, `reader`, `accountant`, `manager`) & gọi `POST /api/auth/logout` | HTTP `200`, JWT hợp lệ 3 phần (`header.payload.sig`), logout `200` | Cả 5 role trả `200 + parts=3`; logout trả `200` | **PASS** |
| `TC-02` | **2. RBAC 5 vai trò (Phân quyền)** | Thử 4 action vượt quyền: Manager `POST /customers`, Reader `POST /tariffs`, Staff `POST /payments`, Accountant `POST /users` | HTTP `403 Forbidden` cho cả 4 trường hợp | Cả 4 request bị chặn với HTTP `403` | **PASS** |
| `TC-03A` | **3. Khách hàng – Validation SĐT** | `POST /api/customers` với số điện thoại không hợp lệ | HTTP `400 Validation Error` | HTTP `400` | **PASS** |
| `TC-03B` | **3. Khách hàng – Tạo mới hợp lệ** | `POST /api/customers` với dữ liệu hợp lệ | HTTP `201 Created`, trả record có ID | HTTP `201` | **PASS** |
| `TC-04` | **4. Đồng hồ nước – Tạo & Thay thế** | Tạo đồng hồ mới (`POST /api/meters`) & thay đồng hồ (`POST /api/meters/:id/replace`) | Tạo mới `201`; thay mới giữ lịch sử đồng hồ cũ (`replaced`) và tạo đồng hồ mới (`active`) | Tạo mới `201`; integration suite `ok 3` xác nhận thay thế giữ lịch sử | **PASS** |
| `TC-05A` | **5. Ghi chỉ số – Chỉ số âm (Normal)** | Ghi chỉ số `current_reading < previous_reading` với `reading_type='normal'` | HTTP `400 NEGATIVE_CONSUMPTION` | HTTP `400 NEGATIVE_CONSUMPTION` | **PASS** |
| `TC-05B` | **5. Ghi chỉ số – Hợp lệ & Chống trùng kỳ** | Ghi chỉ số tăng `25 m³`, sau đó ghi lặp cùng đồng hồ & cùng kỳ | Lần 1 `201` (`consumption=25`); lần 2 bị chặn trùng kỳ | `TC-05B` trả `201 + 25`; integration suite `ok 4` pass chống trùng kỳ | **PASS** |
| `TC-06` | **6. Tính tiền nước (Single Source of Truth)** | `POST /api/invoices/preview` với `25 m³` theo biểu giá bậc thang + VAT + phí BVMT | HTTP `200`, tổng tiền khớp công thức backend (`166,750 đ`) | HTTP `200 + 166750`; `frontend/src/utils/format.js` đã bỏ hàm tính trùng | **PASS** |
| `TC-07` | **7. Biểu giá – Validation & Tạo mới** | `POST /api/tariffs` bậc thang không liên tục (`non-contiguous`) vs bậc thang hợp lệ | Bậc không liên tục trả `400`; hợp lệ trả `201` & đọc lại từ `GET /api/tariffs` | `TC-07A` trả `400`; integration suite `ok 1`, `ok 2` pass | **PASS** |
| `TC-08` | **8. Hóa đơn – Draft, Duplicate Guard, Issue, 0 m³** | Tạo HĐ nháp (`draft`), thử tạo trùng cùng `reading_id`, phát hành (`issued`), và tạo HĐ `0 m³` | Tạo draft `201`, trùng reading `409`, phát hành thành `issued`, `0 m³` xử lý sạch | `TC-08A`: `201`, `409`, `200(issued)`; integration suite `ok 5` (`0 m³`) pass | **PASS** |
| `TC-09` | **9 & 10. Thanh toán một phần & toàn bộ** | Thanh toán đợt 1 `66,750` (`166,750` total), thử trả vượt `150,000`, trả nốt `100,000` | Đợt 1 -> `partial`; trả vượt -> `400`; trả đủ -> `paid`; trả lặp HĐ đã paid bị chặn | `TC-09-10` pass `partial`, `400`, `paid`; integration suite `ok 5` pass duplicate guard | **PASS** |
| `TC-11` | **11 & 12. Công nợ & Báo cáo doanh thu** | `GET /api/reports/analytics` | HTTP `200`, trả `debtRows`, `debtAging`, dữ liệu báo cáo thực từ store | HTTP `200 + rows=3` | **PASS** |
| `TC-13` | **13. Quản lý người dùng – Tạo & Khóa tài khoản** | Admin tạo user `201`, khóa (`inactive`), user bị khóa đăng nhập lại | Tạo `201`; login sau khi khóa bị chặn với `403 ACCOUNT_INACTIVE` | Tạo `201`, login trả `403 ACCOUNT_INACTIVE` | **PASS** |
| `TC-14` | **14. Cài đặt hệ thống – Phân quyền ghi/đọc** | Admin `PUT` `dueDays=21`, Staff `GET` lại cấu hình | Admin `PUT` `200`; Staff `GET` nhận `dueDays=21` | `200` & đọc lại đúng `21` | **PASS** |
| `TC-DB` | **Database Schema & Migrations** | Kiểm tra tĩnh `schema.sql`, `seed.sql`, `002_upgrade...sql`, và model SQL queries | Tương thích hoàn toàn MySQL 8.0, khớp cột với `memoryStore` | Phát hiện lỗi cú pháp MariaDB trong migration `002` và thiếu join `billing_periods` trong `invoiceModel.js` | **FAIL (Static SQL Audit)** |
| `TC-UI` | **Frontend UI, Responsive & E2E** | Kiểm tra bundle & source JSX các trang; chưa chạy browser thực | Build sạch không lỗi; bộ lọc động; đã kiểm thử render trên 4 viewport | Build pass; phát hiện select kỳ lọc hardcode ở 2 trang; **chưa chạy E2E trình duyệt thực** | **PARTIAL (Build Pass / E2E Untested)** |

---

## 3. Danh sách lỗi, lỗ hổng & khoảng trống phát hiện

| Mã | Mức độ | Vị trí cụ thể | Mô tả vấn đề & Nguyên nhân | Ảnh hưởng thực tế | Hướng khắc phục |
| --- | --- | --- | --- | --- | --- |
| `BUG-01` | **P0 – Critical** | [002_upgrade_meter_rollover_settings_invoices.sql](file:///d:/AqualBill/database/migrations/002_upgrade_meter_rollover_settings_invoices.sql#L7-L8), [L27-L29](file:///d:/AqualBill/database/migrations/002_upgrade_meter_rollover_settings_invoices.sql#L27-L29) | Dùng cú pháp `ALTER TABLE ... ADD COLUMN IF NOT EXISTS`. Đây là cú pháp riêng của MariaDB, **không hợp lệ trên MySQL 8.0 chuẩn** (gây lỗi `ER_PARSE_ERROR 1064`). | Chạy migration `002` trên MySQL 8.0 sẽ thất bại ngay lập tức, làm gãy quy trình nâng cấp DB hiện có. | Thay bằng kiểm tra `INFORMATION_SCHEMA.COLUMNS` qua `PREPARE / EXECUTE` hoặc stored procedure idempotent chuẩn MySQL 8.0. |
| `BUG-02` | **P1 – High** | [invoiceModel.js](file:///d:/AqualBill/backend/src/models/invoiceModel.js#L56-L85) | Nhánh MySQL của `findAll` và `findById` chỉ `LEFT JOIN customers c` mà **thiếu `LEFT JOIN billing_periods bp ON bp.id = i.billing_period_id`** (`bp.period_code AS period`). | Khi bật MySQL thật, danh sách và chi tiết hóa đơn trả `period: undefined` (lệch hành vi so với `memoryStore`), làm mất cột kỳ trên UI/CSV. | Bổ sung `LEFT JOIN billing_periods bp ON bp.id = i.billing_period_id` và `bp.period_code AS period` vào cả `findAll` và `findById`. |
| `BUG-03` | **P1 – High** | `backend/.env` (chưa tồn tại) | `Test-Path backend/.env` trả `False`. Hệ thống chạy với ephemeral `JWT_SECRET` và không có cấu hình kết nối MySQL. | Restart server làm vô hiệu hóa toàn bộ JWT đang đăng nhập; dữ liệu nằm trong RAM (`memoryStore`) sẽ mất sạch khi tắt process. | Tạo `backend/.env` từ `.env.example` với `JWT_SECRET` ngẫu nhiên >= 32 ký tự và thông số MySQL 8.0 trước khi deploy. |
| `BUG-04` | **P1 – High** | Môi trường kiểm thử E2E & MySQL | Chưa có phiên chạy thật trên MySQL 8.0 (`localhost:3306` tắt) và chưa có bộ kiểm thử trình duyệt (Playwright/Cypress) qua các viewport `1440px`, `1280px`, `768px`, `390px`. | Chưa có bằng chứng thực thi cho transactions/locks SQL dưới tải thực và độ ổn định giao diện trực quan trên mobile/tablet. | Bật MySQL 8.0, import `schema.sql` + `seed.sql`, chạy lại integration tests với `DB` thật và bổ sung smoke E2E bằng Playwright. |
| `BUG-05` | **P2 – Medium** | [MeterReadingsPage.jsx](file:///d:/AqualBill/frontend/src/pages/MeterReadingsPage.jsx#L261-L265), [L288-L291](file:///d:/AqualBill/frontend/src/pages/MeterReadingsPage.jsx#L288-L291), [DebtsPage.jsx](file:///d:/AqualBill/frontend/src/pages/DebtsPage.jsx#L183-L186) | Danh sách kỳ trong bộ lọc và modal tạo chỉ số đang hardcode 2 giá trị `12/2026` và `11/2026`. | Người dùng không thể tạo hoặc lọc các kỳ phát sinh mới (VD: `01/2027`) trực tiếp từ dropdown giao diện. | Lấy danh sách kỳ động từ API `/api/billing-periods` hoặc sinh động theo tháng hiện tại + dữ liệu đang có. |
| `BUG-06` | **P2 – Medium** | [customerMeterRoutes.js](file:///d:/AqualBill/backend/src/routes/customerMeterRoutes.js#L396-L407) | Endpoint `POST /api/meters/:id/replace` mới kiểm tra `!new_code || !new_serial_number`, chưa chặn giá trị âm cho `new_meter_initial_reading` hoặc `old_meter_final_reading < 0` / `< last_reading` (khi có truyền). | Có thể lưu chỉ số âm hoặc sai lệch lịch sử nếu client gửi payload bất thường. | Bổ sung validation `Number.isFinite(...)` và `>= 0` (cũng như kiểm tra hợp lệ so với chỉ số cuối đồng hồ cũ). |
| `BUG-07` | **P2 – Medium** | [package.json](file:///d:/AqualBill/package.json#L6-L14), [backend/package.json](file:///d:/AqualBill/backend/package.json#L6-L10), [frontend/package.json](file:///d:/AqualBill/frontend/package.json#L6-L10) | Thiếu script `lint` (ESLint) trong pipeline của cả root, backend và frontend. | Không có cổng kiểm tra chất lượng cú pháp / React hooks dependency tự động khi CI chạy. | Cấu hình `eslint` cho `frontend` & `backend` và thêm `"lint"` vào root `package.json`. |
| `BUG-08` | **P3 – Low** | `AquaBill – Báo cáo Chương 1 & 2.docx` (ở thư mục gốc) | File tài liệu Word nằm trực tiếp ở root dự án thay vì nằm trong `docs/`. | Gây lộn xộn cấu trúc thư mục gốc repository. | Di chuyển vào `docs/` (hoặc loại bỏ khỏi git tracking nếu không cần thiết). |

---

## 4. Đánh giá tổng hợp các trụ cột kỹ thuật

1. **Bảo mật & Phân quyền:** Mật khẩu hash bằng `bcryptjs`, xác thực bằng JWT thực có kiểm tra trạng thái tài khoản (`active/inactive`), RBAC 5 vai trò được thực thi ở middleware `authorize(...)`, bắt lỗi JSON lỗi (`INVALID_JSON`) sạch. Chỉ thiếu cấu hình `JWT_SECRET` cố định trong `backend/.env` cho môi trường production.
2. **Toàn vẹn dữ liệu & Nghiệp vụ:** Cách tính bậc thang, VAT, phí BVMT được hợp nhất tại Backend (`POST /api/invoices/preview`); chặn ghi chỉ số âm (`normal`), chặn lập trùng hóa đơn cùng kỳ/chỉ số, chặn thanh toán vượt số dư còn lại. Nhánh `memoryStore` chạy thông suốt 100% ở các kiểm thử hiện tại; nhánh MySQL cần sửa `BUG-01` và `BUG-02` rồi test trực tiếp với MySQL 8.0.
3. **Hiệu năng & Frontend Build:** `vite build` đóng gói chuẩn code-splitting (`index` entry chỉ `27.46 kB`, biểu đồ Recharts tách riêng chunk `charts-vendor` `446.08 kB` tải theo trang Dashboard/Reports).
4. **Tính trung thực kết luận (Production Readiness Gate):**
   - **Đạt chuẩn (Ready):** Demo đồ án, chạy local staging / nghiệm thu chức năng trên `memoryStore`, build frontend production bundle.
   - **Chưa đạt chuẩn Go-Live Production:** Phải xử lý xong `BUG-01`, `BUG-02`, `BUG-03` và chạy kiểm thử xác nhận trên **MySQL 8.0 thật** + **E2E trình duyệt thực** (`BUG-04`) trước khi gắn nhãn *Full Production Ready*.

---

## 5. Checklist Go-Live đề xuất (theo thứ tự ưu tiên)

1. **[P0]** Sửa [002_upgrade_meter_rollover_settings_invoices.sql](file:///d:/AqualBill/database/migrations/002_upgrade_meter_rollover_settings_invoices.sql) bỏ `ADD COLUMN IF NOT EXISTS`, dùng `INFORMATION_SCHEMA` tương thích MySQL 8.0.
2. **[P1]** Bổ sung join `billing_periods` trong [invoiceModel.js](file:///d:/AqualBill/backend/src/models/invoiceModel.js#L56-L85).
3. **[P1]** Tạo `backend/.env` với `JWT_SECRET` mạnh và thông số MySQL 8.0; khởi động MySQL, nạp `schema.sql` + `seed.sql` và chạy lại toàn bộ `npm test` + kiểm thử giao dịch đồng thời trên DB thật.
4. **[P1]** Chạy smoke test E2E trên trình duyệt thật ở 4 kích thước `1440px`, `1280px`, `768px`, `390px`.
5. **[P2]** Chuyển dropdown chọn kỳ ở [MeterReadingsPage.jsx](file:///d:/AqualBill/frontend/src/pages/MeterReadingsPage.jsx) và [DebtsPage.jsx](file:///d:/AqualBill/frontend/src/pages/DebtsPage.jsx) sang dữ liệu động, bổ sung validate số ở `POST /meters/:id/replace`, và thêm `npm run lint`.
