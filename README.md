# AquaBill – Water Billing & Management System

### Hệ thống quản lý khách hàng, tiêu thụ và tính tiền nước sạch

<p align="center">
  **AquaBill**
  <br/>
  Water Billing & Management System
  <br/>
  A Web-Based Water Supply Management Application
</p>

---

## 1. Giới thiệu dự án

### 1.1. Tổng quan

AquaBill là hệ thống phần mềm quản lý hoạt động cung cấp dịch vụ nước sạch, được xây dựng dưới dạng ứng dụng Web Application. Hệ thống hướng đến việc hỗ trợ các đơn vị cung cấp nước trong quá trình quản lý khách hàng, theo dõi đồng hồ nước, ghi nhận chỉ số tiêu thụ, tính toán chi phí sử dụng nước, lập hóa đơn, quản lý thanh toán và thống kê doanh thu.

Trong thực tế, việc quản lý khách hàng và tính tiền nước đòi hỏi phải xử lý nhiều loại dữ liệu khác nhau. Các công việc như ghi nhận chỉ số đồng hồ, xác định lượng nước tiêu thụ, áp dụng biểu giá theo từng bậc, lập hóa đơn và theo dõi công nợ cần được thực hiện chính xác và có tính liên kết.

Nếu các nghiệp vụ này được quản lý thủ công hoặc thông qua nhiều bảng tính riêng biệt, đơn vị cung cấp nước có thể gặp khó khăn trong việc kiểm soát dữ liệu, tra cứu lịch sử, đối chiếu hóa đơn và tổng hợp báo cáo.

Xuất phát từ nhu cầu đó, nhóm xây dựng AquaBill nhằm mô phỏng một hệ thống quản lý và tính tiền nước có quy trình xử lý tập trung, dữ liệu được tổ chức khoa học và các nghiệp vụ được hỗ trợ bởi phần mềm.

### 1.2. Thông tin dự án

| Thông tin | Nội dung |
|---|---|
| Tên dự án | AquaBill |
| Tên đầy đủ | Water Billing & Management System |
| Tên tiếng Việt | Hệ thống quản lý và tính tiền nước |
| Loại ứng dụng | Web Application |
| Lĩnh vực | Quản lý dịch vụ nước sạch |
| Học phần | Ứng dụng Tin học trong Tài chính – Ngân hàng |
| Đơn vị | Trường Đại học Tài chính – Ngân hàng Hà Nội |
| Quy mô nhóm | 5 thành viên |
| Thời gian thực hiện | 14 ngày |
| Frontend | ReactJS, Vite |
| Backend | Node.js, Express.js |
| Database | MySQL |
| Version Control | Git, GitHub |

### 1.3. Mục tiêu dự án

Dự án được thực hiện với các mục tiêu chính:

- Xây dựng hệ thống quản lý thông tin khách hàng sử dụng nước.
- Quản lý thông tin đồng hồ nước và lịch sử lắp đặt.
- Hỗ trợ ghi nhận, lưu trữ và tra cứu chỉ số tiêu thụ nước.
- Tự động xác định lượng nước sử dụng theo từng kỳ.
- Xây dựng cơ chế tính tiền nước dựa trên biểu giá và bậc tiêu thụ.
- Hỗ trợ lập hóa đơn và theo dõi trạng thái thanh toán.
- Quản lý lịch sử giao dịch và công nợ khách hàng.
- Cung cấp chức năng thống kê doanh thu và lượng nước tiêu thụ.
- Xây dựng ứng dụng Web có giao diện trực quan, dễ sử dụng.
- Vận dụng kiến thức về phân tích hệ thống, thiết kế cơ sở dữ liệu, lập trình Web và quản lý dữ liệu vào bài toán thực tế.

### 1.4. Phạm vi dự án

Trong phạm vi bài tập học phần, AquaBill tập trung mô phỏng các nghiệp vụ cốt lõi của một đơn vị cung cấp nước sạch.

**Phạm vi chức năng dự kiến:**

1. Quản lý tài khoản và phân quyền.
2. Quản lý khách hàng.
3. Quản lý đồng hồ nước.
4. Quản lý kỳ ghi chỉ số.
5. Ghi nhận chỉ số nước.
6. Quản lý biểu giá nước.
7. Tính tiền nước.
8. Quản lý hóa đơn.
9. Quản lý thanh toán.
10. Quản lý công nợ.
11. Thống kê và báo cáo.

**Ngoài phạm vi triển khai ban đầu:**

- Kết nối trực tiếp với đồng hồ nước thông minh IoT.
- Tích hợp thanh toán trực tuyến với ngân hàng hoặc ví điện tử.
- Gửi thông báo SMS tự động.
- Triển khai hạ tầng điện toán đám mây quy mô lớn.
- Tích hợp dữ liệu với hệ thống quản lý của cơ quan cung cấp nước thực tế.

Các nội dung trên có thể được xem xét trong những phiên bản phát triển tiếp theo.

---

# 2. Phân tích nghiệp vụ hệ thống

## 2.1. Bài toán thực tế

Một đơn vị cung cấp nước sạch cần quản lý nhiều khách hàng, mỗi khách hàng có thể được gắn với một đồng hồ nước và phát sinh lượng nước tiêu thụ theo từng kỳ.

Vào mỗi kỳ ghi chỉ số, nhân viên cần ghi nhận chỉ số đồng hồ của khách hàng. Hệ thống sử dụng chỉ số đầu kỳ và cuối kỳ để xác định lượng nước tiêu thụ.

Sau khi xác định lượng nước sử dụng, hệ thống áp dụng biểu giá tương ứng với nhóm khách hàng và các bậc tiêu thụ để tính số tiền cần thanh toán.

Kết quả được sử dụng để lập hóa đơn, ghi nhận thanh toán và theo dõi công nợ.

## 2.2. Quy trình nghiệp vụ tổng quát

```text
              BẮT ĐẦU
                  |
                  v
        Quản lý thông tin khách hàng
                  |
                  v
        Quản lý đồng hồ nước
                  |
                  v
        Tạo kỳ ghi chỉ số nước
                  |
                  v
        Ghi nhận chỉ số đồng hồ
                  |
                  v
        Kiểm tra tính hợp lệ
                  |
                  v
        Tính lượng nước tiêu thụ
                  |
                  v
        Xác định nhóm khách hàng
                  |
                  v
        Áp dụng biểu giá nước
                  |
                  v
        Tính tổng tiền nước
                  |
                  v
        Lập hóa đơn
                  |
                  v
        Ghi nhận thanh toán
                  |
                  v
        Cập nhật công nợ
                  |
                  v
        Thống kê và báo cáo
                  |
                  v
                KẾT THÚC
```

## 2.3. Các nghiệp vụ chính

### 2.3.1. Quản lý khách hàng

Hệ thống lưu trữ thông tin của khách hàng sử dụng dịch vụ nước sạch.

Thông tin dự kiến:

