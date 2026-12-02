# Prompt & Ngữ cảnh Dự án AquaBill (Bản cập nhật mới nhất cho Claude viết Báo cáo)

> **Cách dùng:** Đính kèm trực tiếp file `.md` này vào Claude, hoặc copy phần trong khung code tương ứng (Prompt viết **Chương 1 & 2**, hoặc Prompt tổng hợp/rà soát **Chương 3–6**).

---

## PHẦN 1: PROMPT CHÍNH – VIẾT CHƯƠNG 1 & CHƯƠNG 2 (KIỀU GIA HUY)

```markdown
Bạn là chuyên gia phân tích thiết kế hệ thống thông tin và giảng viên hướng dẫn đồ án Công nghệ thông tin / Tin học Tài chính – Ngân hàng.

Hãy giúp tôi viết chi tiết, đầy đủ và chuẩn văn phong học thuật đại học Việt Nam cho **CHƯƠNG 1: TỔNG QUAN ĐỀ TÀI** và **CHƯƠNG 2: KHẢO SÁT VÀ PHÂN TÍCH YÊU CẦU** của dự án sau:

---

### 1. THÔNG TIN HÀNH CHÍNH & PHÂN CÔNG MỚI NHẤT
- **Trường:** Trường Đại học Tài chính – Ngân hàng Hà Nội
- **Học phần:** Ứng dụng Tin học trong Tài chính – Ngân hàng
- **Tên đề tài:** AquaBill – Water Billing & Management System (Hệ thống quản lý khách hàng, tiêu thụ và tính tiền nước sạch)
- **Sinh viên thực hiện Chương 1 & 2:** Kiều Gia Huy – Technical Lead / Full-Stack & Tổng hợp
- **Bảng phân công cập nhật của nhóm (5 thành viên):**
  1. **Kiều Gia Huy** (Technical Lead / Full-Stack & Tổng hợp): Phụ trách toàn bộ phần kỹ thuật (Frontend 12 trang, Backend REST API, Database SQL, tích hợp hệ thống), thiết kế sơ đồ Use Case & Activity, viết Chương 1, 2 và biên tập chuẩn hóa báo cáo Word cuối cùng.
  2. **Ngô Gia Huy** (Database & ERD): Kiểm tra & chạy SQL trên MySQL Workbench, xuất sơ đồ ERD chuẩn 12 bảng, viết Chương 3 (Thiết kế cơ sở dữ liệu).
  3. **Nguyễn Duy An** (Nghiệp vụ & Thuật toán): Vẽ lưu đồ thuật toán tính tiền bậc thang, tính ví dụ minh họa (VAT 5%, phí BVMT 10%) và các ca ngoại lệ, viết Chương 4 (Thuật toán tính tiền nước).
  4. **Nguyễn Trung Đức** (Giao diện & Hướng dẫn): Chụp ảnh minh họa 12 màn hình chức năng trên web, chú thích giao diện và viết hướng dẫn thao tác, viết Chương 5 (Xây dựng giao diện phần mềm).
  5. **Đinh Tiến Đạt** (Demo, Slide & Đánh giá): Chạy thử các luồng nghiệp vụ chính trên web, lập bảng Test Case ngắn gọn (6–8 ca), làm Slide thuyết trình và kịch bản demo, viết Chương 6 (Đánh giá & Kết luận).

---

### 2. HIỆN TRẠNG KỸ THUẬT THỰC TẾ ĐÃ HOÀN THIỆN 100%

#### A. Kiến trúc & Công nghệ hợp nhất
- **Mô hình:** Client – Server 3 lớp hợp nhất Frontend + Backend trên cùng một cổng dịch vụ (`http://localhost:5000` khi chạy `npm start`, hoặc dev mode tách cổng `5173` proxy `/api` sang `5000` khi chạy `npm run dev`).
- **Frontend:** ReactJS 18, Vite 6, Tailwind CSS, Recharts, Lucide React, React Router v6. Giao diện chuẩn Enterprise SaaS Light Mode với bảng màu **Water Utility Blue** (`#0284C7` chủ đạo, `#0C4A6E` nhấn sâu, nền `#F8FAFC`, bề mặt `#FFFFFF`, chữ `#172B3A`, chữ phụ `#64748B`), font `Be Vietnam Pro` / `Inter`, căn số `tabular-nums`.
- **Backend:** Node.js, Express.js (RESTful API chuẩn JSON có `Validator`, `Controller`, `Service`, `Model`, `errorHandler`, hỗ trợ MySQL Transaction).
- **Database:** MySQL 8.0 (`aqua_bill` gồm 12 bảng trong `database/schema.sql` và dữ liệu mẫu trong `database/seed.sql`), tích hợp cơ chế tự động fallback sang `memoryStore` đồng bộ khi chạy demo chưa bật MySQL Server.
- **Repository:** https://github.com/GaHwi0710/AquaBill

