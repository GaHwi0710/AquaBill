-- ============================================================================
-- AquaBill - Script tổng hợp SSMS 2022 (An toàn, Idempotent, Không DROP TABLE)
-- Bao gồm: 01_schema_sqlserver.sql + 02_seed_sqlserver.sql + 03_procedures_views.sql
-- Lưu ý: Chỉ chứa danh mục cốt lõi, không chứa tài khoản mật khẩu yếu mặc định.
-- ============================================================================

-- ============================================================================
-- AquaBill - Lược đồ cơ sở dữ liệu SQL Server (An toàn, Idempotent, Không DROP)
-- Phiên bản schema: v2.0 (Baseline + Enterprise Hardening)
-- Lưu ý: Script này KHÔNG xóa bảng hiện có. Để nâng cấp DB đang vận hành,
--        hãy dùng bộ script trong thư mục database/migrations/.
-- ============================================================================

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

-- 1. Bảng theo dõi phiên bản migration
IF OBJECT_ID(N'dbo.schema_migrations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.schema_migrations (
        migration_id VARCHAR(100)  NOT NULL PRIMARY KEY,
        description  NVARCHAR(255) NOT NULL,
        applied_at   DATETIME2     NOT NULL CONSTRAINT DF_schema_migrations_at DEFAULT (SYSDATETIME()),
        applied_by   NVARCHAR(120) NULL
    );
END
GO

-- 2. Danh mục vai trò
IF OBJECT_ID(N'dbo.roles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.roles (
        id          INT IDENTITY(1,1) PRIMARY KEY,
        role_code   VARCHAR(30)   NOT NULL UNIQUE,
        role_name   NVARCHAR(100) NOT NULL,
        description NVARCHAR(255) NULL
    );
END
GO

-- 3. Người dùng & chính sách bảo mật tài khoản
IF OBJECT_ID(N'dbo.users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.users (
        id                   INT IDENTITY(1,1) PRIMARY KEY,
        username             VARCHAR(60)   NOT NULL UNIQUE,
        password_hash        VARCHAR(255)  NOT NULL,
        full_name            NVARCHAR(120) NOT NULL,
        email                VARCHAR(150)  NULL UNIQUE,
        role_id              INT           NOT NULL,
        status               VARCHAR(20)   NOT NULL CONSTRAINT DF_users_status DEFAULT ('active'),
        last_login           DATETIME2     NULL,
        failed_login_count   INT           NOT NULL CONSTRAINT DF_users_failed_login DEFAULT (0),
        locked_until         DATETIME2     NULL,
        must_change_password BIT           NOT NULL CONSTRAINT DF_users_must_change_pwd DEFAULT (0),
        password_changed_at  DATETIME2     NULL,
        created_at           DATETIME2     NOT NULL CONSTRAINT DF_users_created DEFAULT (SYSDATETIME()),
        updated_at           DATETIME2     NOT NULL CONSTRAINT DF_users_updated DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_users_roles FOREIGN KEY (role_id) REFERENCES dbo.roles(id),
        CONSTRAINT CK_users_status CHECK (status IN ('active', 'inactive'))
    );
END
GO