- Mã khách hàng.
- Họ và tên khách hàng.
- Số điện thoại.
- Địa chỉ sử dụng nước.
- Email.
- Loại khách hàng.
- Ngày đăng ký.
- Trạng thái hoạt động.

Các chức năng:

- Thêm khách hàng mới.
- Chỉnh sửa thông tin.
- Xóa hoặc ngừng hoạt động khách hàng theo quy tắc nghiệp vụ.
- Tìm kiếm theo mã, tên hoặc số điện thoại.
- Xem lịch sử sử dụng nước.
- Xem lịch sử hóa đơn và thanh toán.

### 2.3.2. Quản lý đồng hồ nước

Mỗi đồng hồ nước được quản lý bằng một mã định danh riêng và được liên kết với khách hàng sử dụng.

Thông tin dự kiến:

- Mã đồng hồ.
- Mã khách hàng.
- Số serial đồng hồ.
- Ngày lắp đặt.
- Chỉ số ban đầu.
- Trạng thái đồng hồ.
- Ghi chú kỹ thuật.

Các chức năng:

- Thêm đồng hồ nước.
- Cập nhật thông tin đồng hồ.
- Liên kết đồng hồ với khách hàng.
- Theo dõi trạng thái hoạt động.
- Tra cứu lịch sử ghi chỉ số.

### 2.3.3. Ghi nhận chỉ số nước

Đây là nghiệp vụ quan trọng để xác định lượng nước tiêu thụ của khách hàng.

Hệ thống lưu trữ:

- Mã khách hàng.
- Mã đồng hồ.
- Kỳ ghi chỉ số.
- Chỉ số đầu kỳ.
- Chỉ số cuối kỳ.
- Ngày ghi nhận.
- Nhân viên thực hiện.
- Ghi chú.

Công thức xác định lượng nước tiêu thụ:

\[
Q = CS_{\text{cuối}} - CS_{\text{đầu}}
\]

Trong đó:

- \(Q\): Lượng nước tiêu thụ (m³).
- \(CS_{\text{cuối}}\): Chỉ số đồng hồ cuối kỳ.
- \(CS_{\text{đầu}}\): Chỉ số đồng hồ đầu kỳ.

Ví dụ:

| Chỉ tiêu | Giá trị |
|---|---:|
| Chỉ số đầu kỳ | 1.250 m³ |
| Chỉ số cuối kỳ | 1.280 m³ |
| Lượng nước tiêu thụ | 30 m³ |

Hệ thống cần kiểm tra:

- Chỉ số cuối kỳ không được nhỏ hơn chỉ số đầu kỳ trong trường hợp thông thường.
- Không cho phép ghi nhận trùng dữ liệu cho cùng đồng hồ và cùng kỳ.
- Không cho phép nhập chỉ số âm.
- Có cơ chế ghi chú hoặc xử lý trường hợp đồng hồ hỏng, thay mới hoặc sai lệch chỉ số.

### 2.3.4. Quản lý biểu giá nước

Hệ thống hỗ trợ quản lý biểu giá nước theo nhóm khách hàng và các bậc tiêu thụ.

Thông tin dự kiến:

- Mã biểu giá.
- Tên biểu giá.
- Nhóm khách hàng áp dụng.
- Bậc tiêu thụ.
- Mức tiêu thụ tối thiểu.
- Mức tiêu thụ tối đa.
- Đơn giá.
- Ngày bắt đầu áp dụng.
- Ngày kết thúc áp dụng.
- Trạng thái biểu giá.

Ví dụ minh họa về biểu giá bậc thang:

| Bậc | Lượng nước tiêu thụ | Đơn giá giả định |
|---|---|---:|
| Bậc 1 | 0–10 m³ | 5.000 đ/m³ |
| Bậc 2 | Trên 10–20 m³ | 6.000 đ/m³ |
| Bậc 3 | Trên 20–30 m³ | 7.000 đ/m³ |
| Bậc 4 | Trên 30 m³ | 8.000 đ/m³ |

*Lưu ý: Đây chỉ là dữ liệu giả định để minh họa thuật toán, không phải biểu giá chính thức. Khi triển khai cần sử dụng biểu giá được cấu hình theo quy định và phạm vi áp dụng của đơn vị cung cấp nước.*

### 2.3.5. Tính tiền nước

Hệ thống tính tiền dựa trên:

- Lượng nước tiêu thụ.
- Nhóm khách hàng.
- Biểu giá áp dụng.
- Các bậc tiêu thụ.
- Thuế và phụ phí nếu có cấu hình.

Ví dụ khách hàng sử dụng 25 m³ theo biểu giá minh họa:

- 10 m³ đầu tiên × 5.000 đồng = 50.000 đồng.
- 10 m³ tiếp theo × 6.000 đồng = 60.000 đồng.
- 5 m³ tiếp theo × 7.000 đồng = 35.000 đồng.

Tổng tiền trước thuế và phụ phí:

\[
50.000 + 60.000 + 35.000 = 145.000 \text{ đồng}
\]

Công thức tổng quát:

\[
T = \sum_{i=1}^{n} Q_i \times P_i
\]

Trong đó:

- \(T\): Tổng tiền nước trước các khoản điều chỉnh.
- \(Q_i\): Lượng nước tính trong bậc thứ \(i\).
- \(P_i\): Đơn giá của bậc thứ \(i\).
- \(n\): Số bậc tiêu thụ được áp dụng.

Các khoản thuế, phí và điều chỉnh khác được tính theo cấu hình nghiệp vụ tương ứng.

### 2.3.6. Quản lý hóa đơn

Sau khi hoàn thành quá trình tính tiền, hệ thống tạo hóa đơn cho khách hàng.

Thông tin hóa đơn dự kiến:

- Mã hóa đơn.
- Mã khách hàng.
- Kỳ thanh toán.
- Chỉ số đầu kỳ.
- Chỉ số cuối kỳ.
- Lượng nước tiêu thụ.
- Tiền nước.
- Thuế và phụ phí.
- Tổng tiền thanh toán.
- Ngày lập hóa đơn.
- Hạn thanh toán.
- Trạng thái hóa đơn.

Các trạng thái dự kiến:

- Chưa thanh toán.
- Thanh toán một phần.
- Đã thanh toán.
- Quá hạn.
- Đã hủy.

### 2.3.7. Quản lý thanh toán và công nợ

Hệ thống hỗ trợ ghi nhận các khoản thanh toán của khách hàng.

Thông tin thanh toán:

- Mã giao dịch.
- Mã hóa đơn.
- Số tiền thanh toán.
- Thời gian thanh toán.
- Phương thức thanh toán.
- Người thực hiện.
- Ghi chú.

Các chức năng:

- Ghi nhận thanh toán.
- Tra cứu lịch sử thanh toán.
- Theo dõi hóa đơn chưa thanh toán.
- Theo dõi hóa đơn thanh toán một phần.
- Xác định số tiền còn nợ.
- Tổng hợp công nợ theo khách hàng.

Công thức:

\[
\text{Công nợ} = \text{Tổng tiền hóa đơn} - \text{Tổng tiền đã thanh toán}
\]

