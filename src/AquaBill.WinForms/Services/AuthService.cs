using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using AquaBill.WinForms.Data;
using AquaBill.WinForms.Models;

namespace AquaBill.WinForms.Services
{
    public static class AuthService
    {
        public static UserInfo CurrentUser { get; private set; }

        internal static void SetCurrentUserInternal(UserInfo user)
        {
            CurrentUser = user;
        }

        private static int GetSettingInt(string key, int fallback, int min, int max)
        {
            string raw = ConfigurationManager.AppSettings[key];
            int val;
            if (int.TryParse(raw, out val) && val >= min && val <= max)
            {
                return val;
            }
            return fallback;
        }

        public static bool Login(string username, string password, out UserInfo user, out string errorMessage)
        {
            user = null;
            errorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                errorMessage = "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.";
                return false;
            }

            string cleanUser = username.Trim();
            DbSchemaCapabilities cap = DbSchemaCapabilities.Current();
            string sql = cap.HasUsersSecurityColumns
                ? @"
                    SELECT u.id, u.username, u.password_hash, u.full_name, u.email,
                           u.role_id, r.role_code, r.role_name, u.status, u.last_login,
                           u.failed_login_count, u.locked_until, u.must_change_password
                    FROM dbo.users u
                    INNER JOIN dbo.roles r ON r.id = u.role_id
                    WHERE u.username = @username;"
                : @"
                    SELECT u.id, u.username, u.password_hash, u.full_name, u.email,
                           u.role_id, r.role_code, r.role_name, u.status, u.last_login
                    FROM dbo.users u
                    INNER JOIN dbo.roles r ON r.id = u.role_id
                    WHERE u.username = @username;";

            DataTable dt = DbHelper.QueryTable(sql, new SqlParameter("@username", cleanUser));
            if (dt.Rows.Count == 0)
            {
                // Thực hiện một phép verify giả để giảm chênh lệch thời gian (timing side-channel)
                PasswordHasher.VerifyPassword(password, "PBKDF2$10000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=");
                AppLogger.Warn("AuthService.Login", "Đăng nhập thất bại cho tên đăng nhập không tồn tại.");
                AppRepositories.LogActivity(cleanUser, "Đăng nhập thất bại (tài khoản không tồn tại)", "auth", null);
                errorMessage = "Thông tin đăng nhập không chính xác hoặc tài khoản đang tạm khóa.";
                return false;
            }

            DataRow row = dt.Rows[0];
            int userId = DbHelper.SafeInt(row, "id");
            string storedHash = DbHelper.SafeString(row, "password_hash");
            string status = DbHelper.SafeString(row, "status");
            DateTime? lockedUntil = cap.HasUsersSecurityColumns ? DbHelper.SafeNullableDate(row, "locked_until") : null;

            if (!string.Equals(status, "active", StringComparison.OrdinalIgnoreCase))
            {
                AppLogger.Warn("AuthService.Login", "Từ chối đăng nhập tài khoản đã ngừng hoạt động ID=" + userId);
                AppRepositories.LogActivity(cleanUser, "Từ chối đăng nhập do tài khoản ngừng hoạt động", "auth", userId);
                errorMessage = "Thông tin đăng nhập không chính xác hoặc tài khoản đang tạm khóa.";
                return false;
            }

            if (lockedUntil.HasValue && lockedUntil.Value > DateTime.Now)
            {
                AppLogger.Warn("AuthService.Login", "Từ chối đăng nhập tài khoản đang bị khóa tạm thời ID=" + userId);
                AppRepositories.LogActivity(cleanUser, "Từ chối đăng nhập do tài khoản đang bị khóa tạm thời", "auth", userId);
                errorMessage = string.Format("Tài khoản đang tạm khóa do nhập sai nhiều lần. Vui lòng thử lại sau {0:HH:mm dd/MM}.", lockedUntil.Value);
                return false;
            }

            if (!PasswordHasher.VerifyPassword(password, storedHash))
            {
                if (cap.HasUsersSecurityColumns)
                {
                    int maxFail = GetSettingInt("MaxLoginFailedAttempts", 5, 3, 20);
                    int lockMinutes = GetSettingInt("LockoutMinutes", 15, 1, 1440);
                    int nextFail = DbHelper.SafeInt(row, "failed_login_count") + 1;
                    if (nextFail >= maxFail)
                    {
                        DbHelper.ExecuteNonQuery(
                            "UPDATE dbo.users SET failed_login_count = @cnt, locked_until = DATEADD(MINUTE, @mins, SYSDATETIME()), updated_at = SYSDATETIME() WHERE id = @id",
                            new SqlParameter("@cnt", nextFail),
                            new SqlParameter("@mins", lockMinutes),
                            new SqlParameter("@id", userId));
                        AppLogger.Warn("AuthService.Login", "Đã khóa tạm tài khoản ID=" + userId + " sau " + nextFail + " lần sai.");
                        AppRepositories.LogActivity(cleanUser, "Khóa tạm tài khoản do sai mật khẩu liên tiếp", "auth", userId);
                    }
                    else
                    {
                        DbHelper.ExecuteNonQuery(
                            "UPDATE dbo.users SET failed_login_count = @cnt, updated_at = SYSDATETIME() WHERE id = @id",
                            new SqlParameter("@cnt", nextFail),
                            new SqlParameter("@id", userId));
                    }
                }
                else
                {
                    AppRepositories.LogActivity(cleanUser, "Đăng nhập thất bại (sai mật khẩu)", "auth", userId);
                }

                errorMessage = "Thông tin đăng nhập không chính xác hoặc tài khoản đang tạm khóa.";
                return false;
            }

