using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Data
{
    public static class DbHelper
    {
        private static string _connectionStringOverride;
        private static string _runtimeConnectionString;

        public static int CommandTimeoutSeconds
        {
            get
            {
                string raw = ConfigurationManager.AppSettings["SqlCommandTimeoutSeconds"];
                int val;
                if (int.TryParse(raw, out val) && val >= 5 && val <= 300)
                {
                    return val;
                }
                return 30;
            }
        }

        internal static void SetConnectionStringOverrideForTesting(string connectionString)
        {
            _connectionStringOverride = string.IsNullOrWhiteSpace(connectionString) ? null : connectionString;
            DbSchemaCapabilities.Invalidate();
        }

        internal static void RefreshConnectionStringCache(string connectionString = null)
        {
            _runtimeConnectionString = string.IsNullOrWhiteSpace(connectionString) ? null : connectionString;
            DbSchemaCapabilities.Invalidate();
        }

        public static string GetConnectionString()
        {
            if (!string.IsNullOrWhiteSpace(_connectionStringOverride))
            {
                return _connectionStringOverride;
            }

            if (!string.IsNullOrWhiteSpace(_runtimeConnectionString))
            {
                return _runtimeConnectionString;
            }

            try
            {
                ConnectionStringSettings cfg = ConfigurationManager.ConnectionStrings["AquaBillSqlServer"];
                if (cfg != null && !string.IsNullOrWhiteSpace(cfg.ConnectionString))
                {
                    _runtimeConnectionString = cfg.ConnectionString;
                    return _runtimeConnectionString;
                }
            }
            catch (ConfigurationErrorsException)
            {
                // Fallback khi .NET ConfigurationManager bị lệch cache sau khi Protect/Unprotect section DPAPI trong runtime
            }

            try
            {
                Configuration exeConfig = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                ConnectionStringsSection csSec = exeConfig.GetSection("connectionStrings") as ConnectionStringsSection;
                ConnectionStringSettings exeCfg = csSec != null ? csSec.ConnectionStrings["AquaBillSqlServer"] : null;
                if (exeCfg != null && !string.IsNullOrWhiteSpace(exeCfg.ConnectionString))
                {
                    _runtimeConnectionString = exeCfg.ConnectionString;
                    return _runtimeConnectionString;
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("DbHelper.GetConnectionString", "Không đọc được chuỗi kết nối từ OpenExeConfiguration.", ex);
            }

            return @"Data Source=.\SQLEXPRESS;Initial Catalog=AquaBill;Integrated Security=True;TrustServerCertificate=True;";
        }

        public static SqlConnection CreateConnection()
        {
            SqlConnection conn = new SqlConnection(GetConnectionString());
            conn.Open();
            return conn;
        }

        public static bool TestConnection(out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                using (SqlConnection conn = CreateConnection())
                {
                    using (SqlCommand cmd = new SqlCommand("SELECT 1", conn))
                    {
                        cmd.CommandTimeout = Math.Min(CommandTimeoutSeconds, 15);
                        cmd.ExecuteScalar();
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                AppLogger.Warn("DbHelper.TestConnection", "Kiểm tra kết nối SQL Server thất bại.", ex);
                errorMessage = ex.Message;
                return false;
            }
        }

        public static DataTable QueryTable(string sql, params SqlParameter[] parameters)
        {
            DataTable dt = new DataTable();
            using (SqlConnection conn = CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.CommandTimeout = CommandTimeoutSeconds;
                if (parameters != null && parameters.Length > 0)
                {
                    cmd.Parameters.AddRange(parameters);
                }
                using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(dt);
                }
            }
            return dt;
        }

        public static object ExecuteScalar(string sql, params SqlParameter[] parameters)
        {
            using (SqlConnection conn = CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.CommandTimeout = CommandTimeoutSeconds;
                if (parameters != null && parameters.Length > 0)
                {
                    cmd.Parameters.AddRange(parameters);
                }
                return cmd.ExecuteScalar();
            }
        }

        public static int ExecuteNonQuery(string sql, params SqlParameter[] parameters)
        {
            using (SqlConnection conn = CreateConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.CommandTimeout = CommandTimeoutSeconds;
                if (parameters != null && parameters.Length > 0)
                {
                    cmd.Parameters.AddRange(parameters);
                }
                return cmd.ExecuteNonQuery();
            }
        }

        public static string SafeString(DataRow row, string col)
        {
            if (row == null || !row.Table.Columns.Contains(col) || row[col] == DBNull.Value) return string.Empty;
            return Convert.ToString(row[col]);
        }

        public static int SafeInt(DataRow row, string col)
        {
            if (row == null || !row.Table.Columns.Contains(col) || row[col] == DBNull.Value) return 0;
            return Convert.ToInt32(row[col]);
        }

        public static bool SafeBool(DataRow row, string col)
        {
            if (row == null || !row.Table.Columns.Contains(col) || row[col] == DBNull.Value) return false;
            return Convert.ToBoolean(row[col]);
        }

        public static decimal SafeDecimal(DataRow row, string col)
        {
            if (row == null || !row.Table.Columns.Contains(col) || row[col] == DBNull.Value) return 0m;
            return Convert.ToDecimal(row[col]);
        }

        public static decimal? SafeNullableDecimal(DataRow row, string col)
        {
            if (row == null || !row.Table.Columns.Contains(col) || row[col] == DBNull.Value) return null;
            return Convert.ToDecimal(row[col]);
        }

        public static DateTime SafeDate(DataRow row, string col)
        {
            if (row == null || !row.Table.Columns.Contains(col) || row[col] == DBNull.Value) return DateTime.Today;
            return Convert.ToDateTime(row[col]);
        }

        public static DateTime? SafeNullableDate(DataRow row, string col)
        {
            if (row == null || !row.Table.Columns.Contains(col) || row[col] == DBNull.Value) return null;
            return Convert.ToDateTime(row[col]);
        }
    }
}