### 2.3.8. Thống kê và báo cáo

Hệ thống cung cấp các số liệu phục vụ quản lý:

- Tổng số khách hàng.
- Tổng số đồng hồ nước.
- Tổng lượng nước tiêu thụ.
- Tổng số hóa đơn.
- Tổng doanh thu.
- Tổng công nợ.
- Số hóa đơn đã thanh toán.
- Số hóa đơn chưa thanh toán.
- Thống kê doanh thu theo tháng.
- Thống kê lượng nước tiêu thụ theo kỳ.

---

# 3. Đối tượng sử dụng hệ thống

Các vai trò người dùng dự kiến:

| Vai trò | Quyền và nhiệm vụ |
|---|---|
| Quản trị viên | Quản lý tài khoản, phân quyền và cấu hình hệ thống |
| Nhân viên quản lý | Quản lý khách hàng, đồng hồ và thông tin sử dụng nước |
| Nhân viên ghi chỉ số | Ghi nhận chỉ số đồng hồ nước |
| Nhân viên kế toán | Tính tiền, lập hóa đơn và quản lý thanh toán |
| Người quản lý | Theo dõi thống kê, doanh thu và công nợ |

Các vai trò trên là mô hình phân quyền đề xuất; nhóm có thể gộp vai trò để phù hợp với phạm vi triển khai thực tế.

---

# 4. Công nghệ và công cụ phát triển

## 4.1. Frontend

**ReactJS**

ReactJS được sử dụng để xây dựng giao diện người dùng theo mô hình component-based.

Vai trò:

- Xây dựng giao diện quản lý.
- Tạo các trang chức năng.
- Quản lý trạng thái giao diện.
- Hiển thị dữ liệu từ Backend.
- Gửi yêu cầu và nhận phản hồi từ API.

**Vite**

Vite được sử dụng làm công cụ khởi tạo và phát triển ứng dụng React.

**Tailwind CSS**

Tailwind CSS hỗ trợ xây dựng giao diện bằng các utility class, giúp thống nhất cách trình bày và tối ưu thời gian phát triển.

## 4.2. Backend

**Node.js**

Node.js cung cấp môi trường thực thi JavaScript phía máy chủ.

**Express.js**

Express.js được sử dụng để xây dựng RESTful API, xử lý yêu cầu từ Frontend và thực hiện các nghiệp vụ của hệ thống.

Vai trò:

- Tiếp nhận HTTP Request.
- Kiểm tra dữ liệu đầu vào.
- Xử lý nghiệp vụ.
- Truy vấn Database.
- Trả về dữ liệu JSON.
- Xử lý lỗi và kiểm soát truy cập.

## 4.3. Database

**MySQL**

MySQL được sử dụng để lưu trữ dữ liệu có cấu trúc và quản lý mối quan hệ giữa các đối tượng trong hệ thống.

Các dữ liệu chính:

- Tài khoản.
- Khách hàng.
- Đồng hồ nước.
- Chỉ số tiêu thụ.
- Biểu giá.
- Hóa đơn.
- Thanh toán.

## 4.4. Công cụ hỗ trợ

| Công cụ | Mục đích |
|---|---|
| Visual Studio Code | Viết và quản lý mã nguồn |
| MySQL Workbench | Thiết kế và quản lý cơ sở dữ liệu |
| Postman | Kiểm thử RESTful API |
| Draw.io | Thiết kế sơ đồ UML và ERD |
| Git | Quản lý phiên bản mã nguồn |
| GitHub | Lưu trữ và phối hợp phát triển |
| Browser DevTools | Kiểm tra giao diện và lỗi Frontend |

---

# 5. Kiến trúc hệ thống

## 5.1. Mô hình tổng thể

AquaBill được thiết kế theo mô hình Client – Server, trong đó Frontend đảm nhiệm giao diện, Backend xử lý nghiệp vụ và MySQL lưu trữ dữ liệu.

```text
+--------------------------------------+
|              USER                    |
|        Người sử dụng hệ thống        |
+------------------+-------------------+
                   |
                   v
+--------------------------------------+
|              FRONTEND                |
|             ReactJS + Vite           |
|                                      |
|  - Dashboard                         |
|  - Customer Management               |
|  - Water Meter Management            |
|  - Meter Readings                    |
|  - Water Tariffs                     |
|  - Invoices                          |
|  - Payments                          |
|  - Reports                           |
+------------------+-------------------+
                   |
                   | HTTP / REST API
                   | JSON
                   v
+--------------------------------------+
|               BACKEND                |
|            Node.js + Express          |
|                                      |
|  - Routes                            |
|  - Controllers                       |
|  - Services                          |
|  - Models                            |
|  - Middlewares                       |
|  - Validation                        |
+------------------+-------------------+
                   |
                   | SQL Queries
                   v
+--------------------------------------+
|               DATABASE               |
|                 MySQL                |
|                                      |
|  - Users                             |
|  - Customers                         |
|  - Water Meters                      |
|  - Meter Readings                    |
|  - Water Tariffs                     |
|  - Invoices                          |
|  - Payments                          |
+--------------------------------------+
```

## 5.2. Nguyên tắc phân chia tầng

**Frontend Layer**

Chịu trách nhiệm hiển thị dữ liệu, nhận thao tác người dùng và gửi yêu cầu đến Backend.

**Backend Layer**

Chịu trách nhiệm xử lý nghiệp vụ, kiểm tra dữ liệu, xác thực và trao đổi với Database.

**Database Layer**

Chịu trách nhiệm lưu trữ, tổ chức và đảm bảo tính toàn vẹn của dữ liệu.

Việc phân chia thành các tầng giúp hệ thống dễ phát triển, bảo trì và mở rộng.

---

# 6. Cấu trúc thư mục dự án

Cấu trúc thư mục định hướng của AquaBill:

```text
AquaBill/
│
├── frontend/
│   ├── public/
│   │
│   ├── src/
│   │   ├── assets/
│   │   ├── components/
│   │   ├── pages/
│   │   ├── layouts/
│   │   ├── services/
│   │   ├── hooks/
│   │   ├── context/
│   │   ├── utils/
│   │   ├── styles/
│   │   ├── App.jsx
│   │   └── main.jsx
│   │
│   ├── index.html
│   ├── package.json
│   └── vite.config.js
│
├── backend/
│   ├── src/
│   │   ├── config/
│   │   ├── controllers/
│   │   ├── routes/
│   │   ├── models/
│   │   ├── services/
│   │   ├── middlewares/
│   │   ├── validators/
│   │   ├── utils/
│   │   └── server.js
│   │
│   ├── package.json
│   └── .env.example
│
├── database/
│   ├── schema.sql
│   ├── seed.sql
│   ├── queries.sql
│   └── README.md
│
├── docs/
│   ├── diagrams/
│   │   ├── use-case/
│   │   ├── activity/
│   │   ├── erd/
│   │   └── architecture/
│   │
│   ├── requirements/
│   ├── api/
│   ├── reports/
│   └── user-guide/
│
├── tests/
│   ├── test-cases/
│   ├── test-results/
│   └── integration/
│
├── .gitignore
├── README.md
└── LICENSE
```

