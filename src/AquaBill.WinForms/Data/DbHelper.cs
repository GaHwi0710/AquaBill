using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace AquaBill.WinForms.Data
{
    public static class DbHelper
    {
        public static string GetConnectionString()
        {
            ConnectionStringSettings cfg = ConfigurationManager.ConnectionStrings["AquaBillSqlServer"];
            if (cfg != null && !string.IsNullOrWhiteSpace(cfg.ConnectionString))
            {
                return cfg.ConnectionString;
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
                        cmd.ExecuteScalar();
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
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
