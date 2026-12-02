-- =============================================================================
-- AquaBill - SQL Server 2022 Express / SSMS 2022 Database Schema
-- Project: Water Billing & Management System (.NET Framework 4.8 + SQL Server)
-- =============================================================================

IF DB_ID(N'AquaBill') IS NULL
BEGIN
    CREATE DATABASE AquaBill;
END
GO

USE AquaBill;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Drop existing tables in dependency order for clean re-initialization
IF OBJECT_ID(N'dbo.activity_logs', N'U') IS NOT NULL DROP TABLE dbo.activity_logs;
IF OBJECT_ID(N'dbo.system_settings', N'U') IS NOT NULL DROP TABLE dbo.system_settings;
IF OBJECT_ID(N'dbo.payments', N'U') IS NOT NULL DROP TABLE dbo.payments;
IF OBJECT_ID(N'dbo.invoice_details', N'U') IS NOT NULL DROP TABLE dbo.invoice_details;
IF OBJECT_ID(N'dbo.invoices', N'U') IS NOT NULL DROP TABLE dbo.invoices;
IF OBJECT_ID(N'dbo.tariff_tiers', N'U') IS NOT NULL DROP TABLE dbo.tariff_tiers;
IF OBJECT_ID(N'dbo.water_tariffs', N'U') IS NOT NULL DROP TABLE dbo.water_tariffs;
IF OBJECT_ID(N'dbo.meter_readings', N'U') IS NOT NULL DROP TABLE dbo.meter_readings;
IF OBJECT_ID(N'dbo.billing_periods', N'U') IS NOT NULL DROP TABLE dbo.billing_periods;
IF OBJECT_ID(N'dbo.meter_replacements', N'U') IS NOT NULL DROP TABLE dbo.meter_replacements;
IF OBJECT_ID(N'dbo.water_meters', N'U') IS NOT NULL DROP TABLE dbo.water_meters;
IF OBJECT_ID(N'dbo.customers', N'U') IS NOT NULL DROP TABLE dbo.customers;
IF OBJECT_ID(N'dbo.customer_types', N'U') IS NOT NULL DROP TABLE dbo.customer_types;
IF OBJECT_ID(N'dbo.users', N'U') IS NOT NULL DROP TABLE dbo.users;
IF OBJECT_ID(N'dbo.roles', N'U') IS NOT NULL DROP TABLE dbo.roles;
GO

-- 1. Roles
CREATE TABLE dbo.roles (
    id          INT IDENTITY(1,1) PRIMARY KEY,
    role_code   VARCHAR(30)   NOT NULL UNIQUE,
    role_name   NVARCHAR(100) NOT NULL,
    description NVARCHAR(255) NULL
);
GO

-- 2. Users
CREATE TABLE dbo.users (
    id            INT IDENTITY(1,1) PRIMARY KEY,
    username      VARCHAR(60)   NOT NULL UNIQUE,
    password_hash VARCHAR(255)  NOT NULL,
    full_name     NVARCHAR(120) NOT NULL,
    email         VARCHAR(150)  NULL UNIQUE,
    role_id       INT           NOT NULL,
    status        VARCHAR(20)   NOT NULL CONSTRAINT DF_users_status DEFAULT ('active'),
    last_login    DATETIME2     NULL,
    created_at    DATETIME2     NOT NULL CONSTRAINT DF_users_created DEFAULT (SYSDATETIME()),
    updated_at    DATETIME2     NOT NULL CONSTRAINT DF_users_updated DEFAULT (SYSDATETIME()),
    CONSTRAINT FK_users_roles FOREIGN KEY (role_id) REFERENCES dbo.roles(id),
    CONSTRAINT CK_users_status CHECK (status IN ('active', 'inactive'))
);
GO

-- 3. Customer Types
CREATE TABLE dbo.customer_types (
    id          INT IDENTITY(1,1) PRIMARY KEY,
    type_code   VARCHAR(20)   NOT NULL UNIQUE,
    type_name   NVARCHAR(100) NOT NULL,
    description NVARCHAR(255) NULL
);
GO

-- 4. Customers
CREATE TABLE dbo.customers (
    id               INT IDENTITY(1,1) PRIMARY KEY,
    customer_code    VARCHAR(30)   NOT NULL UNIQUE,
    full_name        NVARCHAR(150) NOT NULL,
    phone            VARCHAR(20)   NOT NULL,
    email            VARCHAR(150)  NULL,
    address          NVARCHAR(255) NOT NULL,
    customer_type_id INT           NOT NULL,
    registered_at    DATE          NOT NULL CONSTRAINT DF_customers_reg DEFAULT (CAST(GETDATE() AS DATE)),
    status           VARCHAR(20)   NOT NULL CONSTRAINT DF_customers_status DEFAULT ('active'),
    created_at       DATETIME2     NOT NULL CONSTRAINT DF_customers_created DEFAULT (SYSDATETIME()),
    CONSTRAINT FK_customers_types FOREIGN KEY (customer_type_id) REFERENCES dbo.customer_types(id),
    CONSTRAINT CK_customers_status CHECK (status IN ('active', 'inactive'))
);
CREATE INDEX IX_customers_type ON dbo.customers(customer_type_id);
CREATE INDEX IX_customers_name ON dbo.customers(full_name);
GO

