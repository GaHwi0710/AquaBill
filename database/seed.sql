-- =============================================================================
-- AquaBill – Synchronized Seed Data (100% aligned with Backend memoryStore)
-- =============================================================================

USE aqua_bill;

INSERT INTO roles (id, code, name, description) VALUES
  (1, 'admin', 'Quản trị viên', 'Quản lý tài khoản, phân quyền và cấu hình hệ thống'),
  (2, 'staff', 'Nhân viên quản lý', 'Quản lý khách hàng và đồng hồ nước'),
  (3, 'reader', 'Nhân viên ghi chỉ số', 'Ghi nhận chỉ số đồng hồ nước theo kỳ'),
  (4, 'accountant', 'Nhân viên kế toán', 'Quản lý biểu giá, lập hóa đơn và thanh toán'),
  (5, 'manager', 'Người quản lý', 'Theo dõi thống kê doanh thu và công nợ');

-- Real bcrypt hash for password '123456'
INSERT INTO users (id, username, password_hash, full_name, email, role_id, status) VALUES
  (1, 'ngogiahuy', '$2b$10$kWYH.hSg7wXjbWzbbRCcbuZ/2wbr0f9cqc6jJDV20Dl.RFzmURc4O', 'Ngô Gia Huy', 'huy.ngo@aquabill.vn', 1, 'active'),
  (2, 'kieugiahuy', '$2b$10$kWYH.hSg7wXjbWzbbRCcbuZ/2wbr0f9cqc6jJDV20Dl.RFzmURc4O', 'Kiều Gia Huy', 'kieugiahuy0710@gmail.com', 4, 'active'),
  (3, 'nguyenduyan', '$2b$10$kWYH.hSg7wXjbWzbbRCcbuZ/2wbr0f9cqc6jJDV20Dl.RFzmURc4O', 'Nguyễn Duy An', 'an.nguyen@aquabill.vn', 5, 'active'),
  (4, 'nguyentrungduc', '$2b$10$kWYH.hSg7wXjbWzbbRCcbuZ/2wbr0f9cqc6jJDV20Dl.RFzmURc4O', 'Nguyễn Trung Đức', 'duc.nguyen@aquabill.vn', 2, 'active'),
  (5, 'dinhtiendat', '$2b$10$kWYH.hSg7wXjbWzbbRCcbuZ/2wbr0f9cqc6jJDV20Dl.RFzmURc4O', 'Đinh Tiến Đạt', 'dat.dinh@aquabill.vn', 3, 'active');

INSERT INTO customer_types (id, code, name, description) VALUES
  (1, 'SH', 'Hộ sinh hoạt', 'Khách hàng sử dụng nước sinh hoạt hộ gia đình'),
  (2, 'KD', 'Kinh doanh dịch vụ', 'Nhà hàng, khách sạn, cửa hàng dịch vụ'),
  (3, 'SX', 'Sản xuất công nghiệp', 'Nhà máy, xưởng sản xuất'),
  (4, 'HC', 'Cơ quan hành chính', 'Trường học, bệnh viện, cơ quan nhà nước');

INSERT INTO customers (id, customer_code, full_name, phone, email, address, customer_type_id, registered_at, status) VALUES
  (1, 'KH-001', 'Nguyễn Văn An', '0912345601', 'an.nguyen@gmail.com', 'Số 12 Phố Huế, Hai Bà Trưng, Hà Nội', 1, '2024-03-15', 'active'),
  (2, 'KH-002', 'Trần Thị Bích Ngọc', '0987654302', 'ngoc.tran@gmail.com', '45 Nguyễn Trãi, Thanh Xuân, Hà Nội', 1, '2024-05-10', 'active'),
  (3, 'KH-003', 'Nhà hàng Sen Việt', '0904112233', 'ketoan@senviet.vn', '88 Trần Duy Hưng, Cầu Giấy, Hà Nội', 2, '2024-06-22', 'active'),
  (4, 'KH-004', 'Phạm Minh Tuấn', '0936889900', 'tuan.pham@outlook.com', '19 Láng Hạ, Đống Đa, Hà Nội', 1, '2025-01-08', 'active'),
  (5, 'KH-005', 'Xưởng In Hoàn Kiếm', '0915778899', 'inhoankiem@company.vn', 'KCN Vĩnh Tuy, Hoàng Mai, Hà Nội', 3, '2024-09-01', 'active'),
  (6, 'KH-006', 'Trường Tiểu học Kim Liên', '0243852110', 'vanphong@kimlien.edu.vn', '14 Hoàng Tích Trí, Đống Đa, Hà Nội', 4, '2023-11-20', 'active'),
  (7, 'KH-007', 'Lê Hoàng Nam', '0977334455', 'nam.le@gmail.com', '102 Giải Phóng, Hai Bà Trưng, Hà Nội', 1, '2025-02-14', 'inactive'),
  (8, 'KH-008', 'Khách sạn Thăng Long', '0902556677', 'finance@thanglonghotel.vn', '27 Lý Thường Kiệt, Hoàn Kiếm, Hà Nội', 2, '2024-04-03', 'active');