### 6.1. Chi tiết thư mục Frontend

| Thư mục | Chức năng |
|---|---|
| assets | Lưu hình ảnh, icon và tài nguyên |
| components | Các thành phần giao diện dùng chung |
| pages | Các trang chức năng |
| layouts | Bố cục tổng thể của ứng dụng |
| services | Các hàm gọi REST API |
| hooks | Custom React Hooks |
| context | Quản lý trạng thái dùng chung |
| utils | Hàm tiện ích |
| styles | CSS và cấu hình giao diện |

### 6.2. Chi tiết thư mục Backend

| Thư mục | Chức năng |
|---|---|
| config | Cấu hình hệ thống và kết nối Database |
| controllers | Tiếp nhận và xử lý Request |
| routes | Khai báo các API Endpoint |
| models | Tương tác với dữ liệu |
| services | Xử lý logic nghiệp vụ |
| middlewares | Xác thực, phân quyền và xử lý trung gian |
| validators | Kiểm tra dữ liệu đầu vào |
| utils | Các hàm hỗ trợ |
| server.js | Khởi chạy Backend Server |

### 6.3. Chi tiết thư mục Database

| Tệp | Chức năng |
|---|---|
| schema.sql | Khai báo cấu trúc cơ sở dữ liệu |
| seed.sql | Khởi tạo dữ liệu mẫu |
| queries.sql | Lưu các truy vấn SQL thường sử dụng |
| README.md | Hướng dẫn thiết lập Database |

### 6.4. Chi tiết thư mục Docs

Thư mục docs lưu trữ tài liệu phục vụ quá trình phân tích, thiết kế và triển khai.

- `diagrams/`: Sơ đồ Use Case, Activity, ERD và kiến trúc.
- `requirements/`: Tài liệu phân tích yêu cầu.
- `api/`: Tài liệu mô tả API.
- `reports/`: Báo cáo học phần.
- `user-guide/`: Hướng dẫn sử dụng hệ thống.

---

# 7. Thiết kế cơ sở dữ liệu dự kiến

## 7.1. Các bảng dữ liệu chính

Cấu trúc cơ sở dữ liệu được thiết kế xoay quanh các nghiệp vụ quản lý khách hàng, ghi chỉ số, tính tiền và thanh toán.

| STT | Tên bảng | Chức năng |
|---|---|---|
| 1 | users | Lưu tài khoản người dùng |
| 2 | roles | Lưu vai trò và quyền hạn |
| 3 | customers | Lưu thông tin khách hàng |
| 4 | water_meters | Quản lý đồng hồ nước |
| 5 | meter_readings | Lưu chỉ số nước theo kỳ |
| 6 | billing_periods | Quản lý kỳ thanh toán |
| 7 | customer_types | Phân loại khách hàng |
| 8 | water_tariffs | Lưu thông tin biểu giá |
| 9 | tariff_tiers | Lưu các bậc tiêu thụ và đơn giá |
| 10 | invoices | Quản lý hóa đơn |
| 11 | invoice_details | Lưu chi tiết các khoản tính tiền |
| 12 | payments | Lưu giao dịch thanh toán |

*Đây là danh sách bảng đề xuất ban đầu. Tên bảng, số lượng bảng và quan hệ chính thức sẽ được thống nhất trong quá trình thiết kế ERD.*

## 7.2. Quan hệ dữ liệu dự kiến

- Một vai trò có thể được gán cho nhiều tài khoản.
- Một khách hàng có thể có lịch sử sử dụng nhiều đồng hồ theo thời gian.
- Một đồng hồ có nhiều lần ghi chỉ số.
- Một kỳ thanh toán có nhiều bản ghi chỉ số.
- Một nhóm khách hàng có thể được áp dụng biểu giá tương ứng.
- Một biểu giá có nhiều bậc tiêu thụ.
- Một khách hàng có nhiều hóa đơn.
- Một hóa đơn có thể có nhiều chi tiết tính tiền.
- Một hóa đơn có thể phát sinh một hoặc nhiều lần thanh toán.

## 7.3. Nguyên tắc thiết kế dữ liệu

- Sử dụng khóa chính để định danh từng bản ghi.
- Sử dụng khóa ngoại để thiết lập quan hệ giữa các bảng.
- Đảm bảo tính toàn vẹn tham chiếu.
- Hạn chế dữ liệu trùng lặp.
- Sử dụng kiểu dữ liệu phù hợp cho tiền tệ, ngày tháng và chỉ số.
- Lưu lịch sử thay đổi cần thiết.
- Không xóa tùy tiện dữ liệu hóa đơn và thanh toán đã phát sinh.
- Đảm bảo dữ liệu được lưu trữ nhất quán giữa các nghiệp vụ.

---

# 8. Thiết kế API dự kiến

Backend cung cấp RESTful API để Frontend có thể trao đổi dữ liệu.

Các API dưới đây là danh sách endpoint định hướng, cần được thống nhất với cấu trúc Backend thực tế.

## 8.1. Authentication

| Method | Endpoint | Chức năng |
|---|---|---|
| POST | /api/auth/login | Đăng nhập |
| POST | /api/auth/logout | Đăng xuất |
| GET | /api/auth/me | Lấy thông tin tài khoản |

## 8.2. Customers

| Method | Endpoint | Chức năng |
|---|---|---|
| GET | /api/customers | Lấy danh sách khách hàng |
| GET | /api/customers/:id | Xem chi tiết khách hàng |
| POST | /api/customers | Thêm khách hàng |
| PUT | /api/customers/:id | Cập nhật khách hàng |
| DELETE | /api/customers/:id | Ngừng hoặc xóa khách hàng theo quy tắc |

## 8.3. Water Meters

| Method | Endpoint | Chức năng |
|---|---|---|
| GET | /api/meters | Lấy danh sách đồng hồ |
| GET | /api/meters/:id | Xem chi tiết đồng hồ |
| POST | /api/meters | Thêm đồng hồ |
| PUT | /api/meters/:id | Cập nhật đồng hồ |
| DELETE | /api/meters/:id | Ngừng sử dụng đồng hồ |

## 8.4. Meter Readings

| Method | Endpoint | Chức năng |
|---|---|---|
| GET | /api/readings | Lấy danh sách chỉ số |
| GET | /api/readings/:id | Xem chi tiết chỉ số |
| POST | /api/readings | Ghi nhận chỉ số |
| PUT | /api/readings/:id | Cập nhật chỉ số |
| GET | /api/readings/customer/:id | Tra cứu lịch sử chỉ số |

## 8.5. Water Tariffs

| Method | Endpoint | Chức năng |
|---|---|---|
| GET | /api/tariffs | Danh sách biểu giá |
| GET | /api/tariffs/:id | Chi tiết biểu giá |
| POST | /api/tariffs | Thêm biểu giá |
| PUT | /api/tariffs/:id | Cập nhật biểu giá |
| DELETE | /api/tariffs/:id | Ngừng áp dụng biểu giá |

