-- ============================================================================
-- Migration 001: Baseline Schema v1 (Idempotent, KHÔNG DROP TABLE, KHÔNG USE DB)
-- Chạy trực tiếp trên database đích đang kết nối.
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

IF OBJECT_ID(N'dbo.users', N'U') IS NULL
BEGIN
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
END
GO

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

IF OBJECT_ID(N'dbo.customers', N'U') IS NULL
BEGIN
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
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_customers_type' AND object_id = OBJECT_ID(N'dbo.customers'))
    CREATE INDEX IX_customers_type ON dbo.customers(customer_type_id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_customers_name' AND object_id = OBJECT_ID(N'dbo.customers'))
    CREATE INDEX IX_customers_name ON dbo.customers(full_name);
GO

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

IF OBJECT_ID(N'dbo.meter_readings', N'U') IS NULL
BEGIN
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
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_readings_period' AND object_id = OBJECT_ID(N'dbo.meter_readings'))
    CREATE INDEX IX_readings_period ON dbo.meter_readings(billing_period_id);
GO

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
        created_at       DATETIME2     NOT NULL CONSTRAINT DF_tariffs_created DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_tariffs_type FOREIGN KEY (customer_type_id) REFERENCES dbo.customer_types(id),
        CONSTRAINT CK_tariffs_status CHECK (status IN ('active', 'inactive'))
    );
END
GO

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

IF OBJECT_ID(N'dbo.invoices', N'U') IS NULL
BEGIN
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
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_invoices_customer' AND object_id = OBJECT_ID(N'dbo.invoices'))
    CREATE INDEX IX_invoices_customer ON dbo.invoices(customer_id);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_invoices_status' AND object_id = OBJECT_ID(N'dbo.invoices'))
    CREATE INDEX IX_invoices_status ON dbo.invoices(status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_invoices_active_reading' AND object_id = OBJECT_ID(N'dbo.invoices'))
    CREATE UNIQUE INDEX UX_invoices_active_reading ON dbo.invoices(meter_reading_id) WHERE status <> 'cancelled';
GO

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

IF NOT EXISTS (SELECT 1 FROM dbo.schema_migrations WHERE migration_id = '001_baseline_schema')
    INSERT INTO dbo.schema_migrations (migration_id, description, applied_by)
    VALUES ('001_baseline_schema', N'Lược đồ cơ sở AquaBill v1', SYSTEM_USER);
GO
