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
