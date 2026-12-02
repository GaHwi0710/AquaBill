# Sơ đồ Use Case – Hệ thống AquaBill (WinForms .NET 4.8)

**Người thực hiện:** Ngô Gia Huy – Phân tích & Thiết kế sơ đồ hệ thống

![Sơ đồ Ca sử dụng AquaBill](aquabill-use-case.png)

---

## 1. Sơ đồ Use Case Tổng quát (Mermaid)

```mermaid
flowchart LR
    Admin["Quản trị viên (Admin)"]
    Staff["Nhân viên QL & Ghi chỉ số"]
    Accountant["Nhân viên Kế toán"]
    Manager["Người quản lý (Manager)"]

    subgraph AquaBill ["Hệ thống AquaBill (.NET 4.8 WinForms)"]
        UC1(["Đăng nhập / Đăng xuất (DangNhap -> frmMain)"])
        UC2(["Quản lý tài khoản & Phân quyền (5 vai trò)"])
        UC3(["Cài đặt hệ thống (VAT, BVMT, Đơn vị)"])
        UC4(["Quản lý khách hàng & Nhóm khách hàng"])
        UC5(["Quản lý đồng hồ nước & Thay thế đồng hồ"])
        UC6(["Ghi chỉ số nước theo kỳ (Thường / Quay vòng)"])
        UC7(["Quản lý biểu giá bậc thang & Mô phỏng tính tiền"])
        UC8(["Tính tiền, Lập & Phát hành hóa đơn (Transaction)"])
        UC9(["Thanh toán (Đủ / Một phần) & Theo dõi công nợ"])
        UC10(["Thống kê Dashboard & In Crystal Reports 2022"])
    end

    Admin --> UC1
    Admin --> UC2
    Admin --> UC3
    Admin --> UC4
    Admin --> UC10

    Staff --> UC1
    Staff --> UC4
    Staff --> UC5
    Staff --> UC6

    Accountant --> UC1
    Accountant --> UC7
    Accountant --> UC8
    Accountant --> UC9
    Accountant --> UC10

    Manager --> UC1
    Manager --> UC10

    UC8 -.->|"<<uses>>"| UC6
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
