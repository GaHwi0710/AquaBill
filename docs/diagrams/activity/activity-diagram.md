# Sơ đồ Hoạt động (Activity Diagram) – Hệ thống AquaBill

**Người thực hiện:** Kiều Gia Huy – Technical Deputy  

---

## 1. Activity Diagram – Luồng nghiệp vụ tổng quát (Ghi chỉ số → Hóa đơn → Thanh toán)

```mermaid
flowchart TD
    Start([Bắt đầu]) --> A[Chọn kỳ ghi chỉ số & Đồng hồ]
    A --> B[Nhập chỉ số cuối kỳ]
    B --> C{Chỉ số hợp lệ?<br/>CS_cuối >= CS_đầu & không trùng}
    C -- Không --> B_Err[Hiển thị lỗi & Yêu cầu nhập lại]
    B_Err --> B
    C -- Có --> D[Tính lượng tiêu thụ Q = CS_cuối - CS_đầu]
    D --> E[Lưu chỉ số nước]
    E --> F[Kế toán chọn lập hóa đơn]
    F --> G{Đã có hóa đơn cho chỉ số này?}
    G -- Có --> G_Err[Từ chối: Tránh lập trùng hóa đơn]
    G_Err --> End1([Kết thúc])
    G -- Không --> H[Lấy nhóm khách hàng & Biểu giá hiệu lực]
    H --> I{Có biểu giá phù hợp?}
    I -- Không --> I_Err[Báo lỗi thiếu cấu hình biểu giá]
    I_Err --> End1
    I -- Có --> J[Tính tiền nước theo bậc thang + Thuế + Phụ phí]
    J --> K[Lưu Hóa đơn & Chi tiết bậc giá]
    K --> L[Ghi nhận thanh toán từ khách hàng]
    L --> M{Đã thanh toán đủ?}
    M -- Một phần --> N[Cập nhật trạng thái: Thanh toán một phần]
    M -- Đủ --> O[Cập nhật trạng thái: Đã thanh toán]
    N --> P[Cập nhật công nợ & Thống kê]
    O --> P
    P --> End2([Kết thúc])
```

---

## 2. Activity Diagram – Quản lý Biểu giá nước (`POST /api/tariffs`)

```mermaid
flowchart TD
    Start([Bắt đầu]) --> Input[Nhập thông tin biểu giá & danh sách bậc]
    Input --> V1{Thông tin cơ bản hợp lệ?<br/>Tên, nhóm KH, ngày hiệu lực}
    V1 -- Không --> Err1[Trả về lỗi 400 Bad Request]
    Err1 --> End([Kết thúc])
    V1 -- Có --> V2{Các bậc tiêu thụ hợp lệ?<br/>Liên tục, không chồng chéo, giá >= 0}
    V2 -- Không --> Err2[Trả về lỗi 400: Bậc giá không hợp lệ]
    Err2 --> End
    V2 -- Có --> CheckActive{Đặt làm biểu giá đang áp dụng?}
    CheckActive -- Có --> Deactivate[Ngừng hiệu lực biểu giá cũ của cùng nhóm KH]
    CheckActive -- Không --> Save
    Deactivate --> Save[Lưu water_tariffs & tariff_tiers trong Transaction]
    Save --> Success[Trả về 201 Created + Dữ liệu biểu giá]
    Success --> End
```

---

## 3. Activity Diagram – Tính tiền & Lập hóa đơn (`POST /api/invoices`)

```mermaid
flowchart TD
    Start([Bắt đầu]) --> Req[Nhận meter_reading_id & due_date]
    Req --> FindReading{Tìm bản ghi chỉ số}
    FindReading -- Không thấy --> E404[Trả về 404 Not Found]
    E404 --> End([Kết thúc])
    FindReading -- Có --> CheckDup{Đã tồn tại hóa đơn<br/>chưa hủy cho chỉ số này?}
    CheckDup -- Có --> E409[Trả về 409 Conflict]
    E409 --> End
    CheckDup -- Không --> FindTariff{Tìm biểu giá hiệu lực<br/>theo loại khách hàng}
    FindTariff -- Không có --> E422[Trả về 422: Chưa có biểu giá]
    E422 --> End
    FindTariff -- Có --> Calc[Gọi thuật toán tính tiền bậc thang]
    Calc --> Tx[Mở DB Transaction: Lưu invoices + invoice_details]
    Tx --> Res[Trả về 201 Created + Chi tiết hóa đơn]
    Res --> End
```
