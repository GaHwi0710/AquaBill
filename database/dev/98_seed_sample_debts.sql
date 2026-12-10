-- ============================================================================
-- AquaBill - Script tạo nhiều mẫu công nợ (Hóa đơn nợ, quá hạn, trả một phần)
-- Chạy sau khi đã có dữ liệu nền từ 99_dev_reset_and_seed.sql
-- Script được viết theo hướng idempotent (chỉ thêm nếu chưa tồn tại invoice_code)
-- ============================================================================
USE AquaBill;
GO

SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Đảm bảo có thêm kỳ 09/2026 và 10/2026 để tạo nhiều mẫu công nợ không trùng chỉ số cũ
IF NOT EXISTS (SELECT 1 FROM dbo.billing_periods WHERE period_code = '09/2026')
    INSERT INTO dbo.billing_periods (period_code, period_name, start_date, end_date, status)
    VALUES ('09/2026', N'Kỳ tháng 09/2026', '2026-09-01', '2026-09-30', 'closed');

IF NOT EXISTS (SELECT 1 FROM dbo.billing_periods WHERE period_code = '10/2026')
    INSERT INTO dbo.billing_periods (period_code, period_name, start_date, end_date, status)
    VALUES ('10/2026', N'Kỳ tháng 10/2026', '2026-10-01', '2026-10-31', 'closed');
GO

-- Đảm bảo có thêm 1 chỉ số kỳ 11/2026 cho Khách hàng 6 (Trường Tiểu học Kim Liên) để tạo mẫu công nợ quá hạn
IF NOT EXISTS (SELECT 1 FROM dbo.meter_readings WHERE water_meter_id = 6 AND billing_period_id = 1 AND is_voided = 0)
BEGIN
    INSERT INTO dbo.meter_readings (
        water_meter_id, billing_period_id, previous_reading, current_reading,
        replacement_old_consumption, consumption, reading_type, meter_max_scale,
        reading_date, recorded_by, note, is_voided
    )
    VALUES (
        6, 1, 3690.00, 3890.00,
        0.00, 200.00, 'normal', NULL,
        '2026-11-30', 5, N'Kỳ 11/2026 - mẫu công nợ quá hạn', 0
    );
END
GO

-- ----------------------------------------------------------------------------
-- Mẫu 1: Khách sạn Thăng Long (KD) - Kỳ 11/2026 - QUÁ HẠN (chưa thanh toán)
-- 150 m3: 50*12,000 + 100*15,000 = 2,100,000
-- VAT 5% = 105,000 | BVMT 10% = 210,000 | Tổng = 2,415,000
-- ----------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM dbo.invoices WHERE invoice_code = 'INV-202611-0001')
BEGIN
    DECLARE @p10_1 INT = (SELECT TOP 1 id FROM dbo.billing_periods WHERE period_code = '10/2026');
    INSERT INTO dbo.meter_readings (water_meter_id, billing_period_id, previous_reading, current_reading, replacement_old_consumption, consumption, reading_type, meter_max_scale, reading_date, recorded_by, note, is_voided)
    VALUES (8, @p10_1, 5950.00, 6100.00, 0.00, 150.00, 'normal', NULL, '2026-10-31', 5, N'Kỳ 10/2026 - mẫu công nợ', 0);
    DECLARE @r1 INT = SCOPE_IDENTITY();

    INSERT INTO dbo.invoices (
        invoice_code, customer_id, meter_reading_id, billing_period_id, tariff_id,
        previous_reading, current_reading, consumption,
        water_amount, tax_amount, env_fee_amount, total_amount, paid_amount,
        issue_date, due_date, status, approval_status, created_by, note
    )
    VALUES (
        'INV-202611-0001', 8, @r1, @p10_1, 2,
        5950.00, 6100.00, 150.00,
        2100000.00, 105000.00, 210000.00, 2415000.00, 0.00,
        '2026-10-31', '2026-11-15', 'overdue', 'approved', 4,
        N'Mẫu công nợ quá hạn - Khách sạn Thăng Long'
    );

    DECLARE @inv1 INT = SCOPE_IDENTITY();
    INSERT INTO dbo.invoice_details (invoice_id, tier_order, range_label, quantity, unit_price, amount) VALUES
    (@inv1, 1, N'Bậc 1 (0 - 50 m3)', 50.00, 12000.00, 600000.00),
    (@inv1, 2, N'Bậc 2 (> 50 m3)',  100.00, 15000.00, 1500000.00);
