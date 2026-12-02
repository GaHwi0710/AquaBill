# Prompt & Ngữ cảnh Dự án AquaBill (Dành cho Claude viết Báo cáo Chương 1 & Chương 2)

> Bạn có thể **đính kèm trực tiếp file `.md` này vào Claude**, hoặc **copy toàn bộ phần Prompt bên dưới** dán vào khung chat của Claude.

---

```markdown
Bạn là chuyên gia phân tích nghiệp vụ hệ thống thông tin và giảng viên hướng dẫn đồ án Công nghệ thông tin / Tin học Tài chính – Ngân hàng.

Hãy giúp tôi viết nội dung **CHƯƠNG 1: TỔNG QUAN ĐỀ TÀI** và **CHƯƠNG 2: KHẢO SÁT VÀ PHÂN TÍCH YÊU CẦU** (văn phong báo cáo học thuật chuẩn đại học Việt Nam, mạch lạc, chi tiết, có bảng biểu, ví dụ minh họa và mục đánh giá tích hợp hệ thống) cho dự án nhóm của tôi.

---

## 1. THÔNG TIN HÀNH CHÍNH & PHÂN CÔNG
- **Trường:** Trường Đại học Tài chính – Ngân hàng Hà Nội
- **Học phần:** Ứng dụng Tin học trong Tài chính – Ngân hàng
- **Tên đề tài:** AquaBill – Water Billing & Management System (Hệ thống quản lý khách hàng, tiêu thụ và tính tiền nước sạch)
- **Người viết báo cáo (phần này):** Kiều Gia Huy – Technical Deputy (Phó phụ trách kỹ thuật – API nghiệp vụ, tích hợp và điều phối kỹ thuật)
- **Thành viên nhóm (5 người):**
  1. Ngô Gia Huy – Technical Lead (Database & Backend nền tảng – Phụ trách Chương 3)
  2. Kiều Gia Huy – Technical Deputy (API nghiệp vụ, tích hợp & điều phối – Phụ trách Chương 1, 2 & biên tập báo cáo cuối)
  3. Nguyễn Duy An – Thuật toán tính tiền nước và hóa đơn (Phụ trách Chương 4)
  4. Nguyễn Trung Đức – Frontend UI/UX (Phụ trách Chương 5)
  5. Đinh Tiến Đạt – Kiểm thử, thống kê và hỗ trợ hoàn thiện (Phụ trách Chương 6)

---

## 2. HIỆN TRẠNG KỸ THUẬT THỰC TẾ CỦA DỰ ÁN AQUABILL
Hệ thống đã được xây dựng hoàn chỉnh theo kiến trúc **Client – Server 3 lớp**, kết nối hợp nhất Frontend + Backend + MySQL:

### A. Công nghệ sử dụng
- **Frontend:** ReactJS 18, Vite 6, Tailwind CSS, Lucide React, Recharts, React Router v6 (giao diện Light Mode SaaS/ERP, bảng màu Water Blue `#0284C7` & `#0C4A6E`).
- **Backend:** Node.js, Express.js (RESTful API chuẩn JSON, có Validator, Controller, Service, Model và Transaction).
- **Database:** MySQL 8.0 (`aqua_bill` với 12 bảng chuẩn hóa), kèm cơ chế tự động fallback sang `memoryStore` khi chạy demo chưa bật MySQL.
- **Công cụ hỗ trợ:** Git, GitHub (`https://github.com/GaHwi0710/AquaBill`), Draw.io, Postman, VS Code.

