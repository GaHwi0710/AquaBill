# AquaBill – Water Billing & Management System

### Hệ thống quản lý khách hàng, tiêu thụ và tính tiền nước sạch

<p align="center">
  <strong>AquaBill</strong>
  <br/>
  Water Billing & Management System
  <br/>
  A Unified Full-Stack Water Supply Management Application
</p>

---

## 1. Giới thiệu dự án

### 1.1. Tổng quan

**AquaBill** là ứng dụng Web quản lý hoạt động cung cấp dịch vụ nước sạch, hỗ trợ các đơn vị cấp nước trong toàn bộ quy trình nghiệp vụ: quản lý khách hàng, quản lý đồng hồ nước, ghi nhận chỉ số tiêu thụ theo kỳ, cấu hình biểu giá bậc thang, tính tiền nước tự động (kèm thuế VAT và phí bảo vệ môi trường), lập hóa đơn, ghi nhận thanh toán, theo dõi công nợ và thống kê doanh thu.

Hệ thống được xây dựng theo kiến trúc **Client – Server 3 lớp** hợp nhất **Frontend + Backend + MySQL**, cho phép chạy đồng bộ trên một cổng duy nhất (`http://localhost:5000`) hoặc chạy chế độ phát triển tách cổng (`5173` & `5000`), đồng thời hỗ trợ tự động fallback sang bộ nhớ hợp nhất khi chưa khởi chạy MySQL Server.

### 1.2. Thông tin dự án

| Thông tin | Nội dung |
|---|---|
| Tên dự án | AquaBill |
| Tên đầy đủ | Water Billing & Management System |
| Tên tiếng Việt | Hệ thống quản lý và tính tiền nước sạch |
| Loại ứng dụng | Web Application (Full-Stack Monorepo) |
| Lĩnh vực | Quản lý dịch vụ nước sạch |
| Học phần | Ứng dụng Tin học trong Tài chính – Ngân hàng |
| Đơn vị | Trường Đại học Tài chính – Ngân hàng Hà Nội |
| Quy mô nhóm | 5 thành viên |
| Thời gian thực hiện | 14 ngày |
| Frontend | ReactJS 18, Vite 6, Tailwind CSS, Recharts, Lucide React |
| Backend | Node.js, Express.js (RESTful API) |
| Database | MySQL 8.0+ (kèm in-memory fallback khi demo) |
| Repository | https://github.com/GaHwi0710/AquaBill |

### 1.3. Mục tiêu và phạm vi chức năng

**Chức năng đã triển khai:**

1. Đăng nhập và phân quyền 5 vai trò người dùng.
2. Dashboard tổng quan với 6 thẻ KPI, biểu đồ doanh thu, tỷ lệ thanh toán, sản lượng tiêu thụ và nhật ký hoạt động.
3. Quản lý khách hàng (phân loại 4 nhóm: Hộ sinh hoạt, Kinh doanh dịch vụ, Sản xuất công nghiệp, Cơ quan hành chính).
4. Quản lý đồng hồ nước và lịch sử liên kết khách hàng.
5. Ghi nhận chỉ số nước theo kỳ, tự động tính lượng tiêu thụ $Q = CS_{\text{cuối}} - CS_{\text{đầu}}$, kiểm tra hợp lệ và chống ghi trùng.
6. Quản lý biểu giá nước lũy tiến theo nhiều bậc tiêu thụ, thuế VAT (5%) và phí BVMT (10%).
7. Tính thử tiền nước và lập hóa đơn chi tiết từng bậc trong Transaction, chống lập trùng hóa đơn.
8. Quản lý thanh toán (thu đủ hoặc một phần) và tự động cập nhật trạng thái hóa đơn.
9. Quản lý công nợ và thu nợ nhanh.
10. Báo cáo thống kê doanh thu, sản lượng theo kỳ và nhóm khách hàng.
11. Quản lý tài khoản và cài đặt tham số hệ thống.

**Ngoài phạm vi phiên bản 1.0:**

- Kết nối đồng hồ nước thông minh IoT thời gian thực.
- Cổng thanh toán trực tuyến ngân hàng / ví điện tử.
- Gửi thông báo SMS tự động.

---

## 2. Nghiệp vụ cốt lõi & Công thức tính toán

### 2.1. Quy trình nghiệp vụ khép kín