-- 5. Water Meters
CREATE TABLE dbo.water_meters (
    id              INT IDENTITY(1,1) PRIMARY KEY,
    meter_code      VARCHAR(40)   NOT NULL UNIQUE,
    serial_number   VARCHAR(60)   NOT NULL UNIQUE,
    customer_id     INT           NOT NULL,
    installed_at    DATE          NOT NULL,
    initial_reading DECIMAL(12,2) NOT NULL CONSTRAINT DF_meters_init DEFAULT (0.00),
    last_reading    DECIMAL(12,2) NOT NULL CONSTRAINT DF_meters_last DEFAULT (0.00),
    status          VARCHAR(20)   NOT NULL CONSTRAINT DF_meters_status DEFAULT ('active'),
    note            NVARCHAR(255) NULL,
    created_at      DATETIME2     NOT NULL CONSTRAINT DF_meters_created DEFAULT (SYSDATETIME()),
    CONSTRAINT FK_meters_customers FOREIGN KEY (customer_id) REFERENCES dbo.customers(id),
    CONSTRAINT CK_meters_status CHECK (status IN ('active', 'broken', 'replaced'))
);
CREATE INDEX IX_meters_customer ON dbo.water_meters(customer_id);
GO

-- 6. Meter Replacements
CREATE TABLE dbo.meter_replacements (
    id                        INT IDENTITY(1,1) PRIMARY KEY,
    customer_id               INT           NOT NULL,
    old_meter_id              INT           NOT NULL,
    new_meter_id              INT           NOT NULL,
    old_meter_final_reading   DECIMAL(12,2) NOT NULL CONSTRAINT DF_rep_old DEFAULT (0.00),
    new_meter_initial_reading DECIMAL(12,2) NOT NULL CONSTRAINT DF_rep_new DEFAULT (0.00),
    replaced_at               DATE          NOT NULL,
    reason                    NVARCHAR(255) NULL,
    performed_by              INT           NULL,
    created_at                DATETIME2     NOT NULL CONSTRAINT DF_rep_created DEFAULT (SYSDATETIME()),
    CONSTRAINT FK_replace_customer FOREIGN KEY (customer_id) REFERENCES dbo.customers(id),
    CONSTRAINT FK_replace_old FOREIGN KEY (old_meter_id) REFERENCES dbo.water_meters(id),
    CONSTRAINT FK_replace_new FOREIGN KEY (new_meter_id) REFERENCES dbo.water_meters(id),
    CONSTRAINT FK_replace_user FOREIGN KEY (performed_by) REFERENCES dbo.users(id)
);
GO

-- 7. Billing Periods
CREATE TABLE dbo.billing_periods (
    id          INT IDENTITY(1,1) PRIMARY KEY,
    period_code VARCHAR(15)   NOT NULL UNIQUE, -- VD: 12/2026
    period_name NVARCHAR(80)  NOT NULL,
    start_date  DATE          NOT NULL,
    end_date    DATE          NOT NULL,
    status      VARCHAR(20)   NOT NULL CONSTRAINT DF_periods_status DEFAULT ('open'),
    CONSTRAINT CK_periods_status CHECK (status IN ('open', 'closed'))
);
GO

-- 8. Meter Readings
CREATE TABLE dbo.meter_readings (
    id                INT IDENTITY(1,1) PRIMARY KEY,
    water_meter_id    INT           NOT NULL,
    billing_period_id INT           NOT NULL,
    previous_reading  DECIMAL(12,2) NOT NULL,
    current_reading   DECIMAL(12,2) NOT NULL,
    consumption       DECIMAL(12,2) NOT NULL,
    reading_type      VARCHAR(30)   NOT NULL CONSTRAINT DF_readings_type DEFAULT ('normal'),
    meter_max_scale   DECIMAL(12,2) NULL,
    reading_date      DATE          NOT NULL,
    recorded_by       INT           NULL,
    note              NVARCHAR(255) NULL,
    created_at        DATETIME2     NOT NULL CONSTRAINT DF_readings_created DEFAULT (SYSDATETIME()),
    CONSTRAINT UQ_meter_period UNIQUE (water_meter_id, billing_period_id),
    CONSTRAINT FK_readings_meter FOREIGN KEY (water_meter_id) REFERENCES dbo.water_meters(id),
    CONSTRAINT FK_readings_period FOREIGN KEY (billing_period_id) REFERENCES dbo.billing_periods(id),
    CONSTRAINT FK_readings_user FOREIGN KEY (recorded_by) REFERENCES dbo.users(id),
    CONSTRAINT CK_readings_type CHECK (reading_type IN ('normal', 'rollover', 'replacement', 'broken_estimate')),
    CONSTRAINT CK_readings_consumption CHECK (consumption >= 0)
);
CREATE INDEX IX_readings_period ON dbo.meter_readings(billing_period_id);
GO

