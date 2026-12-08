-- ============================================================================
-- AquaBill - Phân quyền tối thiểu cho tài khoản ứng dụng SQL Server (Least Privilege)
-- Khuyến nghị: Ứng dụng KHÔNG kết nối bằng quyền sa hoặc db_owner trong vận hành thực tế.
-- Tài khoản ứng dụng chỉ thuộc role db_aquabill_app, KHÔNG được phép DDL, DROP,
-- TRUNCATE hay DELETE trực tiếp trên audit_logs / invoices / payments / meter_readings.
-- ============================================================================

USE AquaBill;
GO

IF DATABASE_PRINCIPAL_ID(N'db_aquabill_app') IS NULL
BEGIN
    CREATE ROLE db_aquabill_app AUTHORIZATION dbo;
END
GO

-- Quyền đọc thông tin khả năng lược đồ & phiên bản migration
GRANT SELECT ON dbo.schema_migrations TO db_aquabill_app;

-- Quyền thao tác dữ liệu nghiệp vụ tối thiểu theo bảng
GRANT SELECT, INSERT, UPDATE ON dbo.roles TO db_aquabill_app;
GRANT SELECT, INSERT, UPDATE ON dbo.users TO db_aquabill_app;
GRANT SELECT, INSERT, UPDATE ON dbo.customer_types TO db_aquabill_app;
GRANT SELECT, INSERT, UPDATE ON dbo.customers TO db_aquabill_app;
GRANT SELECT, INSERT, UPDATE ON dbo.water_meters TO db_aquabill_app;
GRANT SELECT, INSERT, UPDATE ON dbo.meter_replacements TO db_aquabill_app;
GRANT SELECT, INSERT, UPDATE ON dbo.billing_periods TO db_aquabill_app;
GRANT SELECT, INSERT, UPDATE ON dbo.meter_readings TO db_aquabill_app;
GRANT SELECT, INSERT, UPDATE ON dbo.water_tariffs TO db_aquabill_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.tariff_tiers TO db_aquabill_app; -- chỉ xóa bậc giá khi cập nhật biểu giá chưa dùng
GRANT SELECT, INSERT, UPDATE ON dbo.invoices TO db_aquabill_app;
GRANT SELECT, INSERT ON dbo.invoice_details TO db_aquabill_app;
GRANT SELECT, INSERT ON dbo.payments TO db_aquabill_app;
GRANT SELECT, INSERT, UPDATE ON dbo.system_settings TO db_aquabill_app;
GRANT SELECT, INSERT ON dbo.audit_logs TO db_aquabill_app;

-- Quyền xem view & thực thi stored procedure / sequence
GRANT SELECT ON dbo.vw_InvoiceSummary TO db_aquabill_app;
GRANT SELECT ON dbo.vw_InvoicePrint TO db_aquabill_app;
GRANT SELECT ON dbo.vw_DebtAging TO db_aquabill_app;
GRANT SELECT ON dbo.vw_MonthlyRevenue TO db_aquabill_app;
GRANT EXECUTE ON dbo.sp_RecordPayment TO db_aquabill_app;
GRANT UPDATE ON OBJECT::dbo.seq_invoice_code TO db_aquabill_app;
GRANT UPDATE ON OBJECT::dbo.seq_payment_tx_code TO db_aquabill_app;

-- Chặn xóa lịch sử tài chính & audit log ở tầng DB
DENY DELETE, UPDATE ON dbo.audit_logs TO db_aquabill_app;
DENY DELETE ON dbo.payments TO db_aquabill_app;
DENY DELETE ON dbo.invoices TO db_aquabill_app;
DENY DELETE ON dbo.invoice_details TO db_aquabill_app;
DENY DELETE ON dbo.meter_readings TO db_aquabill_app;
DENY DELETE, UPDATE, INSERT ON dbo.schema_migrations TO db_aquabill_app;
GO

/*
-- ============================================================================
-- GÁN QUYỀN TỐI THIỂU KHỚP VỚI PHƯƠNG THỨC XÁC THỰC TRONG App.config
-- ============================================================================
-- Cách 1 (KHUYẾN NGHỊ - Khớp mặc định Integrated Security=True trong App.config):
--   Tạo Login Windows/Domain cho nhóm người dùng vận hành (KHÔNG cấp sysadmin/db_owner
--   vì sysadmin sẽ bỏ qua các lệnh DENY ở trên):
--
--   CREATE LOGIN [DOMAIN\AquaBill_Operators] FROM WINDOWS;
--   USE AquaBill;
--   CREATE USER [DOMAIN\AquaBill_Operators] FOR LOGIN [DOMAIN\AquaBill_Operators];
--   ALTER ROLE db_aquabill_app ADD MEMBER [DOMAIN\AquaBill_Operators];
--
-- Cách 2 (Khi triển khai LAN không dùng Active Directory Domain):
--   Chuyển App.config từ Integrated Security=True sang
--   User ID=aquabill_svc;Password=<MẬT_KHẨU>;Encrypt=True;TrustServerCertificate=False;
--   rồi bật DPAPI trong Cài đặt hệ thống:
--
--   CREATE LOGIN [aquabill_svc] WITH PASSWORD = N'<MẬT_KHẨU_MẠNH_ÍT_NHẤT_16_KÝ_TỰ>', CHECK_POLICY = ON, CHECK_EXPIRATION = ON;
--   USE AquaBill;
--   CREATE USER [aquabill_svc] FOR LOGIN [aquabill_svc];
--   ALTER ROLE db_aquabill_app ADD MEMBER [aquabill_svc];
*/
