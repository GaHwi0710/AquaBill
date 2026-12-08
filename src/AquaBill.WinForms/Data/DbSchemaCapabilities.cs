using System;
using System.Data.SqlClient;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Data
{
    /// <summary>
    /// Kiểm tra an toàn các bảng/cột mở rộng của lược đồ v2 để ứng dụng vận hành tương thích
    /// với cả cơ sở dữ liệu đã nâng cấp (v2) lẫn cơ sở dữ liệu v1 chưa chạy migration.
    /// </summary>
    public sealed class DbSchemaCapabilities
    {
        private static readonly object SyncLock = new object();
        private static string _cachedConnKey;
        private static DbSchemaCapabilities _cached;

        public bool HasUsersSecurityColumns { get; private set; }
        public bool HasCustomerTaxColumns { get; private set; }
        public bool HasMeterReplacementsTable { get; private set; }
        public bool HasReadingVoidColumns { get; private set; }
        public bool HasTariffApprovalColumns { get; private set; }
        public bool HasInvoiceApprovalColumns { get; private set; }
        public bool HasInvoiceEInvoiceColumns { get; private set; }
        public bool HasAuditLogsTable { get; private set; }
        public bool HasSystemSettingsTable { get; private set; }
        public bool HasSequences { get; private set; }

        public bool IsV2FullyMigrated
        {
            get
            {
                return HasUsersSecurityColumns
                    && HasCustomerTaxColumns
                    && HasMeterReplacementsTable
                    && HasReadingVoidColumns
                    && HasTariffApprovalColumns
                    && HasInvoiceApprovalColumns
                    && HasAuditLogsTable
                    && HasSystemSettingsTable
                    && HasSequences;
            }
        }

        public static void Invalidate()
        {
            lock (SyncLock)
            {
                _cached = null;
                _cachedConnKey = null;
            }
        }

        public static DbSchemaCapabilities Current()
        {
            string connKey = DbHelper.GetConnectionString() ?? string.Empty;
            lock (SyncLock)
            {
                if (_cached != null && string.Equals(_cachedConnKey, connKey, StringComparison.Ordinal))
                {
                    return _cached;
                }
            }

            DbSchemaCapabilities probed = Probe(connKey);
            lock (SyncLock)
            {
                _cachedConnKey = connKey;
                _cached = probed;
                return _cached;
            }
        }

        private static DbSchemaCapabilities Probe(string connStr)
        {
            DbSchemaCapabilities cap = new DbSchemaCapabilities();
            if (string.IsNullOrWhiteSpace(connStr)) return cap;

            try
            {
                using (SqlConnection conn = DbHelper.CreateConnection())
                {
                    const string sql = @"
SELECT
    CASE WHEN COL_LENGTH(N'dbo.users', N'failed_login_count') IS NOT NULL
          AND COL_LENGTH(N'dbo.users', N'locked_until') IS NOT NULL
          AND COL_LENGTH(N'dbo.users', N'must_change_password') IS NOT NULL THEN 1 ELSE 0 END AS has_users_sec,
    CASE WHEN COL_LENGTH(N'dbo.customers', N'tax_code') IS NOT NULL
          AND COL_LENGTH(N'dbo.customers', N'citizen_id') IS NOT NULL THEN 1 ELSE 0 END AS has_cust_tax,
    CASE WHEN OBJECT_ID(N'dbo.meter_replacements', N'U') IS NOT NULL THEN 1 ELSE 0 END AS has_repl,
    CASE WHEN COL_LENGTH(N'dbo.meter_readings', N'is_voided') IS NOT NULL
          AND COL_LENGTH(N'dbo.meter_readings', N'replacement_old_consumption') IS NOT NULL THEN 1 ELSE 0 END AS has_reading_void,
    CASE WHEN COL_LENGTH(N'dbo.water_tariffs', N'approval_status') IS NOT NULL
          AND COL_LENGTH(N'dbo.water_tariffs', N'approved_by') IS NOT NULL THEN 1 ELSE 0 END AS has_tariff_app,
    CASE WHEN COL_LENGTH(N'dbo.invoices', N'approval_status') IS NOT NULL
          AND COL_LENGTH(N'dbo.invoices', N'cancel_requested_by') IS NOT NULL THEN 1 ELSE 0 END AS has_inv_app,
    CASE WHEN COL_LENGTH(N'dbo.invoices', N'e_invoice_status') IS NOT NULL THEN 1 ELSE 0 END AS has_inv_einv,
    CASE WHEN OBJECT_ID(N'dbo.audit_logs', N'U') IS NOT NULL THEN 1 ELSE 0 END AS has_audit,
    CASE WHEN OBJECT_ID(N'dbo.system_settings', N'U') IS NOT NULL THEN 1 ELSE 0 END AS has_settings,
    CASE WHEN OBJECT_ID(N'dbo.seq_invoice_code', N'SO') IS NOT NULL
          AND OBJECT_ID(N'dbo.seq_payment_tx_code', N'SO') IS NOT NULL THEN 1 ELSE 0 END AS has_seq;";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.CommandTimeout = DbHelper.CommandTimeoutSeconds;
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                cap.HasUsersSecurityColumns = r.GetInt32(0) == 1;
                                cap.HasCustomerTaxColumns = r.GetInt32(1) == 1;
                                cap.HasMeterReplacementsTable = r.GetInt32(2) == 1;
                                cap.HasReadingVoidColumns = r.GetInt32(3) == 1;
                                cap.HasTariffApprovalColumns = r.GetInt32(4) == 1;
                                cap.HasInvoiceApprovalColumns = r.GetInt32(5) == 1;
                                cap.HasInvoiceEInvoiceColumns = r.GetInt32(6) == 1;
                                cap.HasAuditLogsTable = r.GetInt32(7) == 1;
                                cap.HasSystemSettingsTable = r.GetInt32(8) == 1;
                                cap.HasSequences = r.GetInt32(9) == 1;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("DbSchemaCapabilities.Probe", "Không thể kiểm tra lược đồ DB, sử dụng chế độ tương thích v1.", ex);
            }

            return cap;
        }
    }
}