## 8.6. Invoices

| Method | Endpoint | Chức năng |
|---|---|---|
| GET | /api/invoices | Danh sách hóa đơn |
| GET | /api/invoices/:id | Chi tiết hóa đơn |
| POST | /api/invoices | Tạo hóa đơn |
| PUT | /api/invoices/:id | Cập nhật thông tin theo quy tắc |
| GET | /api/invoices/customer/:id | Hóa đơn của khách hàng |

## 8.7. Payments

| Method | Endpoint | Chức năng |
|---|---|---|
| GET | /api/payments | Danh sách thanh toán |
| POST | /api/payments | Ghi nhận thanh toán |
| GET | /api/payments/:id | Chi tiết giao dịch |
| GET | /api/payments/invoice/:id | Lịch sử thanh toán hóa đơn |

## 8.8. Reports

| Method | Endpoint | Chức năng |
|---|---|---|
| GET | /api/reports/revenue | Thống kê doanh thu |
| GET | /api/reports/consumption | Thống kê lượng nước |
| GET | /api/reports/debts | Thống kê công nợ |
| GET | /api/reports/dashboard | Dữ liệu Dashboard |

---

# 9. Phân công nhiệm vụ nhóm

Dự án được thực hiện bởi 5 thành viên. Mỗi thành viên phụ trách một mảng công việc chính, đồng thời phối hợp với các thành viên khác trong quá trình tích hợp và hoàn thiện hệ thống.

## 9.1. Ngô Gia Huy – Technical Lead / Database & Backend Foundation

**Vai trò:** Trưởng nhóm kỹ thuật, phụ trách thiết kế cơ sở dữ liệu và nền tảng Backend.

**Nhiệm vụ chính:**

1. Xây dựng kiến trúc Backend tổng thể.
2. Thiết kế mô hình dữ liệu và ERD.
3. Xây dựng cơ sở dữ liệu MySQL.
4. Thiết kế các bảng, khóa chính, khóa ngoại và quan hệ dữ liệu.
5. Xây dựng chức năng kết nối Backend với MySQL.
6. Phát triển API nền tảng.
7. Xây dựng API quản lý khách hàng.
8. Xây dựng API quản lý đồng hồ nước.
9. Xây dựng API ghi nhận chỉ số nước.
10. Hỗ trợ xác thực tài khoản và phân quyền.
11. Kiểm tra tính toàn vẹn và hợp lệ của dữ liệu.
12. Thống nhất cấu trúc dữ liệu và API với các thành viên liên quan.

**Sản phẩm bàn giao:**

- Sơ đồ ERD.
- Database MySQL.
- Các tệp SQL.
- Cấu trúc Backend nền tảng.
- API khách hàng, đồng hồ và ghi chỉ số.
- Tài liệu thiết kế cơ sở dữ liệu.

**Phụ trách báo cáo:** Chương 3 – Thiết kế cơ sở dữ liệu.

## 9.2. Kiều Gia Huy – Technical Deputy / Business API & System Integration

**Vai trò:** Phó phụ trách kỹ thuật, phụ trách API nghiệp vụ, tích hợp hệ thống và điều phối kỹ thuật.

Đây là vị trí phụ trách kết nối các thành phần nghiệp vụ để hệ thống có thể hoạt động đồng bộ.

### A. Phân tích và thiết kế hệ thống

1. Phân tích yêu cầu nghiệp vụ của hệ thống AquaBill.
2. Xác định các chức năng cần thiết.
3. Phân tích luồng dữ liệu giữa Frontend, Backend và Database.
4. Xây dựng luồng xử lý từ ghi chỉ số đến lập hóa đơn.
5. Phối hợp với Technical Lead thống nhất thiết kế dữ liệu.
6. Thiết kế Use Case Diagram.
7. Thiết kế Activity Diagram.
8. Xây dựng tài liệu mô tả chức năng và nghiệp vụ.

### B. Phát triển API nghiệp vụ

1. Phối hợp xây dựng API quản lý biểu giá nước.
2. Phát triển API phục vụ nghiệp vụ lập hóa đơn.
3. Xử lý dữ liệu liên quan đến biểu giá và hóa đơn.
4. Kiểm tra dữ liệu đầu vào và đầu ra.
5. Đảm bảo cấu trúc dữ liệu thống nhất giữa các module.
6. Phối hợp với Nguyễn Duy An để tích hợp thuật toán tính tiền nước.
7. Kiểm tra tính chính xác của dữ liệu trước khi lưu hóa đơn.

### C. Tích hợp hệ thống

1. Kết nối các API Backend với giao diện Frontend.
2. Phối hợp với Nguyễn Trung Đức trong quá trình tích hợp giao diện.
3. Kiểm tra luồng dữ liệu giữa các module.
4. Kiểm tra hoạt động của các API bằng Postman.
5. Hỗ trợ xử lý lỗi liên quan đến Database và Backend.
6. Kiểm tra tính đồng bộ giữa dữ liệu khách hàng, chỉ số, biểu giá và hóa đơn.
7. Review code và hỗ trợ các thành viên khi tích hợp.

### D. Điều phối và kiểm soát kỹ thuật

1. Theo dõi tiến độ thực hiện các module.
2. Thống nhất quy ước API và cách trao đổi dữ liệu.
3. Kiểm tra các chức năng trước khi tích hợp.
4. Phát hiện và hỗ trợ xử lý lỗi kỹ thuật.
5. Đảm bảo các module hoạt động thống nhất.
6. Phối hợp với Technical Lead trong các quyết định liên quan đến kiến trúc hệ thống.

### E. Báo cáo và tài liệu

1. Thực hiện Chương 1 – Tổng quan đề tài.
2. Thực hiện Chương 2 – Khảo sát và phân tích yêu cầu.
3. Xây dựng sơ đồ Use Case và Activity Diagram.
4. Mô tả luồng xử lý nghiệp vụ.
5. Tổng hợp tài liệu kỹ thuật.
6. Rà soát, chỉnh sửa và thống nhất nội dung báo cáo toàn nhóm.

**Sản phẩm bàn giao:**

- Tài liệu phân tích nghiệp vụ.
- Use Case Diagram.
- Activity Diagram.
- API nghiệp vụ biểu giá và hóa đơn.
- Module tích hợp nghiệp vụ tính tiền nước.
- Kết quả kiểm thử API và luồng dữ liệu.
- Tài liệu tích hợp Frontend – Backend.
- Nội dung Chương 1 và Chương 2.
- Báo cáo cuối cùng đã được rà soát và chuẩn hóa.

## 9.3. Nguyễn Duy An – Business Logic / Water Billing Algorithm

**Vai trò:** Phụ trách thuật toán và logic nghiệp vụ tính tiền nước.

**Nhiệm vụ chính:**

