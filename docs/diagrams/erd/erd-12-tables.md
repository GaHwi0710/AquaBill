# Sơ đồ Thực thể Liên kết (ERD – 12 Bảng SQL Server 2022)

**Người thực hiện:** Ngô Gia Huy – Phân tích & Thiết kế sơ đồ hệ thống

![ERD 12 bảng AquaBill](aquabill-erd-12-tables.png)

## Danh sách 12 bảng dữ liệu chuẩn trong Database `AquaBill`

1. `roles` – Danh mục 5 vai trò phân quyền (`admin`, `staff`, `reader`, `accountant`, `manager`)
2. `users` – Tài khoản đăng nhập WinForms (`FK role_id -> roles.id`)
3. `customer_types` – 4 nhóm khách hàng (`SH`, `KD`, `SX`, `HC`)
4. `customers` – Hồ sơ khách hàng (`FK customer_type_id -> customer_types.id`)
5. `water_meters` – Đồng hồ nước (`FK customer_id -> customers.id`)
6. `billing_periods` – Kỳ tính tiền theo tháng (`open`, `closed`)
7. `meter_readings` – Chỉ số tiêu thụ theo kỳ (`FK water_meter_id`, `FK billing_period_id`, `FK recorded_by`, `UQ_meter_period`)
8. `water_tariffs` – Biểu giá áp dụng theo nhóm khách hàng (`FK customer_type_id`, `tax_rate`, `env_fee_rate`)
9. `tariff_tiers` – Chi tiết từng bậc giá lũy tiến (`FK tariff_id -> water_tariffs.id`, `ON DELETE CASCADE`)
10. `invoices` – Hóa đơn tiền nước (`FK customer_id`, `FK meter_reading_id`, `FK billing_period_id`, `FK tariff_id`, Filtered Index `UX_invoices_active_reading`)
11. `invoice_details` – Chi tiết phân rã tiền nước từng bậc (`FK invoice_id -> invoices.id`, `ON DELETE CASCADE`)
12. `payments` – Lịch sử giao dịch thu tiền (`FK invoice_id -> invoices.id`, `FK collected_by -> users.id`)