-- 4. Loại khách hàng
IF OBJECT_ID(N'dbo.customer_types', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.customer_types (
        id          INT IDENTITY(1,1) PRIMARY KEY,
        type_code   VARCHAR(20)   NOT NULL UNIQUE,
        type_name   NVARCHAR(100) NOT NULL,
        description NVARCHAR(255) NULL
    );
END
GO

-- 5. Khách hàng (bổ sung tax_code / citizen_id cho chứng từ nội bộ & xuất HĐĐT sau này)
IF OBJECT_ID(N'dbo.customers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.customers (
        id               INT IDENTITY(1,1) PRIMARY KEY,
        customer_code    VARCHAR(30)   NOT NULL UNIQUE,
        full_name        NVARCHAR(150) NOT NULL,
        phone            VARCHAR(20)   NOT NULL,
        email            VARCHAR(150)  NULL,
        address          NVARCHAR(255) NOT NULL,
        tax_code         VARCHAR(20)   NULL,
        citizen_id       VARCHAR(20)   NULL,
        customer_type_id INT           NOT NULL,
        registered_at    DATE          NOT NULL CONSTRAINT DF_customers_reg DEFAULT (CAST(GETDATE() AS DATE)),
        status           VARCHAR(20)   NOT NULL CONSTRAINT DF_customers_status DEFAULT ('active'),
        created_at       DATETIME2     NOT NULL CONSTRAINT DF_customers_created DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_customers_types FOREIGN KEY (customer_type_id) REFERENCES dbo.customer_types(id),
        CONSTRAINT CK_customers_status CHECK (status IN ('active', 'inactive'))
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_customers_type' AND object_id = OBJECT_ID(N'dbo.customers'))
    CREATE INDEX IX_customers_type ON dbo.customers(customer_type_id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_customers_name' AND object_id = OBJECT_ID(N'dbo.customers'))
    CREATE INDEX IX_customers_name ON dbo.customers(full_name);
GO

-- 6. Đồng hồ nước
IF OBJECT_ID(N'dbo.water_meters', N'U') IS NULL
BEGIN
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
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_meters_customer' AND object_id = OBJECT_ID(N'dbo.water_meters'))
    CREATE INDEX IX_meters_customer ON dbo.water_meters(customer_id);
GO

-- 7. Kỳ ghi chỉ số & lập hóa đơn
IF OBJECT_ID(N'dbo.billing_periods', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.billing_periods (
        id          INT IDENTITY(1,1) PRIMARY KEY,
        period_code VARCHAR(15)   NOT NULL UNIQUE,
        period_name NVARCHAR(80)  NOT NULL,
        start_date  DATE          NOT NULL,
        end_date    DATE          NOT NULL,
        status      VARCHAR(20)   NOT NULL CONSTRAINT DF_periods_status DEFAULT ('open'),
        CONSTRAINT CK_periods_status CHECK (status IN ('open', 'closed'))
    );
END
GO

-- 8. Chỉ số đồng hồ (hỗ trợ void an toàn thay cho xóa cứng & cộng dồn thay đồng hồ)
IF OBJECT_ID(N'dbo.meter_readings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.meter_readings (
        id                          INT IDENTITY(1,1) PRIMARY KEY,
        water_meter_id              INT           NOT NULL,
        billing_period_id           INT           NOT NULL,
        previous_reading            DECIMAL(12,2) NOT NULL,
        current_reading             DECIMAL(12,2) NOT NULL,
        replacement_old_consumption DECIMAL(12,2) NOT NULL CONSTRAINT DF_readings_repl_old DEFAULT (0.00),
        consumption                 DECIMAL(12,2) NOT NULL,
        reading_type                VARCHAR(30)   NOT NULL CONSTRAINT DF_readings_type DEFAULT ('normal'),
        meter_max_scale             DECIMAL(12,2) NULL,
        reading_date                DATE          NOT NULL,
        recorded_by                 INT           NULL,
        note                        NVARCHAR(255) NULL,
        is_voided                   BIT           NOT NULL CONSTRAINT DF_readings_voided DEFAULT (0),
        void_reason                 NVARCHAR(255) NULL,
        voided_at                   DATETIME2     NULL,
        voided_by                   INT           NULL,
        created_at                  DATETIME2     NOT NULL CONSTRAINT DF_readings_created DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_readings_meter FOREIGN KEY (water_meter_id) REFERENCES dbo.water_meters(id),
        CONSTRAINT FK_readings_period FOREIGN KEY (billing_period_id) REFERENCES dbo.billing_periods(id),
        CONSTRAINT FK_readings_user FOREIGN KEY (recorded_by) REFERENCES dbo.users(id),
        CONSTRAINT FK_readings_voided_by FOREIGN KEY (voided_by) REFERENCES dbo.users(id),
        CONSTRAINT CK_readings_type CHECK (reading_type IN ('normal', 'rollover', 'replacement', 'broken_estimate')),
        CONSTRAINT CK_readings_consumption CHECK (consumption >= 0),
        CONSTRAINT CK_readings_repl_old CHECK (replacement_old_consumption >= 0)
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_readings_meter_period_active' AND object_id = OBJECT_ID(N'dbo.meter_readings'))
    CREATE UNIQUE INDEX UX_readings_meter_period_active ON dbo.meter_readings(water_meter_id, billing_period_id) WHERE is_voided = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_readings_period' AND object_id = OBJECT_ID(N'dbo.meter_readings'))
    CREATE INDEX IX_readings_period ON dbo.meter_readings(billing_period_id);
GO

-- 9. Nhật ký thay đồng hồ giữa kỳ
IF OBJECT_ID(N'dbo.meter_replacements', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.meter_replacements (
        id                      INT IDENTITY(1,1) PRIMARY KEY,
        customer_id             INT           NOT NULL,
        old_meter_id            INT           NOT NULL,
        new_meter_id            INT           NOT NULL,
        replaced_at             DATE          NOT NULL,
        old_last_billed_reading DECIMAL(12,2) NOT NULL,
        old_final_reading       DECIMAL(12,2) NOT NULL,
        old_unbilled_consumption DECIMAL(12,2) NOT NULL,
        new_initial_reading     DECIMAL(12,2) NOT NULL,
        consumed_in_reading_id  INT           NULL,
        reason                  NVARCHAR(255) NULL,
        replaced_by             INT           NULL,
        created_at              DATETIME2     NOT NULL CONSTRAINT DF_replacements_created DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_repl_customer FOREIGN KEY (customer_id) REFERENCES dbo.customers(id),
        CONSTRAINT FK_repl_old_meter FOREIGN KEY (old_meter_id) REFERENCES dbo.water_meters(id),
        CONSTRAINT FK_repl_new_meter FOREIGN KEY (new_meter_id) REFERENCES dbo.water_meters(id),
        CONSTRAINT FK_repl_reading FOREIGN KEY (consumed_in_reading_id) REFERENCES dbo.meter_readings(id),
        CONSTRAINT FK_repl_user FOREIGN KEY (replaced_by) REFERENCES dbo.users(id),
        CONSTRAINT CK_repl_unbilled CHECK (old_unbilled_consumption >= 0)
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_repl_new_meter_pending' AND object_id = OBJECT_ID(N'dbo.meter_replacements'))
    CREATE INDEX IX_repl_new_meter_pending ON dbo.meter_replacements(new_meter_id) WHERE consumed_in_reading_id IS NULL;
GO

-- 10. Biểu giá nước & phê duyệt Maker-Checker
IF OBJECT_ID(N'dbo.water_tariffs', N'U') IS NULL
BEGIN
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
        approval_status  VARCHAR(20)   NOT NULL CONSTRAINT DF_tariffs_approval DEFAULT ('approved'),
        created_by       INT           NULL,
        approved_by      INT           NULL,
        approved_at      DATETIME2     NULL,
        approval_note    NVARCHAR(255) NULL,
        created_at       DATETIME2     NOT NULL CONSTRAINT DF_tariffs_created DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_tariffs_type FOREIGN KEY (customer_type_id) REFERENCES dbo.customer_types(id),
        CONSTRAINT FK_tariffs_created_by FOREIGN KEY (created_by) REFERENCES dbo.users(id),
        CONSTRAINT FK_tariffs_approved_by FOREIGN KEY (approved_by) REFERENCES dbo.users(id),
        CONSTRAINT CK_tariffs_status CHECK (status IN ('active', 'inactive')),
        CONSTRAINT CK_tariffs_approval CHECK (approval_status IN ('pending', 'approved', 'rejected')),
        CONSTRAINT CK_tariffs_dates CHECK (effective_to IS NULL OR effective_to >= effective_from)
    );
END
GO

-- 11. Bậc giá lũy tiến
IF OBJECT_ID(N'dbo.tariff_tiers', N'U') IS NULL
BEGIN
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
END
GO

-- 12. Sequence đánh số chứng từ an toàn khi đồng thời
IF OBJECT_ID(N'dbo.seq_invoice_code', N'SO') IS NULL
    CREATE SEQUENCE dbo.seq_invoice_code AS BIGINT START WITH 1001 INCREMENT BY 1;
GO

IF OBJECT_ID(N'dbo.seq_payment_tx_code', N'SO') IS NULL
    CREATE SEQUENCE dbo.seq_payment_tx_code AS BIGINT START WITH 1001 INCREMENT BY 1;
GO

-- 13. Hóa đơn / Phiếu báo tiền nước & Maker-Checker hủy hóa đơn
IF OBJECT_ID(N'dbo.invoices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.invoices (
        id                    INT IDENTITY(1,1) PRIMARY KEY,
        invoice_code          VARCHAR(40)   NOT NULL UNIQUE,
        customer_id           INT           NOT NULL,
        meter_reading_id      INT           NOT NULL,
        billing_period_id     INT           NOT NULL,
        tariff_id             INT           NOT NULL,
        previous_reading      DECIMAL(12,2) NOT NULL,
        current_reading       DECIMAL(12,2) NOT NULL,
        consumption           DECIMAL(12,2) NOT NULL,
        water_amount          DECIMAL(18,2) NOT NULL,
        tax_amount            DECIMAL(18,2) NOT NULL,
        env_fee_amount        DECIMAL(18,2) NOT NULL,
        total_amount          DECIMAL(18,2) NOT NULL,
        paid_amount           DECIMAL(18,2) NOT NULL CONSTRAINT DF_invoices_paid DEFAULT (0.00),
        issue_date            DATE          NOT NULL,
        due_date              DATE          NULL,
        status                VARCHAR(20)   NOT NULL CONSTRAINT DF_invoices_status DEFAULT ('issued'),
        approval_status       VARCHAR(20)   NOT NULL CONSTRAINT DF_invoices_approval DEFAULT ('approved'),
        created_by            INT           NULL,
        cancel_requested_by   INT           NULL,
        cancel_requested_at   DATETIME2     NULL,
        cancel_reason         NVARCHAR(255) NULL,
        cancel_approved_by    INT           NULL,
        cancel_approved_at    DATETIME2     NULL,
        e_invoice_provider    VARCHAR(50)   NULL,
        e_invoice_status      VARCHAR(30)   NOT NULL CONSTRAINT DF_invoices_einv_status DEFAULT ('not_issued'),
        e_invoice_lookup_code VARCHAR(100)  NULL,
        note                  NVARCHAR(255) NULL,
        created_at            DATETIME2     NOT NULL CONSTRAINT DF_invoices_created DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_invoices_customer FOREIGN KEY (customer_id) REFERENCES dbo.customers(id),
        CONSTRAINT FK_invoices_reading FOREIGN KEY (meter_reading_id) REFERENCES dbo.meter_readings(id),
        CONSTRAINT FK_invoices_period FOREIGN KEY (billing_period_id) REFERENCES dbo.billing_periods(id),
        CONSTRAINT FK_invoices_tariff FOREIGN KEY (tariff_id) REFERENCES dbo.water_tariffs(id),
        CONSTRAINT FK_invoices_created_by FOREIGN KEY (created_by) REFERENCES dbo.users(id),
        CONSTRAINT FK_invoices_cancel_req_by FOREIGN KEY (cancel_requested_by) REFERENCES dbo.users(id),
        CONSTRAINT FK_invoices_cancel_app_by FOREIGN KEY (cancel_approved_by) REFERENCES dbo.users(id),
        CONSTRAINT CK_invoices_status CHECK (status IN ('draft', 'issued', 'unpaid', 'partial', 'paid', 'overdue', 'cancelled')),
        CONSTRAINT CK_invoices_approval CHECK (approval_status IN ('approved', 'cancel_pending', 'cancel_approved', 'cancel_rejected')),
        CONSTRAINT CK_invoices_einv_status CHECK (e_invoice_status IN ('not_issued', 'pending', 'issued', 'failed', 'cancelled')),
        CONSTRAINT CK_invoices_amounts CHECK (total_amount >= 0 AND paid_amount >= 0 AND paid_amount <= total_amount)
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_invoices_customer' AND object_id = OBJECT_ID(N'dbo.invoices'))
    CREATE INDEX IX_invoices_customer ON dbo.invoices(customer_id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_invoices_status' AND object_id = OBJECT_ID(N'dbo.invoices'))
    CREATE INDEX IX_invoices_status ON dbo.invoices(status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_invoices_period' AND object_id = OBJECT_ID(N'dbo.invoices'))
    CREATE INDEX IX_invoices_period ON dbo.invoices(billing_period_id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_invoices_active_reading' AND object_id = OBJECT_ID(N'dbo.invoices'))
    CREATE UNIQUE INDEX UX_invoices_active_reading ON dbo.invoices(meter_reading_id) WHERE status <> 'cancelled';
GO

-- 14. Chi tiết từng bậc hóa đơn
IF OBJECT_ID(N'dbo.invoice_details', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.invoice_details (
        id          INT IDENTITY(1,1) PRIMARY KEY,
        invoice_id  INT           NOT NULL,
        tier_order  INT           NOT NULL,
        range_label NVARCHAR(80)  NOT NULL,
        quantity    DECIMAL(12,2) NOT NULL,
        unit_price  DECIMAL(14,2) NOT NULL,
        amount      DECIMAL(18,2) NOT NULL,
        CONSTRAINT FK_inv_details_invoice FOREIGN KEY (invoice_id) REFERENCES dbo.invoices(id) ON DELETE CASCADE
    );
END
GO

-- 15. Thanh toán
IF OBJECT_ID(N'dbo.payments', N'U') IS NULL
BEGIN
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
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_payments_invoice' AND object_id = OBJECT_ID(N'dbo.payments'))
    CREATE INDEX IX_payments_invoice ON dbo.payments(invoice_id);
GO

-- 16. Cấu hình hệ thống tập trung trên DB
IF OBJECT_ID(N'dbo.system_settings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.system_settings (
        setting_key   VARCHAR(80)   NOT NULL PRIMARY KEY,
        setting_value NVARCHAR(500) NOT NULL,
        description   NVARCHAR(255) NULL,
        updated_by    INT           NULL,
        updated_at    DATETIME2     NOT NULL CONSTRAINT DF_settings_updated DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_settings_user FOREIGN KEY (updated_by) REFERENCES dbo.users(id)
    );
END
GO

-- 17. Nhật ký kiểm toán (Audit Log tập trung trên SQL Server)
IF OBJECT_ID(N'dbo.audit_logs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.audit_logs (
        id           BIGINT IDENTITY(1,1) PRIMARY KEY,
        user_id      INT           NULL,
        username     VARCHAR(60)   NULL,
        user_role    VARCHAR(30)   NULL,
        action       VARCHAR(80)   NOT NULL,
        entity_name  VARCHAR(60)   NOT NULL,
        entity_id    VARCHAR(60)   NULL,
        summary      NVARCHAR(500) NOT NULL,
        details      NVARCHAR(MAX) NULL,
        machine_name NVARCHAR(100) NULL,
        created_at   DATETIME2     NOT NULL CONSTRAINT DF_audit_created DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_audit_user FOREIGN KEY (user_id) REFERENCES dbo.users(id)
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_audit_created' AND object_id = OBJECT_ID(N'dbo.audit_logs'))
    CREATE INDEX IX_audit_created ON dbo.audit_logs(created_at DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_audit_entity' AND object_id = OBJECT_ID(N'dbo.audit_logs'))
    CREATE INDEX IX_audit_entity ON dbo.audit_logs(entity_name, entity_id);
GO

-- Đánh dấu các migration nền tảng đã có mặt khi tạo mới từ schema v2.0
IF NOT EXISTS (SELECT 1 FROM dbo.schema_migrations WHERE migration_id = '001_baseline_schema')
    INSERT INTO dbo.schema_migrations (migration_id, description, applied_by)
    VALUES ('001_baseline_schema', N'Lược đồ cơ sở AquaBill v1', SYSTEM_USER);
IF NOT EXISTS (SELECT 1 FROM dbo.schema_migrations WHERE migration_id = '002_enterprise_hardening')
    INSERT INTO dbo.schema_migrations (migration_id, description, applied_by)
    VALUES ('002_enterprise_hardening', N'Nâng cấp Enterprise v2: Audit, Settings, Replacement, Void Reading, Maker-Checker, Sequence', SYSTEM_USER);
GO

-- ============================================================================
-- AquaBill - Dữ liệu danh mục nền tảng (Production-Safe, Idempotent)
-- Lưu ý bảo mật:
--   - File này CHỈ nạp danh mục cốt lõi (roles, customer_types, system_settings).
--   - Nạp danh mục cốt lõi (roles, customer_types, system_settings) và 5 tài khoản mặc định (mật khẩu: 123456).
--   - Tài khoản mặc định tự động nâng cấp lên PBKDF2-SHA256 120.000 vòng ngay khi đăng nhập lần đầu.
--   - Để nạp thêm dữ liệu khách hàng/đồng hồ/hóa đơn mẫu, xem:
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

-- 4. Tài khoản người dùng mặc định (mật khẩu chung: 123456)
DECLARE @DefaultPwdHash VARCHAR(255) = 'SHA256:' + LOWER(CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', N'AquaBill@2026:123456'), 2));

IF NOT EXISTS (SELECT 1 FROM dbo.users WHERE username = 'kieugiahuy')
    INSERT INTO dbo.users (username, password_hash, full_name, email, role_id, status, must_change_password)
    VALUES ('kieugiahuy', @DefaultPwdHash, N'Kiều Gia Huy', 'kieugiahuy@aquabill.local', (SELECT TOP 1 id FROM dbo.roles WHERE role_code = 'admin'), 'active', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.users WHERE username = 'ngogiahuy')
    INSERT INTO dbo.users (username, password_hash, full_name, email, role_id, status, must_change_password)
    VALUES ('ngogiahuy', @DefaultPwdHash, N'Ngô Gia Huy', 'ngogiahuy@aquabill.local', (SELECT TOP 1 id FROM dbo.roles WHERE role_code = 'accountant'), 'active', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.users WHERE username = 'nguyentrungduc')
    INSERT INTO dbo.users (username, password_hash, full_name, email, role_id, status, must_change_password)
    VALUES ('nguyentrungduc', @DefaultPwdHash, N'Nguyễn Trung Đức', 'nguyentrungduc@aquabill.local', (SELECT TOP 1 id FROM dbo.roles WHERE role_code = 'staff'), 'active', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.users WHERE username = 'dinhtiendat')
    INSERT INTO dbo.users (username, password_hash, full_name, email, role_id, status, must_change_password)
    VALUES ('dinhtiendat', @DefaultPwdHash, N'Đinh Tiến Đạt', 'dinhtiendat@aquabill.local', (SELECT TOP 1 id FROM dbo.roles WHERE role_code = 'reader'), 'active', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.users WHERE username = 'nguyenduyanh')
    INSERT INTO dbo.users (username, password_hash, full_name, email, role_id, status, must_change_password)
    VALUES ('nguyenduyanh', @DefaultPwdHash, N'Nguyễn Duy Anh', 'nguyenduyanh@aquabill.local', (SELECT TOP 1 id FROM dbo.roles WHERE role_code = 'manager'), 'active', 0);
GO

-- ============================================================================
-- AquaBill - Views và Stored Procedures (Chuẩn v2, An toàn đồng thời)
-- ============================================================================

USE AquaBill;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.seq_payment_tx_code', N'SO') IS NULL
    CREATE SEQUENCE dbo.seq_payment_tx_code AS BIGINT START WITH 1001 INCREMENT BY 1;
GO

IF OBJECT_ID(N'dbo.seq_invoice_code', N'SO') IS NULL
    CREATE SEQUENCE dbo.seq_invoice_code AS BIGINT START WITH 1001 INCREMENT BY 1;
GO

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
    c.tax_code         AS customer_tax_code,
    c.citizen_id       AS customer_citizen_id,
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
    i.approval_status,
    i.e_invoice_status,
    i.e_invoice_lookup_code,
    i.note,
    i.created_at
FROM dbo.invoices i
INNER JOIN dbo.customers c ON c.id = i.customer_id
INNER JOIN dbo.customer_types ct ON ct.id = c.customer_type_id
INNER JOIN dbo.billing_periods bp ON bp.id = i.billing_period_id
INNER JOIN dbo.water_tariffs wt ON wt.id = i.tariff_id;
GO

CREATE OR ALTER VIEW dbo.vw_InvoicePrint
AS
SELECT
    v.id               AS invoice_id,
    v.invoice_code,
    v.customer_code,
    v.customer_name,
    v.customer_phone,
    v.customer_address,
    v.customer_tax_code,
    v.customer_citizen_id,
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
    v.e_invoice_status,
    d.tier_order,
    d.range_label,
    d.quantity,
    d.unit_price,
    d.amount           AS tier_amount
FROM dbo.vw_InvoiceSummary v
LEFT JOIN dbo.invoice_details d ON d.invoice_id = v.id;
GO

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
  AND v.approval_status <> 'cancel_pending'
  AND v.remaining_amount > 0;
GO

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

    IF @payment_method NOT IN ('cash', 'bank_transfer', 'e_wallet')
    BEGIN
        THROW 50006, N'Phương thức thanh toán không hợp lệ.', 1;
    END

    BEGIN TRANSACTION;

    DECLARE @total_amount DECIMAL(18,2),
            @paid_amount DECIMAL(18,2),
            @status VARCHAR(20),
            @approval_status VARCHAR(20),
            @remaining DECIMAL(18,2);

    SELECT
        @total_amount    = total_amount,
        @paid_amount     = paid_amount,
        @status          = status,
        @approval_status = approval_status
    FROM dbo.invoices WITH (UPDLOCK, ROWLOCK)
    WHERE id = @invoice_id;

    IF @total_amount IS NULL
    BEGIN
        THROW 50002, N'Không tìm thấy hóa đơn cần thanh toán.', 1;
    END

    IF @status IN ('draft', 'cancelled')
    BEGIN
        THROW 50003, N'Không thể thanh toán chứng từ bản nháp hoặc đã hủy.', 1;
    END

    IF @approval_status = 'cancel_pending'
    BEGIN
        THROW 50007, N'Chứng từ đang chờ duyệt hủy (Maker-Checker), không thể thu tiền.', 1;
    END

    SET @remaining = @total_amount - @paid_amount;

    IF @remaining <= 0 OR @status = 'paid'
    BEGIN
        THROW 50004, N'Chứng từ này đã được thanh toán đủ trước đó.', 1;
    END

    IF @amount > @remaining
    BEGIN
        THROW 50005, N'Số tiền thanh toán vượt quá công nợ còn lại.', 1;
    END

    DECLARE @seqVal BIGINT = NEXT VALUE FOR dbo.seq_payment_tx_code;
    SET @transaction_code = 'GD-' + FORMAT(GETDATE(), 'yyyyMM') + '-' + RIGHT('000000' + CAST(@seqVal AS VARCHAR(20)), 6);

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
