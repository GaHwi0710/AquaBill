-- ============================================================================
-- CẢNH BÁO: SCRIPT RESET VÀ NẠP DỮ LIỆU MẪU CHỈ DÀNH CHO MÔI TRƯỜNG DEV / TEST
-- KHÔNG BAO GIỜ CHẠY TRÊN CƠ SỞ DỮ LIỆU PRODUCTION!
-- Các tài khoản mẫu bên dưới đặt must_change_password = 1 và KHÔNG dùng cho
-- vận hành thực tế.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

-- Bảo vệ chống chạy nhầm lên DB thật
DECLARE @ConfirmDevReset BIT = 0; -- Phải chủ động đổi thành 1 khi chạy ở local dev
IF @ConfirmDevReset <> 1
BEGIN
    RAISERROR(N'BỊ CHẶN AN TOÀN: Đặt @ConfirmDevReset = 1 trong script nếu bạn chắc chắn đang ở môi trường DEV/TEST và muốn xóa toàn bộ dữ liệu hiện tại.', 16, 1);
    RETURN;
END
GO

IF OBJECT_ID(N'dbo.audit_logs', N'U') IS NOT NULL DELETE FROM dbo.audit_logs;
IF OBJECT_ID(N'dbo.payments', N'U') IS NOT NULL DELETE FROM dbo.payments;
IF OBJECT_ID(N'dbo.invoice_details', N'U') IS NOT NULL DELETE FROM dbo.invoice_details;
IF OBJECT_ID(N'dbo.invoices', N'U') IS NOT NULL DELETE FROM dbo.invoices;
IF OBJECT_ID(N'dbo.meter_replacements', N'U') IS NOT NULL DELETE FROM dbo.meter_replacements;
IF OBJECT_ID(N'dbo.meter_readings', N'U') IS NOT NULL DELETE FROM dbo.meter_readings;
IF OBJECT_ID(N'dbo.billing_periods', N'U') IS NOT NULL DELETE FROM dbo.billing_periods;
IF OBJECT_ID(N'dbo.tariff_tiers', N'U') IS NOT NULL DELETE FROM dbo.tariff_tiers;
IF OBJECT_ID(N'dbo.water_tariffs', N'U') IS NOT NULL DELETE FROM dbo.water_tariffs;
IF OBJECT_ID(N'dbo.water_meters', N'U') IS NOT NULL DELETE FROM dbo.water_meters;
IF OBJECT_ID(N'dbo.customers', N'U') IS NOT NULL DELETE FROM dbo.customers;
IF OBJECT_ID(N'dbo.system_settings', N'U') IS NOT NULL DELETE FROM dbo.system_settings;
IF OBJECT_ID(N'dbo.users', N'U') IS NOT NULL DELETE FROM dbo.users;
GO

-- Nạp lại roles & customer_types nếu trống
IF NOT EXISTS (SELECT 1 FROM dbo.roles WHERE id = 1)
BEGIN
    SET IDENTITY_INSERT dbo.roles ON;
    INSERT INTO dbo.roles (id, role_code, role_name, description) VALUES
    (1, 'admin',      N'Quản trị hệ thống',    N'Toàn quyền quản trị hệ thống, phân quyền, cấu hình và điều hành mọi nghiệp vụ'),
    (2, 'staff',      N'Nhân viên CSKH',       N'Quản lý hồ sơ khách hàng, nhóm khách hàng và đồng hồ nước'),
    (3, 'reader',     N'Nhân viên ghi chỉ số', N'Ghi nhận và nhập chỉ số tiêu thụ nước định kỳ'),
    (4, 'accountant', N'Nhân viên kế toán',   N'Soạn biểu giá, lập/phát hành chứng từ, thu tiền và thu nợ'),
    (5, 'manager',    N'Ban quản lý',         N'Giám sát vận hành, phê duyệt Maker-Checker và báo cáo');
    SET IDENTITY_INSERT dbo.roles OFF;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.customer_types WHERE id = 1)
BEGIN
    SET IDENTITY_INSERT dbo.customer_types ON;
    INSERT INTO dbo.customer_types (id, type_code, type_name, description) VALUES
    (1, 'SH', N'Hộ sinh hoạt',         N'Khách hàng sử dụng nước sinh hoạt gia đình'),
    (2, 'KD', N'Kinh doanh dịch vụ',   N'Nhà hàng, khách sạn, cửa hàng dịch vụ'),
    (3, 'SX', N'Sản xuất công nghiệp', N'Nhà máy, xưởng sản xuất'),
    (4, 'HC', N'Cơ quan hành chính',   N'Trường học, bệnh viện, cơ quan nhà nước');
    SET IDENTITY_INSERT dbo.customer_types OFF;
