-- ============================================================================
-- Migration 002: Enterprise Hardening v2 (Idempotent, KHÔNG mất dữ liệu)
-- Nâng cấp an toàn từ v1 (001_baseline_schema) lên v2 mà KHÔNG xóa bảng.
-- Chạy trực tiếp trên database đích đang kết nối (KHÔNG hardcode USE AquaBill).
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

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

-- 1. Cột bảo mật trên dbo.users
IF COL_LENGTH(N'dbo.users', N'failed_login_count') IS NULL
    ALTER TABLE dbo.users ADD failed_login_count INT NOT NULL CONSTRAINT DF_users_failed_login DEFAULT (0);
IF COL_LENGTH(N'dbo.users', N'locked_until') IS NULL
    ALTER TABLE dbo.users ADD locked_until DATETIME2 NULL;
IF COL_LENGTH(N'dbo.users', N'must_change_password') IS NULL
    ALTER TABLE dbo.users ADD must_change_password BIT NOT NULL CONSTRAINT DF_users_must_change_pwd DEFAULT (0);
IF COL_LENGTH(N'dbo.users', N'password_changed_at') IS NULL
    ALTER TABLE dbo.users ADD password_changed_at DATETIME2 NULL;
GO

-- 2. Cột mã số thuế & CCCD trên dbo.customers
IF COL_LENGTH(N'dbo.customers', N'tax_code') IS NULL
    ALTER TABLE dbo.customers ADD tax_code VARCHAR(20) NULL;
IF COL_LENGTH(N'dbo.customers', N'citizen_id') IS NULL
    ALTER TABLE dbo.customers ADD citizen_id VARCHAR(20) NULL;
GO

-- 3. Nâng cấp dbo.meter_readings (void an toàn + replacement_old_consumption)
IF COL_LENGTH(N'dbo.meter_readings', N'replacement_old_consumption') IS NULL
    ALTER TABLE dbo.meter_readings ADD replacement_old_consumption DECIMAL(12,2) NOT NULL CONSTRAINT DF_readings_repl_old DEFAULT (0.00) CONSTRAINT CK_readings_repl_old CHECK (replacement_old_consumption >= 0);
IF COL_LENGTH(N'dbo.meter_readings', N'is_voided') IS NULL
    ALTER TABLE dbo.meter_readings ADD is_voided BIT NOT NULL CONSTRAINT DF_readings_voided DEFAULT (0);
IF COL_LENGTH(N'dbo.meter_readings', N'void_reason') IS NULL
    ALTER TABLE dbo.meter_readings ADD void_reason NVARCHAR(255) NULL;
IF COL_LENGTH(N'dbo.meter_readings', N'voided_at') IS NULL
    ALTER TABLE dbo.meter_readings ADD voided_at DATETIME2 NULL;
IF COL_LENGTH(N'dbo.meter_readings', N'voided_by') IS NULL
    ALTER TABLE dbo.meter_readings ADD voided_by INT NULL CONSTRAINT FK_readings_voided_by FOREIGN KEY REFERENCES dbo.users(id);
GO

-- Gỡ ràng buộc unique cũ UQ_meter_period (nếu còn) để thay bằng filtered unique index WHERE is_voided = 0
IF EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'UQ_meter_period' AND parent_object_id = OBJECT_ID(N'dbo.meter_readings'))
    ALTER TABLE dbo.meter_readings DROP CONSTRAINT UQ_meter_period;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_readings_meter_period_active' AND object_id = OBJECT_ID(N'dbo.meter_readings'))
    CREATE UNIQUE INDEX UX_readings_meter_period_active ON dbo.meter_readings(water_meter_id, billing_period_id) WHERE is_voided = 0;
GO