1. Nghiên cứu cách tính tiền nước theo biểu giá.
2. Phân tích phương pháp tính tiền theo bậc thang.
3. Xây dựng thuật toán xác định lượng nước tiêu thụ.
4. Xây dựng hàm tính tiền theo từng bậc.
5. Xử lý trường hợp khách hàng thuộc các nhóm khác nhau.
6. Xử lý thuế và phụ phí theo cấu hình.
7. Xử lý trường hợp chỉ số cuối nhỏ hơn chỉ số đầu.
8. Xử lý trường hợp không phát sinh tiêu thụ.
9. Xử lý trường hợp dữ liệu ghi chỉ số bất thường.
10. Xây dựng bộ dữ liệu kiểm thử thuật toán.
11. Phối hợp với Kiều Gia Huy để tích hợp thuật toán vào Backend.

**Sản phẩm bàn giao:**

- Thuật toán tính tiền nước.
- Module xử lý logic tính tiền.
- Bộ dữ liệu kiểm thử.
- Kết quả kiểm tra các trường hợp tính tiền.
- Tài liệu mô tả thuật toán.

**Phụ trách báo cáo:** Chương 4 – Xây dựng thuật toán tính tiền nước.

## 9.4. Nguyễn Trung Đức – Frontend Developer / User Interface

**Vai trò:** Phụ trách thiết kế và phát triển giao diện người dùng.

**Nhiệm vụ chính:**

1. Thiết kế giao diện tổng thể của AquaBill.
2. Xây dựng bố cục Dashboard.
3. Xây dựng giao diện đăng nhập.
4. Xây dựng giao diện quản lý khách hàng.
5. Xây dựng giao diện quản lý đồng hồ nước.
6. Xây dựng giao diện ghi chỉ số.
7. Xây dựng giao diện quản lý biểu giá.
8. Xây dựng giao diện hóa đơn.
9. Xây dựng giao diện thanh toán.
10. Xây dựng giao diện thống kê và báo cáo.
11. Kết nối Frontend với các API Backend.
12. Kiểm tra hiển thị dữ liệu và xử lý lỗi giao diện.
13. Tối ưu giao diện trên các kích thước màn hình.

**Sản phẩm bàn giao:**

- Source code Frontend.
- Các trang giao diện chức năng.
- Các component dùng chung.
- Giao diện kết nối API.
- Ảnh chụp màn hình các chức năng.

**Phụ trách báo cáo:** Chương 5 – Xây dựng giao diện và triển khai phần mềm.

## 9.5. Đinh Tiến Đạt – Tester / Reporting & Quality Assurance

**Vai trò:** Phụ trách kiểm thử, thống kê và hỗ trợ hoàn thiện sản phẩm.

**Nhiệm vụ chính:**

1. Xây dựng kế hoạch kiểm thử hệ thống.
2. Xây dựng các Test Case.
3. Chuẩn bị dữ liệu mẫu.
4. Kiểm thử chức năng quản lý khách hàng.
5. Kiểm thử chức năng quản lý đồng hồ nước.
6. Kiểm thử chức năng ghi chỉ số.
7. Kiểm thử thuật toán tính tiền nước.
8. Kiểm thử chức năng lập hóa đơn.
9. Kiểm thử chức năng thanh toán.
10. Kiểm tra các trường hợp dữ liệu sai hoặc thiếu.
11. Kiểm thử tích hợp giữa Frontend và Backend.
12. Ghi nhận lỗi và phối hợp với các thành viên để sửa lỗi.
13. Hỗ trợ xây dựng chức năng thống kê doanh thu và lượng nước.
14. Chuẩn bị hình ảnh minh họa phục vụ báo cáo.
15. Hỗ trợ hoàn thiện slide và tài liệu hướng dẫn.

**Sản phẩm bàn giao:**

- Kế hoạch kiểm thử.
- Bộ Test Case.
- Dữ liệu kiểm thử.
- Báo cáo kết quả kiểm thử.
- Danh sách lỗi và trạng thái xử lý.
- Module thống kê cơ bản.
- Hình ảnh minh họa hệ thống.

**Phụ trách báo cáo:** Chương 6 – Kiểm thử và đánh giá hệ thống.

---

# 10. Bảng tổng hợp phân công

| Thành viên | Vai trò | Công việc trọng tâm | Chương báo cáo |
|---|---|---|---|
| Ngô Gia Huy | Technical Lead | Database, Backend nền tảng | Chương 3 |
| Kiều Gia Huy | Technical Deputy | Phân tích, API nghiệp vụ, tích hợp | Chương 1, 2 |
| Nguyễn Duy An | Business Logic Developer | Thuật toán tính tiền nước | Chương 4 |
| Nguyễn Trung Đức | Frontend Developer | Giao diện và kết nối API | Chương 5 |
| Đinh Tiến Đạt | Tester / QA | Kiểm thử và thống kê | Chương 6 |

### Nguyên tắc phối hợp

- Mỗi thành viên chịu trách nhiệm chính đối với phần việc được phân công.
- Các module phải thống nhất cấu trúc dữ liệu và API trước khi tích hợp.
- Thành viên phụ trách Backend cần trao đổi thường xuyên với Frontend.
- Thành viên phụ trách thuật toán phải thống nhất đầu vào và đầu ra với Backend.
- Thành viên kiểm thử cần thực hiện kiểm tra xuyên suốt quá trình phát triển.
- Kiều Gia Huy phối hợp điều phối và rà soát kỹ thuật, không thay thế trách nhiệm chuyên môn của từng thành viên.
- Mọi thành viên đều có trách nhiệm kiểm tra và hoàn thiện sản phẩm cuối cùng.

---

# 11. Kế hoạch triển khai dự án – 14 ngày

| Giai đoạn | Thời gian | Công việc |
|---|---|---|
| Phân tích | Ngày 1–2 | Khảo sát nghiệp vụ, yêu cầu, ERD, API và giao diện |
| Xây dựng nền tảng | Ngày 3–5 | Database, Backend, thuật toán và giao diện |
| Phát triển chức năng | Ngày 6–9 | Hoàn thiện các module và tích hợp |
| Kiểm thử | Ngày 10–12 | Kiểm thử chức năng, dữ liệu và sửa lỗi |
| Hoàn thiện | Ngày 13–14 | Báo cáo, slide, tài liệu và demo |

## 11.1. Công việc theo từng giai đoạn

**Ngày 1–2: Phân tích và thiết kế**

- Thống nhất nghiệp vụ.
- Chốt danh sách chức năng.
- Thiết kế ERD.
- Thống nhất cấu trúc thư mục.
- Thống nhất quy ước API.
- Phác thảo giao diện.
- Xây dựng kế hoạch thực hiện.

**Ngày 3–5: Phát triển nền tảng**

- Khởi tạo Frontend.
- Khởi tạo Backend.
- Thiết lập MySQL.
- Xây dựng API cơ bản.
- Xây dựng thuật toán tính tiền.
- Xây dựng các trang giao diện chính.
- Chuẩn bị dữ liệu mẫu.

**Ngày 6–9: Hoàn thiện chức năng**

