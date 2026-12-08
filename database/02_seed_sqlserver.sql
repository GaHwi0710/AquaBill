-- ============================================================================
-- AquaBill - Dữ liệu danh mục nền tảng (Production-Safe, Idempotent)
-- Lưu ý bảo mật:
--   - File này CHỈ nạp danh mục cốt lõi (roles, customer_types, system_settings).
--   - KHÔNG nạp tài khoản mật khẩu yếu mặc định (như 123456) hay dữ liệu giả.
--   - Sau khi triển khai mới, quản trị viên DB tạo tài khoản Admin ban đầu
--     với mật khẩu mạnh ngẫu nhiên và đặt must_change_password = 1.
--   - Để nạp dữ liệu mẫu phục vụ môi trường DEV / ĐÁNH GIÁ, xem:
--     database/dev/99_dev_reset_and_seed.sql
-- ============================================================================

USE AquaBill;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

-- 1. Vai trò chuẩn (RBAC)
IF NOT EXISTS (SELECT 1 FROM dbo.roles WHERE role_code = 'admin')
    INSERT INTO dbo.roles (role_code, role_name, description) VALUES ('admin', N'Quản trị hệ thống', N'Toàn quyền quản trị hệ thống, phân quyền, cấu hình và điều hành mọi nghiệp vụ');
IF NOT EXISTS (SELECT 1 FROM dbo.roles WHERE role_code = 'staff')
    INSERT INTO dbo.roles (role_code, role_name, description) VALUES ('staff', N'Nhân viên CSKH', N'Quản lý hồ sơ khách hàng, nhóm khách hàng và đồng hồ nước');
IF NOT EXISTS (SELECT 1 FROM dbo.roles WHERE role_code = 'reader')
    INSERT INTO dbo.roles (role_code, role_name, description) VALUES ('reader', N'Nhân viên ghi chỉ số', N'Ghi nhận và nhập chỉ số tiêu thụ nước định kỳ');
IF NOT EXISTS (SELECT 1 FROM dbo.roles WHERE role_code = 'accountant')
    INSERT INTO dbo.roles (role_code, role_name, description) VALUES ('accountant', N'Nhân viên kế toán', N'Soạn biểu giá, lập/phát hành phiếu báo/hóa đơn, thu tiền và thu nợ');
IF NOT EXISTS (SELECT 1 FROM dbo.roles WHERE role_code = 'manager')
    INSERT INTO dbo.roles (role_code, role_name, description) VALUES ('manager', N'Ban quản lý', N'Giám sát vận hành, phê duyệt Maker-Checker (biểu giá/hủy chứng từ) và xem báo cáo');
GO

-- 2. Nhóm khách hàng chuẩn
IF NOT EXISTS (SELECT 1 FROM dbo.customer_types WHERE type_code = 'SH')
    INSERT INTO dbo.customer_types (type_code, type_name, description) VALUES ('SH', N'Hộ sinh hoạt', N'Khách hàng sử dụng nước sinh hoạt gia đình');
IF NOT EXISTS (SELECT 1 FROM dbo.customer_types WHERE type_code = 'KD')
    INSERT INTO dbo.customer_types (type_code, type_name, description) VALUES ('KD', N'Kinh doanh dịch vụ', N'Nhà hàng, khách sạn, cửa hàng dịch vụ');
IF NOT EXISTS (SELECT 1 FROM dbo.customer_types WHERE type_code = 'SX')
    INSERT INTO dbo.customer_types (type_code, type_name, description) VALUES ('SX', N'Sản xuất công nghiệp', N'Nhà máy, xưởng sản xuất');
IF NOT EXISTS (SELECT 1 FROM dbo.customer_types WHERE type_code = 'HC')
    INSERT INTO dbo.customer_types (type_code, type_name, description) VALUES ('HC', N'Cơ quan hành chính', N'Trường học, bệnh viện, cơ quan nhà nước');
GO

-- 3. Cấu hình hệ thống mặc định trên DB
IF OBJECT_ID(N'dbo.system_settings', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.system_settings WHERE setting_key = 'companyName')
        INSERT INTO dbo.system_settings (setting_key, setting_value, description) VALUES ('companyName', N'CÔNG TY CẤP NƯỚC SẠCH AQUABILL', N'Tên đơn vị cấp nước');
    IF NOT EXISTS (SELECT 1 FROM dbo.system_settings WHERE setting_key = 'taxCode')
        INSERT INTO dbo.system_settings (setting_key, setting_value, description) VALUES ('taxCode', N'CHƯA CẬP NHẬT MST', N'Mã số thuế doanh nghiệp');
    IF NOT EXISTS (SELECT 1 FROM dbo.system_settings WHERE setting_key = 'hotline')
        INSERT INTO dbo.system_settings (setting_key, setting_value, description) VALUES ('hotline', N'1900-0000', N'Số tổng đài CSKH');
    IF NOT EXISTS (SELECT 1 FROM dbo.system_settings WHERE setting_key = 'address')
        INSERT INTO dbo.system_settings (setting_key, setting_value, description) VALUES ('address', N'Địa chỉ đơn vị cấp nước', N'Địa chỉ trụ sở');
    IF NOT EXISTS (SELECT 1 FROM dbo.system_settings WHERE setting_key = 'defaultVat')
        INSERT INTO dbo.system_settings (setting_key, setting_value, description) VALUES ('defaultVat', N'5', N'Thuế suất GTGT mặc định (%) - cần Kế toán xác nhận theo Luật 48/2024/QH15');
    IF NOT EXISTS (SELECT 1 FROM dbo.system_settings WHERE setting_key = 'defaultEnvFee')
        INSERT INTO dbo.system_settings (setting_key, setting_value, description) VALUES ('defaultEnvFee', N'10', N'Phí BVMT nước thải sinh hoạt mặc định (%) - NĐ 53/2020/NĐ-CP & HĐND tỉnh');
    IF NOT EXISTS (SELECT 1 FROM dbo.system_settings WHERE setting_key = 'dueDays')
        INSERT INTO dbo.system_settings (setting_key, setting_value, description) VALUES ('dueDays', N'15', N'Số ngày hạn thanh toán mặc định');
    IF NOT EXISTS (SELECT 1 FROM dbo.system_settings WHERE setting_key = 'anomalyThresholdMultiplier')
        INSERT INTO dbo.system_settings (setting_key, setting_value, description) VALUES ('anomalyThresholdMultiplier', N'2.5', N'Hệ số cảnh báo tiêu thụ bất thường so với trung bình các kỳ trước');
    IF NOT EXISTS (SELECT 1 FROM dbo.system_settings WHERE setting_key = 'enableAnomalyWarning')
        INSERT INTO dbo.system_settings (setting_key, setting_value, description) VALUES ('enableAnomalyWarning', N'true', N'Bật/tắt cảnh báo tiêu thụ bất thường khi ghi chỉ số');
    IF NOT EXISTS (SELECT 1 FROM dbo.system_settings WHERE setting_key = 'enableMakerChecker')
        INSERT INTO dbo.system_settings (setting_key, setting_value, description) VALUES ('enableMakerChecker', N'true', N'Bật kiểm soát 2 lớp (Maker-Checker) cho biểu giá & hủy chứng từ');
END
GO