-- 4. Bảng theo dõi thay đồng hồ giữa kỳ
IF OBJECT_ID(N'dbo.meter_replacements', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.meter_replacements (
        id                       INT IDENTITY(1,1) PRIMARY KEY,
        customer_id              INT           NOT NULL,
        old_meter_id             INT           NOT NULL,
        new_meter_id             INT           NOT NULL,
        replaced_at              DATE          NOT NULL,
        old_last_billed_reading  DECIMAL(12,2) NOT NULL,
        old_final_reading        DECIMAL(12,2) NOT NULL,
        old_unbilled_consumption DECIMAL(12,2) NOT NULL,
        new_initial_reading      DECIMAL(12,2) NOT NULL,
        consumed_in_reading_id   INT           NULL,
        reason                   NVARCHAR(255) NULL,
        replaced_by              INT           NULL,
        created_at               DATETIME2     NOT NULL CONSTRAINT DF_replacements_created DEFAULT (SYSDATETIME()),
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

-- 5. Maker-Checker trên dbo.water_tariffs
IF COL_LENGTH(N'dbo.water_tariffs', N'approval_status') IS NULL
    ALTER TABLE dbo.water_tariffs ADD approval_status VARCHAR(20) NOT NULL CONSTRAINT DF_tariffs_approval DEFAULT ('approved') CONSTRAINT CK_tariffs_approval CHECK (approval_status IN ('pending', 'approved', 'rejected'));
IF COL_LENGTH(N'dbo.water_tariffs', N'created_by') IS NULL
    ALTER TABLE dbo.water_tariffs ADD created_by INT NULL CONSTRAINT FK_tariffs_created_by FOREIGN KEY REFERENCES dbo.users(id);
IF COL_LENGTH(N'dbo.water_tariffs', N'approved_by') IS NULL
    ALTER TABLE dbo.water_tariffs ADD approved_by INT NULL CONSTRAINT FK_tariffs_approved_by FOREIGN KEY REFERENCES dbo.users(id);
IF COL_LENGTH(N'dbo.water_tariffs', N'approved_at') IS NULL
    ALTER TABLE dbo.water_tariffs ADD approved_at DATETIME2 NULL;
IF COL_LENGTH(N'dbo.water_tariffs', N'approval_note') IS NULL
    ALTER TABLE dbo.water_tariffs ADD approval_note NVARCHAR(255) NULL;
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_tariffs_dates' AND parent_object_id = OBJECT_ID(N'dbo.water_tariffs'))
    ALTER TABLE dbo.water_tariffs ADD CONSTRAINT CK_tariffs_dates CHECK (effective_to IS NULL OR effective_to >= effective_from);
GO

-- 6. Maker-Checker & metadata HĐĐT trên dbo.invoices
IF COL_LENGTH(N'dbo.invoices', N'approval_status') IS NULL
    ALTER TABLE dbo.invoices ADD approval_status VARCHAR(20) NOT NULL CONSTRAINT DF_invoices_approval DEFAULT ('approved') CONSTRAINT CK_invoices_approval CHECK (approval_status IN ('approved', 'cancel_pending', 'cancel_approved', 'cancel_rejected'));
IF COL_LENGTH(N'dbo.invoices', N'created_by') IS NULL
    ALTER TABLE dbo.invoices ADD created_by INT NULL CONSTRAINT FK_invoices_created_by FOREIGN KEY REFERENCES dbo.users(id);
IF COL_LENGTH(N'dbo.invoices', N'cancel_requested_by') IS NULL
    ALTER TABLE dbo.invoices ADD cancel_requested_by INT NULL CONSTRAINT FK_invoices_cancel_req_by FOREIGN KEY REFERENCES dbo.users(id);
IF COL_LENGTH(N'dbo.invoices', N'cancel_requested_at') IS NULL
    ALTER TABLE dbo.invoices ADD cancel_requested_at DATETIME2 NULL;
IF COL_LENGTH(N'dbo.invoices', N'cancel_reason') IS NULL
    ALTER TABLE dbo.invoices ADD cancel_reason NVARCHAR(255) NULL;
IF COL_LENGTH(N'dbo.invoices', N'cancel_approved_by') IS NULL
    ALTER TABLE dbo.invoices ADD cancel_approved_by INT NULL CONSTRAINT FK_invoices_cancel_app_by FOREIGN KEY REFERENCES dbo.users(id);
IF COL_LENGTH(N'dbo.invoices', N'cancel_approved_at') IS NULL
    ALTER TABLE dbo.invoices ADD cancel_approved_at DATETIME2 NULL;
IF COL_LENGTH(N'dbo.invoices', N'e_invoice_provider') IS NULL
    ALTER TABLE dbo.invoices ADD e_invoice_provider VARCHAR(50) NULL;
IF COL_LENGTH(N'dbo.invoices', N'e_invoice_status') IS NULL
    ALTER TABLE dbo.invoices ADD e_invoice_status VARCHAR(30) NOT NULL CONSTRAINT DF_invoices_einv_status DEFAULT ('not_issued') CONSTRAINT CK_invoices_einv_status CHECK (e_invoice_status IN ('not_issued', 'pending', 'issued', 'failed', 'cancelled'));
IF COL_LENGTH(N'dbo.invoices', N'e_invoice_lookup_code') IS NULL
    ALTER TABLE dbo.invoices ADD e_invoice_lookup_code VARCHAR(100) NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_invoices_period' AND object_id = OBJECT_ID(N'dbo.invoices'))
    CREATE INDEX IX_invoices_period ON dbo.invoices(billing_period_id);
GO

-- 7. Bảng system_settings & audit_logs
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

-- 8. Sequence đánh số hóa đơn và giao dịch thanh toán (đặt START sau max số hiện có để không trùng)
IF OBJECT_ID(N'dbo.seq_invoice_code', N'SO') IS NULL
    CREATE SEQUENCE dbo.seq_invoice_code AS BIGINT START WITH 1001 INCREMENT BY 1;
GO

IF OBJECT_ID(N'dbo.seq_payment_tx_code', N'SO') IS NULL
    CREATE SEQUENCE dbo.seq_payment_tx_code AS BIGINT START WITH 1001 INCREMENT BY 1;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.schema_migrations WHERE migration_id = '002_enterprise_hardening')
    INSERT INTO dbo.schema_migrations (migration_id, description, applied_by)
    VALUES ('002_enterprise_hardening', N'Nâng cấp Enterprise v2: Audit, Settings, Replacement, Void Reading, Maker-Checker, Sequence', SYSTEM_USER);
GO