INSERT INTO water_meters (id, meter_code, serial_number, customer_id, installed_at, initial_reading, last_reading, status, note) VALUES
  (1, 'DH-1001', 'SN-VN-2024-001', 1, '2024-03-16', 0.00, 1275.00, 'active', 'Đồng hồ cơ DN15'),
  (2, 'DH-1002', 'SN-VN-2024-002', 2, '2024-05-11', 10.00, 518.00, 'active', 'Đồng hồ cơ DN15'),
  (3, 'DH-1003', 'SN-VN-2024-003', 3, '2024-06-23', 0.00, 2480.00, 'active', 'Đồng hồ lưu lượng lớn DN25'),
  (4, 'DH-1004', 'SN-VN-2025-004', 4, '2025-01-09', 0.00, 432.00, 'active', 'Vị trí hộp kỹ thuật tầng 1'),
  (5, 'DH-1005', 'SN-VN-2024-005', 5, '2024-09-02', 100.00, 5120.00, 'active', 'Đồng hồ công nghiệp DN40'),
  (6, 'DH-1006', 'SN-VN-2023-006', 6, '2023-11-21', 0.00, 3890.00, 'active', 'Kiểm định định kỳ 12/2025'),
  (7, 'DH-1007', 'SN-VN-2025-007', 7, '2025-02-15', 0.00, 140.00, 'broken', 'Chờ thay mới đồng hồ'),
  (8, 'DH-1008', 'SN-VN-2024-008', 8, '2024-04-04', 0.00, 6410.00, 'active', 'Đồng hồ DN32');

INSERT INTO billing_periods (id, period_code, period_name, start_date, end_date, status) VALUES
  (1, '11/2026', 'Kỳ tháng 11/2026', '2026-11-01', '2026-11-30', 'closed'),
  (2, '12/2026', 'Kỳ tháng 12/2026', '2026-12-01', '2026-12-31', 'open');

INSERT INTO water_tariffs (id, code, name, customer_type_id, tax_rate, env_fee_rate, effective_from, effective_to, status) VALUES
  (1, 'BG-SH-2026', 'Biểu giá nước sinh hoạt 2026', 1, 0.0500, 0.1000, '2026-01-01', NULL, 'active'),
  (2, 'BG-KD-2026', 'Biểu giá kinh doanh dịch vụ 2026', 2, 0.0500, 0.1000, '2026-01-01', NULL, 'active'),
  (3, 'BG-SX-2026', 'Biểu giá sản xuất công nghiệp 2026', 3, 0.0500, 0.1000, '2026-01-01', NULL, 'active'),
  (4, 'BG-HC-2026', 'Biểu giá cơ quan hành chính 2026', 4, 0.0500, 0.1000, '2026-01-01', NULL, 'active');

INSERT INTO tariff_tiers (tariff_id, tier_order, min_usage, max_usage, unit_price) VALUES
  (1, 1, 0.00, 10.00, 5000.00),
  (1, 2, 10.00, 20.00, 6000.00),
  (1, 3, 20.00, 30.00, 7000.00),
  (1, 4, 30.00, NULL, 8000.00),
  (2, 1, 0.00, 50.00, 12000.00),
  (2, 2, 50.00, NULL, 15000.00),
  (3, 1, 0.00, 100.00, 9500.00),
  (3, 2, 100.00, NULL, 11500.00),
  (4, 1, 0.00, NULL, 8500.00);

INSERT INTO meter_readings (id, water_meter_id, billing_period_id, previous_reading, current_reading, consumption, reading_type, reading_date, recorded_by, note) VALUES
  (9, 8, 1, 6100.00, 6250.00, 150.00, 'normal', '2026-11-30', 5, 'Kỳ 11/2026'),
  (12, 1, 2, 1250.00, 1275.00, 25.00, 'normal', '2026-12-01', 5, 'Bình thường'),
  (13, 2, 2, 500.00, 518.00, 18.00, 'normal', '2026-12-01', 5, NULL),
  (14, 3, 2, 2395.00, 2480.00, 85.00, 'normal', '2026-12-01', 5, NULL),
  (15, 4, 2, 410.00, 432.00, 22.00, 'normal', '2026-12-02', 5, 'Chờ lập hóa đơn'),
  (16, 5, 2, 4980.00, 5120.00, 140.00, 'normal', '2026-12-02', 5, NULL),
  (17, 8, 2, 6250.00, 6410.00, 160.00, 'normal', '2026-12-02', 5, 'Chờ lập hóa đơn');