END
GO

-- ----------------------------------------------------------------------------
-- Mẫu 2: Nguyễn Văn An (SH) - Kỳ 12/2026 - CHƯA THANH TOÁN (trong hạn)
-- 25 m3: 10*5,000 + 10*6,000 + 5*7,000 = 145,000
-- VAT 5% = 7,250 | BVMT 10% = 14,500 | Tổng = 166,750
-- ----------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM dbo.invoices WHERE invoice_code = 'INV-202612-0001')
BEGIN
    DECLARE @p10_2 INT = (SELECT TOP 1 id FROM dbo.billing_periods WHERE period_code = '10/2026');
    INSERT INTO dbo.meter_readings (water_meter_id, billing_period_id, previous_reading, current_reading, replacement_old_consumption, consumption, reading_type, meter_max_scale, reading_date, recorded_by, note, is_voided)
    VALUES (1, @p10_2, 1225.00, 1250.00, 0.00, 25.00, 'normal', NULL, '2026-10-31', 5, N'Kỳ 10/2026 - mẫu công nợ', 0);
    DECLARE @r2 INT = SCOPE_IDENTITY();

    INSERT INTO dbo.invoices (
        invoice_code, customer_id, meter_reading_id, billing_period_id, tariff_id,
        previous_reading, current_reading, consumption,
        water_amount, tax_amount, env_fee_amount, total_amount, paid_amount,
        issue_date, due_date, status, approval_status, created_by, note
    )
    VALUES (
        'INV-202612-0001', 1, @r2, @p10_2, 1,
        1225.00, 1250.00, 25.00,
        145000.00, 7250.00, 14500.00, 166750.00, 0.00,
        '2026-12-02', '2026-12-17', 'unpaid', 'approved', 4,
        N'Mẫu công nợ mới phát hành - chưa thanh toán'
    );

    DECLARE @inv2 INT = SCOPE_IDENTITY();
    INSERT INTO dbo.invoice_details (invoice_id, tier_order, range_label, quantity, unit_price, amount) VALUES
    (@inv2, 1, N'Bậc 1 (0 - 10 m3)',  10.00, 5000.00, 50000.00),
    (@inv2, 2, N'Bậc 2 (10 - 20 m3)', 10.00, 6000.00, 60000.00),
    (@inv2, 3, N'Bậc 3 (20 - 30 m3)',  5.00, 7000.00, 35000.00);
END
GO

-- ----------------------------------------------------------------------------
-- Mẫu 3: Trần Thị Bích Ngọc (SH) - Kỳ 12/2026 - THANH TOÁN MỘT PHẦN
-- 18 m3: 10*5,000 + 8*6,000 = 98,000
-- VAT 5% = 4,900 | BVMT 10% = 9,800 | Tổng = 112,700 | Đã trả = 50,000
-- ----------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM dbo.invoices WHERE invoice_code = 'INV-202612-0002')
BEGIN
    DECLARE @p10_3 INT = (SELECT TOP 1 id FROM dbo.billing_periods WHERE period_code = '10/2026');
    INSERT INTO dbo.meter_readings (water_meter_id, billing_period_id, previous_reading, current_reading, replacement_old_consumption, consumption, reading_type, meter_max_scale, reading_date, recorded_by, note, is_voided)
    VALUES (2, @p10_3, 482.00, 500.00, 0.00, 18.00, 'normal', NULL, '2026-10-31', 5, N'Kỳ 10/2026 - mẫu công nợ', 0);
    DECLARE @r3 INT = SCOPE_IDENTITY();

    INSERT INTO dbo.invoices (
        invoice_code, customer_id, meter_reading_id, billing_period_id, tariff_id,
        previous_reading, current_reading, consumption,
        water_amount, tax_amount, env_fee_amount, total_amount, paid_amount,
        issue_date, due_date, status, approval_status, created_by, note
    )
    VALUES (
        'INV-202612-0002', 2, @r3, @p10_3, 1,
        482.00, 500.00, 18.00,
        98000.00, 4900.00, 9800.00, 112700.00, 50000.00,
        '2026-12-02', '2026-12-17', 'partial', 'approved', 4,
        N'Mẫu công nợ thanh toán một phần (ví điện tử)'
    );

    DECLARE @inv3 INT = SCOPE_IDENTITY();
    INSERT INTO dbo.invoice_details (invoice_id, tier_order, range_label, quantity, unit_price, amount) VALUES
    (@inv3, 1, N'Bậc 1 (0 - 10 m3)',  10.00, 5000.00, 50000.00),
    (@inv3, 2, N'Bậc 2 (10 - 20 m3)',  8.00, 6000.00, 48000.00);

    INSERT INTO dbo.payments (transaction_code, invoice_id, amount, payment_method, paid_at, collected_by, note)
    VALUES ('PAY-202612-0001', @inv3, 50000.00, 'e_wallet', '2026-12-05 09:30:00', 4, N'Khách hàng thanh toán trước 50,000đ');
