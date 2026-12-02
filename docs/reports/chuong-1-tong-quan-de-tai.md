# CHƯƠNG 1: TỔNG QUAN ĐỀ TÀI

**Người phụ trách:** Kiều Gia Huy – Technical Deputy  
**Học phần:** Ứng dụng Tin học trong Tài chính – Ngân hàng  
**Đơn vị:** Trường Đại học Tài chính – Ngân hàng Hà Nội  

---

## 1.1. Lý do chọn đề tài

Nước sạch là nhu cầu thiết yếu trong sinh hoạt và sản xuất kinh doanh. Đối với các đơn vị cung cấp dịch vụ nước sạch, công tác quản lý khách hàng, theo dõi đồng hồ đo nước, ghi nhận chỉ số tiêu thụ định kỳ, áp dụng biểu giá bậc thang, lập hóa đơn và kiểm soát công nợ là chuỗi nghiệp vụ diễn ra thường xuyên với khối lượng dữ liệu lớn.

Trong trường hợp quản lý thủ công bằng sổ sách hoặc các tệp bảng tính rời rạc, đơn vị dễ gặp phải các vấn đề như: sai sót khi tính tiền theo nhiều bậc tiêu thụ, khó kiểm soát trùng lặp hoặc nhầm lẫn chỉ số giữa các kỳ, mất thời gian tra cứu lịch sử hóa đơn – thanh toán và khó tổng hợp báo cáo doanh thu, công nợ kịp thời.

Từ thực tiễn đó, nhóm lựa chọn đề tài **"AquaBill – Hệ thống quản lý khách hàng, tiêu thụ và tính tiền nước sạch"** nhằm ứng dụng công nghệ Web và cơ sở dữ liệu quan hệ để chuẩn hóa quy trình nghiệp vụ, tự động hóa khâu tính toán tiền nước và hỗ trợ quản trị tài chính minh bạch.

## 1.2. Mục tiêu của đề tài

- Xây dựng hệ thống Web quản lý tập trung thông tin khách hàng, đồng hồ nước và kỳ ghi chỉ số.
- Tự động hóa quá trình tính lượng nước tiêu thụ và tính tiền nước theo biểu giá bậc thang tương ứng với từng nhóm khách hàng.
- Hỗ trợ lập hóa đơn chi tiết, theo dõi trạng thái thanh toán (chưa thanh toán, thanh toán một phần, đã thanh toán, quá hạn) và quản lý công nợ.
- Cung cấp các số liệu thống kê doanh thu, sản lượng tiêu thụ và công nợ phục vụ công tác điều hành.

## 1.3. Đối tượng và phạm vi nghiên cứu

### Đối tượng nghiên cứu
- Quy trình nghiệp vụ quản lý cấp nước sạch: quản lý hồ sơ khách hàng, đồng hồ, ghi chỉ số, cấu hình biểu giá, lập hóa đơn và thu tiền.
- Kiến trúc ứng dụng Web theo mô hình Client – Server (ReactJS + Node.js/Express + MySQL).

### Phạm vi triển khai
- **Trong phạm vi:** Quản lý tài khoản và phân quyền; quản lý khách hàng; quản lý đồng hồ nước; quản lý kỳ và ghi nhận chỉ số; quản lý biểu giá bậc thang; tính tiền nước; lập và quản lý hóa đơn; ghi nhận thanh toán và công nợ; thống kê báo cáo.
- **Ngoài phạm vi ban đầu:** Kết nối đồng hồ IoT thời gian thực, tích hợp cổng thanh toán ngân hàng/ví điện tử trực tuyến và hệ thống gửi SMS tự động.

## 1.4. Phương pháp thực hiện và Công nghệ sử dụng

- **Phương pháp:** Khảo sát nghiệp vụ thực tế, phân tích hướng đối tượng (Use Case, Activity Diagram), thiết kế cơ sở dữ liệu quan hệ (ERD), phát triển theo mô hình phân tầng và kiểm thử tích hợp.
- **Công nghệ:**
  - **Frontend:** ReactJS, Vite, Tailwind CSS.
  - **Backend:** Node.js, Express.js (RESTful API).
  - **Database:** MySQL.
  - **Quản lý mã nguồn & kiểm thử:** Git, GitHub, Postman.

## 1.5. Kết cấu báo cáo

Báo cáo gồm 6 chương:
- **Chương 1:** Tổng quan đề tài.
- **Chương 2:** Khảo sát và phân tích yêu cầu.
- **Chương 3:** Thiết kế cơ sở dữ liệu.
- **Chương 4:** Xây dựng thuật toán tính tiền nước.
- **Chương 5:** Xây dựng giao diện và triển khai phần mềm.
- **Chương 6:** Kiểm thử và đánh giá hệ thống.