END
GO

-- Tài khoản DEV/TEST nội bộ (mật khẩu tạm cho mục đích demo cục bộ; ép đổi ngay khi đăng nhập nếu bật kiểm tra)
DECLARE @DevHash VARCHAR(255) = 'SHA256:' + LOWER(CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', N'AquaBill@2026:DevOnly#2026'), 2));

SET IDENTITY_INSERT dbo.users ON;
INSERT INTO dbo.users (id, username, password_hash, full_name, email, role_id, status, must_change_password) VALUES
(1, 'dev_accountant', @DevHash, N'Kế toán mẫu (Dev)',       'accountant.dev@example.local', 4, 'active', 1),
(2, 'dev_admin',      @DevHash, N'Quản trị mẫu (Dev)',      'admin.dev@example.local',      1, 'active', 1),
(3, 'dev_manager',    @DevHash, N'Quản lý mẫu (Dev)',       'manager.dev@example.local',    5, 'active', 1),
(4, 'dev_staff',      @DevHash, N'CSKH mẫu (Dev)',          'staff.dev@example.local',      2, 'active', 1),
(5, 'dev_reader',     @DevHash, N'Ghi chỉ số mẫu (Dev)',    'reader.dev@example.local',     3, 'active', 1);
SET IDENTITY_INSERT dbo.users OFF;
GO

SET IDENTITY_INSERT dbo.customers ON;
INSERT INTO dbo.customers (id, customer_code, full_name, phone, email, address, tax_code, citizen_id, customer_type_id, registered_at, status) VALUES
(1, 'KH-001', N'Nguyễn Văn An',            '0912345601', 'an.nguyen@example.local',         N'Số 12 Phố Huế, Hai Bà Trưng, Hà Nội',     NULL,         '001090000001', 1, '2024-03-15', 'active'),
(2, 'KH-002', N'Trần Thị Bích Ngọc',       '0987654302', 'ngoc.tran@example.local',         N'45 Nguyễn Trãi, Thanh Xuân, Hà Nội',       NULL,         '001192000002', 1, '2024-05-10', 'active'),
(3, 'KH-003', N'Nhà hàng Sen Việt',        '0904112233', 'ketoan@senviet.example.local',    N'88 Trần Duy Hưng, Cầu Giấy, Hà Nội',       '0109998881', NULL,           2, '2024-06-22', 'active'),
(4, 'KH-004', N'Phạm Minh Tuấn',           '0936889900', 'tuan.pham@example.local',         N'19 Láng Hạ, Đống Đa, Hà Nội',              NULL,         '001088000004', 1, '2025-01-08', 'active'),
(5, 'KH-005', N'Xưởng In Hoàn Kiếm',       '0915778899', 'inhoankiem@example.local',        N'KCN Vĩnh Tuy, Hoàng Mai, Hà Nội',          '0107776665', NULL,           3, '2024-09-01', 'active'),
(6, 'KH-006', N'Trường Tiểu học Kim Liên', '0243852110', 'vanphong@kimlien.example.local',  N'14 Hoàng Tích Trí, Đống Đa, Hà Nội',       '0105554443', NULL,           4, '2023-11-20', 'active'),
(7, 'KH-007', N'Lê Hoàng Nam',             '0977334455', 'nam.le@example.local',            N'102 Giải Phóng, Hai Bà Trưng, Hà Nội',     NULL,         NULL,           1, '2025-02-14', 'inactive'),
(8, 'KH-008', N'Khách sạn Thăng Long',     '0902556677', 'finance@thanglong.example.local', N'27 Lý Thường Kiệt, Hoàn Kiếm, Hà Nội',     '0103332221', NULL,           2, '2024-04-03', 'active');
SET IDENTITY_INSERT dbo.customers OFF;
GO

SET IDENTITY_INSERT dbo.water_meters ON;
INSERT INTO dbo.water_meters (id, meter_code, serial_number, customer_id, installed_at, initial_reading, last_reading, status, note) VALUES
(1, 'DH-1001', 'SN-VN-2024-001', 1, '2024-03-16',   0.00, 1275.00, 'active', N'Đồng hồ cơ DN15'),
(2, 'DH-1002', 'SN-VN-2024-002', 2, '2024-05-11',  10.00,  518.00, 'active', N'Đồng hồ cơ DN15'),
(3, 'DH-1003', 'SN-VN-2024-003', 3, '2024-06-23',   0.00, 2480.00, 'active', N'Đồng hồ lưu lượng lớn DN25'),
(4, 'DH-1004', 'SN-VN-2025-004', 4, '2025-01-09',   0.00,  432.00, 'active', N'Vị trí hộp kỹ thuật tầng 1'),
(5, 'DH-1005', 'SN-VN-2024-005', 5, '2024-09-02', 100.00, 5120.00, 'active', N'Đồng hồ công nghiệp DN40'),
(6, 'DH-1006', 'SN-VN-2023-006', 6, '2023-11-21',   0.00, 3890.00, 'active', N'Kiểm định định kỳ 12/2025'),
(7, 'DH-1007', 'SN-VN-2025-007', 7, '2025-02-15',   0.00,  140.00, 'broken', N'Chờ thay mới đồng hồ'),
(8, 'DH-1008', 'SN-VN-2024-008', 8, '2024-04-04',   0.00, 6410.00, 'active', N'Đồng hồ DN32');
SET IDENTITY_INSERT dbo.water_meters OFF;
GO

SET IDENTITY_INSERT dbo.billing_periods ON;
INSERT INTO dbo.billing_periods (id, period_code, period_name, start_date, end_date, status) VALUES
(1, '11/2026', N'Kỳ tháng 11/2026', '2026-11-01', '2026-11-30', 'closed'),
(2, '12/2026', N'Kỳ tháng 12/2026', '2026-12-01', '2026-12-31', 'open');
SET IDENTITY_INSERT dbo.billing_periods OFF;
GO

SET IDENTITY_INSERT dbo.water_tariffs ON;
INSERT INTO dbo.water_tariffs (id, tariff_code, tariff_name, customer_type_id, tax_rate, env_fee_rate, effective_from, effective_to, status, approval_status, created_by, approved_by, approved_at) VALUES
(1, 'BG-SH-2026', N'Biểu giá nước sinh hoạt 2026',       1, 0.0500, 0.1000, '2026-01-01', NULL, 'active', 'approved', 1, 3, SYSDATETIME()),
(2, 'BG-KD-2026', N'Biểu giá kinh doanh dịch vụ 2026',   2, 0.0500, 0.1000, '2026-01-01', NULL, 'active', 'approved', 1, 3, SYSDATETIME()),
(3, 'BG-SX-2026', N'Biểu giá sản xuất công nghiệp 2026', 3, 0.0500, 0.0000, '2026-01-01', NULL, 'active', 'approved', 1, 3, SYSDATETIME()),
(4, 'BG-HC-2026', N'Biểu giá cơ quan hành chính 2026',   4, 0.0500, 0.1000, '2026-01-01', NULL, 'active', 'approved', 1, 3, SYSDATETIME());
SET IDENTITY_INSERT dbo.water_tariffs OFF;
GO

INSERT INTO dbo.tariff_tiers (tariff_id, tier_order, min_usage, max_usage, unit_price) VALUES
(1, 1,   0.00,  10.00,  5000.00),
(1, 2,  10.00,  20.00,  6000.00),
(1, 3,  20.00,  30.00,  7000.00),
(1, 4,  30.00,  NULL,   8000.00),
(2, 1,   0.00,  50.00, 12000.00),
(2, 2,  50.00,  NULL,  15000.00),
(3, 1,   0.00, 100.00,  9500.00),
(3, 2, 100.00,  NULL,  11500.00),
(4, 1,   0.00,  NULL,   8500.00);
GO

SET IDENTITY_INSERT dbo.meter_readings ON;
INSERT INTO dbo.meter_readings (id, water_meter_id, billing_period_id, previous_reading, current_reading, replacement_old_consumption, consumption, reading_type, meter_max_scale, reading_date, recorded_by, note, is_voided) VALUES
( 9, 8, 1, 6100.00, 6250.00, 0.00, 150.00, 'normal', NULL, '2026-11-30', 5, N'Kỳ 11/2026', 0),
(12, 1, 2, 1250.00, 1275.00, 0.00,  25.00, 'normal', NULL, '2026-12-01', 5, N'Bình thường', 0),
(13, 2, 2,  500.00,  518.00, 0.00,  18.00, 'normal', NULL, '2026-12-01', 5, N'', 0),
(14, 3, 2, 2395.00, 2480.00, 0.00,  85.00, 'normal', NULL, '2026-12-01', 5, N'', 0),
(15, 4, 2,  410.00,  432.00, 0.00,  22.00, 'normal', NULL, '2026-12-02', 5, N'Chờ lập chứng từ', 0),
(16, 5, 2, 4980.00, 5120.00, 0.00, 140.00, 'normal', NULL, '2026-12-02', 5, N'', 0),
(17, 8, 2, 6250.00, 6410.00, 0.00, 160.00, 'normal', NULL, '2026-12-02', 5, N'Chờ lập chứng từ', 0);
SET IDENTITY_INSERT dbo.meter_readings OFF;
GO