END
GO

-- ----------------------------------------------------------------------------
-- Mẫu 4: Nhà hàng Sen Việt (KD) - Kỳ 12/2026 - THANH TOÁN MỘT PHẦN
-- 85 m3: 50*12,000 + 35*15,000 = 1,125,000
-- VAT 5% = 56,250 | BVMT 10% = 112,500 | Tổng = 1,293,750 | Đã trả = 500,000
-- ----------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM dbo.invoices WHERE invoice_code = 'INV-202612-0003')
BEGIN
    DECLARE @p10_4 INT = (SELECT TOP 1 id FROM dbo.billing_periods WHERE period_code = '10/2026');
    INSERT INTO dbo.meter_readings (water_meter_id, billing_period_id, previous_reading, current_reading, replacement_old_consumption, consumption, reading_type, meter_max_scale, reading_date, recorded_by, note, is_voided)
    VALUES (3, @p10_4, 2310.00, 2395.00, 0.00, 85.00, 'normal', NULL, '2026-10-31', 5, N'Kỳ 10/2026 - mẫu công nợ', 0);
    DECLARE @r4 INT = SCOPE_IDENTITY();

    INSERT INTO dbo.invoices (
        invoice_code, customer_id, meter_reading_id, billing_period_id, tariff_id,
        previous_reading, current_reading, consumption,
        water_amount, tax_amount, env_fee_amount, total_amount, paid_amount,
        issue_date, due_date, status, approval_status, created_by, note
    )
    VALUES (
        'INV-202612-0003', 3, @r4, @p10_4, 2,
        2310.00, 2395.00, 85.00,
        1125000.00, 56250.00, 112500.00, 1293750.00, 500000.00,
        '2026-12-02', '2026-12-17', 'partial', 'approved', 4,
        N'Mẫu công nợ thanh toán một phần (chuyển khoản)'
    );

    DECLARE @inv4 INT = SCOPE_IDENTITY();
    INSERT INTO dbo.invoice_details (invoice_id, tier_order, range_label, quantity, unit_price, amount) VALUES
    (@inv4, 1, N'Bậc 1 (0 - 50 m3)', 50.00, 12000.00, 600000.00),
    (@inv4, 2, N'Bậc 2 (> 50 m3)',  35.00, 15000.00, 525000.00);

    INSERT INTO dbo.payments (transaction_code, invoice_id, amount, payment_method, paid_at, collected_by, note)
    VALUES ('PAY-202612-0002', @inv4, 500000.00, 'bank_transfer', '2026-12-06 14:15:00', 4, N'Chuyển khoản đợt 1');
END
GO