- Hoàn thiện quản lý khách hàng.
- Hoàn thiện quản lý đồng hồ.
- Hoàn thiện ghi chỉ số.
- Hoàn thiện biểu giá.
- Tích hợp tính tiền.
- Hoàn thiện hóa đơn.
- Tích hợp thanh toán.
- Xây dựng Dashboard và thống kê.

**Ngày 10–12: Kiểm thử và sửa lỗi**

- Kiểm thử từng chức năng.
- Kiểm thử dữ liệu đầu vào.
- Kiểm tra kết quả tính tiền.
- Kiểm tra trạng thái hóa đơn.
- Kiểm tra thanh toán.
- Kiểm thử tích hợp.
- Sửa lỗi và tối ưu hệ thống.

**Ngày 13–14: Hoàn thiện và nghiệm thu**

- Hoàn thiện báo cáo.
- Chụp ảnh minh họa.
- Hoàn thiện slide.
- Kiểm tra lại toàn bộ chức năng.
- Chuẩn bị dữ liệu demo.
- Phân chia nội dung thuyết trình.
- Chạy thử hệ thống trước khi nộp.

---

# 12. Kiểm thử hệ thống

## 12.1. Mục tiêu kiểm thử

Đảm bảo các chức năng hoạt động đúng yêu cầu, dữ liệu được lưu trữ chính xác và các nghiệp vụ có sự liên kết hợp lý.

## 12.2. Các nhóm kiểm thử

| Nhóm kiểm thử | Nội dung |
|---|---|
| Authentication | Đăng nhập, xác thực và phân quyền |
| Customer | Thêm, sửa, tra cứu khách hàng |
| Water Meter | Quản lý và cập nhật đồng hồ |
| Meter Reading | Ghi nhận và kiểm tra chỉ số |
| Water Tariff | Kiểm tra biểu giá |
| Billing | Kiểm tra kết quả tính tiền |
| Invoice | Tạo và quản lý hóa đơn |
| Payment | Ghi nhận thanh toán |
| Reports | Kiểm tra số liệu thống kê |
| Integration | Kiểm tra liên kết giữa các module |

## 12.3. Một số trường hợp kiểm thử quan trọng

| Mã | Trường hợp kiểm thử | Kết quả mong đợi |
|---|---|---|
| TC01 | Thêm khách hàng hợp lệ | Lưu khách hàng thành công |
| TC02 | Thiếu thông tin bắt buộc | Thông báo lỗi |
| TC03 | Ghi chỉ số hợp lệ | Lưu dữ liệu thành công |
| TC04 | Chỉ số cuối nhỏ hơn đầu | Từ chối hoặc yêu cầu xử lý ngoại lệ |
| TC05 | Ghi trùng chỉ số cùng kỳ | Không tạo bản ghi trùng |
| TC06 | Khách hàng không tiêu thụ nước | Lượng tiêu thụ bằng 0 |
| TC07 | Tính tiền theo một bậc | Kết quả đúng |
| TC08 | Tính tiền theo nhiều bậc | Kết quả đúng |
| TC09 | Tạo hóa đơn | Hóa đơn được tạo |
| TC10 | Thanh toán đủ tiền | Trạng thái đã thanh toán |
| TC11 | Thanh toán một phần | Cập nhật số tiền còn nợ |
| TC12 | Truy vấn thống kê | Số liệu khớp với dữ liệu |

## 12.4. Tiêu chí đánh giá

- Các chức năng chính hoạt động ổn định.
- Dữ liệu được lưu trữ chính xác.
- Thuật toán tính tiền cho kết quả đúng theo biểu giá cấu hình.
- Hóa đơn và thanh toán được liên kết đúng.
- Giao diện dễ sử dụng.
- Không phát sinh lỗi nghiêm trọng trong các luồng nghiệp vụ chính.

---

# 13. Hướng dẫn cài đặt và chạy dự án

*Phần này áp dụng khi nhóm đã hoàn thiện source code tương ứng.*

## 13.1. Yêu cầu môi trường

- Node.js.
- npm.
- MySQL Server.
- MySQL Workbench.
- Visual Studio Code.
- Git.

## 13.2. Clone repository

```bash
git clone <REPOSITORY_URL>
cd AquaBill
```

## 13.3. Cài đặt Database

Mở MySQL Workbench và thực hiện:

1. Kết nối MySQL Server.
2. Tạo Database.
3. Chạy file `database/schema.sql`.
4. Chạy file `database/seed.sql` để thêm dữ liệu mẫu.
5. Kiểm tra các bảng đã được tạo.

Tên Database dự kiến:

```sql
CREATE DATABASE aqua_bill;
```

## 13.4. Cài đặt Backend

```bash
cd backend
npm install
```

Tạo file `.env` dựa trên `.env.example`:

```env
PORT=5000

DB_HOST=localhost
DB_PORT=3306
DB_USER=root
DB_PASSWORD=your_password
DB_NAME=aqua_bill

JWT_SECRET=your_secret_key
```

Khởi chạy Backend:

```bash
npm run dev
```

## 13.5. Cài đặt Frontend

Mở terminal mới:

```bash
cd frontend
npm install
npm run dev
```

Sau khi chạy thành công, truy cập địa chỉ Local URL được Vite hiển thị trong terminal.

## 13.6. Lưu ý

- Không đưa file `.env` chứa thông tin đăng nhập thật lên GitHub.
- Không chia sẻ mật khẩu Database hoặc JWT Secret.
- Đảm bảo MySQL Server đang hoạt động trước khi khởi chạy Backend.
- Cần cài đặt dependencies trước khi chạy từng phần.
- Các câu lệnh có thể được điều chỉnh theo cấu hình thực tế của dự án.

---

# 14. Quy trình làm việc với Git và GitHub

Để tránh xung đột mã nguồn, nhóm thống nhất sử dụng Git để quản lý phiên bản.

## 14.1. Quy ước nhánh

| Branch | Mục đích |
|---|---|
| main | Phiên bản ổn định |
| develop | Nhánh phát triển chung |
| feature/backend | Phát triển Backend |
| feature/frontend | Phát triển Frontend |
| feature/database | Thiết kế Database |
| feature/billing | Thuật toán tính tiền |
| feature/testing | Kiểm thử |

## 14.2. Quy trình làm việc

1. Lấy mã nguồn mới nhất từ GitHub.
2. Tạo hoặc chuyển sang nhánh làm việc.
3. Phát triển chức năng được giao.
4. Kiểm tra lỗi trước khi commit.
5. Commit mã nguồn với nội dung rõ ràng.
6. Push lên GitHub.
7. Tạo Pull Request khi cần tích hợp.
8. Review và kiểm tra trước khi merge.

## 14.3. Quy ước commit

```bash
feat: add customer management
feat: implement water billing
fix: correct invoice calculation
fix: resolve database connection
docs: update project README
test: add invoice test cases
refactor: improve API structure
```

---

# 15. Định hướng giao diện người dùng

Giao diện AquaBill được định hướng theo phong cách phần mềm quản lý doanh nghiệp: rõ ràng, hiện đại, dễ thao tác và tập trung vào dữ liệu.