```text
Khách hàng -> Gắn đồng hồ -> Tạo kỳ ghi chỉ số -> Ghi nhận chỉ số (Q = CS_cuối - CS_đầu)
    -> Xác định nhóm KH & Biểu giá hiệu lực -> Tính tiền bậc thang + VAT + Phí BVMT
    -> Lập hóa đơn (Transaction) -> Ghi nhận thanh toán -> Cập nhật công nợ -> Báo cáo
```

### 2.2. Công thức tính tiền nước bậc thang

- **Lượng nước tiêu thụ:** $Q = CS_{\text{cuối}} - CS_{\text{đầu}}$ (m³)
- **Tiền nước theo bậc:** $T = \sum_{i=1}^{n} Q_i \times P_i$
- **Tổng thanh toán:** $\text{Tổng tiền} = T + \text{VAT} + \text{Phí BVMT}$
- **Công nợ còn lại:** $\text{Công nợ} = \text{Tổng tiền hóa đơn} - \text{Tổng tiền đã thanh toán}$

Ví dụ khách hàng sinh hoạt dùng **25 m³** (10 m³ × 5.000 đ + 10 m³ × 6.000 đ + 5 m³ × 7.000 đ):
- Tiền nước trước thuế: **145.000 đ**
- Thuế VAT (5%): **7.250 đ**
- Phí BVMT (10%): **14.500 đ**
- Tổng hóa đơn: **166.750 đ**

---

## 3. Kiến trúc & Cấu trúc thư mục thực tế

```text
AquaBill/
├── package.json                       # Script chạy hợp nhất Frontend + Backend
├── .gitignore
├── README.md
│
├── frontend/                          # React + Vite + Tailwind (Water Blue SaaS UI)
│   ├── index.html
│   ├── package.json
│   ├── tailwind.config.js
│   ├── vite.config.js                 # Proxy /api -> http://localhost:5000
│   └── src/
│       ├── components/
│       │   ├── ui/                    # Button, Card, Badge, Input, Modal, Pagination, StateViews
│       │   └── shared/                # DataTable, PageHeader, StatCard, StatusBadge
│       ├── layouts/
│       │   └── DashboardLayout.jsx    # Sidebar phân nhóm, Header, Mobile Drawer
│       ├── pages/                     # 12 trang chức năng hoàn chỉnh
│       ├── context/                   # AuthContext, ToastContext
│       ├── hooks/                     # useDataTable
│       ├── services/                  # api.js (kết nối toàn bộ REST API)
│       ├── utils/                     # format.js & calculateTieredWaterBill
│       └── data/                      # mockData.js
│
├── backend/                           # Node.js + Express RESTful API
│   ├── package.json
│   ├── .env.example
│   └── src/
│       ├── config/                    # db.js (MySQL + fallback), memoryStore.js
│       ├── routes/                    # coreRoutes.js, tariffRoutes.js, invoiceRoutes.js
│       ├── controllers/               # tariffController.js, invoiceController.js
│       ├── services/                  # tariffService.js, invoiceService.js, billingIntegrationService.js
│       ├── models/                    # tariffModel.js, invoiceModel.js
│       ├── validators/                # tariffValidator.js, invoiceValidator.js
│       ├── middlewares/               # errorHandler.js
│       ├── utils/                     # apiResponse.js
│       ├── app.js                     # Express phục vụ cả /api/* và frontend/dist
│       └── server.js
│
├── database/                          # Cơ sở dữ liệu MySQL (12 bảng)
│   ├── schema.sql
│   ├── seed.sql
│   ├── queries.sql
│   └── README.md
│
├── docs/                              # Tài liệu phân tích, sơ đồ, API và báo cáo
│   ├── requirements/                  # business-analysis.md, Tai-Lieu-Phan-Tich-Nghiep-Vu-AquaBill.docx
│   ├── diagrams/                      # Use Case, Activity, Architecture (.md, .drawio, .png)
│   ├── api/                           # api-spec.md, frontend-backend-integration.md, Postman Collection
│   └── reports/                       # Chương 1, 2 (.md & .docx), Bảng phân công mới, Prompt Claude
│
└── tests/                             # Kiểm thử tích hợp API
    ├── integration/tariffs-invoices.test.js
    └── test-results/api-test-results.md
```

---

## 4. Thiết kế cơ sở dữ liệu (`database/schema.sql`)

Hệ thống gồm **12 bảng** chuẩn hóa trên MySQL (`aqua_bill`):