-- 9. Water Tariffs
CREATE TABLE dbo.water_tariffs (
    id               INT IDENTITY(1,1) PRIMARY KEY,
    tariff_code      VARCHAR(40)   NOT NULL UNIQUE,
    tariff_name      NVARCHAR(150) NOT NULL,
    customer_type_id INT           NOT NULL,
    tax_rate         DECIMAL(6,4)  NOT NULL CONSTRAINT DF_tariffs_tax DEFAULT (0.0500),
    env_fee_rate     DECIMAL(6,4)  NOT NULL CONSTRAINT DF_tariffs_env DEFAULT (0.1000),
    effective_from   DATE          NOT NULL,
    effective_to     DATE          NULL,
    status           VARCHAR(20)   NOT NULL CONSTRAINT DF_tariffs_status DEFAULT ('active'),
    created_at       DATETIME2     NOT NULL CONSTRAINT DF_tariffs_created DEFAULT (SYSDATETIME()),
    CONSTRAINT FK_tariffs_type FOREIGN KEY (customer_type_id) REFERENCES dbo.customer_types(id),
    CONSTRAINT CK_tariffs_status CHECK (status IN ('active', 'inactive'))
);
GO

-- 10. Tariff Tiers
CREATE TABLE dbo.tariff_tiers (
    id         INT IDENTITY(1,1) PRIMARY KEY,
    tariff_id  INT           NOT NULL,
    tier_order INT           NOT NULL,
    min_usage  DECIMAL(12,2) NOT NULL,
    max_usage  DECIMAL(12,2) NULL,
    unit_price DECIMAL(14,2) NOT NULL,
    CONSTRAINT UQ_tariff_tier UNIQUE (tariff_id, tier_order),
    CONSTRAINT FK_tiers_tariff FOREIGN KEY (tariff_id) REFERENCES dbo.water_tariffs(id) ON DELETE CASCADE,
    CONSTRAINT CK_tiers_price CHECK (unit_price >= 0)
);
GO

-- 11. Invoices
CREATE TABLE dbo.invoices (
    id                INT IDENTITY(1,1) PRIMARY KEY,
    invoice_code      VARCHAR(40)   NOT NULL UNIQUE,
    customer_id       INT           NOT NULL,
    meter_reading_id  INT           NOT NULL,
    billing_period_id INT           NOT NULL,
    tariff_id         INT           NOT NULL,
    previous_reading  DECIMAL(12,2) NOT NULL,
    current_reading   DECIMAL(12,2) NOT NULL,
    consumption       DECIMAL(12,2) NOT NULL,
    water_amount      DECIMAL(18,2) NOT NULL,
    tax_amount        DECIMAL(18,2) NOT NULL,
    env_fee_amount    DECIMAL(18,2) NOT NULL,
    total_amount      DECIMAL(18,2) NOT NULL,
    paid_amount       DECIMAL(18,2) NOT NULL CONSTRAINT DF_invoices_paid DEFAULT (0.00),
    issue_date        DATE          NOT NULL,
    due_date          DATE          NULL,
    status            VARCHAR(20)   NOT NULL CONSTRAINT DF_invoices_status DEFAULT ('issued'),
    note              NVARCHAR(255) NULL,
    created_at        DATETIME2     NOT NULL CONSTRAINT DF_invoices_created DEFAULT (SYSDATETIME()),
    CONSTRAINT FK_invoices_customer FOREIGN KEY (customer_id) REFERENCES dbo.customers(id),
    CONSTRAINT FK_invoices_reading FOREIGN KEY (meter_reading_id) REFERENCES dbo.meter_readings(id),
    CONSTRAINT FK_invoices_period FOREIGN KEY (billing_period_id) REFERENCES dbo.billing_periods(id),
    CONSTRAINT FK_invoices_tariff FOREIGN KEY (tariff_id) REFERENCES dbo.water_tariffs(id),
    CONSTRAINT CK_invoices_status CHECK (status IN ('draft', 'issued', 'unpaid', 'partial', 'paid', 'overdue', 'cancelled')),
    CONSTRAINT CK_invoices_amounts CHECK (total_amount >= 0 AND paid_amount >= 0 AND paid_amount <= total_amount)
);
CREATE INDEX IX_invoices_customer ON dbo.invoices(customer_id);
CREATE INDEX IX_invoices_status ON dbo.invoices(status);
CREATE UNIQUE INDEX UX_invoices_active_reading ON dbo.invoices(meter_reading_id) WHERE status <> 'cancelled';
GO