#### B. 12 Bảng Cơ sở dữ liệu (`database/schema.sql`)
1. `roles` – Vai trò phân quyền
2. `users` – Tài khoản nhân sự
3. `customer_types` – 4 nhóm khách hàng (Hộ sinh hoạt, Kinh doanh dịch vụ, Sản xuất công nghiệp, Cơ quan hành chính)
4. `customers` – Hồ sơ khách hàng
5. `water_meters` – Đồng hồ nước gắn theo khách hàng (`active`, `broken`, `replaced`, `inactive`)
6. `billing_periods` – Kỳ ghi chỉ số / kỳ thanh toán (`open`, `closed`)
7. `meter_readings` – Chỉ số đầu kỳ, cuối kỳ, sản lượng tiêu thụ (`Q = CS_cuối - CS_đầu`), ràng buộc `UNIQUE (water_meter_id, billing_period_id)` và `CHECK (current_reading >= previous_reading >= 0)`
8. `water_tariffs` – Biểu giá nước theo nhóm khách hàng, cấu hình `tax_rate` (5%) và `env_fee_rate` (10%)
9. `tariff_tiers` – Các bậc tiêu thụ lũy tiến (`tier_order`, `min_usage`, `max_usage`, `unit_price`)
10. `invoices` – Hóa đơn tiền nước (`unpaid`, `partial`, `paid`, `overdue`, `cancelled`)
11. `invoice_details` – Chi tiết phân rã tiền nước theo từng bậc trên hóa đơn
12. `payments` – Giao dịch thanh toán (`cash`, `bank_transfer`), cộng dồn `paid_amount` và tính công nợ `total_amount - paid_amount`

#### C. 12 Màn hình chức năng Frontend (`frontend/src/pages/`)
1. **Login (`/login`):** Đăng nhập Split-screen hiện đại.
2. **Dashboard (`/`):** 6 thẻ KPI (Tổng khách hàng, Đồng hồ hoạt động, Doanh thu tháng, Lượng nước tiêu thụ, Hóa đơn đã thanh toán, Hóa đơn chưa thanh toán), thanh thao tác nhanh, biểu đồ Doanh thu theo tháng (AreaChart), Tỷ lệ thanh toán (Donut PieChart), Sản lượng tiêu thụ (BarChart), Hóa đơn gần đây & Hoạt động gần đây.
3. **Quản lý khách hàng (`/customers`):** Thêm, sửa, ngừng hoạt động, tìm kiếm, lọc nhóm & trạng thái, phân trang.
4. **Quản lý đồng hồ nước (`/meters`):** Quản lý số serial, ngày lắp đặt, chỉ số ban đầu, trạng thái kỹ thuật.
5. **Ghi chỉ số nước (`/readings`):** Nhập chỉ số cuối kỳ, tự động tính `Q`, kiểm tra không âm, chặn `CS_cuối < CS_đầu` và chặn ghi trùng kỳ.
6. **Quản lý biểu giá nước (`/tariffs`):** Cấu hình biểu giá nhiều bậc, kiểm tra bậc liên tục không chồng chéo.
7. **Quản lý hóa đơn (`/invoices`):** Tính thử tiền nước (`POST /api/invoices/preview`), lập hóa đơn chính thức (`POST /api/invoices`), xem chi tiết phân rã từng bậc, hủy hóa đơn hợp lệ.
8. **Quản lý thanh toán (`/payments`):** Thu đủ hoặc một phần, tự động cập nhật trạng thái hóa đơn.
9. **Quản lý công nợ (`/debts`):** Theo dõi hóa đơn còn nợ/quá hạn và thu nợ nhanh.
10. **Báo cáo thống kê (`/reports`):** Thống kê doanh thu, sản lượng theo kỳ và theo 4 nhóm khách hàng.
11. **Quản lý tài khoản (`/users`):** Quản lý nhân sự theo 5 vai trò phân quyền.
12. **Cài đặt (`/settings`):** Thông tin đơn vị cấp nước, VAT, phí BVMT và hạn thanh toán mặc định.

#### D. Hệ thống RESTful API đồng bộ toàn luồng (`backend/src/routes/`)
- `POST /api/auth/login` – Đăng nhập
- `GET / POST / PUT /api/customers` – Quản lý khách hàng
- `GET / POST / PUT /api/meters` – Quản lý đồng hồ nước
- `GET / POST / PUT / DELETE /api/readings` – Ghi nhận và quản lý chỉ số
- `GET / POST / PUT / DELETE /api/tariffs` – Quản lý biểu giá bậc thang
- `GET / POST / PUT /api/invoices` & `POST /api/invoices/preview` – Tính thử & Lập hóa đơn (Transaction)
- `GET / POST /api/payments` – Ghi nhận thanh toán & cập nhật công nợ
- `GET / POST / PUT /api/users` – Quản lý tài khoản
- `GET /api/reports/dashboard` & `GET /api/health` – Thống kê tổng quan & Kiểm tra kết nối DB