            // Thành công: reset bộ đếm lỗi, nâng cấp hash nếu đang dùng thuật toán cũ (SHA256 hoặc SHA1)
            int targetIterations = GetSettingInt("Pbkdf2Iterations", PasswordHasher.DefaultPbkdf2Iterations, 10000, 600000);
            bool upgradedHash = PasswordHasher.NeedsUpgrade(storedHash, targetIterations);
            if (upgradedHash)
            {
                string newHash = PasswordHasher.HashPassword(password, targetIterations);
                if (cap.HasUsersSecurityColumns)
                {
                    DbHelper.ExecuteNonQuery(
                        "UPDATE dbo.users SET password_hash = @h, last_login = SYSDATETIME(), failed_login_count = 0, locked_until = NULL, password_changed_at = ISNULL(password_changed_at, SYSDATETIME()), updated_at = SYSDATETIME() WHERE id = @id",
                        new SqlParameter("@h", newHash),
                        new SqlParameter("@id", userId));
                }
                else
                {
                    DbHelper.ExecuteNonQuery(
                        "UPDATE dbo.users SET password_hash = @h, last_login = SYSDATETIME(), updated_at = SYSDATETIME() WHERE id = @id",
                        new SqlParameter("@h", newHash),
                        new SqlParameter("@id", userId));
                }
                AppLogger.Info("AuthService.Login", "Đã nâng cấp chuẩn băm mật khẩu lên PBKDF2-SHA256 cho user ID=" + userId);
            }
            else if (cap.HasUsersSecurityColumns)
            {
                DbHelper.ExecuteNonQuery(
                    "UPDATE dbo.users SET last_login = SYSDATETIME(), failed_login_count = 0, locked_until = NULL WHERE id = @id",
                    new SqlParameter("@id", userId));
            }
            else
            {
                DbHelper.ExecuteNonQuery(
                    "UPDATE dbo.users SET last_login = SYSDATETIME() WHERE id = @id",
                    new SqlParameter("@id", userId));
            }

            bool mustChange = cap.HasUsersSecurityColumns && DbHelper.SafeBool(row, "must_change_password");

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
                LastLogin = DateTime.Now,
                FailedLoginCount = 0,
                LockedUntil = null,
                MustChangePassword = mustChange
            };

            CurrentUser = user;
            AppRepositories.LogActivity(user.FullName, "Đăng nhập hệ thống (" + user.RoleLabel + ")", "auth", user.Id);
            return true;
        }

        public static bool ChangePassword(string currentPassword, string newPassword, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (CurrentUser == null)
            {
                errorMessage = "Phiên đăng nhập không hợp lệ. Vui lòng đăng nhập lại.";
                return false;
            }
            if (string.IsNullOrEmpty(currentPassword))
            {
                errorMessage = "Vui lòng nhập mật khẩu hiện tại.";
                return false;
            }
            if (string.Equals(currentPassword, newPassword, StringComparison.Ordinal))
            {
                errorMessage = "Mật khẩu mới phải khác mật khẩu hiện tại.";
                return false;
            }
            if (!PasswordHasher.ValidatePasswordStrength(newPassword, CurrentUser.Username, out errorMessage))
            {
                return false;
            }

            DataTable dt = DbHelper.QueryTable("SELECT password_hash FROM dbo.users WHERE id = @id",
                new SqlParameter("@id", CurrentUser.Id));
            if (dt.Rows.Count == 0)
            {
                errorMessage = "Không tìm thấy thông tin tài khoản.";
                return false;
            }

            string storedHash = DbHelper.SafeString(dt.Rows[0], "password_hash");
            if (!PasswordHasher.VerifyPassword(currentPassword, storedHash))
            {
                errorMessage = "Mật khẩu hiện tại không chính xác.";
                AppRepositories.LogActivity(CurrentUser.FullName, "Đổi mật khẩu thất bại (sai mật khẩu hiện tại)", "auth", CurrentUser.Id);
                return false;
            }

            int targetIterations = GetSettingInt("Pbkdf2Iterations", PasswordHasher.DefaultPbkdf2Iterations, 10000, 600000);
            string newHash = PasswordHasher.HashPassword(newPassword, targetIterations);
            DbSchemaCapabilities cap = DbSchemaCapabilities.Current();

            if (cap.HasUsersSecurityColumns)
            {
                DbHelper.ExecuteNonQuery(
                    "UPDATE dbo.users SET password_hash = @h, must_change_password = 0, password_changed_at = SYSDATETIME(), updated_at = SYSDATETIME() WHERE id = @id",
                    new SqlParameter("@h", newHash),
                    new SqlParameter("@id", CurrentUser.Id));
            }
            else
            {
                DbHelper.ExecuteNonQuery(
                    "UPDATE dbo.users SET password_hash = @h, updated_at = SYSDATETIME() WHERE id = @id",
                    new SqlParameter("@h", newHash),
                    new SqlParameter("@id", CurrentUser.Id));
            }

            CurrentUser.MustChangePassword = false;
            AppRepositories.LogActivity(CurrentUser.FullName, "Đổi mật khẩu tài khoản thành công", "auth", CurrentUser.Id);
            return true;
        }

        public static void Logout()
        {
            if (CurrentUser != null)
            {
                AppRepositories.LogActivity(CurrentUser.FullName, "Đăng xuất hệ thống", "auth", CurrentUser.Id);
            }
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