### B. Cấu trúc Cơ sở dữ liệu (12 bảng trong `database/schema.sql`)
1. `roles` (vai trò phân quyền)
2. `users` (tài khoản hệ thống)
3. `customer_types` (4 nhóm khách hàng: Hộ sinh hoạt, Kinh doanh dịch vụ, Sản xuất công nghiệp, Cơ quan hành chính)
4. `customers` (hồ sơ khách hàng)
5. `water_meters` (đồng hồ nước gắn với khách hàng)
6. `billing_periods` (kỳ ghi chỉ số / kỳ thanh toán)
7. `meter_readings` (chỉ số đầu kỳ, cuối kỳ, lượng tiêu thụ `Q = CS_cuối - CS_đầu`, ràng buộc chống ghi trùng cùng đồng hồ & kỳ)
8. `water_tariffs` (biểu giá nước theo nhóm khách hàng, thuế VAT mặc định 5%, phí BVMT mặc định 10%)
9. `tariff_tiers` (các bậc tiêu thụ lũy tiến: `tier_order`, `min_usage`, `max_usage`, `unit_price`)
10. `invoices` (hóa đơn với các trạng thái: `unpaid`, `partial`, `paid`, `overdue`, `cancelled`)
11. `invoice_details` (chi tiết phân rã tiền nước theo từng bậc trên hóa đơn)
12. `payments` (giao dịch thanh toán tiền mặt / chuyển khoản, cập nhật công nợ `total_amount - paid_amount`)

### C. Các màn hình chức năng Frontend (12 trang)
1. **Login (`/login`):** Đăng nhập phân quyền, giao diện Split-screen.
2. **Dashboard (`/`):** 6 thẻ KPI (Tổng khách hàng, Đồng hồ hoạt động, Doanh thu tháng, Lượng nước tiêu thụ, Hóa đơn đã thanh toán, Hóa đơn chưa thanh toán), biểu đồ doanh thu theo tháng (AreaChart), biểu đồ tỷ lệ thanh toán (Donut PieChart), biểu đồ sản lượng tiêu thụ (BarChart), danh sách hóa đơn gần đây & hoạt động gần đây.
3. **Quản lý khách hàng (`/customers`):** Thêm, sửa, ngừng hoạt động, tìm kiếm, lọc theo nhóm/trạng thái, phân trang.
4. **Quản lý đồng hồ nước (`/meters`):** Quản lý số serial, ngày lắp đặt, chỉ số ban đầu, trạng thái kỹ thuật.
5. **Ghi chỉ số nước (`/readings`):** Nhập chỉ số cuối kỳ, tự động tính `Q`, chặn `CS_cuối < CS_đầu` và chặn ghi trùng kỳ.
6. **Quản lý biểu giá nước (`/tariffs`):** Cấu hình biểu giá nhiều bậc theo nhóm khách hàng, kiểm tra tính liên tục của các bậc.
7. **Quản lý hóa đơn (`/invoices`):** Tính thử tiền nước (`POST /api/invoices/preview`), lập hóa đơn chính thức (`POST /api/invoices`), xem chi tiết phân rã từng bậc, hủy hóa đơn hợp lệ.
8. **Quản lý thanh toán (`/payments`):** Ghi nhận thanh toán đủ hoặc một phần, tự động cập nhật trạng thái hóa đơn.
9. **Quản lý công nợ (`/debts`):** Tổng hợp hóa đơn còn nợ, hóa đơn quá hạn, thu nợ nhanh.
10. **Báo cáo thống kê (`/reports`):** Thống kê doanh thu, sản lượng tiêu thụ và tổng hợp theo nhóm khách hàng.
11. **Quản lý tài khoản (`/users`):** Quản lý nhân sự theo 5 vai trò (Quản trị viên, Nhân viên quản lý, Nhân viên ghi chỉ số, Nhân viên kế toán, Người quản lý).
12. **Cài đặt (`/settings`):** Thông tin đơn vị cấp nước, thuế suất VAT & phí BVMT mặc định, hạn thanh toán.

### D. Các API nghiệp vụ & Tích hợp hệ thống
- `POST /api/auth/login` – Đăng nhập
- `GET/POST/PUT /api/customers` – Quản lý khách hàng
- `GET/POST /api/meters` – Quản lý đồng hồ
- `GET/POST /api/readings` – Ghi nhận chỉ số
- `GET/POST/PUT/DELETE /api/tariffs` – Quản lý biểu giá bậc thang
- `GET/POST/PUT /api/invoices` & `POST /api/invoices/preview` – Tính thử & lập hóa đơn (Transaction)
- `GET/POST /api/payments` – Ghi nhận thanh toán & cập nhật công nợ
- `GET /api/reports/dashboard` – Số liệu tổng quan