#### E. Các sơ đồ hình ảnh đã có sẵn để chèn vào Chương 2
- `docs/diagrams/use-case/aquabill-use-case.png` → Chú thích là **[Hình 2.1: Sơ đồ Use Case Tổng quát hệ thống AquaBill]**
- `docs/diagrams/activity/aquabill-activity-billing.png` → Chú thích là **[Hình 2.2: Sơ đồ Hoạt động quy trình Ghi chỉ số – Tính tiền – Lập hóa đơn]**
- `docs/diagrams/architecture/aquabill-architecture.png` → Chú thích là **[Hình 2.3: Kiến trúc 3 lớp và luồng tích hợp Frontend – Backend – Database]**

---

### 3. YÊU CẦU TRÌNH BÀY CHƯƠNG 1 & CHƯƠNG 2

Hãy viết thật chỉn chu, mạch lạc, chi tiết (có bảng biểu, công thức minh họa 25 m³ = 166.750 đ, vị trí chèn đúng 3 hình `[Hình 2.1]`, `[Hình 2.2]`, `[Hình 2.3]`) theo bố cục:

- **CHƯƠNG 1: TỔNG QUAN ĐỀ TÀI**
  - 1.1. Lý do chọn đề tài
  - 1.2. Mục tiêu của đề tài (nghiệp vụ & kỹ thuật)
  - 1.3. Đối tượng và phạm vi nghiên cứu (phiên bản 1.0 và ngoài phạm vi)
  - 1.4. Công nghệ và công cụ phát triển (bảng tổng hợp)
  - 1.5. Phân công nhiệm vụ nhóm và kết cấu báo cáo (dùng đúng bảng phân công cập nhật ở trên)

- **CHƯƠNG 2: KHẢO SÁT VÀ PHÂN TÍCH YÊU CẦU**
  - 2.1. Khảo sát quy trình nghiệp vụ cấp nước sạch thực tế (chu trình 5 bước khép kín)
  - 2.2. Đối tượng sử dụng và mô hình phân quyền (5 vai trò)
  - 2.3. Phân tích yêu cầu chức năng (FR-01 đến FR-09, nhấn mạnh nghiệp vụ Biểu giá bậc thang, Công thức tính tiền nước và Chống lập trùng hóa đơn)
  - 2.4. Phân tích yêu cầu phi chức năng (chính xác `DECIMAL(15,2)`, Transaction, bảo mật, Light Mode SaaS UI)
  - 2.5. Mô hình hóa hệ thống (Use Case Tổng quát kèm `[Hình 2.1]`, đặc tả chi tiết UC Quản lý biểu giá & UC Lập hóa đơn, Activity Diagram kèm `[Hình 2.2]`)
  - 2.6. Kiến trúc và mô tả tích hợp hệ thống (luồng dữ liệu 3 lớp kèm `[Hình 2.3]`, chuẩn JSON Request/Response, HTTP Status Code, tích hợp hợp nhất Frontend + Backend trên cổng 5000 và cơ chế fallback bộ nhớ)

Lưu ý: Chỉ mô tả đúng những gì đã xây dựng trong phần hiện trạng ở trên, không bịa đặt tính năng ngoài thực tế.
```

---

## PHẦN 2: PROMPT BỔ SUNG (DÙNG KHI BIÊN TẬP HOẶC HỖ TRỢ CÁC BẠN VIẾT CHƯƠNG 3–6)

```markdown
Dựa trên toàn bộ thông số kỹ thuật thực tế của dự án **AquaBill** ở trên (12 bảng trong `database/schema.sql`, thuật toán tính tiền lũy tiến + VAT 5% + phí BVMT 10%, 12 màn hình Frontend React/Tailwind màu Water Blue `#0284C7`, và 5 test cases tích hợp đạt 100%), hãy giúp tôi soạn/rà soát nội dung chuẩn văn phong báo cáo cho:
- **Chương 3:** Phân tích, thiết kế cơ sở dữ liệu (mô tả 12 bảng, khóa chính, khóa ngoại, ràng buộc `UNIQUE`/`CHECK` và vị trí chèn sơ đồ ERD).
- **Chương 4:** Thiết kế thuật toán tính tiền nước (công thức tổng quát, lưu đồ, ví dụ từng bậc và xử lý 4 trường hợp ngoại lệ: `0 m³`, `CS_cuối < CS_đầu`, ghi trùng kỳ, chưa cấu hình biểu giá).
- **Chương 5:** Xây dựng giao diện phần mềm (mô tả Design System Water Blue và chức năng chính của 12 màn hình kèm vị trí chèn ảnh chụp).
- **Chương 6:** Kiểm thử và đánh giá hệ thống (bảng 8 Test Case chạy thử thực tế trên web, ưu điểm, hạn chế và hướng phát triển tương lai).
```
