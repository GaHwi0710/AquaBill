# Sơ đồ Hoạt động (Activity Diagram) – Hệ thống AquaBill (WinForms .NET 4.8)

**Người thực hiện:** Ngô Gia Huy – Phân tích & Thiết kế sơ đồ hệ thống

![Sơ đồ Hoạt động Lập hóa đơn & Thanh toán](aquabill-activity-billing.png)

---

## 1. Activity Diagram – Luồng nghiệp vụ tổng quát (Ghi chỉ số → Tính tiền → Lập hóa đơn → Thanh toán)

```mermaid
flowchart TD
    Start([Bắt đầu]) --> A[Chọn kỳ ghi chỉ số & Đồng hồ trên ReadingsControl]
    A --> B[Nhập chỉ số đầu kỳ / cuối kỳ]
    B --> C{Chỉ số hợp lệ & chưa ghi trùng kỳ?}
    C -- Không --> B_Err[Hiển thị cảnh báo & Yêu cầu nhập lại]
    B_Err --> B
    C -- Hợp lệ --> D[Tính lượng tiêu thụ Q & Lưu vào meter_readings]
    D --> E[Cập nhật last_reading cho water_meters]
    E --> F[Xác định Nhóm KH & Biểu giá hiệu lực]
    F --> G[BillingCalculator.CalculateWaterBill: Bậc thang + VAT 5% + BVMT 10%]
    G --> H[Mở SqlTransaction: Lưu invoices + invoice_details]
    H --> I[Phát hành & In hóa đơn qua CrystalReportService]
    I --> J[Khách hàng thanh toán Tiền mặt / Chuyển khoản]
    J --> K[Gọi Stored Procedure dbo.sp_RecordPayment]
    K --> M{Đã trả đủ 100% tổng tiền hóa đơn?}
    M -- Một phần --> N[Trạng thái -> partial; Theo dõi nợ vw_DebtAging]
    M -- Trả đủ --> O[Trạng thái -> paid; Cập nhật vw_MonthlyRevenue]
    N --> End([Kết thúc])
    O --> End
```

---

## 2. Activity Diagram – Quản lý Biểu giá bậc thang (`TariffsControl`)

```mermaid
flowchart TD
    Start([Bắt đầu]) --> Input[Nhập thông tin biểu giá & danh sách bậc tiêu thụ]
    Input --> V1{Thông tin cơ bản hợp lệ?<br/>Mã, tên biểu giá, nhóm KH, ngày hiệu lực}
    V1 -- Không --> Err1[Hiển thị MessageBox cảnh báo nhập thiếu]
    Err1 --> End([Kết thúc])
    V1 -- Có --> V2{Các bậc liên tục, min_usage = max bậc trước, giá >= 0?}
    V2 -- Không --> Err2[Từ chối lưu: Bậc giá hở khoảng hoặc chồng chéo]
    Err2 --> End
    V2 -- Có --> Save[Lưu water_tariffs & tariff_tiers trong SqlTransaction]
    Save --> Sim[Mô phỏng thử 25 m³ = 166.750 đ ngay trên giao diện]
    Sim --> End
```

---

## 3. Activity Diagram – Lập Hóa đơn & Chống trùng (`InvoicesControl`)

```mermaid
flowchart TD
    Start([Bắt đầu]) --> Req[Chọn bản ghi meter_readings chưa lập hóa đơn]
    Req --> CheckDup{Kiểm tra UX_invoices_active_reading<br/>Đã tồn tại hóa đơn chưa hủy?}
    CheckDup -- Đã có --> E409[Từ chối lập trùng hóa đơn trên cùng kỳ/chỉ số]
    E409 --> End([Kết thúc])
    CheckDup -- Chưa có --> FindTariff{Tìm biểu giá active theo customer_type_id}
    FindTariff -- Không có --> E422[Cảnh báo chưa cấu hình biểu giá hiệu lực]
    E422 --> End
    FindTariff -- Có --> Calc[Chạy BillingCalculator & Xem trước chi tiết bậc]
    Calc --> Tx[Mở SqlTransaction: Insert invoices + invoice_details]
    Tx --> Print[Mở CrystalReportService.PreviewInvoice]
    Print --> End
```
