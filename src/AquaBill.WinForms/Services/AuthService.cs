using System;
using System.Data;
using System.Data.SqlClient;
using AquaBill.WinForms.Data;
using AquaBill.WinForms.Models;

namespace AquaBill.WinForms.Services
{
    public static class AuthService
    {
        public static UserInfo CurrentUser { get; private set; }

        public static bool Login(string username, string password, out UserInfo user, out string errorMessage)
        {
            user = null;
            errorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                errorMessage = "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.";
                return false;
            }

            const string sql = @"
                SELECT u.id, u.username, u.password_hash, u.full_name, u.email,
                       u.role_id, r.role_code, r.role_name, u.status, u.last_login
                FROM dbo.users u
                INNER JOIN dbo.roles r ON r.id = u.role_id
                WHERE u.username = @username;";

            DataTable dt = DbHelper.QueryTable(sql, new SqlParameter("@username", username.Trim()));
            if (dt.Rows.Count == 0)
            {
                errorMessage = "Tên đăng nhập hoặc mật khẩu không chính xác.";
                return false;
            }

            DataRow row = dt.Rows[0];
            string storedHash = DbHelper.SafeString(row, "password_hash");
            string status = DbHelper.SafeString(row, "status");

            if (!PasswordHasher.VerifyPassword(password, storedHash))
            {
                errorMessage = "Tên đăng nhập hoặc mật khẩu không chính xác.";
                return false;
            }

            if (!string.Equals(status, "active", StringComparison.OrdinalIgnoreCase))
            {
                errorMessage = "Tài khoản này đã bị khóa. Vui lòng liên hệ Quản trị viên.";
                return false;
            }

            int userId = DbHelper.SafeInt(row, "id");
            DbHelper.ExecuteNonQuery("UPDATE dbo.users SET last_login = SYSDATETIME() WHERE id = @id",
                new SqlParameter("@id", userId));

            user = new UserInfo
            {
                Id = userId,
                Username = DbHelper.SafeString(row, "username"),
                FullName = DbHelper.SafeString(row, "full_name"),
                Email = DbHelper.SafeString(row, "email"),
                RoleId = DbHelper.SafeInt(row, "role_id"),
                RoleCode = DbHelper.SafeString(row, "role_code"),
                RoleLabel = DbHelper.SafeString(row, "role_name"),
                Status = status,
                LastLogin = DateTime.Now
            };

            CurrentUser = user;
            return true;
        }

        public static void Logout()
        {
            CurrentUser = null;
        }

        public static bool HasRole(params string[] allowedRoles)
        {
            if (CurrentUser == null) return false;
            for (int i = 0; i < allowedRoles.Length; i++)
            {
                if (string.Equals(CurrentUser.RoleCode, allowedRoles[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