-- 12. Invoice Details
CREATE TABLE dbo.invoice_details (
    id         INT IDENTITY(1,1) PRIMARY KEY,
    invoice_id INT           NOT NULL,
    tier_order INT           NOT NULL,
    range_label NVARCHAR(80) NOT NULL,
    quantity   DECIMAL(12,2) NOT NULL,
    unit_price DECIMAL(14,2) NOT NULL,
    amount     DECIMAL(18,2) NOT NULL,
    CONSTRAINT FK_inv_details_invoice FOREIGN KEY (invoice_id) REFERENCES dbo.invoices(id) ON DELETE CASCADE
);
GO

-- 13. Payments
CREATE TABLE dbo.payments (
    id               INT IDENTITY(1,1) PRIMARY KEY,
    transaction_code VARCHAR(40)   NOT NULL UNIQUE,
    invoice_id       INT           NOT NULL,
    amount           DECIMAL(18,2) NOT NULL,
    payment_method   VARCHAR(30)   NOT NULL CONSTRAINT DF_payments_method DEFAULT ('bank_transfer'),
    paid_at          DATETIME2     NOT NULL CONSTRAINT DF_payments_paid DEFAULT (SYSDATETIME()),
    collected_by     INT           NULL,
    note             NVARCHAR(255) NULL,
    CONSTRAINT FK_payments_invoice FOREIGN KEY (invoice_id) REFERENCES dbo.invoices(id),
    CONSTRAINT FK_payments_user FOREIGN KEY (collected_by) REFERENCES dbo.users(id),
    CONSTRAINT CK_payments_method CHECK (payment_method IN ('cash', 'bank_transfer', 'e_wallet')),
    CONSTRAINT CK_payments_amount CHECK (amount > 0)
);
CREATE INDEX IX_payments_invoice ON dbo.payments(invoice_id);
GO

-- 14. System Settings
CREATE TABLE dbo.system_settings (
    id            INT IDENTITY(1,1) PRIMARY KEY,
    setting_key   VARCHAR(80)    NOT NULL UNIQUE,
    setting_value NVARCHAR(1000) NOT NULL,
    updated_by    INT            NULL,
    updated_at    DATETIME2      NOT NULL CONSTRAINT DF_settings_updated DEFAULT (SYSDATETIME()),
    CONSTRAINT FK_settings_user FOREIGN KEY (updated_by) REFERENCES dbo.users(id)
);
GO

-- 15. Activity Logs
CREATE TABLE dbo.activity_logs (
    id          INT IDENTITY(1,1) PRIMARY KEY,
    actor_name  NVARCHAR(120) NOT NULL,
    action      NVARCHAR(255) NOT NULL,
    entity_type VARCHAR(50)   NOT NULL,
    entity_id   INT           NULL,
    created_at  DATETIME2     NOT NULL CONSTRAINT DF_logs_created DEFAULT (SYSDATETIME())
);
GO

-- =============================================================================
-- AquaBill - SQL Server 2022 Express / SSMS 2022 Seed Data
-- Default demo password for all accounts: 123456
-- =============================================================================

USE AquaBill;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

-- 1. Roles
SET IDENTITY_INSERT dbo.roles ON;
INSERT INTO dbo.roles (id, role_code, role_name, description) VALUES
(1, 'admin',      N'Quản trị viên',         N'Toàn quyền quản trị hệ thống'),
(2, 'staff',      N'Nhân viên quản lý',     N'Quản lý khách hàng, đồng hồ, ghi chỉ số'),
(3, 'reader',     N'Nhân viên ghi chỉ số',  N'Ghi nhận chỉ số nước hàng kỳ'),
(4, 'accountant', N'Nhân viên kế toán',     N'Thiết lập biểu giá, lập hóa đơn và thanh toán'),
(5, 'manager',    N'Người quản lý',         N'Xem báo cáo doanh thu, sản lượng và công nợ');
SET IDENTITY_INSERT dbo.roles OFF;
GO