INSERT INTO invoices (
  id, invoice_code, customer_id, meter_reading_id, billing_period_id, tariff_id,
  previous_reading, current_reading, consumption,
  water_amount, tax_amount, env_fee_amount, total_amount, paid_amount,
  issue_date, due_date, status, note
) VALUES
  (101, 'HD-202612-0101', 1, 12, 2, 1, 1250.00, 1275.00, 25.00, 145000.00, 7250.00, 14500.00, 166750.00, 166750.00, '2026-12-01', '2026-12-15', 'paid', 'Đã thanh toán đủ'),
  (102, 'HD-202612-0102', 2, 13, 2, 1, 500.00, 518.00, 18.00, 98000.00, 4900.00, 9800.00, 112700.00, 50000.00, '2026-12-01', '2026-12-15', 'partial', 'Thanh toán một phần'),
  (103, 'HD-202612-0103', 3, 14, 2, 2, 2395.00, 2480.00, 85.00, 1125000.00, 56250.00, 112500.00, 1293750.00, 0.00, '2026-12-01', '2026-12-15', 'unpaid', NULL),
  (104, 'HD-202612-0104', 5, 16, 2, 3, 4980.00, 5120.00, 140.00, 1410000.00, 70500.00, 141000.00, 1621500.00, 1621500.00, '2026-12-02', '2026-12-16', 'paid', 'Thanh toán đủ'),
  (105, 'HD-202611-0098', 8, 9, 1, 2, 6100.00, 6250.00, 150.00, 2100000.00, 105000.00, 210000.00, 2415000.00, 0.00, '2026-11-02', '2026-11-18', 'overdue', 'Quá hạn thanh toán');

INSERT INTO invoice_details (invoice_id, tier_order, range_label, quantity, unit_price, amount) VALUES
  (101, 1, '0 - 10 m³', 10.00, 5000.00, 50000.00),
  (101, 2, 'Trên 10 - 20 m³', 10.00, 6000.00, 60000.00),
  (101, 3, 'Trên 20 - 30 m³', 5.00, 7000.00, 35000.00),
  (102, 1, '0 - 10 m³', 10.00, 5000.00, 50000.00),
  (102, 2, 'Trên 10 - 20 m³', 8.00, 6000.00, 48000.00),
  (103, 1, '0 - 50 m³', 50.00, 12000.00, 600000.00),
  (103, 2, 'Trên 50 m³', 35.00, 15000.00, 525000.00),
  (104, 1, '0 - 100 m³', 100.00, 9500.00, 950000.00),
  (104, 2, 'Trên 100 m³', 40.00, 11500.00, 460000.00),
  (105, 1, '0 - 50 m³', 50.00, 12000.00, 600000.00),
  (105, 2, 'Trên 50 m³', 100.00, 15000.00, 1500000.00);

INSERT INTO payments (id, transaction_code, invoice_id, amount, payment_method, paid_at, collected_by, note) VALUES
  (1, 'GD-202612-001', 101, 166750.00, 'bank_transfer', '2026-12-02 09:15:00', 2, 'Chuyển khoản Vietcombank'),
  (2, 'GD-202612-002', 102, 50000.00, 'cash', '2026-12-02 10:30:00', 2, 'Đặt cọc một phần tại quầy'),
  (3, 'GD-202612-003', 104, 1621500.00, 'bank_transfer', '2026-12-02 14:20:00', 2, 'Thanh toán đủ qua UNC');

INSERT INTO system_settings (setting_key, setting_value, updated_by) VALUES
  ('companyName', 'Công ty Cấp nước Sạch AquaBill Hà Nội', 1),
  ('taxCode', '0109876543', 1),
  ('hotline', '1900 6868', 1),
  ('address', 'Số 10 Nguyễn Văn Huyên, Cầu Giấy, Hà Nội', 1),
  ('defaultVat', '5', 1),
  ('defaultEnvFee', '10', 1),
  ('dueDays', '15', 1),
  ('anomalyThresholdMultiplier', '2.5', 1);

INSERT INTO activity_logs (actor_name, action, entity_type, entity_id) VALUES
  ('Kiều Gia Huy', 'Lập hóa đơn HD-202612-0104 cho Xưởng In Hoàn Kiếm', 'invoice', 104),
  ('Kiều Gia Huy', 'Ghi nhận thanh toán 1.621.500 đ qua chuyển khoản', 'payment', 3),
  ('Đinh Tiến Đạt', 'Chốt chỉ số đồng hồ DH-1008 (160 m³)', 'reading', 17),
  ('Kiều Gia Huy', 'Cập nhật biểu giá nước sinh hoạt 2026 (BG-SH-2026)', 'tariff', 1);
