-- =============================================================================
-- AquaBill – Common SQL Queries
-- =============================================================================

USE aqua_bill;

-- 1. Lấy biểu giá đang hiệu lực cùng các bậc tiêu thụ cho nhóm khách hàng
SELECT wt.id, wt.code, wt.name, ct.name AS customer_type_name,
       tt.tier_order, tt.min_usage, tt.max_usage, tt.unit_price
FROM water_tariffs wt
INNER JOIN customer_types ct ON ct.id = wt.customer_type_id
INNER JOIN tariff_tiers tt ON tt.tariff_id = wt.id
WHERE wt.status = 'active'
ORDER BY wt.customer_type_id, tt.tier_order;

-- 2. Danh sách chỉ số nước chưa lập hóa đơn trong kỳ hiện tại
SELECT mr.id AS meter_reading_id, wm.meter_code, c.customer_code, c.full_name,
       mr.previous_reading, mr.current_reading, mr.consumption, bp.period_name
FROM meter_readings mr
INNER JOIN water_meters wm ON wm.id = mr.water_meter_id
INNER JOIN customers c ON c.id = wm.customer_id
INNER JOIN billing_periods bp ON bp.id = mr.billing_period_id
LEFT JOIN invoices i ON i.meter_reading_id = mr.id AND i.status != 'cancelled'
WHERE i.id IS NULL;

-- 3. Thống kê doanh thu và công nợ theo kỳ thanh toán
SELECT bp.period_code,
       COUNT(i.id) AS total_invoices,
       SUM(i.consumption) AS total_consumption_m3,
       SUM(i.total_amount) AS total_billed,
       SUM(i.paid_amount) AS total_collected,
       SUM(i.total_amount - i.paid_amount) AS total_debt
FROM invoices i
INNER JOIN billing_periods bp ON bp.id = i.billing_period_id
WHERE i.status != 'cancelled'
GROUP BY bp.period_code
ORDER BY bp.period_code DESC;

-- 4. Tổng hợp công nợ theo từng khách hàng
SELECT c.customer_code, c.full_name, c.phone,
       COUNT(i.id) AS unpaid_invoices,
       SUM(i.total_amount - i.paid_amount) AS remaining_debt
FROM customers c
INNER JOIN invoices i ON i.customer_id = c.id
WHERE i.status IN ('unpaid', 'partial', 'overdue')
GROUP BY c.id, c.customer_code, c.full_name, c.phone
HAVING remaining_debt > 0
ORDER BY remaining_debt DESC;