Các màn hình chính dự kiến:

1. Login – Đăng nhập.
2. Dashboard – Tổng quan.
3. Customers – Quản lý khách hàng.
4. Water Meters – Quản lý đồng hồ.
5. Meter Readings – Ghi chỉ số nước.
6. Tariffs – Quản lý biểu giá.
7. Invoices – Quản lý hóa đơn.
8. Payments – Quản lý thanh toán.
9. Debts – Quản lý công nợ.
10. Reports – Thống kê và báo cáo.
11. Users – Quản lý tài khoản.

Các thành phần giao diện:

- Sidebar điều hướng.
- Header và thông tin tài khoản.
- Dashboard Cards.
- Data Tables.
- Search và Filter.
- Form nhập liệu.
- Modal xác nhận.
- Biểu đồ thống kê.
- Thông báo thành công và lỗi.

---

# 16. Những yêu cầu kỹ thuật cần đảm bảo

## 16.1. Tính chính xác

Các nghiệp vụ tính toán phải cho kết quả chính xác theo biểu giá và quy tắc đã cấu hình.

## 16.2. Tính toàn vẹn dữ liệu

Dữ liệu giữa khách hàng, đồng hồ, chỉ số, hóa đơn và thanh toán phải có mối liên kết rõ ràng.

## 16.3. Tính bảo mật

- Kiểm tra quyền truy cập.
- Xác thực tài khoản.
- Không lưu mật khẩu dưới dạng văn bản thuần.
- Bảo vệ thông tin kết nối Database.
- Kiểm tra dữ liệu đầu vào.
- Không cho phép người dùng thực hiện các thao tác vượt quyền.

## 16.4. Khả năng bảo trì

Mã nguồn được phân chia theo module, hạn chế viết toàn bộ logic trong một tệp và sử dụng quy ước chung giữa các thành viên.

## 16.5. Khả năng mở rộng

Kiến trúc cần cho phép bổ sung các chức năng mới mà không ảnh hưởng quá lớn đến những module hiện có.

---

# 17. Khó khăn và giải pháp dự kiến

| Khó khăn | Giải pháp |
|---|---|
| Nghiệp vụ tính tiền nhiều bậc | Tách riêng module thuật toán |
| Dữ liệu giữa các module không thống nhất | Thống nhất ERD và API trước khi code |
| Xung đột khi tích hợp | Sử dụng Git và quy trình review |
| Lỗi dữ liệu chỉ số | Xây dựng validation |
| Sai lệch kết quả hóa đơn | Kiểm thử bằng dữ liệu mẫu |
| Tiến độ ngắn | Chia nhỏ chức năng và theo dõi hằng ngày |
| Khó khăn khi kết nối Frontend – Backend | Thống nhất định dạng Request/Response |

---

# 18. Hạn chế và hướng phát triển

## 18.1. Hạn chế trong phiên bản đầu

- Hệ thống chủ yếu phục vụ mục đích học tập và mô phỏng nghiệp vụ.
- Chưa tích hợp thiết bị đo nước thông minh.
- Chưa có cổng thanh toán trực tuyến.
- Chưa tích hợp SMS hoặc Email tự động.
- Chưa triển khai hệ thống trên môi trường sản xuất thực tế.
- Một số nghiệp vụ có thể được đơn giản hóa để phù hợp với thời gian thực hiện.

## 18.2. Hướng phát triển trong tương lai

- Tích hợp thanh toán trực tuyến qua ngân hàng và ví điện tử.
- Kết nối đồng hồ nước thông minh IoT.
- Tự động ghi nhận chỉ số tiêu thụ.
- Gửi thông báo hóa đơn qua Email và SMS.
- Phát triển ứng dụng di động cho khách hàng.
- Xây dựng cổng tra cứu hóa đơn trực tuyến.
- Phân tích dữ liệu tiêu thụ nước theo thời gian.
- Ứng dụng AI để dự đoán lượng nước tiêu thụ và phát hiện bất thường.
- Mở rộng hệ thống cho nhiều chi nhánh và khu vực cung cấp nước.

---

# 19. Thành viên thực hiện

| STT | Họ và tên | Vai trò |
|---|---|---|
| 1 | Ngô Gia Huy | Technical Lead – Database & Backend |
| 2 | Kiều Gia Huy | Technical Deputy – Business API & Integration |
| 3 | Nguyễn Duy An | Business Logic – Water Billing |
| 4 | Nguyễn Trung Đức | Frontend Developer |
| 5 | Đinh Tiến Đạt | Tester – QA & Reporting |

---

# 20. Đóng góp cá nhân

**Kiều Gia Huy – Technical Deputy**

Trong dự án AquaBill, tôi đảm nhiệm vai trò Phó phụ trách kỹ thuật, tập trung vào phân tích nghiệp vụ, xây dựng API nghiệp vụ, tích hợp hệ thống và kiểm soát tính thống nhất giữa các module.

Các công việc chính bao gồm:

- Phân tích và mô hình hóa yêu cầu nghiệp vụ.
- Thiết kế sơ đồ Use Case và Activity Diagram.
- Phối hợp thiết kế cấu trúc dữ liệu và API.
- Phát triển API nghiệp vụ liên quan đến biểu giá và hóa đơn.
- Tích hợp module tính tiền nước vào Backend.
- Phối hợp kết nối Frontend với Backend.
- Kiểm thử API và kiểm tra luồng dữ liệu.
- Hỗ trợ xử lý lỗi kỹ thuật và review code.
- Theo dõi tiến độ tích hợp giữa các thành viên.
- Tổng hợp và chuẩn hóa tài liệu báo cáo.

Thông qua quá trình thực hiện, tôi hướng đến việc nâng cao kỹ năng phân tích nghiệp vụ, thiết kế hệ thống, phát triển RESTful API, xử lý dữ liệu và phối hợp xây dựng một ứng dụng Web hoàn chỉnh.

---

# 21. Kết luận

AquaBill là dự án ứng dụng kiến thức công nghệ thông tin vào bài toán quản lý và tính tiền nước trong lĩnh vực cung cấp dịch vụ nước sạch.

Thông qua việc xây dựng hệ thống, nhóm có cơ hội tiếp cận và thực hành quy trình phát triển phần mềm từ khảo sát yêu cầu, phân tích nghiệp vụ, thiết kế cơ sở dữ liệu, xây dựng Backend, phát triển Frontend đến kiểm thử và hoàn thiện sản phẩm.

Dự án không chỉ hướng đến việc xây dựng một ứng dụng có các chức năng quản lý và tính toán cơ bản mà còn giúp các thành viên nâng cao khả năng làm việc nhóm, quản lý mã nguồn, giải quyết vấn đề và tích hợp các thành phần trong một hệ thống phần mềm.

**AquaBill – Simplifying Water Billing & Management.**

---

<p align="center">
  Developed by AquaBill Team
  <br/>
  Ứng dụng Tin học trong Tài chính – Ngân hàng
  <br/>
  Hanoi Financial and Banking University
</p>