---

## 3. YÊU CẦU VIẾT CHI TIẾT CHO CHƯƠNG 1 & CHƯƠNG 2

Hãy viết đầy đủ, chỉn chu (có đánh số đề mục `1.1`, `1.2`..., `2.1`, `2.2`..., bảng so sánh, công thức, và ghi chú vị trí chèn hình sơ đồ `[Hình 2.1: Sơ đồ Use Case Tổng quát]`, `[Hình 2.2: Sơ đồ Hoạt động quy trình tính tiền – lập hóa đơn]`) theo đúng khung sau:

### CHƯƠNG 1: TỔNG QUAN ĐỀ TÀI
- **1.1. Lý do chọn đề tài** (nêu rõ bài toán thực tế của đơn vị cấp nước sạch, bất cập khi làm thủ công/Excel về tính tiền bậc thang, sai lệch chỉ số, đối soát công nợ).
- **1.2. Mục tiêu của đề tài** (mục tiêu nghiệp vụ + mục tiêu kỹ thuật).
- **1.3. Đối tượng và phạm vi nghiên cứu** (nêu rõ phạm vi trong phiên bản 1.0 và các hạng mục ngoài phạm vi ban đầu như IoT, cổng thanh toán ngân hàng trực tuyến, SMS tự động).
- **1.4. Công nghệ và công cụ phát triển** (bảng tổng hợp Frontend, Backend, Database, Công cụ thiết kế & kiểm thử).
- **1.5. Phân công nhiệm vụ và kết cấu báo cáo** (bảng phân công 5 thành viên và tóm tắt nội dung 6 chương).

### CHƯƠNG 2: KHẢO SÁT VÀ PHÂN TÍCH YÊU CẦU
- **2.1. Khảo sát quy trình nghiệp vụ thực tế** (mô tả quy trình 5 bước khép kín từ tiếp nhận khách hàng → gắn đồng hồ → ghi chỉ số → áp biểu giá bậc thang & lập hóa đơn → thu tiền & báo cáo).
- **2.2. Xác định tác nhân và phân quyền hệ thống** (bảng 5 vai trò người dùng và ma trận quyền hạn).
- **2.3. Phân tích yêu cầu chức năng (FR-01 đến FR-09)** (mô tả chi tiết đầu vào, xử lý, ràng buộc nghiệp vụ của từng chức năng, đặc biệt nhấn mạnh nghiệp vụ Biểu giá bậc thang, Tính tiền nước có công thức minh họa 25 m³, và Lập hóa đơn chống trùng).
- **2.4. Phân tích yêu cầu phi chức năng** (độ chính xác tài chính `DECIMAL(15,2)`, toàn vẹn dữ liệu bằng Transaction, bảo mật, hiệu năng và giao diện chuẩn Enterprise Light Mode).
- **2.5. Mô hình hóa hệ thống (Use Case & Activity Diagram)** (mô tả chi tiết các Use Case chính, đặc tả Use Case *Quản lý biểu giá* & *Lập hóa đơn*, và mô tả luồng Activity Diagram kèm vị trí chèn hình).
- **2.6. Kiến trúc và mô tả tích hợp hệ thống** (mô tả luồng dữ liệu 3 tầng Frontend ↔ RESTful API ↔ MySQL, quy ước JSON Request/Response, HTTP Status Code `200/201/400/404/409/422` và cơ chế hợp nhất Frontend + Backend).

Lưu ý: Không bịa đặt tính năng không có trong phần hiện trạng kỹ thuật ở trên. Trình bày bằng tiếng Việt chuẩn mực, sẵn sàng copy vào Microsoft Word.
```