-- ----------------------------------------------------------------------------
-- Mẫu 5: Xưởng In Hoàn Kiếm (SX) - Kỳ 12/2026 - QUÁ HẠN (chưa thanh toán)
-- 140 m3: 100*9,500 + 40*11,500 = 1,410,000
-- VAT 5% = 70,500 | BVMT 0% = 0 | Tổng = 1,480,500
-- ----------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM dbo.invoices WHERE invoice_code = 'INV-202612-0004')
BEGIN
    DECLARE @p09_5 INT = (SELECT TOP 1 id FROM dbo.billing_periods WHERE period_code = '09/2026');
    INSERT INTO dbo.meter_readings (water_meter_id, billing_period_id, previous_reading, current_reading, replacement_old_consumption, consumption, reading_type, meter_max_scale, reading_date, recorded_by, note, is_voided)
    VALUES (5, @p09_5, 4840.00, 4980.00, 0.00, 140.00, 'normal', NULL, '2026-09-30', 5, N'Kỳ 09/2026 - mẫu công nợ', 0);
    DECLARE @r5 INT = SCOPE_IDENTITY();

    INSERT INTO dbo.invoices (
        invoice_code, customer_id, meter_reading_id, billing_period_id, tariff_id,
        previous_reading, current_reading, consumption,
        water_amount, tax_amount, env_fee_amount, total_amount, paid_amount,
        issue_date, due_date, status, approval_status, created_by, note
    )
    VALUES (
        'INV-202612-0004', 5, @r5, @p09_5, 3,
        4840.00, 4980.00, 140.00,
        1410000.00, 70500.00, 0.00, 1480500.00, 0.00,
        '2026-09-30', '2026-10-15', 'overdue', 'approved', 4,
        N'Mẫu công nợ quá hạn - khối sản xuất'
    );

    DECLARE @inv5 INT = SCOPE_IDENTITY();
    INSERT INTO dbo.invoice_details (invoice_id, tier_order, range_label, quantity, unit_price, amount) VALUES
    (@inv5, 1, N'Bậc 1 (0 - 100 m3)', 100.00,  9500.00, 950000.00),
    (@inv5, 2, N'Bậc 2 (> 100 m3)',   40.00, 11500.00, 460000.00);
END
GO

-- ----------------------------------------------------------------------------
-- Mẫu 6: Trường Tiểu học Kim Liên (HC) - Kỳ 11/2026 - QUÁ HẠN (đã trả 1 phần)
-- 200 m3: 200*8,500 = 1,700,000
-- VAT 5% = 85,000 | BVMT 10% = 170,000 | Tổng = 1,955,000 | Đã trả = 800,000
-- ----------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM dbo.invoices WHERE invoice_code = 'INV-202611-0002')
BEGIN
    DECLARE @reading6 INT = (
        SELECT TOP 1 id FROM dbo.meter_readings
        WHERE water_meter_id = 6 AND billing_period_id = 1 AND is_voided = 0
        ORDER BY id DESC
    );

    IF @reading6 IS NOT NULL
    BEGIN
        INSERT INTO dbo.invoices (
            invoice_code, customer_id, meter_reading_id, billing_period_id, tariff_id,
            previous_reading, current_reading, consumption,
            water_amount, tax_amount, env_fee_amount, total_amount, paid_amount,
            issue_date, due_date, status, approval_status, created_by, note
        )
        VALUES (
            'INV-202611-0002', 6, @reading6, 1, 4,
            3690.00, 3890.00, 200.00,
            1700000.00, 85000.00, 170000.00, 1955000.00, 800000.00,
            '2026-11-30', '2026-12-08', 'overdue', 'approved', 4,
            N'Mẫu công nợ quá hạn - đã thanh toán một phần'
        );

        DECLARE @inv6 INT = SCOPE_IDENTITY();
        INSERT INTO dbo.invoice_details (invoice_id, tier_order, range_label, quantity, unit_price, amount) VALUES
        (@inv6, 1, N'Đồng giá (1 bậc)', 200.00, 8500.00, 1700000.00);

        INSERT INTO dbo.payments (transaction_code, invoice_id, amount, payment_method, paid_at, collected_by, note)
        VALUES ('PAY-202612-0003', @inv6, 800000.00, 'cash', '2026-12-09 10:00:00', 4, N'Thanh toán tiền mặt một phần');
    END
END
GO

PRINT N'Đã tạo xong 6 mẫu công nợ đa dạng (unpaid, partial, overdue).';
GO
