# CHƯƠNG 2: KHẢO SÁT VÀ PHÂN TÍCH YÊU CẦU

**Người phụ trách:** Kiều Gia Huy – Technical Deputy  

---

## 2.1. Khảo sát quy trình nghiệp vụ thực tế

Tại một đơn vị cung cấp nước sạch, chu trình nghiệp vụ hàng tháng diễn ra theo trình tự khép kín:

1. **Tiếp nhận & Quản lý khách hàng:** Lưu thông tin cá nhân/tổ chức, phân loại nhóm sử dụng nước (Sinh hoạt, Kinh doanh, Sản xuất, Hành chính) và gắn đồng hồ nước tương ứng.
2. **Mở kỳ & Ghi nhận chỉ số:** Nhân viên ghi chỉ số chốt số đo trên đồng hồ vào cuối kỳ. Lượng nước tiêu thụ được xác định bằng hiệu số giữa chỉ số cuối kỳ và chỉ số đầu kỳ ($Q = CS_{\text{cuối}} - CS_{\text{đầu}}$).
3. **Áp dụng biểu giá & Tính tiền:** Căn cứ vào nhóm khách hàng và biểu giá bậc thang đang có hiệu lực, hệ thống phân bổ lượng nước tiêu thụ vào từng bậc, nhân với đơn giá tương ứng, sau đó cộng thêm thuế VAT và phụ phí (nếu có).
4. **Lập hóa đơn & Thu tiền:** Xuất hóa đơn cho khách hàng, theo dõi hạn thanh toán, ghi nhận các lần thanh toán (đủ hoặc một phần) và cập nhật công nợ còn lại.
5. **Tổng hợp báo cáo:** Theo dõi doanh thu, sản lượng tiêu thụ và công nợ theo từng kỳ.

## 2.2. Yêu cầu chức năng và phi chức năng

### 2.2.1. Yêu cầu chức năng
1. **Quản lý tài khoản & phân quyền:** Hỗ trợ 5 nhóm vai trò (Quản trị viên, Nhân viên quản lý, Nhân viên ghi chỉ số, Nhân viên kế toán, Người quản lý).
2. **Quản lý khách hàng & đồng hồ:** Thêm, sửa, tìm kiếm, ngừng hoạt động và liên kết đồng hồ – khách hàng.
3. **Quản lý kỳ & ghi chỉ số:** Kiểm soát chỉ số không âm, $CS_{\text{cuối}} \ge CS_{\text{đầu}}$, không ghi trùng trong cùng một kỳ.
4. **Quản lý biểu giá:** Hỗ trợ cấu hình nhiều bậc tiêu thụ theo từng nhóm khách hàng, đảm bảo các bậc liên tục và không chồng chéo.
5. **Tính tiền & Lập hóa đơn:** Tự động tính tiền bậc thang, lưu chi tiết từng bậc, ngăn lập trùng hóa đơn cho cùng một bản ghi chỉ số.
6. **Thanh toán & Công nợ:** Hỗ trợ thanh toán nhiều lần cho một hóa đơn và tự động cập nhật trạng thái hóa đơn.
7. **Thống kê & Báo cáo:** Dashboard tổng quan và báo cáo doanh thu, sản lượng, công nợ.

### 2.2.2. Yêu cầu phi chức năng
- **Độ chính xác:** Phép tính tiền tệ chính xác, lưu trữ phân rã từng bậc để dễ đối soát.
- **Tính toàn vẹn:** Sử dụng giao dịch cơ sở dữ liệu (Transaction) cho các thao tác tạo hóa đơn và ghi nhận thanh toán; không xóa vật lý dữ liệu tài chính.
- **Bảo mật:** Mã hóa mật khẩu, xác thực bằng JWT và kiểm tra phân quyền trên từng API.
- **Tính dễ sử dụng:** Giao diện rõ ràng, hỗ trợ tìm kiếm, lọc dữ liệu và thông báo lỗi trực quan.

## 2.3. Mô hình hóa yêu cầu (Use Case & Activity Diagram)

Chi tiết sơ đồ và đặc tả được trình bày tại:
- Sơ đồ Use Case: [use-case-diagram.md](file:///d:/AqualBill/docs/diagrams/use-case/use-case-diagram.md)
- Sơ đồ Hoạt động (Activity Diagram): [activity-diagram.md](file:///d:/AqualBill/docs/diagrams/activity/activity-diagram.md)
- Tài liệu phân tích nghiệp vụ chi tiết: [business-analysis.md](file:///d:/AqualBill/docs/requirements/business-analysis.md)

## 2.4. Phân tích luồng dữ liệu và giao tiếp hệ thống

Hệ thống áp dụng kiến trúc 3 lớp (Presentation – Business Logic – Data Access) giao tiếp qua chuẩn RESTful API với định dạng JSON. Quy ước API và hướng dẫn tích hợp Frontend – Backend được chuẩn hóa tại [api-spec.md](file:///d:/AqualBill/docs/api/api-spec.md) và [frontend-backend-integration.md](file:///d:/AqualBill/docs/api/frontend-backend-integration.md).
