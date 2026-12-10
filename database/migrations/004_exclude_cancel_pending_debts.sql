-- Migration 004: Exclude invoices awaiting cancellation from all debt consumers.
-- Safe to re-run; updates a view only and does not modify invoice data.

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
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
