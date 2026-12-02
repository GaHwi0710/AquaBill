# Sơ đồ Use Case – Hệ thống AquaBill

**Người thực hiện:** Kiều Gia Huy – Technical Deputy  

---

## 1. Sơ đồ Use Case Tổng quát

```mermaid
flowchart LR
    Admin["Quản trị viên"]
    Staff["Nhân viên quản lý"]
    Reader["Nhân viên ghi chỉ số"]
    Accountant["Nhân viên kế toán"]
    Manager["Người quản lý"]

    subgraph AquaBill ["Hệ thống AquaBill"]
        UC1(["Đăng nhập / Quản lý tài khoản"])
        UC2(["Quản lý khách hàng"])
        UC3(["Quản lý đồng hồ nước"])
        UC4(["Quản lý kỳ ghi chỉ số"])
        UC5(["Ghi nhận chỉ số nước"])
        UC6(["Quản lý biểu giá nước"])
        UC7(["Tính tiền & Lập hóa đơn"])
        UC8(["Ghi nhận thanh toán & Công nợ"])
        UC9(["Xem thống kê & Báo cáo"])
    end

    Admin --> UC1
    Staff --> UC1
    Staff --> UC2
    Staff --> UC3

    Reader --> UC1
    Reader --> UC4
    Reader --> UC5

    Accountant --> UC1
    Accountant --> UC6
    Accountant --> UC7
    Accountant --> UC8

    Manager --> UC1
    Manager --> UC9
```

---

## 2. Đặc tả các Use Case nghiệp vụ trọng tâm (Biểu giá & Hóa đơn)

### UC6 – Quản lý biểu giá nước
- **Tác nhân chính:** Nhân viên kế toán (hoặc Quản trị viên).
- **Tiền điều kiện:** Người dùng đã đăng nhập với quyền hợp lệ.
- **Luồng chính:**
  1. Người dùng truy cập màn hình Quản lý biểu giá.
  2. Hệ thống hiển thị danh sách biểu giá theo nhóm khách hàng và trạng thái hiệu lực.
  3. Người dùng chọn "Thêm biểu giá mới", nhập tên biểu giá, nhóm khách hàng, ngày hiệu lực, thuế/phí và danh sách các bậc tiêu thụ (`min_usage`, `max_usage`, `unit_price`).
  4. Hệ thống kiểm tra tính hợp lệ của các bậc (liên tục, không trùng lặp, đơn giá >= 0).
  5. Hệ thống lưu biểu giá và các bậc vào `water_tariffs` và `tariff_tiers`.
- **Luồng ngoại lệ:**
  - Bậc tiêu thụ bị hở khoảng hoặc chồng chéo → Hệ thống từ chối và hiển thị thông báo lỗi.

### UC7 – Tính tiền & Lập hóa đơn
- **Tác nhân chính:** Nhân viên kế toán.
- **Tiền điều kiện:**
  - Đã có bản ghi chỉ số nước (`meter_readings`) hợp lệ cho kỳ cần lập hóa đơn.
  - Nhóm khách hàng đã có biểu giá đang hiệu lực.
- **Luồng chính:**
  1. Kế toán chọn bản ghi chỉ số (hoặc chọn kỳ để lập hóa đơn).
  2. Hệ thống lấy lượng nước tiêu thụ $Q$, loại khách hàng và biểu giá áp dụng.
  3. Hệ thống chạy thuật toán tính tiền bậc thang, tính thuế và phụ phí.
  4. Hệ thống hiển thị bản xem trước (hoặc lưu trực tiếp) gồm chi tiết từng bậc và tổng tiền.
  5. Hệ thống tạo hóa đơn (`invoices`) ở trạng thái `unpaid` cùng các dòng chi tiết (`invoice_details`).
- **Luồng ngoại lệ:**
  - Bản ghi chỉ số đã có hóa đơn trước đó → Hệ thống từ chối lập trùng.
  - Không tìm thấy biểu giá hiệu lực cho nhóm khách hàng → Hệ thống báo lỗi yêu cầu cấu hình biểu giá.

### UC8 – Ghi nhận thanh toán & Cập nhật công nợ
- **Tác nhân chính:** Nhân viên kế toán.
- **Tiền điều kiện:** Hóa đơn tồn tại và có trạng thái `unpaid`, `partial` hoặc `overdue`.
- **Luồng chính:**
  1. Kế toán chọn hóa đơn cần thanh toán và nhập số tiền, phương thức thanh toán (`cash`, `bank_transfer`), ghi chú.
  2. Hệ thống kiểm tra số tiền thanh toán > 0 và không vượt quá số tiền còn nợ.
  3. Hệ thống lưu giao dịch vào `payments`, cộng dồn `paid_amount` trên hóa đơn.
  4. Nếu `paid_amount == total_amount` → cập nhật trạng thái `paid`; ngược lại → `partial`.
