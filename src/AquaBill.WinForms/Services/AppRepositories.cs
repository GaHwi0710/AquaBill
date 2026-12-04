using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Text;
using AquaBill.WinForms.Data;
using AquaBill.WinForms.Models;

namespace AquaBill.WinForms.Services
{
    public static class AppRepositories
    {
        private static readonly object RngLock = new object();
        private static readonly object LogLock = new object();
        private static readonly Random SharedRng = new Random();

        private static string GetAuditLogPath()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AquaBill", "logs");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return Path.Combine(dir, "activity.log");
        }

        private static int NextRandomCode(int min, int max)
        {
            lock (RngLock)
            {
                return SharedRng.Next(min, max);
            }
        }

        private static void RequireRole(params string[] allowedRoles)
        {
            if (AuthService.CurrentUser == null)
            {
                throw new UnauthorizedAccessException("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.");
            }
            if (!AuthService.HasRole(allowedRoles))
            {
                throw new UnauthorizedAccessException("Tài khoản hiện tại không có quyền thực hiện thao tác này.");
            }
        }

        public static void LogActivity(string actorName, string action, string entityType, int? entityId)
        {
            string actor = string.IsNullOrWhiteSpace(actorName) ? "Hệ thống" : actorName.Replace("|", "/").Trim();
            string act = (action ?? string.Empty).Replace("|", "/").Replace("\r", " ").Replace("\n", " ").Trim();
            string ent = string.IsNullOrWhiteSpace(entityType) ? "system" : entityType.Trim();
            System.Diagnostics.Debug.WriteLine(string.Format("[AquaBill] {0}: {1}", actor, act));

            try
            {
                string line = string.Format("{0:yyyy-MM-dd HH:mm:ss}|{1}|{2}|{3}|{4}",
                    DateTime.Now, actor, ent, entityId.HasValue ? entityId.Value.ToString(CultureInfo.InvariantCulture) : "", act);
                lock (LogLock)
                {
                    File.AppendAllText(GetAuditLogPath(), line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch
            {
            }
        }

        private static void LogCurrentActor(string action, string entityType, int? entityId)
        {
            string actor = AuthService.CurrentUser != null ? AuthService.CurrentUser.FullName : "Hệ thống";
            LogActivity(actor, action, entityType, entityId);
        }

        public static bool IsConnectionStringEncrypted()
        {
            try
            {
                Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                ConfigurationSection sec = config.GetSection("connectionStrings");
                return sec != null && sec.SectionInformation.IsProtected;
            }
            catch
            {
                return false;
            }
        }

        public static bool ToggleConnectionStringEncryption(bool encrypt)
        {
            RequireRole("admin");
            Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
            ConfigurationSection sec = config.GetSection("connectionStrings");
            if (sec == null) throw new InvalidOperationException("Không tìm thấy cấu hình connectionStrings.");

            if (encrypt && !sec.SectionInformation.IsProtected)
            {
                sec.SectionInformation.ProtectSection("DataProtectionConfigurationProvider");
                sec.SectionInformation.ForceSave = true;
                config.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("connectionStrings");
            }
            else if (!encrypt && sec.SectionInformation.IsProtected)
            {
                sec.SectionInformation.UnprotectSection();
                sec.SectionInformation.ForceSave = true;
                config.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("connectionStrings");
            }
            string actor = AuthService.CurrentUser != null ? AuthService.CurrentUser.FullName : "Admin";
            LogActivity(actor, encrypt ? "Mã hóa chuỗi kết nối SQL (DPAPI)" : "Giải mã chuỗi kết nối SQL", "settings", null);
            return sec.SectionInformation.IsProtected;
        }

        public static List<CustomerType> GetCustomerTypes()
        {
            DataTable dt = DbHelper.QueryTable("SELECT id, type_code, type_name, description FROM dbo.customer_types ORDER BY id ASC");
            List<CustomerType> list = new List<CustomerType>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new CustomerType
                {
                    Id = DbHelper.SafeInt(r, "id"),
                    Code = DbHelper.SafeString(r, "type_code"),
                    Name = DbHelper.SafeString(r, "type_name"),
                    Description = DbHelper.SafeString(r, "description")
                });
            }
            return list;
        }

        public static void SaveCustomerType(CustomerType model, bool isNew)
        {
            RequireRole("admin", "staff");
            if (model == null || string.IsNullOrWhiteSpace(model.Code) || string.IsNullOrWhiteSpace(model.Name))
                throw new ArgumentException("Mã nhóm và tên nhóm khách hàng không được để trống.");

            if (isNew)
            {
                object dup = DbHelper.ExecuteScalar("SELECT COUNT(1) FROM dbo.customer_types WHERE type_code = @c",
                    new SqlParameter("@c", model.Code.Trim()));
                if (Convert.ToInt32(dup) > 0)
                    throw new InvalidOperationException("Mã nhóm khách hàng đã tồn tại.");

                DbHelper.ExecuteNonQuery(
                    "INSERT INTO dbo.customer_types (type_code, type_name, description) VALUES (@c, @n, @d)",
                    new SqlParameter("@c", model.Code.Trim().ToUpperInvariant()),
                    new SqlParameter("@n", model.Name.Trim()),
                    new SqlParameter("@d", string.IsNullOrWhiteSpace(model.Description) ? (object)DBNull.Value : model.Description.Trim()));
            }
            else
            {
                DbHelper.ExecuteNonQuery(
                    "UPDATE dbo.customer_types SET type_name = @n, description = @d WHERE id = @id",
                    new SqlParameter("@id", model.Id),
                    new SqlParameter("@n", model.Name.Trim()),
                    new SqlParameter("@d", string.IsNullOrWhiteSpace(model.Description) ? (object)DBNull.Value : model.Description.Trim()));
            }
            LogCurrentActor((model.Id <= 0 ? "Thêm nhóm khách hàng " : "Cập nhật nhóm khách hàng ") + model.Name.Trim(), "customer_type", model.Id > 0 ? (int?)model.Id : null);
        }

        public static List<Customer> GetCustomers()
        {
            const string sql = @"
                SELECT c.id, c.customer_code, c.full_name, c.phone, c.email, c.address,
                       c.customer_type_id, ct.type_name AS customer_type_name, c.registered_at, c.status
                FROM dbo.customers c
                INNER JOIN dbo.customer_types ct ON ct.id = c.customer_type_id
                ORDER BY c.id DESC;";
            DataTable dt = DbHelper.QueryTable(sql);
            List<Customer> list = new List<Customer>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new Customer
                {
                    Id = DbHelper.SafeInt(r, "id"),
                    CustomerCode = DbHelper.SafeString(r, "customer_code"),
                    FullName = DbHelper.SafeString(r, "full_name"),
                    Phone = DbHelper.SafeString(r, "phone"),
                    Email = DbHelper.SafeString(r, "email"),
                    Address = DbHelper.SafeString(r, "address"),
                    CustomerTypeId = DbHelper.SafeInt(r, "customer_type_id"),
                    CustomerTypeName = DbHelper.SafeString(r, "customer_type_name"),
                    RegisteredAt = DbHelper.SafeDate(r, "registered_at"),
                    Status = DbHelper.SafeString(r, "status")
                });
            }
            return list;
        }

        public static void SaveCustomer(Customer model, bool isNew)
        {
            RequireRole("admin", "staff");
            if (model == null || string.IsNullOrWhiteSpace(model.CustomerCode) || string.IsNullOrWhiteSpace(model.FullName) ||
                string.IsNullOrWhiteSpace(model.Phone) || string.IsNullOrWhiteSpace(model.Address))
            {
                throw new ArgumentException("Vui lòng nhập đầy đủ mã, tên, số điện thoại và địa chỉ khách hàng.");
            }
            if (isNew)
            {
                object exists = DbHelper.ExecuteScalar("SELECT COUNT(1) FROM dbo.customers WHERE customer_code = @code",
                    new SqlParameter("@code", model.CustomerCode.Trim()));
                if (Convert.ToInt32(exists) > 0)
                    throw new InvalidOperationException("Mã khách hàng đã tồn tại.");

                const string sql = @"
                    INSERT INTO dbo.customers (customer_code, full_name, phone, email, address, customer_type_id, registered_at, status)
                    VALUES (@code, @name, @phone, @email, @addr, @typeId, @reg, @status);";
                DbHelper.ExecuteNonQuery(sql,
                    new SqlParameter("@code", model.CustomerCode.Trim()),
                    new SqlParameter("@name", model.FullName.Trim()),
                    new SqlParameter("@phone", model.Phone.Trim()),
                    new SqlParameter("@email", string.IsNullOrWhiteSpace(model.Email) ? (object)DBNull.Value : model.Email.Trim()),
                    new SqlParameter("@addr", model.Address.Trim()),
                    new SqlParameter("@typeId", model.CustomerTypeId),
                    new SqlParameter("@reg", model.RegisteredAt.Date),
                    new SqlParameter("@status", model.Status ?? "active"));
            }
            else
            {
                const string sql = @"
                    UPDATE dbo.customers
                    SET full_name = @name, phone = @phone, email = @email, address = @addr,
                        customer_type_id = @typeId, status = @status
                    WHERE id = @id;";
                DbHelper.ExecuteNonQuery(sql,
                    new SqlParameter("@id", model.Id),
                    new SqlParameter("@name", model.FullName.Trim()),
                    new SqlParameter("@phone", model.Phone.Trim()),
                    new SqlParameter("@email", string.IsNullOrWhiteSpace(model.Email) ? (object)DBNull.Value : model.Email.Trim()),
                    new SqlParameter("@addr", model.Address.Trim()),
                    new SqlParameter("@typeId", model.CustomerTypeId),
                    new SqlParameter("@status", model.Status ?? "active"));
            }
        }

        public static void ToggleCustomerStatus(int id, string nextStatus)
        {
            RequireRole("admin", "staff");
            if (nextStatus != "active" && nextStatus != "inactive")
                throw new ArgumentException("Trạng thái khách hàng không hợp lệ.");
            DbHelper.ExecuteNonQuery("UPDATE dbo.customers SET status = @status WHERE id = @id",
                new SqlParameter("@id", id),
                new SqlParameter("@status", nextStatus));
        }

        public static List<WaterMeter> GetWaterMeters()
        {
            const string sql = @"
                SELECT wm.id, wm.meter_code, wm.serial_number, wm.customer_id,
                       c.full_name AS customer_name, wm.installed_at, wm.initial_reading,
                       wm.last_reading, wm.status, wm.note
                FROM dbo.water_meters wm
                INNER JOIN dbo.customers c ON c.id = wm.customer_id
                ORDER BY wm.id DESC;";
            DataTable dt = DbHelper.QueryTable(sql);
            List<WaterMeter> list = new List<WaterMeter>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new WaterMeter
                {
                    Id = DbHelper.SafeInt(r, "id"),
                    MeterCode = DbHelper.SafeString(r, "meter_code"),
                    SerialNumber = DbHelper.SafeString(r, "serial_number"),
                    CustomerId = DbHelper.SafeInt(r, "customer_id"),
                    CustomerName = DbHelper.SafeString(r, "customer_name"),
                    InstalledAt = DbHelper.SafeDate(r, "installed_at"),
                    InitialReading = DbHelper.SafeDecimal(r, "initial_reading"),
                    LastReading = DbHelper.SafeDecimal(r, "last_reading"),
                    Status = DbHelper.SafeString(r, "status"),
                    Note = DbHelper.SafeString(r, "note")
                });
            }
            return list;
        }

        public static void SaveWaterMeter(WaterMeter model, bool isNew)
        {
            RequireRole("admin", "staff");
            if (model == null || model.CustomerId <= 0)
                throw new ArgumentException("Vui lòng chọn khách hàng hợp lệ.");
            if (isNew)
            {
                if (string.IsNullOrWhiteSpace(model.MeterCode) || string.IsNullOrWhiteSpace(model.SerialNumber))
                    throw new ArgumentException("Mã đồng hồ và số sê-ri không được để trống.");
                if (model.InitialReading < 0)
                    throw new ArgumentException("Chỉ số ban đầu không được âm.");
                object dup = DbHelper.ExecuteScalar(
                    "SELECT COUNT(1) FROM dbo.water_meters WHERE meter_code = @code OR serial_number = @serial",
                    new SqlParameter("@code", model.MeterCode.Trim()),
                    new SqlParameter("@serial", model.SerialNumber.Trim()));
                if (Convert.ToInt32(dup) > 0)
                    throw new InvalidOperationException("Mã đồng hồ hoặc số sê-ri đã tồn tại.");

                const string sql = @"
                    INSERT INTO dbo.water_meters (meter_code, serial_number, customer_id, installed_at, initial_reading, last_reading, status, note)
                    VALUES (@code, @serial, @cid, @inst, @init, @init, @status, @note);";
                DbHelper.ExecuteNonQuery(sql,
                    new SqlParameter("@code", model.MeterCode.Trim()),
                    new SqlParameter("@serial", model.SerialNumber.Trim()),
                    new SqlParameter("@cid", model.CustomerId),
                    new SqlParameter("@inst", model.InstalledAt.Date),
                    new SqlParameter("@init", model.InitialReading),
                    new SqlParameter("@status", model.Status ?? "active"),
                    new SqlParameter("@note", string.IsNullOrWhiteSpace(model.Note) ? (object)DBNull.Value : model.Note.Trim()));
            }
            else
            {
                const string sql = @"
                    UPDATE dbo.water_meters
                    SET customer_id = @cid, installed_at = @inst, status = @status, note = @note
                    WHERE id = @id;";
                DbHelper.ExecuteNonQuery(sql,
                    new SqlParameter("@id", model.Id),
                    new SqlParameter("@cid", model.CustomerId),
                    new SqlParameter("@inst", model.InstalledAt.Date),
                    new SqlParameter("@status", model.Status ?? "active"),
                    new SqlParameter("@note", string.IsNullOrWhiteSpace(model.Note) ? (object)DBNull.Value : model.Note.Trim()));
            }
            LogCurrentActor(model.Id <= 0 ? "Thêm đồng hồ nước cho KH #" + model.CustomerId : "Cập nhật đồng hồ nước #" + model.Id, "water_meter", model.Id > 0 ? (int?)model.Id : null);
        }

        public static void ReplaceWaterMeter(int oldMeterId, string newCode, string newSerial, decimal oldFinalReading, decimal newInitialReading, string reason, int? userId)
        {
            RequireRole("admin", "staff");
            if (string.IsNullOrWhiteSpace(newCode) || string.IsNullOrWhiteSpace(newSerial))
                throw new ArgumentException("Mã đồng hồ mới và số sê-ri mới không được để trống.");
            if (oldFinalReading < 0 || newInitialReading < 0)
                throw new ArgumentException("Chỉ số đồng hồ không được âm.");

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    int customerId = 0;
                    string oldCode = string.Empty;
                    string oldStatus = string.Empty;
                    using (SqlCommand cmd = new SqlCommand("SELECT customer_id, meter_code, status FROM dbo.water_meters WHERE id = @id", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", oldMeterId);
                        using (SqlDataReader rdr = cmd.ExecuteReader())
                        {
                            if (!rdr.Read()) throw new InvalidOperationException("Không tìm thấy đồng hồ cần thay.");
                            customerId = rdr.GetInt32(0);
                            oldCode = rdr.GetString(1);
                            oldStatus = rdr.GetString(2);
                        }
                    }

                    if (string.Equals(oldStatus, "replaced", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Đồng hồ này đã được thay thế trước đó.");

                    using (SqlCommand dup = new SqlCommand(
                        "SELECT COUNT(1) FROM dbo.water_meters WHERE meter_code = @code OR serial_number = @serial", conn, tx))
                    {
                        dup.Parameters.AddWithValue("@code", newCode.Trim());
                        dup.Parameters.AddWithValue("@serial", newSerial.Trim());
                        if (Convert.ToInt32(dup.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Mã đồng hồ mới hoặc số sê-ri mới đã tồn tại.");
                    }

                    int newMeterId;
                    using (SqlCommand cmd = new SqlCommand(@"
                        INSERT INTO dbo.water_meters (meter_code, serial_number, customer_id, installed_at, initial_reading, last_reading, status, note)
                        VALUES (@code, @serial, @cid, CAST(GETDATE() AS DATE), @init, @init, 'active', @note);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@code", newCode.Trim());
                        cmd.Parameters.AddWithValue("@serial", newSerial.Trim());
                        cmd.Parameters.AddWithValue("@cid", customerId);
                        cmd.Parameters.AddWithValue("@init", newInitialReading);
                        cmd.Parameters.AddWithValue("@note", "Thay thế cho " + oldCode);
                        newMeterId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    using (SqlCommand cmd = new SqlCommand(
                        "UPDATE dbo.water_meters SET status = 'replaced', last_reading = @final, note = @note WHERE id = @id", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@final", oldFinalReading);
                        cmd.Parameters.AddWithValue("@note", string.Format("Đã thay bằng {0} ({1})", newCode.Trim(), string.IsNullOrWhiteSpace(reason) ? "Thay mới định kỳ" : reason.Trim()));
                        cmd.Parameters.AddWithValue("@id", oldMeterId);
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    string actor = AuthService.CurrentUser != null ? AuthService.CurrentUser.FullName : "Nhân sự";
                    LogActivity(actor, "Thay thế đồng hồ " + oldCode + " -> " + newCode.Trim(), "meter", oldMeterId);
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static List<MeterReading> GetReadings()
        {
            const string sql = @"
                SELECT mr.id, mr.water_meter_id, wm.meter_code, wm.customer_id, c.full_name AS customer_name,
                       c.customer_type_id, mr.billing_period_id, bp.period_code AS period,
                       mr.previous_reading, mr.current_reading, mr.consumption, mr.reading_type,
                       mr.meter_max_scale, mr.reading_date, ISNULL(u.full_name, N'Hệ thống') AS staff_name,
                       CASE WHEN i.id IS NOT NULL THEN 1 ELSE 0 END AS invoiced, mr.note
                FROM dbo.meter_readings mr
                INNER JOIN dbo.water_meters wm ON wm.id = mr.water_meter_id
                INNER JOIN dbo.customers c ON c.id = wm.customer_id
                INNER JOIN dbo.billing_periods bp ON bp.id = mr.billing_period_id
                LEFT JOIN dbo.users u ON u.id = mr.recorded_by
                LEFT JOIN dbo.invoices i ON i.meter_reading_id = mr.id AND i.status <> 'cancelled'
                ORDER BY mr.id DESC;";
            DataTable dt = DbHelper.QueryTable(sql);
            List<MeterReading> list = new List<MeterReading>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new MeterReading
                {
                    Id = DbHelper.SafeInt(r, "id"),
                    WaterMeterId = DbHelper.SafeInt(r, "water_meter_id"),
                    MeterCode = DbHelper.SafeString(r, "meter_code"),
                    CustomerId = DbHelper.SafeInt(r, "customer_id"),
                    CustomerName = DbHelper.SafeString(r, "customer_name"),
                    CustomerTypeId = DbHelper.SafeInt(r, "customer_type_id"),
                    BillingPeriodId = DbHelper.SafeInt(r, "billing_period_id"),
                    Period = DbHelper.SafeString(r, "period"),
                    PreviousReading = DbHelper.SafeDecimal(r, "previous_reading"),
                    CurrentReading = DbHelper.SafeDecimal(r, "current_reading"),
                    Consumption = DbHelper.SafeDecimal(r, "consumption"),
                    ReadingType = DbHelper.SafeString(r, "reading_type"),
                    MeterMaxScale = DbHelper.SafeNullableDecimal(r, "meter_max_scale"),
                    ReadingDate = DbHelper.SafeDate(r, "reading_date"),
                    StaffName = DbHelper.SafeString(r, "staff_name"),
                    Invoiced = DbHelper.SafeInt(r, "invoiced") == 1,
                    Note = DbHelper.SafeString(r, "note")
                });
            }
            return list;
        }

        public static List<string> GetBillingPeriodCodes()
        {
            DataTable dt = DbHelper.QueryTable("SELECT period_code FROM dbo.billing_periods ORDER BY start_date DESC");
            List<string> codes = new List<string>();
            foreach (DataRow r in dt.Rows)
            {
                codes.Add(DbHelper.SafeString(r, "period_code"));
            }
            if (codes.Count == 0)
            {
                codes.Add(DateTime.Today.ToString("MM/yyyy"));
            }
            return codes;
        }

        public static int RecordReading(string periodCode, int meterId, decimal prev, decimal curr, string readingType, decimal? maxScale, DateTime readingDate, int? recordedBy, string note)
        {
            RequireRole("admin", "reader");
            string normPeriod = (periodCode ?? string.Empty).Trim();
            DateTime parsedPeriod;
            if (!DateTime.TryParseExact(normPeriod, "MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedPeriod))
                throw new ArgumentException("Kỳ ghi chỉ số phải đúng định dạng MM/yyyy (ví dụ: 12/2026).");

            decimal consumption = BillingCalculator.ComputeConsumption(prev, curr, readingType, maxScale);

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    using (SqlCommand mCmd = new SqlCommand("SELECT status FROM dbo.water_meters WHERE id = @mid", conn, tx))
                    {
                        mCmd.Parameters.AddWithValue("@mid", meterId);
                        object mStatus = mCmd.ExecuteScalar();
                        if (mStatus == null || mStatus == DBNull.Value)
                            throw new InvalidOperationException("Không tìm thấy đồng hồ nước.");
                        if (string.Equals(Convert.ToString(mStatus), "replaced", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("Đồng hồ đã được thay thế, không thể ghi thêm chỉ số.");
                    }

                    int periodId = 0;
                    string periodStatus = "open";
                    using (SqlCommand cmd = new SqlCommand("SELECT id, status FROM dbo.billing_periods WHERE period_code = @p", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@p", normPeriod);
                        using (SqlDataReader rdr = cmd.ExecuteReader())
                        {
                            if (rdr.Read())
                            {
                                periodId = rdr.GetInt32(0);
                                periodStatus = rdr.GetString(1);
                            }
                        }
                    }

                    if (periodId > 0 && string.Equals(periodStatus, "closed", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException(string.Format("Kỳ {0} đã đóng sổ, không thể ghi thêm chỉ số.", normPeriod));

                    if (periodId == 0)
                    {
                        DateTime firstDay = new DateTime(parsedPeriod.Year, parsedPeriod.Month, 1);
                        DateTime lastDay = firstDay.AddMonths(1).AddDays(-1);
                        using (SqlCommand cmd = new SqlCommand(@"
                            INSERT INTO dbo.billing_periods (period_code, period_name, start_date, end_date, status)
                            VALUES (@p, @pname, @s, @e, 'open');
                            SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@p", normPeriod);
                            cmd.Parameters.AddWithValue("@pname", "Kỳ tháng " + normPeriod);
                            cmd.Parameters.AddWithValue("@s", firstDay);
                            cmd.Parameters.AddWithValue("@e", lastDay);
                            periodId = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand(
                        "SELECT COUNT(1) FROM dbo.meter_readings WHERE water_meter_id = @mid AND billing_period_id = @pid", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@mid", meterId);
                        cmd.Parameters.AddWithValue("@pid", periodId);
                        if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                            throw new InvalidOperationException(string.Format("Đồng hồ này đã được ghi chỉ số trong kỳ {0}.", periodCode));
                    }

                    int readingId;
                    using (SqlCommand cmd = new SqlCommand(@"
                        INSERT INTO dbo.meter_readings (water_meter_id, billing_period_id, previous_reading, current_reading, consumption, reading_type, meter_max_scale, reading_date, recorded_by, note)
                        VALUES (@mid, @pid, @prev, @curr, @cons, @rtype, @maxS, @rdate, @uid, @note);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@mid", meterId);
                        cmd.Parameters.AddWithValue("@pid", periodId);
                        cmd.Parameters.AddWithValue("@prev", prev);
                        cmd.Parameters.AddWithValue("@curr", curr);
                        cmd.Parameters.AddWithValue("@cons", consumption);
                        cmd.Parameters.AddWithValue("@rtype", string.IsNullOrEmpty(readingType) ? "normal" : readingType);
                        cmd.Parameters.AddWithValue("@maxS", maxScale.HasValue ? (object)maxScale.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@rdate", readingDate.Date);
                        cmd.Parameters.AddWithValue("@uid", recordedBy.HasValue ? (object)recordedBy.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@note", string.IsNullOrWhiteSpace(note) ? (object)DBNull.Value : note.Trim());
                        readingId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    using (SqlCommand cmd = new SqlCommand("UPDATE dbo.water_meters SET last_reading = @curr WHERE id = @mid", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@curr", curr);
                        cmd.Parameters.AddWithValue("@mid", meterId);
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    return readingId;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static void DeleteReading(int readingId)
        {
            RequireRole("admin", "reader");

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    int meterId = 0;
                    using (SqlCommand fCmd = new SqlCommand("SELECT water_meter_id FROM dbo.meter_readings WHERE id = @id", conn, tx))
                    {
                        fCmd.Parameters.AddWithValue("@id", readingId);
                        object mObj = fCmd.ExecuteScalar();
                        if (mObj == null || mObj == DBNull.Value)
                            throw new InvalidOperationException("Không tìm thấy bản ghi chỉ số cần xóa.");
                        meterId = Convert.ToInt32(mObj);
                    }

                    using (SqlCommand invCmd = new SqlCommand(
                        "SELECT COUNT(1) FROM dbo.invoices WHERE meter_reading_id = @id AND status <> 'cancelled'", conn, tx))
                    {
                        invCmd.Parameters.AddWithValue("@id", readingId);
                        if (Convert.ToInt32(invCmd.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Không thể xóa bản ghi chỉ số đã lập hóa đơn.");
                    }

                    using (SqlCommand anyInvCmd = new SqlCommand(
                        "SELECT COUNT(1) FROM dbo.invoices WHERE meter_reading_id = @id", conn, tx))
                    {
                        anyInvCmd.Parameters.AddWithValue("@id", readingId);
                        if (Convert.ToInt32(anyInvCmd.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Bản ghi chỉ số đã gắn với lịch sử hóa đơn (bao gồm hóa đơn đã hủy), không thể xóa.");
                    }

                    using (SqlCommand delCmd = new SqlCommand("DELETE FROM dbo.meter_readings WHERE id = @id", conn, tx))
                    {
                        delCmd.Parameters.AddWithValue("@id", readingId);
                        delCmd.ExecuteNonQuery();
                    }

                    using (SqlCommand syncCmd = new SqlCommand(@"
                        UPDATE dbo.water_meters
                        SET last_reading = ISNULL(
                            (SELECT TOP 1 current_reading FROM dbo.meter_readings WHERE water_meter_id = @mid ORDER BY reading_date DESC, id DESC),
                            initial_reading)
                        WHERE id = @mid;", conn, tx))
                    {
                        syncCmd.Parameters.AddWithValue("@mid", meterId);
                        syncCmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    string actor = AuthService.CurrentUser != null ? AuthService.CurrentUser.FullName : "Nhân sự";
                    LogActivity(actor, "Xóa bản ghi chỉ số #" + readingId, "reading", readingId);
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static List<WaterTariff> GetTariffs()
        {
            const string sql = @"
                SELECT t.id, t.tariff_code, t.tariff_name, t.customer_type_id,
                       ct.type_name AS customer_type_name, t.tax_rate, t.env_fee_rate,
                       t.effective_from, t.effective_to, t.status
                FROM dbo.water_tariffs t
                INNER JOIN dbo.customer_types ct ON ct.id = t.customer_type_id
                ORDER BY t.id DESC;";
            DataTable dt = DbHelper.QueryTable(sql);
            DataTable tiersDt = DbHelper.QueryTable("SELECT id, tariff_id, tier_order, min_usage, max_usage, unit_price FROM dbo.tariff_tiers ORDER BY tier_order ASC");

            Dictionary<int, List<TariffTier>> tierMap = new Dictionary<int, List<TariffTier>>();
            foreach (DataRow tr in tiersDt.Rows)
            {
                int tid = DbHelper.SafeInt(tr, "tariff_id");
                if (!tierMap.ContainsKey(tid)) tierMap[tid] = new List<TariffTier>();
                tierMap[tid].Add(new TariffTier
                {
                    Id = DbHelper.SafeInt(tr, "id"),
                    TariffId = tid,
                    TierOrder = DbHelper.SafeInt(tr, "tier_order"),
                    MinUsage = DbHelper.SafeDecimal(tr, "min_usage"),
                    MaxUsage = DbHelper.SafeNullableDecimal(tr, "max_usage"),
                    UnitPrice = DbHelper.SafeDecimal(tr, "unit_price")
                });
            }

            List<WaterTariff> list = new List<WaterTariff>();
            foreach (DataRow r in dt.Rows)
            {
                int id = DbHelper.SafeInt(r, "id");
                list.Add(new WaterTariff
                {
                    Id = id,
                    TariffCode = DbHelper.SafeString(r, "tariff_code"),
                    TariffName = DbHelper.SafeString(r, "tariff_name"),
                    CustomerTypeId = DbHelper.SafeInt(r, "customer_type_id"),
                    CustomerTypeName = DbHelper.SafeString(r, "customer_type_name"),
                    TaxRate = DbHelper.SafeDecimal(r, "tax_rate"),
                    EnvFeeRate = DbHelper.SafeDecimal(r, "env_fee_rate"),
                    EffectiveFrom = DbHelper.SafeDate(r, "effective_from"),
                    EffectiveTo = DbHelper.SafeNullableDate(r, "effective_to"),
                    Status = DbHelper.SafeString(r, "status"),
                    Tiers = tierMap.ContainsKey(id) ? tierMap[id] : new List<TariffTier>()
                });
            }
            return list;
        }

        public static WaterTariff GetActiveTariffForCustomerType(int customerTypeId, DateTime? targetDate)
        {
            DateTime checkDate = targetDate.HasValue ? targetDate.Value.Date : DateTime.Today;
            List<WaterTariff> all = GetTariffs();
            foreach (WaterTariff t in all)
            {
                if (t.CustomerTypeId == customerTypeId &&
                    string.Equals(t.Status, "active", StringComparison.OrdinalIgnoreCase) &&
                    t.EffectiveFrom.Date <= checkDate &&
                    (!t.EffectiveTo.HasValue || t.EffectiveTo.Value.Date >= checkDate))
                {
                    return t;
                }
            }
            foreach (WaterTariff t in all)
            {
                if (t.CustomerTypeId == customerTypeId && string.Equals(t.Status, "active", StringComparison.OrdinalIgnoreCase))
                {
                    return t;
                }
            }
            return null;
        }

        public static int CreateTariff(WaterTariff model)
        {
            RequireRole("admin", "accountant");
            if (model == null || string.IsNullOrWhiteSpace(model.TariffCode) || string.IsNullOrWhiteSpace(model.TariffName))
                throw new ArgumentException("Mã biểu giá và tên biểu giá không được để trống.");
            if (model.TaxRate < 0 || model.EnvFeeRate < 0)
                throw new ArgumentException("Thuế VAT và phí BVMT không được âm.");

            string err = BillingCalculator.ValidateContiguousTiers(model.Tiers);
            if (!string.IsNullOrEmpty(err)) throw new ArgumentException(err);

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    using (SqlCommand dup = new SqlCommand("SELECT COUNT(1) FROM dbo.water_tariffs WHERE tariff_code = @c", conn, tx))
                    {
                        dup.Parameters.AddWithValue("@c", model.TariffCode.Trim());
                        if (Convert.ToInt32(dup.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Mã biểu giá đã tồn tại.");
                    }

                    int newId;
                    using (SqlCommand cmd = new SqlCommand(@"
                        INSERT INTO dbo.water_tariffs (tariff_code, tariff_name, customer_type_id, tax_rate, env_fee_rate, effective_from, effective_to, status)
                        VALUES (@code, @name, @typeId, @tax, @env, @from, @to, 'active');
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@code", model.TariffCode.Trim());
                        cmd.Parameters.AddWithValue("@name", model.TariffName.Trim());
                        cmd.Parameters.AddWithValue("@typeId", model.CustomerTypeId);
                        cmd.Parameters.AddWithValue("@tax", model.TaxRate);
                        cmd.Parameters.AddWithValue("@env", model.EnvFeeRate);
                        cmd.Parameters.AddWithValue("@from", model.EffectiveFrom.Date);
                        cmd.Parameters.AddWithValue("@to", model.EffectiveTo.HasValue ? (object)model.EffectiveTo.Value.Date : DBNull.Value);
                        newId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    foreach (TariffTier tier in model.Tiers)
                    {
                        using (SqlCommand cmd = new SqlCommand(@"
                            INSERT INTO dbo.tariff_tiers (tariff_id, tier_order, min_usage, max_usage, unit_price)
                            VALUES (@tid, @ord, @min, @max, @price);", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@tid", newId);
                            cmd.Parameters.AddWithValue("@ord", tier.TierOrder);
                            cmd.Parameters.AddWithValue("@min", tier.MinUsage);
                            cmd.Parameters.AddWithValue("@max", tier.MaxUsage.HasValue ? (object)tier.MaxUsage.Value : DBNull.Value);
                            cmd.Parameters.AddWithValue("@price", tier.UnitPrice);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();
                    LogCurrentActor("Tạo biểu giá bậc thang #" + newId, "tariff", newId);
                    return newId;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static void ToggleTariffStatus(int id, string nextStatus)
        {
            RequireRole("admin", "manager");
            if (nextStatus != "active" && nextStatus != "inactive")
                throw new ArgumentException("Trạng thái biểu giá không hợp lệ.");
            DbHelper.ExecuteNonQuery("UPDATE dbo.water_tariffs SET status = @status WHERE id = @id",
                new SqlParameter("@id", id),
                new SqlParameter("@status", nextStatus));
            LogCurrentActor((nextStatus == "active" ? "Kích hoạt biểu giá #" : "Ngừng áp dụng biểu giá #") + id, "tariff", id);
        }

        public static List<Invoice> GetInvoices()
        {
            DataTable dt = DbHelper.QueryTable("SELECT * FROM dbo.vw_InvoiceSummary ORDER BY id DESC");
            List<Invoice> list = new List<Invoice>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(MapInvoiceRow(r));
            }
            return list;
        }

        public static Invoice GetInvoiceById(int invoiceId)
        {
            DataTable dt = DbHelper.QueryTable("SELECT * FROM dbo.vw_InvoiceSummary WHERE id = @id",
                new SqlParameter("@id", invoiceId));
            if (dt.Rows.Count == 0) return null;

            Invoice inv = MapInvoiceRow(dt.Rows[0]);
            DataTable detDt = DbHelper.QueryTable(
                "SELECT tier_order, range_label, quantity, unit_price, amount FROM dbo.invoice_details WHERE invoice_id = @id ORDER BY tier_order ASC",
                new SqlParameter("@id", invoiceId));

            foreach (DataRow dr in detDt.Rows)
            {
                inv.Details.Add(new InvoiceDetail
                {
                    TierOrder = DbHelper.SafeInt(dr, "tier_order"),
                    RangeLabel = DbHelper.SafeString(dr, "range_label"),
                    Quantity = DbHelper.SafeDecimal(dr, "quantity"),
                    UnitPrice = DbHelper.SafeDecimal(dr, "unit_price"),
                    Amount = DbHelper.SafeDecimal(dr, "amount")
                });
            }
            return inv;
        }

        private static Invoice MapInvoiceRow(DataRow r)
        {
            return new Invoice
            {
                Id = DbHelper.SafeInt(r, "id"),
                InvoiceCode = DbHelper.SafeString(r, "invoice_code"),
                CustomerId = DbHelper.SafeInt(r, "customer_id"),
                CustomerCode = DbHelper.SafeString(r, "customer_code"),
                CustomerName = DbHelper.SafeString(r, "customer_name"),
                CustomerPhone = DbHelper.SafeString(r, "customer_phone"),
                CustomerAddress = DbHelper.SafeString(r, "customer_address"),
                CustomerTypeName = DbHelper.SafeString(r, "customer_type_name"),
                MeterReadingId = DbHelper.SafeInt(r, "meter_reading_id"),
                BillingPeriodId = DbHelper.SafeInt(r, "billing_period_id"),
                Period = DbHelper.SafeString(r, "period"),
                TariffId = DbHelper.SafeInt(r, "tariff_id"),
                TariffCode = DbHelper.SafeString(r, "tariff_code"),
                PreviousReading = DbHelper.SafeDecimal(r, "previous_reading"),
                CurrentReading = DbHelper.SafeDecimal(r, "current_reading"),
                Consumption = DbHelper.SafeDecimal(r, "consumption"),
                WaterAmount = DbHelper.SafeDecimal(r, "water_amount"),
                TaxAmount = DbHelper.SafeDecimal(r, "tax_amount"),
                EnvFeeAmount = DbHelper.SafeDecimal(r, "env_fee_amount"),
                TotalAmount = DbHelper.SafeDecimal(r, "total_amount"),
                PaidAmount = DbHelper.SafeDecimal(r, "paid_amount"),
                RemainingAmount = DbHelper.SafeDecimal(r, "remaining_amount"),
                IssueDate = DbHelper.SafeDate(r, "issue_date"),
                DueDate = DbHelper.SafeNullableDate(r, "due_date"),
                Status = DbHelper.SafeString(r, "status"),
                Note = DbHelper.SafeString(r, "note")
            };
        }

        public static BillingPreviewResult PreviewInvoiceForReading(int readingId)
        {
            DataTable dt = DbHelper.QueryTable(@"
                SELECT mr.consumption, mr.reading_date, c.customer_type_id
                FROM dbo.meter_readings mr
                INNER JOIN dbo.water_meters wm ON wm.id = mr.water_meter_id
                INNER JOIN dbo.customers c ON c.id = wm.customer_id
                WHERE mr.id = @id", new SqlParameter("@id", readingId));

            if (dt.Rows.Count == 0) throw new InvalidOperationException("Không tìm thấy bản ghi chỉ số.");

            decimal consumption = DbHelper.SafeDecimal(dt.Rows[0], "consumption");
            DateTime rDate = DbHelper.SafeDate(dt.Rows[0], "reading_date");
            int cTypeId = DbHelper.SafeInt(dt.Rows[0], "customer_type_id");

            WaterTariff tariff = GetActiveTariffForCustomerType(cTypeId, rDate);
            if (tariff == null) throw new InvalidOperationException("Chưa có biểu giá hiệu lực cho nhóm khách hàng này.");

            return BillingCalculator.CalculateWaterBill(consumption, tariff);
        }

        public static int CreateInvoiceFromReading(int readingId, DateTime dueDate, string initialStatus, string note)
        {
            RequireRole("admin", "accountant");
            DataTable dt = DbHelper.QueryTable(@"
                SELECT mr.id, mr.billing_period_id, mr.previous_reading, mr.current_reading, mr.consumption, mr.reading_date,
                       wm.customer_id, c.customer_type_id
                FROM dbo.meter_readings mr
                INNER JOIN dbo.water_meters wm ON wm.id = mr.water_meter_id
                INNER JOIN dbo.customers c ON c.id = wm.customer_id
                WHERE mr.id = @id", new SqlParameter("@id", readingId));

            if (dt.Rows.Count == 0) throw new InvalidOperationException("Không tìm thấy bản ghi chỉ số nước.");

            DataRow r = dt.Rows[0];
            int customerId = DbHelper.SafeInt(r, "customer_id");
            int periodId = DbHelper.SafeInt(r, "billing_period_id");
            int customerTypeId = DbHelper.SafeInt(r, "customer_type_id");
            decimal prev = DbHelper.SafeDecimal(r, "previous_reading");
            decimal curr = DbHelper.SafeDecimal(r, "current_reading");
            decimal cons = DbHelper.SafeDecimal(r, "consumption");
            DateTime rDate = DbHelper.SafeDate(r, "reading_date");

            WaterTariff tariff = GetActiveTariffForCustomerType(customerTypeId, rDate);
            if (tariff == null) throw new InvalidOperationException("Chưa có biểu giá hiệu lực cho nhóm khách hàng này.");

            BillingPreviewResult calc = BillingCalculator.CalculateWaterBill(cons, tariff);
            string status = string.IsNullOrEmpty(initialStatus) ? "issued" : initialStatus;
            if (status != "issued" && status != "draft")
                throw new ArgumentException("Trạng thái khởi tạo hóa đơn chỉ nhận issued hoặc draft.");

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    using (SqlCommand dupCmd = new SqlCommand(
                        "SELECT COUNT(1) FROM dbo.invoices WHERE meter_reading_id = @rid AND status <> 'cancelled'", conn, tx))
                    {
                        dupCmd.Parameters.AddWithValue("@rid", readingId);
                        if (Convert.ToInt32(dupCmd.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Bản ghi chỉ số này đã được lập hóa đơn trước đó.");
                    }

                    string code = string.Empty;
                    for (int attempt = 0; attempt < 20; attempt++)
                    {
                        string candidate = string.Format("HD-{0:yyyyMM}-{1}", DateTime.Today, NextRandomCode(1000, 10000));
                        using (SqlCommand cCmd = new SqlCommand("SELECT COUNT(1) FROM dbo.invoices WHERE invoice_code = @c", conn, tx))
                        {
                            cCmd.Parameters.AddWithValue("@c", candidate);
                            if (Convert.ToInt32(cCmd.ExecuteScalar()) == 0)
                            {
                                code = candidate;
                                break;
                            }
                        }
                    }
                    if (string.IsNullOrEmpty(code))
                    {
                        code = string.Format("HD-{0:yyyyMM}-{1}", DateTime.Today, Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant());
                    }

                    int invoiceId;
                    using (SqlCommand cmd = new SqlCommand(@"
                        INSERT INTO dbo.invoices (
                            invoice_code, customer_id, meter_reading_id, billing_period_id, tariff_id,
                            previous_reading, current_reading, consumption,
                            water_amount, tax_amount, env_fee_amount, total_amount, paid_amount,
                            issue_date, due_date, status, note
                        ) VALUES (
                            @code, @cid, @rid, @pid, @tid,
                            @prev, @curr, @cons,
                            @water, @tax, @env, @total, 0,
                            CAST(GETDATE() AS DATE), @due, @status, @note
                        );
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@code", code);
                        cmd.Parameters.AddWithValue("@cid", customerId);
                        cmd.Parameters.AddWithValue("@rid", readingId);
                        cmd.Parameters.AddWithValue("@pid", periodId);
                        cmd.Parameters.AddWithValue("@tid", tariff.Id);
                        cmd.Parameters.AddWithValue("@prev", prev);
                        cmd.Parameters.AddWithValue("@curr", curr);
                        cmd.Parameters.AddWithValue("@cons", cons);
                        cmd.Parameters.AddWithValue("@water", calc.WaterAmount);
                        cmd.Parameters.AddWithValue("@tax", calc.TaxAmount);
                        cmd.Parameters.AddWithValue("@env", calc.EnvFeeAmount);
                        cmd.Parameters.AddWithValue("@total", calc.TotalAmount);
                        cmd.Parameters.AddWithValue("@due", dueDate.Date);
                        cmd.Parameters.AddWithValue("@status", status);
                        cmd.Parameters.AddWithValue("@note", string.IsNullOrWhiteSpace(note) ? (object)DBNull.Value : note.Trim());
                        invoiceId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    foreach (InvoiceDetail det in calc.Details)
                    {
                        using (SqlCommand dCmd = new SqlCommand(@"
                            INSERT INTO dbo.invoice_details (invoice_id, tier_order, range_label, quantity, unit_price, amount)
                            VALUES (@iid, @ord, @lbl, @qty, @price, @amt);", conn, tx))
                        {
                            dCmd.Parameters.AddWithValue("@iid", invoiceId);
                            dCmd.Parameters.AddWithValue("@ord", det.TierOrder);
                            dCmd.Parameters.AddWithValue("@lbl", det.RangeLabel);
                            dCmd.Parameters.AddWithValue("@qty", det.Quantity);
                            dCmd.Parameters.AddWithValue("@price", det.UnitPrice);
                            dCmd.Parameters.AddWithValue("@amt", det.Amount);
                            dCmd.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();
                    return invoiceId;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static void UpdateInvoiceStatus(int invoiceId, string nextStatus)
        {
            if (nextStatus == "cancelled")
                RequireRole("admin", "manager");
            else
                RequireRole("admin", "accountant");
            if (nextStatus != "issued" && nextStatus != "cancelled" && nextStatus != "unpaid" && nextStatus != "overdue")
                throw new ArgumentException("Trạng thái hóa đơn không hợp lệ.");

            DataTable curDt = DbHelper.QueryTable("SELECT status, paid_amount FROM dbo.invoices WHERE id = @id",
                new SqlParameter("@id", invoiceId));
            if (curDt.Rows.Count == 0)
                throw new InvalidOperationException("Không tìm thấy hóa đơn.");

            string currentStatus = DbHelper.SafeString(curDt.Rows[0], "status");
            decimal paidAmount = DbHelper.SafeDecimal(curDt.Rows[0], "paid_amount");

            if (currentStatus == "cancelled" || currentStatus == "paid")
                throw new InvalidOperationException("Không thể thay đổi trạng thái hóa đơn đã thanh toán hoặc đã hủy.");

            if (nextStatus == "cancelled" && paidAmount > 0m)
                throw new InvalidOperationException("Không thể hủy hóa đơn đã phát sinh thanh toán.");

            if (nextStatus == "issued" && currentStatus != "draft")
                throw new InvalidOperationException("Chỉ phát hành được hóa đơn ở trạng thái bản nháp.");

            DbHelper.ExecuteNonQuery("UPDATE dbo.invoices SET status = @status WHERE id = @id",
                new SqlParameter("@id", invoiceId),
                new SqlParameter("@status", nextStatus));
            string actor = AuthService.CurrentUser != null ? AuthService.CurrentUser.FullName : "Kế toán";
            LogActivity(actor, "Đổi trạng thái HĐ #" + invoiceId + " -> " + AquaBill.WinForms.Forms.UiTheme.TranslateInvoiceStatus(nextStatus), "invoice", invoiceId);
        }

        public static List<Payment> GetPayments()
        {
            const string sql = @"
                SELECT p.id, p.transaction_code, p.invoice_id, i.invoice_code, c.full_name AS customer_name,
                       p.amount, p.payment_method, p.paid_at, ISNULL(u.full_name, N'Hệ thống') AS collector_name, p.note
                FROM dbo.payments p
                INNER JOIN dbo.invoices i ON i.id = p.invoice_id
                INNER JOIN dbo.customers c ON c.id = i.customer_id
                LEFT JOIN dbo.users u ON u.id = p.collected_by
                ORDER BY p.id DESC;";
            DataTable dt = DbHelper.QueryTable(sql);
            List<Payment> list = new List<Payment>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new Payment
                {
                    Id = DbHelper.SafeInt(r, "id"),
                    TransactionCode = DbHelper.SafeString(r, "transaction_code"),
                    InvoiceId = DbHelper.SafeInt(r, "invoice_id"),
                    InvoiceCode = DbHelper.SafeString(r, "invoice_code"),
                    CustomerName = DbHelper.SafeString(r, "customer_name"),
                    Amount = DbHelper.SafeDecimal(r, "amount"),
                    PaymentMethod = DbHelper.SafeString(r, "payment_method"),
                    PaidAt = DbHelper.SafeDate(r, "paid_at"),
                    CollectorName = DbHelper.SafeString(r, "collector_name"),
                    Note = DbHelper.SafeString(r, "note")
                });
            }
            return list;
        }

        public static string RecordPayment(int invoiceId, decimal amount, string method, int? collectorId, string note)
        {
            RequireRole("admin", "accountant");
            if (amount <= 0m)
                throw new ArgumentException("Số tiền thanh toán phải lớn hơn 0.");

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlCommand cmd = new SqlCommand("dbo.sp_RecordPayment", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@invoice_id", invoiceId);
                cmd.Parameters.AddWithValue("@amount", amount);
                cmd.Parameters.AddWithValue("@payment_method", string.IsNullOrEmpty(method) ? "bank_transfer" : method);
                cmd.Parameters.AddWithValue("@collected_by", collectorId.HasValue ? (object)collectorId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@note", string.IsNullOrWhiteSpace(note) ? (object)DBNull.Value : note.Trim());

                SqlParameter outParam = new SqlParameter("@transaction_code", SqlDbType.VarChar, 40);
                outParam.Direction = ParameterDirection.Output;
                cmd.Parameters.Add(outParam);

                cmd.ExecuteNonQuery();
                return Convert.ToString(outParam.Value);
            }
        }

        public static List<DebtRow> GetDebtRows()
        {
            DataTable dt = DbHelper.QueryTable("SELECT * FROM dbo.vw_DebtAging ORDER BY overdue_days DESC, remaining_amount DESC");
            List<DebtRow> list = new List<DebtRow>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new DebtRow
                {
                    InvoiceId = DbHelper.SafeInt(r, "invoice_id"),
                    InvoiceCode = DbHelper.SafeString(r, "invoice_code"),
                    CustomerCode = DbHelper.SafeString(r, "customer_code"),
                    CustomerName = DbHelper.SafeString(r, "customer_name"),
                    CustomerPhone = DbHelper.SafeString(r, "customer_phone"),
                    CustomerTypeName = DbHelper.SafeString(r, "customer_type_name"),
                    Period = DbHelper.SafeString(r, "period"),
                    TotalAmount = DbHelper.SafeDecimal(r, "total_amount"),
                    PaidAmount = DbHelper.SafeDecimal(r, "paid_amount"),
                    RemainingAmount = DbHelper.SafeDecimal(r, "remaining_amount"),
                    DueDate = DbHelper.SafeNullableDate(r, "due_date"),
                    Status = DbHelper.SafeString(r, "status"),
                    OverdueDays = DbHelper.SafeInt(r, "overdue_days")
                });
            }
            return list;
        }

        public static DashboardSummary GetDashboardSummary()
        {
            return GetDashboardSummary("all");
        }

        public static DashboardSummary GetDashboardSummary(string periodFilter)
        {
            bool filterPeriod = !string.IsNullOrEmpty(periodFilter) && !string.Equals(periodFilter, "all", StringComparison.OrdinalIgnoreCase);
            string periodJoin = filterPeriod ? " INNER JOIN dbo.billing_periods bp ON bp.id = i.billing_period_id AND bp.period_code = @period " : " ";

            string sql = string.Format(@"
                SELECT
                    (SELECT COUNT(1) FROM dbo.customers WHERE status = 'active') AS TotalCustomers,
                    (SELECT COUNT(1) FROM dbo.water_meters WHERE status = 'active') AS TotalMeters,
                    (SELECT ISNULL(SUM(i.paid_amount), 0) FROM dbo.invoices i {0} WHERE i.status <> 'cancelled') AS TotalRevenue,
                    (SELECT ISNULL(SUM(i.total_amount - i.paid_amount), 0) FROM dbo.invoices i {0} WHERE i.status IN ('issued','unpaid','partial','overdue')) AS TotalDebt,
                    (SELECT COUNT(1) FROM dbo.invoices i {0} WHERE i.status IN ('issued','unpaid','partial')) AS UnpaidInvoices,
                    (SELECT COUNT(1) FROM dbo.invoices i {0} WHERE i.status = 'overdue' OR (i.status IN ('issued','unpaid','partial') AND i.due_date < CAST(GETDATE() AS DATE))) AS OverdueInvoices,
                    (SELECT ISNULL(SUM(i.consumption), 0) FROM dbo.invoices i {0} WHERE i.status <> 'cancelled') AS TotalConsumption;", periodJoin);

            DataTable dt = filterPeriod
                ? DbHelper.QueryTable(sql, new SqlParameter("@period", periodFilter.Trim()))
                : DbHelper.QueryTable(sql);
            DataRow r = dt.Rows[0];
            return new DashboardSummary
            {
                TotalCustomers = DbHelper.SafeInt(r, "TotalCustomers"),
                TotalMeters = DbHelper.SafeInt(r, "TotalMeters"),
                TotalRevenue = DbHelper.SafeDecimal(r, "TotalRevenue"),
                TotalDebt = DbHelper.SafeDecimal(r, "TotalDebt"),
                UnpaidInvoices = DbHelper.SafeInt(r, "UnpaidInvoices"),
                OverdueInvoices = DbHelper.SafeInt(r, "OverdueInvoices"),
                TotalConsumption = DbHelper.SafeDecimal(r, "TotalConsumption")
            };
        }

        public static List<PeriodMetricRow> GetPeriodMetricRows()
        {
            const string sql = @"
                SELECT bp.period_code AS period,
                       ISNULL(SUM(i.total_amount), 0) AS billed,
                       ISNULL(SUM(i.paid_amount), 0) AS collected,
                       ISNULL(SUM(i.consumption), 0) AS consumption
                FROM dbo.billing_periods bp
                LEFT JOIN dbo.invoices i ON i.billing_period_id = bp.id AND i.status <> 'cancelled'
                GROUP BY bp.period_code, bp.start_date
                ORDER BY bp.start_date ASC;";
            DataTable dt = DbHelper.QueryTable(sql);
            List<PeriodMetricRow> list = new List<PeriodMetricRow>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new PeriodMetricRow
                {
                    Period = DbHelper.SafeString(r, "period"),
                    Billed = DbHelper.SafeDecimal(r, "billed"),
                    Collected = DbHelper.SafeDecimal(r, "collected"),
                    Consumption = DbHelper.SafeDecimal(r, "consumption")
                });
            }
            return list;
        }

        public static List<CustomerGroupStat> GetCustomerGroupStats()
        {
            const string sql = @"
                SELECT ct.type_code, ct.type_name, COUNT(c.id) AS cnt
                FROM dbo.customer_types ct
                LEFT JOIN dbo.customers c ON c.customer_type_id = ct.id AND c.status = 'active'
                GROUP BY ct.id, ct.type_code, ct.type_name
                ORDER BY ct.id ASC;";
            DataTable dt = DbHelper.QueryTable(sql);
            List<CustomerGroupStat> list = new List<CustomerGroupStat>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new CustomerGroupStat
                {
                    TypeCode = DbHelper.SafeString(r, "type_code"),
                    TypeName = DbHelper.SafeString(r, "type_name"),
                    CustomerCount = DbHelper.SafeInt(r, "cnt")
                });
            }
            return list;
        }

        public static List<RevenueRow> GetMonthlyRevenue()
        {
            DataTable dt = DbHelper.QueryTable("SELECT * FROM dbo.vw_MonthlyRevenue ORDER BY period DESC, total_billed DESC");
            List<RevenueRow> list = new List<RevenueRow>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new RevenueRow
                {
                    Period = DbHelper.SafeString(r, "period"),
                    CustomerTypeName = DbHelper.SafeString(r, "customer_type_name"),
                    InvoiceCount = DbHelper.SafeInt(r, "invoice_count"),
                    TotalConsumption = DbHelper.SafeDecimal(r, "total_consumption"),
                    TotalWaterAmount = DbHelper.SafeDecimal(r, "total_water_amount"),
                    TotalTaxAmount = DbHelper.SafeDecimal(r, "total_tax_amount"),
                    TotalEnvFeeAmount = DbHelper.SafeDecimal(r, "total_env_fee_amount"),
                    TotalBilled = DbHelper.SafeDecimal(r, "total_billed"),
                    TotalCollected = DbHelper.SafeDecimal(r, "total_collected"),
                    TotalOutstanding = DbHelper.SafeDecimal(r, "total_outstanding")
                });
            }
            return list;
        }

        public static List<ActivityLog> GetRecentActivities()
        {
            const string sql = @"
                SELECT TOP 8 * FROM (
                    SELECT p.id, ISNULL(u.full_name, N'Kế toán') AS actor_name,
                           N'Thu tiền ' + i.invoice_code + N' (' + FORMAT(p.amount, 'N0') + N' đ)' AS action,
                           'payment' AS entity_type, p.paid_at AS created_at
                    FROM dbo.payments p
                    INNER JOIN dbo.invoices i ON i.id = p.invoice_id
                    LEFT JOIN dbo.users u ON u.id = p.collected_by
                    UNION ALL
                    SELECT i.id, N'Kế toán' AS actor_name,
                           N'Lập hóa đơn ' + i.invoice_code + N' cho ' + c.full_name AS action,
                           'invoice' AS entity_type, i.created_at
                    FROM dbo.invoices i
                    INNER JOIN dbo.customers c ON c.id = i.customer_id
                    UNION ALL
                    SELECT mr.id, ISNULL(u.full_name, N'Nhân viên ghi số') AS actor_name,
                           N'Ghi chỉ số ' + wm.meter_code + N' (' + CAST(CAST(mr.consumption AS INT) AS NVARCHAR(20)) + N' m³)' AS action,
                           'reading' AS entity_type, mr.created_at
                    FROM dbo.meter_readings mr
                    INNER JOIN dbo.water_meters wm ON wm.id = mr.water_meter_id
                    LEFT JOIN dbo.users u ON u.id = mr.recorded_by
                ) logs
                ORDER BY logs.created_at DESC;";
            DataTable dt = DbHelper.QueryTable(sql);
            List<ActivityLog> list = new List<ActivityLog>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new ActivityLog
                {
                    Id = DbHelper.SafeInt(r, "id"),
                    ActorName = DbHelper.SafeString(r, "actor_name"),
                    Action = DbHelper.SafeString(r, "action"),
                    EntityType = DbHelper.SafeString(r, "entity_type"),
                    CreatedAt = DbHelper.SafeDate(r, "created_at")
                });
            }

            try
            {
                string logPath = GetAuditLogPath();
                if (File.Exists(logPath))
                {
                    string[] lines;
                    lock (LogLock)
                    {
                        lines = File.ReadAllLines(logPath, Encoding.UTF8);
                    }
                    int start = Math.Max(0, lines.Length - 20);
                    for (int i = lines.Length - 1; i >= start; i--)
                    {
                        string[] parts = lines[i].Split('|');
                        if (parts.Length < 5) continue;
                        DateTime createdAt;
                        if (!DateTime.TryParseExact(parts[0], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out createdAt))
                            continue;
                        list.Add(new ActivityLog
                        {
                            Id = 0,
                            ActorName = parts[1],
                            EntityType = parts[2],
                            Action = parts[4],
                            CreatedAt = createdAt
                        });
                    }
                }
            }
            catch
            {
            }

            list.Sort(delegate(ActivityLog a, ActivityLog b) { return b.CreatedAt.CompareTo(a.CreatedAt); });
            if (list.Count > 15) list.RemoveRange(15, list.Count - 15);
            return list;
        }

        public static List<UserInfo> GetUsers()
        {
            const string sql = @"
                SELECT u.id, u.username, u.full_name, u.email, u.role_id, r.role_code, r.role_name, u.status, u.last_login
                FROM dbo.users u
                INNER JOIN dbo.roles r ON r.id = u.role_id
                ORDER BY u.id ASC;";
            DataTable dt = DbHelper.QueryTable(sql);
            List<UserInfo> list = new List<UserInfo>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new UserInfo
                {
                    Id = DbHelper.SafeInt(r, "id"),
                    Username = DbHelper.SafeString(r, "username"),
                    FullName = DbHelper.SafeString(r, "full_name"),
                    Email = DbHelper.SafeString(r, "email"),
                    RoleId = DbHelper.SafeInt(r, "role_id"),
                    RoleCode = DbHelper.SafeString(r, "role_code"),
                    RoleLabel = DbHelper.SafeString(r, "role_name"),
                    Status = DbHelper.SafeString(r, "status"),
                    LastLogin = DbHelper.SafeNullableDate(r, "last_login")
                });
            }
            return list;
        }

        public static DataTable GetRolesTable()
        {
            return DbHelper.QueryTable("SELECT id, role_code, role_name FROM dbo.roles ORDER BY id ASC");
        }

        public static void CreateUser(string username, string password, string fullName, string email, int roleId)
        {
            RequireRole("admin");
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(fullName) || string.IsNullOrEmpty(password) || password.Length < 6)
                throw new ArgumentException("Vui lòng nhập tên đăng nhập, họ tên và mật khẩu tối thiểu 6 ký tự.");

            object dup = DbHelper.ExecuteScalar("SELECT COUNT(1) FROM dbo.users WHERE username = @u",
                new SqlParameter("@u", username.Trim()));
            if (Convert.ToInt32(dup) > 0) throw new InvalidOperationException("Tên đăng nhập đã tồn tại.");

            string hash = PasswordHasher.HashPassword(password);
            const string sql = @"
                INSERT INTO dbo.users (username, password_hash, full_name, email, role_id, status)
                VALUES (@u, @h, @name, @email, @rid, 'active');";
            DbHelper.ExecuteNonQuery(sql,
                new SqlParameter("@u", username.Trim()),
                new SqlParameter("@h", hash),
                new SqlParameter("@name", fullName.Trim()),
                new SqlParameter("@email", string.IsNullOrWhiteSpace(email) ? (object)DBNull.Value : email.Trim()),
                new SqlParameter("@rid", roleId));
            LogCurrentActor("Tạo tài khoản " + username.Trim() + " (" + fullName.Trim() + ")", "user", null);
        }

        public static void UpdateUser(int id, string fullName, string email, int roleId, string status)
        {
            RequireRole("admin");
            if (string.IsNullOrWhiteSpace(fullName))
                throw new ArgumentException("Họ và tên không được để trống.");
            if (status != "active" && status != "inactive")
                throw new ArgumentException("Trạng thái tài khoản không hợp lệ.");

            const string sql = @"
                UPDATE dbo.users
                SET full_name = @name, email = @email, role_id = @rid, status = @status, updated_at = SYSDATETIME()
                WHERE id = @id;";
            DbHelper.ExecuteNonQuery(sql,
                new SqlParameter("@id", id),
                new SqlParameter("@name", fullName.Trim()),
                new SqlParameter("@email", string.IsNullOrWhiteSpace(email) ? (object)DBNull.Value : email.Trim()),
                new SqlParameter("@rid", roleId),
                new SqlParameter("@status", status));
            LogCurrentActor("Cập nhật tài khoản #" + id + " (" + fullName.Trim() + ")", "user", id);
        }

        public static void ResetUserPassword(int id, string newPassword)
        {
            RequireRole("admin");
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
                throw new ArgumentException("Mật khẩu mới phải có ít nhất 6 ký tự.");

            string hash = PasswordHasher.HashPassword(newPassword);
            DbHelper.ExecuteNonQuery("UPDATE dbo.users SET password_hash = @h, updated_at = SYSDATETIME() WHERE id = @id",
                new SqlParameter("@id", id),
                new SqlParameter("@h", hash));
            string actor = AuthService.CurrentUser != null ? AuthService.CurrentUser.FullName : "Admin";
            LogActivity(actor, "Đặt lại mật khẩu tài khoản #" + id, "user", id);
        }

        public static SystemSettingsModel GetSettings()
        {
            System.Collections.Specialized.NameValueCollection cfg = System.Configuration.ConfigurationManager.AppSettings;
            string vatStr = cfg["defaultVat"] ?? "5";
            string envStr = cfg["defaultEnvFee"] ?? "10";
            string dueStr = cfg["dueDays"] ?? "15";
            string anomStr = cfg["anomalyThresholdMultiplier"] ?? "2.5";

            return new SystemSettingsModel
            {
                CompanyName = cfg["companyName"] ?? "Công ty Cấp nước Sạch AquaBill Hà Nội",
                TaxCode = cfg["taxCode"] ?? "0109876543",
                Hotline = cfg["hotline"] ?? "1900 6868",
                Address = cfg["address"] ?? "Số 10 Nguyễn Văn Huyên, Cầu Giấy, Hà Nội",
                DefaultVat = decimal.Parse(vatStr, System.Globalization.CultureInfo.InvariantCulture),
                DefaultEnvFee = decimal.Parse(envStr, System.Globalization.CultureInfo.InvariantCulture),
                DueDays = int.Parse(dueStr, System.Globalization.CultureInfo.InvariantCulture),
                AnomalyThresholdMultiplier = decimal.Parse(anomStr, System.Globalization.CultureInfo.InvariantCulture)
            };
        }

        public static void SaveSettings(SystemSettingsModel s, int? userId)
        {
            RequireRole("admin");
            if (s == null || string.IsNullOrWhiteSpace(s.CompanyName))
                throw new ArgumentException("Tên đơn vị cấp nước không được để trống.");
            if (s.DefaultVat < 0 || s.DefaultEnvFee < 0 || s.DueDays <= 0 || s.AnomalyThresholdMultiplier < 1)
                throw new ArgumentException("Thông số thuế, phí, hạn thanh toán hoặc hệ số cảnh báo không hợp lệ.");

            System.Configuration.Configuration config = System.Configuration.ConfigurationManager.OpenExeConfiguration(System.Configuration.ConfigurationUserLevel.None);
            SetConfigKey(config, "companyName", s.CompanyName ?? string.Empty);
            SetConfigKey(config, "taxCode", s.TaxCode ?? string.Empty);
            SetConfigKey(config, "hotline", s.Hotline ?? string.Empty);
            SetConfigKey(config, "address", s.Address ?? string.Empty);
            SetConfigKey(config, "defaultVat", s.DefaultVat.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
            SetConfigKey(config, "defaultEnvFee", s.DefaultEnvFee.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
            SetConfigKey(config, "dueDays", s.DueDays.ToString(System.Globalization.CultureInfo.InvariantCulture));
            SetConfigKey(config, "anomalyThresholdMultiplier", s.AnomalyThresholdMultiplier.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
            config.Save(System.Configuration.ConfigurationSaveMode.Modified);
            System.Configuration.ConfigurationManager.RefreshSection("appSettings");
            string actor = AuthService.CurrentUser != null ? AuthService.CurrentUser.FullName : "Admin";
            LogActivity(actor, "Cập nhật cài đặt hệ thống (VAT/BVMT/Hạn TT)", "settings", userId);
        }

        private static void SetConfigKey(System.Configuration.Configuration config, string key, string value)
        {
            if (config.AppSettings.Settings[key] != null)
            {
                config.AppSettings.Settings[key].Value = value;
            }
            else
            {
                config.AppSettings.Settings.Add(key, value);
            }
        }
    }
}
