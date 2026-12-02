# Lưu đồ Thuật toán Tính tiền Nước Bậc thang (Flowchart) – AquaBill

**Người thực hiện:** Ngô Gia Huy – Phân tích & Thiết kế sơ đồ hệ thống

![Flowchart tính tiền nước bậc thang 25 m3 = 166.750 đ](aquabill-flowchart-billing.png)

## Minh họa kiểm chứng từ Seed Data SQL Server (`HD-202612-0101`)

- Khách hàng: `KH-001` – **Nguyễn Văn An** (Nhóm: `Hộ sinh hoạt`, Biểu giá: `BG-SH-2026`)
- Chỉ số đầu kỳ: `1.250 m³` | Chỉ số cuối kỳ: `1.275 m³` → Lượng tiêu thụ $Q = 25\text{ m}^3$
- Phân bổ bậc thang:
  - Bậc 1 (`0 - 10 m³`): `10 × 5.000 = 50.000 đ`
  - Bậc 2 (`Trên 10 - 20 m³`): `10 × 6.000 = 60.000 đ`
  - Bậc 3 (`Trên 20 - 30 m³`): `5 × 7.000 = 35.000 đ`
  - Bậc 4 (`Trên 30 m³`): `0 × 8.000 = 0 đ`
- Tiền nước trước thuế: `145.000 đ`
- Thuế VAT (5%): `7.250 đ`
- Phí BVMT (10%): `14.500 đ`
- **Tổng thanh toán:** **`166.750 đ`**