| STT | Tên bảng | Chức năng |
|---|---|---|
| 1 | `roles` | Vai trò phân quyền |
| 2 | `users` | Tài khoản nhân sự |
| 3 | `customer_types` | Nhóm khách hàng áp biểu giá |
| 4 | `customers` | Thông tin khách hàng |
| 5 | `water_meters` | Đồng hồ nước & chỉ số ban đầu |
| 6 | `billing_periods` | Kỳ ghi chỉ số / kỳ thanh toán |
| 7 | `meter_readings` | Chỉ số đầu kỳ, cuối kỳ, sản lượng (unique theo đồng hồ & kỳ) |
| 8 | `water_tariffs` | Biểu giá nước theo nhóm khách hàng & hiệu lực |
| 9 | `tariff_tiers` | Các bậc tiêu thụ và đơn giá lũy tiến |
| 10 | `invoices` | Hóa đơn tiền nước & trạng thái thanh toán |
| 11 | `invoice_details` | Chi tiết phân rã tiền nước từng bậc |
| 12 | `payments` | Giao dịch thu tiền và cập nhật công nợ |

---

## 5. Phân công nhiệm vụ nhóm (Cập nhật giai đoạn hoàn thiện)

| STT | Thành viên | Vai trò | Nhiệm vụ chính | Báo cáo phụ trách |
|---|---|---|---|---|
| 1 | **Kiều Gia Huy** | Technical Lead / Full-Stack & Tổng hợp | Phụ trách toàn bộ phần kỹ thuật (Frontend 12 trang, Backend REST API, Database SQL, tích hợp hệ thống), thiết kế sơ đồ Use Case & Activity, biên tập & chuẩn hóa báo cáo Word cuối cùng. | Chương 1, 2 & Biên tập tổng |
| 2 | **Ngô Gia Huy** | Database & ERD | Kiểm tra & chạy database trên MySQL Workbench, xuất/vẽ sơ đồ ERD chuẩn 12 bảng, mô tả thiết kế cơ sở dữ liệu. | Chương 3 (Thiết kế CSDL) |
| 3 | **Nguyễn Duy An** | Nghiệp vụ & Thuật toán | Vẽ lưu đồ thuật toán tính tiền bậc thang, trình bày công thức, ví dụ minh họa và các trường hợp ngoại lệ. | Chương 4 (Thuật toán tính tiền nước) |
| 4 | **Nguyễn Trung Đức** | Giao diện & Hướng dẫn | Chụp ảnh minh họa 12 màn hình chức năng trên web, chú thích giao diện và viết hướng dẫn sử dụng. | Chương 5 (Giao diện phần mềm) |
| 5 | **Đinh Tiến Đạt** | Demo, Slide & Đánh giá | Chạy thử luồng nghiệp vụ trên web, lập bảng Test Case ngắn gọn (6–8 ca), thiết kế Slide thuyết trình và kịch bản demo bảo vệ. | Chương 6 (Đánh giá & Kết luận) |

---

## 6. Hướng dẫn cài đặt và chạy dự án

### 6.1. Cài đặt dependencies (lần đầu)

Từ thư mục gốc `AquaBill/`:

```bash
npm run install:all
```

### 6.2. Cấu hình MySQL (tùy chọn – nếu muốn lưu vào MySQL thật)

1. Chạy [database/schema.sql](database/schema.sql) và [database/seed.sql](database/seed.sql) trong MySQL Workbench.
2. Tạo tệp `backend/.env` từ `backend/.env.example` và điền `DB_PASSWORD` của bạn.
*(Nếu chưa bật MySQL, Backend vẫn tự động chạy ổn định bằng bộ nhớ đồng bộ để demo ngay).*

### 6.3. Chạy toàn bộ hệ thống

- **Chế độ hợp nhất (1 cổng duy nhất `http://localhost:5000`):**
  ```bash
  npm run build
  npm start
  ```
- **Chế độ phát triển (Frontend `5173` + Backend `5000`):**
  ```bash
  npm run dev
  ```
- **Chạy kiểm thử tích hợp API:**
  ```bash
  npm test
  ```

**Tài khoản đăng nhập mẫu:** `kieugiahuy` / `123456`

---

<p align="center">
  Developed by AquaBill Team – Kiều Gia Huy & Cộng sự
  <br/>
  Ứng dụng Tin học trong Tài chính – Ngân hàng
  <br/>
  Trường Đại học Tài chính – Ngân hàng Hà Nội
</p>