-- 2. Users (Password = '123456', SHA256 salted format matched by PasswordHasher.cs)
DECLARE @SeedHash VARCHAR(255) = 'SHA256:' + LOWER(CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', N'AquaBill@2026:123456'), 2));

SET IDENTITY_INSERT dbo.users ON;
INSERT INTO dbo.users (id, username, password_hash, full_name, email, role_id, status, last_login) VALUES
(1, 'ngogiahuy',      @SeedHash, N'Ngô Gia Huy',      'huy.ngo@aquabill.vn',     1, 'active', '2026-12-02 07:45:00'),
(2, 'kieugiahuy',     @SeedHash, N'Kiều Gia Huy',     'kieugiahuy0710@gmail.com', 4, 'active', '2026-12-02 08:00:00'),
(3, 'nguyenduyan',    @SeedHash, N'Nguyễn Duy An',    'an.nguyen@aquabill.vn',   5, 'active', '2026-12-01 17:20:00'),
(4, 'nguyentrungduc', @SeedHash, N'Nguyễn Trung Đức', 'duc.nguyen@aquabill.vn',  2, 'active', '2026-12-01 16:05:00'),
(5, 'dinhtiendat',    @SeedHash, N'Đinh Tiến Đạt',    'dat.dinh@aquabill.vn',    3, 'active', '2026-12-02 06:55:00');
SET IDENTITY_INSERT dbo.users OFF;
GO

-- 3. Customer Types
SET IDENTITY_INSERT dbo.customer_types ON;
INSERT INTO dbo.customer_types (id, type_code, type_name, description) VALUES
(1, 'SH', N'Hộ sinh hoạt',         N'Khách hàng sử dụng nước sinh hoạt gia đình'),
(2, 'KD', N'Kinh doanh dịch vụ',   N'Nhà hàng, khách sạn, cửa hàng dịch vụ'),
(3, 'SX', N'Sản xuất công nghiệp', N'Nhà máy, xưởng sản xuất'),
(4, 'HC', N'Cơ quan hành chính',   N'Trường học, bệnh viện, cơ quan nhà nước');
SET IDENTITY_INSERT dbo.customer_types OFF;
GO

-- 4. Customers
SET IDENTITY_INSERT dbo.customers ON;
INSERT INTO dbo.customers (id, customer_code, full_name, phone, email, address, customer_type_id, registered_at, status) VALUES
(1, 'KH-001', N'Nguyễn Văn An',            '0912345601', 'an.nguyen@gmail.com',         N'Số 12 Phố Huế, Hai Bà Trưng, Hà Nội',     1, '2024-03-15', 'active'),
(2, 'KH-002', N'Trần Thị Bích Ngọc',       '0987654302', 'ngoc.tran@gmail.com',         N'45 Nguyễn Trãi, Thanh Xuân, Hà Nội',       1, '2024-05-10', 'active'),
(3, 'KH-003', N'Nhà hàng Sen Việt',        '0904112233', 'ketoan@senviet.vn',           N'88 Trần Duy Hưng, Cầu Giấy, Hà Nội',       2, '2024-06-22', 'active'),
(4, 'KH-004', N'Phạm Minh Tuấn',           '0936889900', 'tuan.pham@outlook.com',       N'19 Láng Hạ, Đống Đa, Hà Nội',              1, '2025-01-08', 'active'),
(5, 'KH-005', N'Xưởng In Hoàn Kiếm',       '0915778899', 'inhoankiem@company.vn',       N'KCN Vĩnh Tuy, Hoàng Mai, Hà Nội',          3, '2024-09-01', 'active'),
(6, 'KH-006', N'Trường Tiểu học Kim Liên', '0243852110', 'vanphong@kimlien.edu.vn',     N'14 Hoàng Tích Trí, Đống Đa, Hà Nội',       4, '2023-11-20', 'active'),
(7, 'KH-007', N'Lê Hoàng Nam',             '0977334455', 'nam.le@gmail.com',            N'102 Giải Phóng, Hai Bà Trưng, Hà Nội',     1, '2025-02-14', 'inactive'),
(8, 'KH-008', N'Khách sạn Thăng Long',     '0902556677', 'finance@thanglonghotel.vn',   N'27 Lý Thường Kiệt, Hoàn Kiếm, Hà Nội',     2, '2024-04-03', 'active');
SET IDENTITY_INSERT dbo.customers OFF;
GO

-- 5. Water Meters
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

-- 6. Billing Periods
SET IDENTITY_INSERT dbo.billing_periods ON;
INSERT INTO dbo.billing_periods (id, period_code, period_name, start_date, end_date, status) VALUES
(1, '11/2026', N'Kỳ tháng 11/2026', '2026-11-01', '2026-11-30', 'closed'),
(2, '12/2026', N'Kỳ tháng 12/2026', '2026-12-01', '2026-12-31', 'open');
SET IDENTITY_INSERT dbo.billing_periods OFF;
GO

-- 7. Meter Readings
SET IDENTITY_INSERT dbo.meter_readings ON;
INSERT INTO dbo.meter_readings (id, water_meter_id, billing_period_id, previous_reading, current_reading, consumption, reading_type, meter_max_scale, reading_date, recorded_by, note) VALUES
( 9, 8, 1, 6100.00, 6250.00, 150.00, 'normal', NULL, '2026-11-30', 5, N'Kỳ 11/2026'),
(12, 1, 2, 1250.00, 1275.00,  25.00, 'normal', NULL, '2026-12-01', 5, N'Bình thường'),
(13, 2, 2,  500.00,  518.00,  18.00, 'normal', NULL, '2026-12-01', 5, N''),
(14, 3, 2, 2395.00, 2480.00,  85.00, 'normal', NULL, '2026-12-01', 5, N''),
(15, 4, 2,  410.00,  432.00,  22.00, 'normal', NULL, '2026-12-02', 5, N'Chờ lập hóa đơn'),
(16, 5, 2, 4980.00, 5120.00, 140.00, 'normal', NULL, '2026-12-02', 5, N''),
(17, 8, 2, 6250.00, 6410.00, 160.00, 'normal', NULL, '2026-12-02', 5, N'Chờ lập hóa đơn');
SET IDENTITY_INSERT dbo.meter_readings OFF;
GO

-- 8. Water Tariffs
SET IDENTITY_INSERT dbo.water_tariffs ON;
INSERT INTO dbo.water_tariffs (id, tariff_code, tariff_name, customer_type_id, tax_rate, env_fee_rate, effective_from, effective_to, status) VALUES
(1, 'BG-SH-2026', N'Biểu giá nước sinh hoạt 2026',       1, 0.0500, 0.1000, '2026-01-01', NULL, 'active'),
(2, 'BG-KD-2026', N'Biểu giá kinh doanh dịch vụ 2026',   2, 0.0500, 0.1000, '2026-01-01', NULL, 'active'),
(3, 'BG-SX-2026', N'Biểu giá sản xuất công nghiệp 2026', 3, 0.0500, 0.1000, '2026-01-01', NULL, 'active'),
(4, 'BG-HC-2026', N'Biểu giá cơ quan hành chính 2026',   4, 0.0500, 0.1000, '2026-01-01', NULL, 'active');
SET IDENTITY_INSERT dbo.water_tariffs OFF;
GO

-- 9. Tariff Tiers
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

-- 10. Invoices
SET IDENTITY_INSERT dbo.invoices ON;
INSERT INTO dbo.invoices (id, invoice_code, customer_id, meter_reading_id, billing_period_id, tariff_id, previous_reading, current_reading, consumption, water_amount, tax_amount, env_fee_amount, total_amount, paid_amount, issue_date, due_date, status, note) VALUES
(101, 'HD-202612-0101', 1, 12, 2, 1, 1250.00, 1275.00,  25.00,  145000.00,   7250.00,  14500.00,  166750.00,  166750.00, '2026-12-01', '2026-12-15', 'paid',    N'Đã thanh toán'),
(102, 'HD-202612-0102', 2, 13, 2, 1,  500.00,  518.00,  18.00,   98000.00,   4900.00,   9800.00,  112700.00,   50000.00, '2026-12-01', '2026-12-15', 'partial', N'Đặt cọc một phần'),
(103, 'HD-202612-0103', 3, 14, 2, 2, 2395.00, 2480.00,  85.00, 1125000.00,  56250.00, 112500.00, 1293750.00,       0.00, '2026-12-01', '2026-12-15', 'unpaid',  N'Chờ thanh toán'),
(104, 'HD-202612-0104', 5, 16, 2, 3, 4980.00, 5120.00, 140.00, 1410000.00,  70500.00, 141000.00, 1621500.00, 1621500.00, '2026-12-02', '2026-12-16', 'paid',    N'Thanh toán đủ qua UNC'),
(105, 'HD-202611-0098', 8,  9, 1, 2, 6100.00, 6250.00, 150.00, 2100000.00, 105000.00, 210000.00, 2415000.00,       0.00, '2026-11-02', '2026-11-18', 'overdue', N'Quá hạn kỳ 11/2026');
SET IDENTITY_INSERT dbo.invoices OFF;
GO

-- 11. Invoice Details
INSERT INTO dbo.invoice_details (invoice_id, tier_order, range_label, quantity, unit_price, amount) VALUES
(101, 1, N'0 - 10 m³',        10.00,  5000.00,   50000.00),
(101, 2, N'Trên 10 - 20 m³',  10.00,  6000.00,   60000.00),
(101, 3, N'Trên 20 - 30 m³',   5.00,  7000.00,   35000.00),
(102, 1, N'0 - 10 m³',        10.00,  5000.00,   50000.00),
(102, 2, N'Trên 10 - 20 m³',   8.00,  6000.00,   48000.00),
(103, 1, N'0 - 50 m³',        50.00, 12000.00,  600000.00),
(103, 2, N'Trên 50 m³',       35.00, 15000.00,  525000.00),
(104, 1, N'0 - 100 m³',      100.00,  9500.00,  950000.00),
(104, 2, N'Trên 100 m³',      40.00, 11500.00,  460000.00),
(105, 1, N'0 - 50 m³',        50.00, 12000.00,  600000.00),
(105, 2, N'Trên 50 m³',      100.00, 15000.00, 1500000.00);
GO

-- 12. Payments
SET IDENTITY_INSERT dbo.payments ON;
INSERT INTO dbo.payments (id, transaction_code, invoice_id, amount, payment_method, paid_at, collected_by, note) VALUES
(1, 'GD-202612-001', 101,  166750.00, 'bank_transfer', '2026-12-02 09:15:00', 2, N'Chuyển khoản Vietcombank'),
(2, 'GD-202612-002', 102,   50000.00, 'cash',          '2026-12-02 10:30:00', 2, N'Đặt cọc một phần tại quầy'),
(3, 'GD-202612-003', 104, 1621500.00, 'bank_transfer', '2026-12-02 14:20:00', 2, N'Thanh toán đủ qua UNC');
SET IDENTITY_INSERT dbo.payments OFF;
GO

-- 13. System Settings
INSERT INTO dbo.system_settings (setting_key, setting_value, updated_by) VALUES
('companyName',                N'Công ty Cấp nước Sạch AquaBill Hà Nội', 1),
('taxCode',                    N'0109876543',                            1),
('hotline',                    N'1900 6868',                             1),
('address',                    N'Số 10 Nguyễn Văn Huyên, Cầu Giấy, Hà Nội', 1),
('defaultVat',                 N'5',                                     1),
('defaultEnvFee',              N'10',                                    1),
('dueDays',                    N'15',                                    1),
('anomalyThresholdMultiplier', N'2.5',                                   1);
GO

-- 14. Activity Logs
INSERT INTO dbo.activity_logs (actor_name, action, entity_type, entity_id, created_at) VALUES
(N'Kiều Gia Huy',  N'Lập hóa đơn HD-202612-0104 cho Xưởng In Hoàn Kiếm',    'invoice', 104, '2026-12-02 14:25:00'),
(N'Kiều Gia Huy',  N'Ghi nhận thanh toán 1.621.500 đ qua chuyển khoản',     'payment',   3, '2026-12-02 14:20:00'),
(N'Đinh Tiến Đạt', N'Chốt chỉ số đồng hồ DH-1008 (160 m³)',                 'reading',  17, '2026-12-02 11:10:00'),
(N'Kiều Gia Huy',  N'Cập nhật biểu giá nước sinh hoạt 2026 (BG-SH-2026)',   'tariff',    1, '2026-12-02 09:30:00');
GO

-- =============================================================================
-- AquaBill - SQL Server 2022 Views & Stored Procedures (SSMS & Crystal Reports)
-- =============================================================================

USE AquaBill;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. View tổng hợp hóa đơn (dùng cho màn hình Hóa đơn & lọc nhanh)
CREATE OR ALTER VIEW dbo.vw_InvoiceSummary
AS
SELECT
    i.id,
    i.invoice_code,
    i.customer_id,
    c.customer_code,
    c.full_name        AS customer_name,
    c.phone            AS customer_phone,
    c.address          AS customer_address,
    ct.id              AS customer_type_id,
    ct.type_name       AS customer_type_name,
    i.meter_reading_id,
    i.billing_period_id,
    bp.period_code     AS period,
    i.tariff_id,
    wt.tariff_code,
    wt.tariff_name,
    i.previous_reading,
    i.current_reading,
    i.consumption,
    i.water_amount,
    i.tax_amount,
    i.env_fee_amount,
    i.total_amount,
    i.paid_amount,
    (i.total_amount - i.paid_amount) AS remaining_amount,
    i.issue_date,
    i.due_date,
    i.status,
    i.note,
    i.created_at
FROM dbo.invoices i
INNER JOIN dbo.customers c ON c.id = i.customer_id
INNER JOIN dbo.customer_types ct ON ct.id = c.customer_type_id
INNER JOIN dbo.billing_periods bp ON bp.id = i.billing_period_id
INNER JOIN dbo.water_tariffs wt ON wt.id = i.tariff_id;
GO

-- 2. View in chi tiết hóa đơn (Nguồn dữ liệu trực tiếp cho Crystal Report rptHoaDonNuoc.rpt)
CREATE OR ALTER VIEW dbo.vw_InvoicePrint
AS
SELECT
    v.id               AS invoice_id,
    v.invoice_code,
    v.customer_code,
    v.customer_name,
    v.customer_phone,
    v.customer_address,
    v.customer_type_name,
    v.period,
    v.tariff_code,
    v.tariff_name,
    v.previous_reading,
    v.current_reading,
    v.consumption,
    v.water_amount,
    v.tax_amount,
    v.env_fee_amount,
    v.total_amount,
    v.paid_amount,
    v.remaining_amount,
    v.issue_date,
    v.due_date,
    v.status,
    d.tier_order,
    d.range_label,
    d.quantity,
    d.unit_price,
    d.amount           AS tier_amount
FROM dbo.vw_InvoiceSummary v
INNER JOIN dbo.invoice_details d ON d.invoice_id = v.id;
GO

-- 3. View công nợ & phân tích tuổi nợ (Nguồn dữ liệu cho Crystal Report rptCongNo.rpt)
CREATE OR ALTER VIEW dbo.vw_DebtAging
AS
SELECT
    v.id               AS invoice_id,
    v.invoice_code,
    v.customer_code,
    v.customer_name,
    v.customer_phone,
    v.customer_type_name,
    v.period,
    v.total_amount,
    v.paid_amount,
    v.remaining_amount,
    v.issue_date,
    v.due_date,
    v.status,
    CASE
        WHEN v.due_date IS NOT NULL AND v.due_date < CAST(GETDATE() AS DATE)
            THEN DATEDIFF(DAY, v.due_date, CAST(GETDATE() AS DATE))
        ELSE 0
    END AS overdue_days
FROM dbo.vw_InvoiceSummary v
WHERE v.status IN ('issued', 'unpaid', 'partial', 'overdue')
  AND v.remaining_amount > 0;
GO

-- 4. View thống kê doanh thu theo kỳ & nhóm khách hàng (Nguồn cho Crystal Report rptDoanhThuThang.rpt)
CREATE OR ALTER VIEW dbo.vw_MonthlyRevenue
AS
SELECT
    bp.period_code     AS period,
    ct.type_name       AS customer_type_name,
    COUNT(i.id)        AS invoice_count,
    SUM(i.consumption) AS total_consumption,
    SUM(i.water_amount) AS total_water_amount,
    SUM(i.tax_amount)  AS total_tax_amount,
    SUM(i.env_fee_amount) AS total_env_fee_amount,
    SUM(i.total_amount) AS total_billed,
    SUM(i.paid_amount) AS total_collected,
    SUM(i.total_amount - i.paid_amount) AS total_outstanding
FROM dbo.invoices i
INNER JOIN dbo.billing_periods bp ON bp.id = i.billing_period_id
INNER JOIN dbo.customers c ON c.id = i.customer_id
INNER JOIN dbo.customer_types ct ON ct.id = c.customer_type_id
WHERE i.status <> 'cancelled'
GROUP BY bp.period_code, ct.type_name;
GO

-- 5. Stored Procedure ghi nhận thanh toán an toàn (chống thu vượt nợ & tự cập nhật trạng thái hóa đơn)
CREATE OR ALTER PROCEDURE dbo.sp_RecordPayment
    @invoice_id       INT,
    @amount           DECIMAL(18,2),
    @payment_method   VARCHAR(30),
    @collected_by     INT = NULL,
    @note             NVARCHAR(255) = NULL,
    @transaction_code VARCHAR(40) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @amount <= 0
    BEGIN
        THROW 50001, N'Số tiền thanh toán phải lớn hơn 0.', 1;
    END

    BEGIN TRANSACTION;

    DECLARE @total_amount DECIMAL(18,2), @paid_amount DECIMAL(18,2), @status VARCHAR(20), @remaining DECIMAL(18,2);

    SELECT
        @total_amount = total_amount,
        @paid_amount  = paid_amount,
        @status       = status
    FROM dbo.invoices WITH (UPDLOCK, ROWLOCK)
    WHERE id = @invoice_id;

    IF @total_amount IS NULL
    BEGIN
        THROW 50002, N'Không tìm thấy hóa đơn cần thanh toán.', 1;
    END

    IF @status IN ('draft', 'cancelled')
    BEGIN
        THROW 50003, N'Không thể thanh toán hóa đơn bản nháp hoặc đã hủy.', 1;
    END

    SET @remaining = @total_amount - @paid_amount;

    IF @remaining <= 0 OR @status = 'paid'
    BEGIN
        THROW 50004, N'Hóa đơn này đã được thanh toán đủ trước đó.', 1;
    END

    IF @amount > @remaining
    BEGIN
        THROW 50005, N'Số tiền thanh toán vượt quá công nợ còn lại.', 1;
    END

    SET @transaction_code = 'GD-' + FORMAT(GETDATE(), 'yyyyMM') + '-' + RIGHT('0000' + CAST(ABS(CHECKSUM(NEWID())) % 10000 AS VARCHAR(4)), 4);

    INSERT INTO dbo.payments (transaction_code, invoice_id, amount, payment_method, paid_at, collected_by, note)
    VALUES (@transaction_code, @invoice_id, @amount, @payment_method, SYSDATETIME(), @collected_by, @note);

    DECLARE @new_paid DECIMAL(18,2) = @paid_amount + @amount;
    DECLARE @new_status VARCHAR(20) = CASE WHEN @new_paid >= @total_amount THEN 'paid' ELSE 'partial' END;

    UPDATE dbo.invoices
    SET paid_amount = @new_paid,
        status      = @new_status
    WHERE id = @invoice_id;

    COMMIT TRANSACTION;
END
GO

