using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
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
            string dir = AppLogger.GetLogDirectory();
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

        private static void RequireAuthenticated()
        {
            if (AuthService.CurrentUser == null)
            {
                throw new UnauthorizedAccessException("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.");
            }
        }

        private static void RequireRole(params string[] allowedRoles)
        {
            RequireAuthenticated();
            if (!AuthService.HasRole(allowedRoles))
            {
                throw new UnauthorizedAccessException("Tài khoản hiện tại không có quyền thực hiện thao tác này.");
            }
        }

        private static SqlCommand CreateTxCommand(string sql, SqlConnection conn, SqlTransaction tx)
        {
            SqlCommand cmd = new SqlCommand(sql, conn, tx);
            cmd.CommandTimeout = DbHelper.CommandTimeoutSeconds;
            return cmd;
        }

        public static void LogActivity(string actorName, string action, string entityType, int? entityId, string details = null)
        {
            string actor = string.IsNullOrWhiteSpace(actorName) ? "Hệ thống" : actorName.Replace("|", "/").Trim();
            string summary = (action ?? string.Empty).Replace("|", "/").Replace("\r", " ").Replace("\n", " ").Trim();
            string ent = string.IsNullOrWhiteSpace(entityType) ? "system" : entityType.Trim();

            AppLogger.Info("Audit." + ent, actor + ": " + summary);

            // Ghi vào DB dbo.audit_logs nếu đã có bảng (không làm gián đoạn luồng chính nếu offline)
            try
            {
                if (DbSchemaCapabilities.Current().HasAuditLogsTable)
                {
                    UserInfo cur = AuthService.CurrentUser;
                    using (SqlConnection conn = DbHelper.CreateConnection())
                    using (SqlCommand cmd = new SqlCommand(@"
                        INSERT INTO dbo.audit_logs (user_id, username, user_role, action, entity_name, entity_id, summary, details, machine_name)
                        VALUES (@uid, @uname, @urole, @act, @ent, @eid, @sum, @det, @mach);", conn))
                    {
                        cmd.CommandTimeout = Math.Min(DbHelper.CommandTimeoutSeconds, 10);
                        cmd.Parameters.AddWithValue("@uid", cur != null && cur.Id > 0 ? (object)cur.Id : DBNull.Value);
                        cmd.Parameters.AddWithValue("@uname", cur != null && !string.IsNullOrWhiteSpace(cur.Username) ? (object)cur.Username : DBNull.Value);
                        cmd.Parameters.AddWithValue("@urole", cur != null && !string.IsNullOrWhiteSpace(cur.RoleCode) ? (object)cur.RoleCode : DBNull.Value);
                        cmd.Parameters.AddWithValue("@act", summary.Length > 80 ? summary.Substring(0, 80) : summary);
                        cmd.Parameters.AddWithValue("@ent", ent.Length > 60 ? ent.Substring(0, 60) : ent);
                        cmd.Parameters.AddWithValue("@eid", entityId.HasValue ? (object)entityId.Value.ToString(CultureInfo.InvariantCulture) : DBNull.Value);
                        cmd.Parameters.AddWithValue("@sum", string.Format("[{0}] {1}", actor, summary));
                        cmd.Parameters.AddWithValue("@det", string.IsNullOrWhiteSpace(details) ? (object)DBNull.Value : details);
                        cmd.Parameters.AddWithValue("@mach", Environment.MachineName ?? string.Empty);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("AppRepositories.LogActivity", "Không thể ghi bản ghi kiểm toán vào SQL Server.", ex);
            }

            try
            {
                string line = string.Format("{0:yyyy-MM-dd HH:mm:ss}|{1}|{2}|{3}|{4}",
                    DateTime.Now, actor, ent, entityId.HasValue ? entityId.Value.ToString(CultureInfo.InvariantCulture) : "", summary);
                lock (LogLock)
                {
                    File.AppendAllText(GetAuditLogPath(), line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("AppRepositories.LogActivity", "Không thể ghi tệp activity.log.", ex);
            }
        }

        public static void LogDataExport(string title, string filePath, int rowCount)
        {
            string fileName = string.IsNullOrWhiteSpace(filePath) ? "" : Path.GetFileName(filePath);
            LogCurrentActor(
                string.Format("Xuất báo cáo/dữ liệu Excel \"{0}\" ({1} dòng)", title, rowCount),
                "export",
                null,
                "Tệp: " + fileName);
        }

        private static void LogCurrentActor(string action, string entityType, int? entityId, string details = null)
        {
            string actor = AuthService.CurrentUser != null ? AuthService.CurrentUser.FullName : "Hệ thống";
            LogActivity(actor, action, entityType, entityId, details);
        }

        public static bool IsConnectionStringEncrypted()
        {
            try
            {
                Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                ConfigurationSection sec = config.GetSection("connectionStrings");
                return sec != null && sec.SectionInformation.IsProtected;
            }
            catch (Exception ex)
            {
                AppLogger.Warn("AppRepositories.IsConnectionStringEncrypted", "Không kiểm tra được trạng thái mã hóa App.config.", ex);
                return false;
            }
        }

        public static bool ToggleConnectionStringEncryption(bool encrypt)
        {
            RequireRole("admin");
            Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
            ConnectionStringsSection csSec = config.GetSection("connectionStrings") as ConnectionStringsSection;
            if (csSec == null) throw new InvalidOperationException("Không tìm thấy cấu hình connectionStrings.");

            ConnectionStringSettings connSetting = csSec.ConnectionStrings["AquaBillSqlServer"];
            string plainConnStr = connSetting != null ? connSetting.ConnectionString : null;

            if (encrypt && !csSec.SectionInformation.IsProtected)
            {
                csSec.SectionInformation.ProtectSection("DataProtectionConfigurationProvider");
                csSec.SectionInformation.ForceSave = true;
                config.Save(ConfigurationSaveMode.Modified);
            }
            else if (!encrypt && csSec.SectionInformation.IsProtected)
            {
                csSec.SectionInformation.UnprotectSection();
                csSec.SectionInformation.ForceSave = true;
                config.Save(ConfigurationSaveMode.Modified);
            }

            DbHelper.RefreshConnectionStringCache(plainConnStr);
            try { ConfigurationManager.RefreshSection("connectionStrings"); } catch { }

            LogCurrentActor(encrypt ? "Mã hóa chuỗi kết nối SQL (DPAPI)" : "Giải mã chuỗi kết nối SQL", "settings", null);
            return csSec.SectionInformation.IsProtected;
        }

        // ===================== CUSTOMER TYPES =====================

        public static List<CustomerType> GetCustomerTypes()
        {
            RequireAuthenticated();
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

            int? savedId = model.Id > 0 ? (int?)model.Id : null;
            if (isNew)
            {
                object dup = DbHelper.ExecuteScalar("SELECT COUNT(1) FROM dbo.customer_types WHERE type_code = @c",
                    new SqlParameter("@c", model.Code.Trim()));
                if (Convert.ToInt32(dup) > 0)
                    throw new InvalidOperationException("Mã nhóm khách hàng đã tồn tại.");

                object newIdObj = DbHelper.ExecuteScalar(
                    "INSERT INTO dbo.customer_types (type_code, type_name, description) VALUES (@c, @n, @d); SELECT CAST(SCOPE_IDENTITY() AS INT);",
                    new SqlParameter("@c", model.Code.Trim().ToUpperInvariant()),
                    new SqlParameter("@n", model.Name.Trim()),
                    new SqlParameter("@d", string.IsNullOrWhiteSpace(model.Description) ? (object)DBNull.Value : model.Description.Trim()));
                savedId = Convert.ToInt32(newIdObj);
            }
            else
            {
                DbHelper.ExecuteNonQuery(
                    "UPDATE dbo.customer_types SET type_name = @n, description = @d WHERE id = @id",
                    new SqlParameter("@id", model.Id),
                    new SqlParameter("@n", model.Name.Trim()),
                    new SqlParameter("@d", string.IsNullOrWhiteSpace(model.Description) ? (object)DBNull.Value : model.Description.Trim()));
            }
            LogCurrentActor((isNew ? "Thêm nhóm khách hàng " : "Cập nhật nhóm khách hàng ") + model.Name.Trim(), "customer_type", savedId);
        }

        // ===================== CUSTOMERS =====================

        public static List<Customer> GetCustomers()
        {
            RequireAuthenticated();
            bool hasTax = DbSchemaCapabilities.Current().HasCustomerTaxColumns;
            string sql = hasTax
                ? @"
                    SELECT c.id, c.customer_code, c.full_name, c.phone, c.email, c.address,
                           c.tax_code, c.citizen_id,
                           c.customer_type_id, ct.type_name AS customer_type_name, c.registered_at, c.status
                    FROM dbo.customers c
                    INNER JOIN dbo.customer_types ct ON ct.id = c.customer_type_id
                    ORDER BY c.id DESC;"
                : @"
                    SELECT c.id, c.customer_code, c.full_name, c.phone, c.email, c.address,
                           c.customer_type_id, ct.type_name AS customer_type_name, c.registered_at, c.status
                    FROM dbo.customers c
                    INNER JOIN dbo.customer_types ct ON ct.id = c.customer_type_id
                    ORDER BY c.id DESC;";

            DataTable dt = DbHelper.QueryTable(sql);
            return MapCustomers(dt, hasTax);
        }

        public static PagedResult<Customer> GetCustomersPaged(string keyword, int? customerTypeId, string status, int pageIndex, int pageSize)
        {
            RequireAuthenticated();
            if (pageIndex < 1) pageIndex = 1;
            if (pageSize < 1) pageSize = 50;
            bool hasTax = DbSchemaCapabilities.Current().HasCustomerTaxColumns;

            List<string> whereParts = new List<string>();
            List<SqlParameter> pms = new List<SqlParameter>();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                whereParts.Add(hasTax
                    ? "(c.customer_code LIKE @kw OR c.full_name LIKE @kw OR c.phone LIKE @kw OR c.address LIKE @kw OR ISNULL(c.tax_code,'') LIKE @kw)"
                    : "(c.customer_code LIKE @kw OR c.full_name LIKE @kw OR c.phone LIKE @kw OR c.address LIKE @kw)");
                pms.Add(new SqlParameter("@kw", "%" + keyword.Trim() + "%"));
            }
            if (customerTypeId.HasValue && customerTypeId.Value > 0)
            {
                whereParts.Add("c.customer_type_id = @ctid");
                pms.Add(new SqlParameter("@ctid", customerTypeId.Value));
            }
            if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "all", StringComparison.OrdinalIgnoreCase))
            {
                whereParts.Add("c.status = @st");
                pms.Add(new SqlParameter("@st", status.Trim()));
            }

            string whereSql = whereParts.Count > 0 ? "WHERE " + string.Join(" AND ", whereParts) : "";
            string countSql = "SELECT COUNT(1) FROM dbo.customers c " + whereSql;
            int total = Convert.ToInt32(DbHelper.ExecuteScalar(countSql, pms.Select(CloneParam).ToArray()));

            string cols = hasTax
                ? "c.id, c.customer_code, c.full_name, c.phone, c.email, c.address, c.tax_code, c.citizen_id, c.customer_type_id, ct.type_name AS customer_type_name, c.registered_at, c.status"
                : "c.id, c.customer_code, c.full_name, c.phone, c.email, c.address, c.customer_type_id, ct.type_name AS customer_type_name, c.registered_at, c.status";

            pms.Add(new SqlParameter("@offset", (pageIndex - 1) * pageSize));
            pms.Add(new SqlParameter("@limit", pageSize));

            string dataSql = string.Format(@"
                SELECT {0}
                FROM dbo.customers c
                INNER JOIN dbo.customer_types ct ON ct.id = c.customer_type_id
                {1}
                ORDER BY c.id DESC
                OFFSET @offset ROWS FETCH NEXT @limit ROWS ONLY;", cols, whereSql);

            DataTable dt = DbHelper.QueryTable(dataSql, pms.ToArray());
            return new PagedResult<Customer>
            {
                Items = MapCustomers(dt, hasTax),
                TotalCount = total,
                PageIndex = pageIndex,
                PageSize = pageSize
            };
        }

        private static List<Customer> MapCustomers(DataTable dt, bool hasTax)
        {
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
                    TaxCode = hasTax ? DbHelper.SafeString(r, "tax_code") : string.Empty,
                    CitizenId = hasTax ? DbHelper.SafeString(r, "citizen_id") : string.Empty,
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

            bool hasTax = DbSchemaCapabilities.Current().HasCustomerTaxColumns;
            int? savedId = model.Id > 0 ? (int?)model.Id : null;

            if (isNew)
            {
                object exists = DbHelper.ExecuteScalar("SELECT COUNT(1) FROM dbo.customers WHERE customer_code = @code",
                    new SqlParameter("@code", model.CustomerCode.Trim()));
                if (Convert.ToInt32(exists) > 0)
                    throw new InvalidOperationException("Mã khách hàng đã tồn tại.");

                string sql = hasTax
                    ? @"INSERT INTO dbo.customers (customer_code, full_name, phone, email, address, tax_code, citizen_id, customer_type_id, registered_at, status)
                        VALUES (@code, @name, @phone, @email, @addr, @taxCode, @cid, @typeId, @reg, @status);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);"
                    : @"INSERT INTO dbo.customers (customer_code, full_name, phone, email, address, customer_type_id, registered_at, status)
                        VALUES (@code, @name, @phone, @email, @addr, @typeId, @reg, @status);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);";

                List<SqlParameter> ps = new List<SqlParameter>
                {
                    new SqlParameter("@code", model.CustomerCode.Trim()),
                    new SqlParameter("@name", model.FullName.Trim()),
                    new SqlParameter("@phone", model.Phone.Trim()),
                    new SqlParameter("@email", string.IsNullOrWhiteSpace(model.Email) ? (object)DBNull.Value : model.Email.Trim()),
                    new SqlParameter("@addr", model.Address.Trim()),
                    new SqlParameter("@typeId", model.CustomerTypeId),
                    new SqlParameter("@reg", model.RegisteredAt.Date),
                    new SqlParameter("@status", model.Status ?? "active")
                };
                if (hasTax)
                {
                    ps.Add(new SqlParameter("@taxCode", string.IsNullOrWhiteSpace(model.TaxCode) ? (object)DBNull.Value : model.TaxCode.Trim()));
                    ps.Add(new SqlParameter("@cid", string.IsNullOrWhiteSpace(model.CitizenId) ? (object)DBNull.Value : model.CitizenId.Trim()));
                }
                savedId = Convert.ToInt32(DbHelper.ExecuteScalar(sql, ps.ToArray()));
            }
            else
            {
                string sql = hasTax
                    ? @"UPDATE dbo.customers
                        SET full_name = @name, phone = @phone, email = @email, address = @addr,
                            tax_code = @taxCode, citizen_id = @cid, customer_type_id = @typeId, status = @status
                        WHERE id = @id;"
                    : @"UPDATE dbo.customers
                        SET full_name = @name, phone = @phone, email = @email, address = @addr,
                            customer_type_id = @typeId, status = @status
                        WHERE id = @id;";

                List<SqlParameter> ps = new List<SqlParameter>
                {
                    new SqlParameter("@id", model.Id),
                    new SqlParameter("@name", model.FullName.Trim()),
                    new SqlParameter("@phone", model.Phone.Trim()),
                    new SqlParameter("@email", string.IsNullOrWhiteSpace(model.Email) ? (object)DBNull.Value : model.Email.Trim()),
                    new SqlParameter("@addr", model.Address.Trim()),
                    new SqlParameter("@typeId", model.CustomerTypeId),
                    new SqlParameter("@status", model.Status ?? "active")
                };
                if (hasTax)
                {
                    ps.Add(new SqlParameter("@taxCode", string.IsNullOrWhiteSpace(model.TaxCode) ? (object)DBNull.Value : model.TaxCode.Trim()));
                    ps.Add(new SqlParameter("@cid", string.IsNullOrWhiteSpace(model.CitizenId) ? (object)DBNull.Value : model.CitizenId.Trim()));
                }
                DbHelper.ExecuteNonQuery(sql, ps.ToArray());
            }

            LogCurrentActor((isNew ? "Thêm khách hàng " : "Cập nhật khách hàng ") + model.CustomerCode.Trim(), "customer", savedId);
        }

        public static void ToggleCustomerStatus(int id, string nextStatus)
        {
            RequireRole("admin", "staff");
            if (nextStatus != "active" && nextStatus != "inactive")
                throw new ArgumentException("Trạng thái khách hàng không hợp lệ.");
            DbHelper.ExecuteNonQuery("UPDATE dbo.customers SET status = @status WHERE id = @id",
                new SqlParameter("@id", id),
                new SqlParameter("@status", nextStatus));
            LogCurrentActor("Đổi trạng thái khách hàng #" + id + " -> " + nextStatus, "customer", id);
        }

        // ===================== WATER METERS =====================

        public static List<WaterMeter> GetWaterMeters()
        {
            RequireAuthenticated();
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

                object custStatus = DbHelper.ExecuteScalar("SELECT status FROM dbo.customers WHERE id = @cid",
                    new SqlParameter("@cid", model.CustomerId));
                if (custStatus == null || custStatus == DBNull.Value)
                    throw new InvalidOperationException("Không tìm thấy khách hàng.");
                if (!string.Equals(Convert.ToString(custStatus), "active", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Khách hàng đã ngừng hoạt động, không thể gắn đồng hồ mới.");

                object dup = DbHelper.ExecuteScalar(
                    "SELECT COUNT(1) FROM dbo.water_meters WHERE meter_code = @code OR serial_number = @serial",
                    new SqlParameter("@code", model.MeterCode.Trim()),
                    new SqlParameter("@serial", model.SerialNumber.Trim()));
                if (Convert.ToInt32(dup) > 0)
                    throw new InvalidOperationException("Mã đồng hồ hoặc số sê-ri đã tồn tại.");

                const string sql = @"
                    INSERT INTO dbo.water_meters (meter_code, serial_number, customer_id, installed_at, initial_reading, last_reading, status, note)
                    VALUES (@code, @serial, @cid, @inst, @init, @init, @status, @note);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";
                int newId = Convert.ToInt32(DbHelper.ExecuteScalar(sql,
                    new SqlParameter("@code", model.MeterCode.Trim()),
                    new SqlParameter("@serial", model.SerialNumber.Trim()),
                    new SqlParameter("@cid", model.CustomerId),
                    new SqlParameter("@inst", model.InstalledAt.Date),
                    new SqlParameter("@init", model.InitialReading),
                    new SqlParameter("@status", model.Status ?? "active"),
                    new SqlParameter("@note", string.IsNullOrWhiteSpace(model.Note) ? (object)DBNull.Value : model.Note.Trim())));
                LogCurrentActor("Thêm đồng hồ nước " + model.MeterCode.Trim() + " cho KH #" + model.CustomerId, "water_meter", newId);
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
                LogCurrentActor("Cập nhật đồng hồ nước #" + model.Id, "water_meter", model.Id);
            }
        }

        public static void ReplaceWaterMeter(int oldMeterId, string newCode, string newSerial, decimal oldFinalReading, decimal newInitialReading, string reason, int? userId)
        {
            RequireRole("admin", "staff");
            if (string.IsNullOrWhiteSpace(newCode) || string.IsNullOrWhiteSpace(newSerial))
                throw new ArgumentException("Mã đồng hồ mới và số sê-ri mới không được để trống.");
            if (oldFinalReading < 0 || newInitialReading < 0)
                throw new ArgumentException("Chỉ số đồng hồ không được âm.");

            DbSchemaCapabilities cap = DbSchemaCapabilities.Current();

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    int customerId = 0;
                    string oldCode = string.Empty;
                    string oldStatus = string.Empty;
                    decimal lastBilledReading = 0m;
                    string customerStatus = string.Empty;

                    using (SqlCommand cmd = CreateTxCommand(@"
                        SELECT wm.customer_id, wm.meter_code, wm.status, wm.last_reading, c.status AS customer_status
                        FROM dbo.water_meters wm WITH (UPDLOCK, ROWLOCK)
                        INNER JOIN dbo.customers c ON c.id = wm.customer_id
                        WHERE wm.id = @id", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", oldMeterId);
                        using (SqlDataReader rdr = cmd.ExecuteReader())
                        {
                            if (!rdr.Read()) throw new InvalidOperationException("Không tìm thấy đồng hồ cần thay.");
                            customerId = rdr.GetInt32(0);
                            oldCode = rdr.GetString(1);
                            oldStatus = rdr.GetString(2);
                            lastBilledReading = rdr.GetDecimal(3);
                            customerStatus = rdr.GetString(4);
                        }
                    }

                    if (!string.Equals(customerStatus, "active", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Khách hàng đã ngừng hoạt động, không thể thay đồng hồ.");

                    if (string.Equals(oldStatus, "replaced", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Đồng hồ này đã được thay thế trước đó.");

                    if (oldFinalReading < lastBilledReading)
                    {
                        throw new ArgumentException(string.Format(
                            "Chỉ số chốt cuối cùng của đồng hồ cũ ({0:0.##}) không được nhỏ hơn chỉ số kỳ trước ({1:0.##}).",
                            oldFinalReading, lastBilledReading));
                    }

                    decimal oldUnbilledConsumption = oldFinalReading - lastBilledReading;

                    using (SqlCommand dup = CreateTxCommand(
                        "SELECT COUNT(1) FROM dbo.water_meters WHERE meter_code = @code OR serial_number = @serial", conn, tx))
                    {
                        dup.Parameters.AddWithValue("@code", newCode.Trim());
                        dup.Parameters.AddWithValue("@serial", newSerial.Trim());
                        if (Convert.ToInt32(dup.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Mã đồng hồ mới hoặc số sê-ri mới đã tồn tại.");
                    }

                    int newMeterId;
                    using (SqlCommand cmd = CreateTxCommand(@"
                        INSERT INTO dbo.water_meters (meter_code, serial_number, customer_id, installed_at, initial_reading, last_reading, status, note)
                        VALUES (@code, @serial, @cid, CAST(GETDATE() AS DATE), @init, @init, 'active', @note);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@code", newCode.Trim());
                        cmd.Parameters.AddWithValue("@serial", newSerial.Trim());
                        cmd.Parameters.AddWithValue("@cid", customerId);
                        cmd.Parameters.AddWithValue("@init", newInitialReading);
                        cmd.Parameters.AddWithValue("@note", string.Format("Thay thế cho {0} (chưa tính kỳ trước: {1:0.##} m³)", oldCode, oldUnbilledConsumption));
                        newMeterId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    using (SqlCommand cmd = CreateTxCommand(
                        "UPDATE dbo.water_meters SET status = 'replaced', last_reading = @final, note = @note WHERE id = @id", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@final", oldFinalReading);
                        cmd.Parameters.AddWithValue("@note", string.Format("Đã thay bằng {0} ({1})", newCode.Trim(), string.IsNullOrWhiteSpace(reason) ? "Thay mới định kỳ" : reason.Trim()));
                        cmd.Parameters.AddWithValue("@id", oldMeterId);
                        cmd.ExecuteNonQuery();
                    }

                    if (cap.HasMeterReplacementsTable)
                    {
                        using (SqlCommand replCmd = CreateTxCommand(@"
                            INSERT INTO dbo.meter_replacements (
                                customer_id, old_meter_id, new_meter_id, replaced_at,
                                old_last_billed_reading, old_final_reading, old_unbilled_consumption,
                                new_initial_reading, reason, replaced_by
                            ) VALUES (
                                @cid, @oldId, @newId, CAST(GETDATE() AS DATE),
                                @oldPrev, @oldFinal, @unbilled,
                                @newInit, @reason, @uid
                            );", conn, tx))
                        {
                            replCmd.Parameters.AddWithValue("@cid", customerId);
                            replCmd.Parameters.AddWithValue("@oldId", oldMeterId);
                            replCmd.Parameters.AddWithValue("@newId", newMeterId);
                            replCmd.Parameters.AddWithValue("@oldPrev", lastBilledReading);
                            replCmd.Parameters.AddWithValue("@oldFinal", oldFinalReading);
                            replCmd.Parameters.AddWithValue("@unbilled", oldUnbilledConsumption);
                            replCmd.Parameters.AddWithValue("@newInit", newInitialReading);
                            replCmd.Parameters.AddWithValue("@reason", string.IsNullOrWhiteSpace(reason) ? (object)DBNull.Value : reason.Trim());
                            replCmd.Parameters.AddWithValue("@uid", userId.HasValue ? (object)userId.Value : DBNull.Value);
                            replCmd.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();
                    LogCurrentActor(
                        string.Format("Thay thế đồng hồ {0} -> {1} (sản lượng cũ chưa lập HĐ: {2:0.##} m³)", oldCode, newCode.Trim(), oldUnbilledConsumption),
                        "water_meter",
                        oldMeterId);
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static decimal GetPendingReplacementConsumption(int meterId)
        {
            RequireAuthenticated();
            if (!DbSchemaCapabilities.Current().HasMeterReplacementsTable) return 0m;
            object val = DbHelper.ExecuteScalar(
                "SELECT ISNULL(SUM(old_unbilled_consumption), 0) FROM dbo.meter_replacements WHERE new_meter_id = @mid AND consumed_in_reading_id IS NULL;",
                new SqlParameter("@mid", meterId));
            return val == null || val == DBNull.Value ? 0m : Convert.ToDecimal(val);
        }

        // ===================== BILLING PERIODS =====================

        public static List<BillingPeriod> GetBillingPeriods()
        {
            RequireAuthenticated();
            DataTable dt = DbHelper.QueryTable("SELECT id, period_code, period_name, start_date, end_date, status FROM dbo.billing_periods ORDER BY start_date DESC");
            List<BillingPeriod> list = new List<BillingPeriod>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new BillingPeriod
                {
                    Id = DbHelper.SafeInt(r, "id"),
                    PeriodCode = DbHelper.SafeString(r, "period_code"),
                    PeriodName = DbHelper.SafeString(r, "period_name"),
                    StartDate = DbHelper.SafeDate(r, "start_date"),
                    EndDate = DbHelper.SafeDate(r, "end_date"),
                    Status = DbHelper.SafeString(r, "status")
                });
            }
            return list;
        }

        public static List<string> GetBillingPeriodCodes()
        {
            RequireAuthenticated();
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

        public static int OpenBillingPeriod(string periodCode, string periodName, DateTime? startDate = null, DateTime? endDate = null)
        {
            RequireRole("admin", "accountant", "manager");
            string normPeriod = (periodCode ?? string.Empty).Trim();
            DateTime parsed;
            if (!DateTime.TryParseExact(normPeriod, "MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                throw new ArgumentException("Kỳ ghi chỉ số phải đúng định dạng MM/yyyy (ví dụ: 12/2026).");

            DateTime firstDay = startDate.HasValue ? startDate.Value.Date : new DateTime(parsed.Year, parsed.Month, 1);
            DateTime lastDay = endDate.HasValue ? endDate.Value.Date : new DateTime(parsed.Year, parsed.Month, 1).AddMonths(1).AddDays(-1);
            if (lastDay < firstDay)
                throw new ArgumentException("Ngày kết thúc kỳ phải lớn hơn hoặc bằng ngày bắt đầu.");

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    using (SqlCommand chk = CreateTxCommand("SELECT id, status FROM dbo.billing_periods WITH (UPDLOCK, HOLDLOCK) WHERE period_code = @p", conn, tx))
                    {
                        chk.Parameters.AddWithValue("@p", normPeriod);
                        using (SqlDataReader r = chk.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                string st = r.GetString(1);
                                throw new InvalidOperationException(string.Format("Kỳ {0} đã tồn tại (trạng thái: {1}).", normPeriod, st == "open" ? "Đang mở" : "Đã khóa sổ"));
                            }
                        }
                    }

                    string name = string.IsNullOrWhiteSpace(periodName) ? "Kỳ tháng " + normPeriod : periodName.Trim();
                    int newId;
                    using (SqlCommand ins = CreateTxCommand(@"
                        INSERT INTO dbo.billing_periods (period_code, period_name, start_date, end_date, status)
                        VALUES (@p, @pname, @s, @e, 'open');
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tx))
                    {
                        ins.Parameters.AddWithValue("@p", normPeriod);
                        ins.Parameters.AddWithValue("@pname", name);
                        ins.Parameters.AddWithValue("@s", firstDay);
                        ins.Parameters.AddWithValue("@e", lastDay);
                        newId = Convert.ToInt32(ins.ExecuteScalar());
                    }

                    tx.Commit();
                    LogCurrentActor("Mở kỳ cước mới " + normPeriod, "billing_period", newId);
                    return newId;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static void CloseBillingPeriod(int periodId)
        {
            RequireRole("admin", "accountant", "manager");
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    string periodCode;
                    string status;
                    using (SqlCommand chk = CreateTxCommand("SELECT period_code, status FROM dbo.billing_periods WITH (UPDLOCK, ROWLOCK) WHERE id = @id", conn, tx))
                    {
                        chk.Parameters.AddWithValue("@id", periodId);
                        using (SqlDataReader r = chk.ExecuteReader())
                        {
                            if (!r.Read()) throw new InvalidOperationException("Không tìm thấy kỳ cước.");
                            periodCode = r.GetString(0);
                            status = r.GetString(1);
                        }
                    }

                    if (string.Equals(status, "closed", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Kỳ " + periodCode + " đã được khóa sổ trước đó.");

                    using (SqlCommand draftCmd = CreateTxCommand("SELECT COUNT(1) FROM dbo.invoices WHERE billing_period_id = @pid AND status = 'draft'", conn, tx))
                    {
                        draftCmd.Parameters.AddWithValue("@pid", periodId);
                        if (Convert.ToInt32(draftCmd.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Vẫn còn chứng từ bản nháp trong kỳ " + periodCode + ". Vui lòng phát hành hoặc hủy trước khi khóa sổ.");
                    }

                    using (SqlCommand upd = CreateTxCommand("UPDATE dbo.billing_periods SET status = 'closed' WHERE id = @id", conn, tx))
                    {
                        upd.Parameters.AddWithValue("@id", periodId);
                        upd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    LogCurrentActor("Đóng / Khóa sổ kỳ cước " + periodCode, "billing_period", periodId);
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        // ===================== METER READINGS =====================

        public static List<MeterReading> GetReadings()
        {
            return GetReadings(false);
        }

        public static List<MeterReading> GetReadings(bool includeVoided)
        {
            RequireAuthenticated();
            bool hasVoid = DbSchemaCapabilities.Current().HasReadingVoidColumns;
            string sql = BuildReadingsSelectSql(hasVoid, includeVoided, null, false);
            DataTable dt = DbHelper.QueryTable(sql);
            return MapReadings(dt, hasVoid);
        }

        public static PagedResult<MeterReading> GetReadingsPaged(string keyword, string periodCode, bool includeVoided, int pageIndex, int pageSize)
        {
            RequireAuthenticated();
            if (pageIndex < 1) pageIndex = 1;
            if (pageSize < 1) pageSize = 50;
            bool hasVoid = DbSchemaCapabilities.Current().HasReadingVoidColumns;

            List<string> whereParts = new List<string>();
            List<SqlParameter> pms = new List<SqlParameter>();

            if (hasVoid && !includeVoided)
            {
                whereParts.Add("mr.is_voided = 0");
            }
            if (!string.IsNullOrWhiteSpace(periodCode) && !string.Equals(periodCode, "all", StringComparison.OrdinalIgnoreCase))
            {
                whereParts.Add("bp.period_code = @period");
                pms.Add(new SqlParameter("@period", periodCode.Trim()));
            }
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                whereParts.Add("(wm.meter_code LIKE @kw OR c.full_name LIKE @kw OR c.customer_code LIKE @kw)");
                pms.Add(new SqlParameter("@kw", "%" + keyword.Trim() + "%"));
            }

            string whereSql = whereParts.Count > 0 ? "WHERE " + string.Join(" AND ", whereParts) : "";
            string countSql = @"
                SELECT COUNT(1)
                FROM dbo.meter_readings mr
                INNER JOIN dbo.water_meters wm ON wm.id = mr.water_meter_id
                INNER JOIN dbo.customers c ON c.id = wm.customer_id
                INNER JOIN dbo.billing_periods bp ON bp.id = mr.billing_period_id
                " + whereSql;
            int total = Convert.ToInt32(DbHelper.ExecuteScalar(countSql, pms.Select(CloneParam).ToArray()));

            pms.Add(new SqlParameter("@offset", (pageIndex - 1) * pageSize));
            pms.Add(new SqlParameter("@limit", pageSize));
            string dataSql = BuildReadingsSelectSql(hasVoid, includeVoided, whereSql, true);
            DataTable dt = DbHelper.QueryTable(dataSql, pms.ToArray());

            return new PagedResult<MeterReading>
            {
                Items = MapReadings(dt, hasVoid),
                TotalCount = total,
                PageIndex = pageIndex,
                PageSize = pageSize
            };
        }

        private static string BuildReadingsSelectSql(bool hasVoid, bool includeVoided, string customWhere, bool paged)
        {
            string extraCols = hasVoid
                ? ", mr.replacement_old_consumption, mr.is_voided, mr.void_reason, mr.voided_at"
                : ", CAST(0 AS DECIMAL(12,2)) AS replacement_old_consumption, CAST(0 AS BIT) AS is_voided, CAST(NULL AS NVARCHAR(255)) AS void_reason, CAST(NULL AS DATETIME2) AS voided_at";

            string whereClause = customWhere;
            if (string.IsNullOrEmpty(whereClause) && hasVoid && !includeVoided)
            {
                whereClause = "WHERE mr.is_voided = 0";
            }

            string tail = paged ? "OFFSET @offset ROWS FETCH NEXT @limit ROWS ONLY;" : ";";
            return string.Format(@"
                SELECT mr.id, mr.water_meter_id, wm.meter_code, wm.customer_id, c.full_name AS customer_name,
                       c.customer_type_id, mr.billing_period_id, bp.period_code AS period,
                       mr.previous_reading, mr.current_reading, mr.consumption, mr.reading_type,
                       mr.meter_max_scale, mr.reading_date, ISNULL(u.full_name, N'Hệ thống') AS staff_name,
                       CASE WHEN i.id IS NOT NULL THEN 1 ELSE 0 END AS invoiced, mr.note{0}
                FROM dbo.meter_readings mr
                INNER JOIN dbo.water_meters wm ON wm.id = mr.water_meter_id
                INNER JOIN dbo.customers c ON c.id = wm.customer_id
                INNER JOIN dbo.billing_periods bp ON bp.id = mr.billing_period_id
                LEFT JOIN dbo.users u ON u.id = mr.recorded_by
                LEFT JOIN dbo.invoices i ON i.meter_reading_id = mr.id AND i.status <> 'cancelled'
                {1}
                ORDER BY mr.id DESC
                {2}", extraCols, whereClause ?? string.Empty, tail);
        }

        private static List<MeterReading> MapReadings(DataTable dt, bool hasVoid)
        {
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
                    ReplacementOldConsumption = hasVoid ? DbHelper.SafeDecimal(r, "replacement_old_consumption") : 0m,
                    Consumption = DbHelper.SafeDecimal(r, "consumption"),
                    ReadingType = DbHelper.SafeString(r, "reading_type"),
                    MeterMaxScale = DbHelper.SafeNullableDecimal(r, "meter_max_scale"),
                    ReadingDate = DbHelper.SafeDate(r, "reading_date"),
                    StaffName = DbHelper.SafeString(r, "staff_name"),
                    Invoiced = DbHelper.SafeInt(r, "invoiced") == 1,
                    IsVoided = hasVoid && DbHelper.SafeBool(r, "is_voided"),
                    VoidReason = hasVoid ? DbHelper.SafeString(r, "void_reason") : string.Empty,
                    VoidedAt = hasVoid ? DbHelper.SafeNullableDate(r, "voided_at") : null,
                    Note = DbHelper.SafeString(r, "note")
                });
            }
            return list;
        }

        public static ConsumptionAnomalyCheckResult CheckConsumptionAnomaly(int meterId, decimal candidateConsumption)
        {
            RequireAuthenticated();
            SystemSettingsModel settings = GetSettings();
            decimal multiplier = settings.AnomalyThresholdMultiplier >= 1m ? settings.AnomalyThresholdMultiplier : 2.5m;

            ConsumptionAnomalyCheckResult res = new ConsumptionAnomalyCheckResult
            {
                CurrentConsumption = candidateConsumption,
                ThresholdMultiplier = multiplier,
                IsAnomaly = false
            };

            if (!settings.EnableAnomalyWarning || candidateConsumption <= 0m)
            {
                return res;
            }

            bool hasVoid = DbSchemaCapabilities.Current().HasReadingVoidColumns;
            string sql = hasVoid
                ? "SELECT TOP 6 consumption FROM dbo.meter_readings WHERE water_meter_id = @mid AND is_voided = 0 AND consumption > 0 ORDER BY reading_date DESC, id DESC;"
                : "SELECT TOP 6 consumption FROM dbo.meter_readings WHERE water_meter_id = @mid AND consumption > 0 ORDER BY reading_date DESC, id DESC;";

            DataTable dt = DbHelper.QueryTable(sql, new SqlParameter("@mid", meterId));
            if (dt.Rows.Count == 0) return res;

            decimal sum = 0m;
            foreach (DataRow row in dt.Rows)
            {
                sum += DbHelper.SafeDecimal(row, "consumption");
            }
            decimal avg = Math.Round(sum / dt.Rows.Count, 2, MidpointRounding.AwayFromZero);
            res.ValidHistoryCount = dt.Rows.Count;
            res.AveragePrevious = avg;

            if (avg > 0m && candidateConsumption > avg * multiplier)
            {
                res.IsAnomaly = true;
                res.WarningMessage = string.Format(
                    "Cảnh báo tiêu thụ bất thường: Sản lượng mới ({0:#,##0.##} m³) vượt ngưỡng {1:0.##} lần so với trung bình {2} kỳ trước ({3:#,##0.##} m³). Bạn vẫn muốn lưu chỉ số này?",
                    candidateConsumption, multiplier, dt.Rows.Count, avg);
            }

            return res;
        }

        public static int RecordReading(string periodCode, int meterId, decimal prev, decimal curr, string readingType, decimal? maxScale, DateTime readingDate, int? recordedBy, string note)
        {
            RequireRole("admin", "reader");
            string normPeriod = (periodCode ?? string.Empty).Trim();
            DateTime parsedPeriod;
            if (!DateTime.TryParseExact(normPeriod, "MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedPeriod))
                throw new ArgumentException("Kỳ ghi chỉ số phải đúng định dạng MM/yyyy (ví dụ: 12/2026).");

            string effectiveType = string.IsNullOrWhiteSpace(readingType) ? "normal" : readingType.Trim().ToLowerInvariant();
            DbSchemaCapabilities cap = DbSchemaCapabilities.Current();

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    string mStatus;
                    string custStatus;
                    string meterCode;
                    using (SqlCommand mCmd = CreateTxCommand(@"
                        SELECT wm.status, c.status, wm.meter_code
                        FROM dbo.water_meters wm WITH (UPDLOCK, ROWLOCK)
                        INNER JOIN dbo.customers c ON c.id = wm.customer_id
                        WHERE wm.id = @mid", conn, tx))
                    {
                        mCmd.Parameters.AddWithValue("@mid", meterId);
                        using (SqlDataReader rdr = mCmd.ExecuteReader())
                        {
                            if (!rdr.Read())
                                throw new InvalidOperationException("Không tìm thấy đồng hồ nước.");
                            mStatus = rdr.GetString(0);
                            custStatus = rdr.GetString(1);
                            meterCode = rdr.GetString(2);
                        }
                    }

                    if (!string.Equals(custStatus, "active", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Khách hàng đã ngừng hoạt động, không thể ghi chỉ số mới.");
                    if (string.Equals(mStatus, "replaced", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Đồng hồ đã được thay thế, không thể ghi thêm chỉ số.");
                    if (string.Equals(mStatus, "broken", StringComparison.OrdinalIgnoreCase) && effectiveType != "broken_estimate")
                        throw new InvalidOperationException("Đồng hồ đang báo hỏng. Chỉ cho phép ghi loại 'Ước tính khi hỏng' hoặc thay đồng hồ mới trước.");

                    decimal pendingOldCons = 0m;
                    if (cap.HasMeterReplacementsTable)
                    {
                        using (SqlCommand rCmd = CreateTxCommand(
                            "SELECT ISNULL(SUM(old_unbilled_consumption), 0) FROM dbo.meter_replacements WITH (UPDLOCK, ROWLOCK) WHERE new_meter_id = @mid AND consumed_in_reading_id IS NULL;", conn, tx))
                        {
                            rCmd.Parameters.AddWithValue("@mid", meterId);
                            object o = rCmd.ExecuteScalar();
                            if (o != null && o != DBNull.Value) pendingOldCons = Convert.ToDecimal(o);
                        }
                        if (pendingOldCons > 0m)
                        {
                            effectiveType = "replacement";
                        }
                    }

                    decimal consumption = BillingCalculator.ComputeConsumption(prev, curr, effectiveType, maxScale, pendingOldCons);

                    int periodId = 0;
                    string periodStatus = "open";
                    using (SqlCommand cmd = CreateTxCommand("SELECT id, status FROM dbo.billing_periods WITH (UPDLOCK, HOLDLOCK) WHERE period_code = @p", conn, tx))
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
                        using (SqlCommand cmd = CreateTxCommand(@"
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

                    string dupSql = cap.HasReadingVoidColumns
                        ? "SELECT COUNT(1) FROM dbo.meter_readings WHERE water_meter_id = @mid AND billing_period_id = @pid AND is_voided = 0"
                        : "SELECT COUNT(1) FROM dbo.meter_readings WHERE water_meter_id = @mid AND billing_period_id = @pid";

                    using (SqlCommand cmd = CreateTxCommand(dupSql, conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@mid", meterId);
                        cmd.Parameters.AddWithValue("@pid", periodId);
                        if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                            throw new InvalidOperationException(string.Format("Đồng hồ {0} đã có chỉ số hiệu lực trong kỳ {1}.", meterCode, normPeriod));
                    }

                    int readingId;
                    string insertSql = cap.HasReadingVoidColumns
                        ? @"
                            INSERT INTO dbo.meter_readings (water_meter_id, billing_period_id, previous_reading, current_reading, replacement_old_consumption, consumption, reading_type, meter_max_scale, reading_date, recorded_by, note, is_voided)
                            VALUES (@mid, @pid, @prev, @curr, @replOld, @cons, @rtype, @maxS, @rdate, @uid, @note, 0);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);"
                        : @"
                            INSERT INTO dbo.meter_readings (water_meter_id, billing_period_id, previous_reading, current_reading, consumption, reading_type, meter_max_scale, reading_date, recorded_by, note)
                            VALUES (@mid, @pid, @prev, @curr, @cons, @rtype, @maxS, @rdate, @uid, @note);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);";

                    using (SqlCommand cmd = CreateTxCommand(insertSql, conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@mid", meterId);
                        cmd.Parameters.AddWithValue("@pid", periodId);
                        cmd.Parameters.AddWithValue("@prev", prev);
                        cmd.Parameters.AddWithValue("@curr", curr);
                        if (cap.HasReadingVoidColumns) cmd.Parameters.AddWithValue("@replOld", pendingOldCons);
                        cmd.Parameters.AddWithValue("@cons", consumption);
                        cmd.Parameters.AddWithValue("@rtype", effectiveType);
                        cmd.Parameters.AddWithValue("@maxS", maxScale.HasValue ? (object)maxScale.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@rdate", readingDate.Date);
                        cmd.Parameters.AddWithValue("@uid", recordedBy.HasValue ? (object)recordedBy.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@note", string.IsNullOrWhiteSpace(note) ? (object)DBNull.Value : note.Trim());
                        readingId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    if (cap.HasMeterReplacementsTable && pendingOldCons > 0m)
                    {
                        using (SqlCommand linkRepl = CreateTxCommand(
                            "UPDATE dbo.meter_replacements SET consumed_in_reading_id = @rid WHERE new_meter_id = @mid AND consumed_in_reading_id IS NULL;", conn, tx))
                        {
                            linkRepl.Parameters.AddWithValue("@rid", readingId);
                            linkRepl.Parameters.AddWithValue("@mid", meterId);
                            linkRepl.ExecuteNonQuery();
                        }
                    }

                    using (SqlCommand cmd = CreateTxCommand("UPDATE dbo.water_meters SET last_reading = @curr WHERE id = @mid", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@curr", curr);
                        cmd.Parameters.AddWithValue("@mid", meterId);
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    LogCurrentActor(
                        string.Format("Ghi chỉ số {0} kỳ {1}: {2:0.##} -> {3:0.##} (tiêu thụ {4:0.##} m³)", meterCode, normPeriod, prev, curr, consumption),
                        "reading",
                        readingId);
                    return readingId;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static void VoidReading(int readingId, string reason)
        {
            RequireRole("admin", "reader", "manager");
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Vui lòng nhập lý do hủy hiệu lực chỉ số.");

            DbSchemaCapabilities cap = DbSchemaCapabilities.Current();
            if (!cap.HasReadingVoidColumns)
            {
                DeleteReading(readingId);
                return;
            }

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    int meterId;
                    bool alreadyVoided;
                    using (SqlCommand fCmd = CreateTxCommand("SELECT water_meter_id, is_voided FROM dbo.meter_readings WITH (UPDLOCK, ROWLOCK) WHERE id = @id", conn, tx))
                    {
                        fCmd.Parameters.AddWithValue("@id", readingId);
                        using (SqlDataReader rdr = fCmd.ExecuteReader())
                        {
                            if (!rdr.Read()) throw new InvalidOperationException("Không tìm thấy bản ghi chỉ số.");
                            meterId = rdr.GetInt32(0);
                            alreadyVoided = rdr.GetBoolean(1);
                        }
                    }

                    if (alreadyVoided)
                        throw new InvalidOperationException("Bản ghi chỉ số này đã bị hủy hiệu lực trước đó.");

                    using (SqlCommand invCmd = CreateTxCommand(
                        "SELECT COUNT(1) FROM dbo.invoices WHERE meter_reading_id = @id AND status <> 'cancelled'", conn, tx))
                    {
                        invCmd.Parameters.AddWithValue("@id", readingId);
                        if (Convert.ToInt32(invCmd.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Chỉ số đang gắn với chứng từ còn hiệu lực. Vui lòng hủy chứng từ trước khi hủy chỉ số.");
                    }

                    int? uid = AuthService.CurrentUser != null ? (int?)AuthService.CurrentUser.Id : null;
                    using (SqlCommand vCmd = CreateTxCommand(@"
                        UPDATE dbo.meter_readings
                        SET is_voided = 1, void_reason = @reason, voided_at = SYSDATETIME(), voided_by = @uid
                        WHERE id = @id;", conn, tx))
                    {
                        vCmd.Parameters.AddWithValue("@id", readingId);
                        vCmd.Parameters.AddWithValue("@reason", reason.Trim());
                        vCmd.Parameters.AddWithValue("@uid", uid.HasValue ? (object)uid.Value : DBNull.Value);
                        vCmd.ExecuteNonQuery();
                    }

                    if (cap.HasMeterReplacementsTable)
                    {
                        using (SqlCommand relRepl = CreateTxCommand(
                            "UPDATE dbo.meter_replacements SET consumed_in_reading_id = NULL WHERE consumed_in_reading_id = @rid;", conn, tx))
                        {
                            relRepl.Parameters.AddWithValue("@rid", readingId);
                            relRepl.ExecuteNonQuery();
                        }
                    }

                    using (SqlCommand syncCmd = CreateTxCommand(@"
                        UPDATE dbo.water_meters
                        SET last_reading = ISNULL(
                            (SELECT TOP 1 current_reading FROM dbo.meter_readings WHERE water_meter_id = @mid AND is_voided = 0 ORDER BY reading_date DESC, id DESC),
                            initial_reading)
                        WHERE id = @mid;", conn, tx))
                    {
                        syncCmd.Parameters.AddWithValue("@mid", meterId);
                        syncCmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    LogCurrentActor("Hủy hiệu lực chỉ số #" + readingId + " (" + reason.Trim() + ")", "reading", readingId);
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
            DbSchemaCapabilities cap = DbSchemaCapabilities.Current();

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    int meterId = 0;
                    using (SqlCommand fCmd = CreateTxCommand("SELECT water_meter_id FROM dbo.meter_readings WHERE id = @id", conn, tx))
                    {
                        fCmd.Parameters.AddWithValue("@id", readingId);
                        object mObj = fCmd.ExecuteScalar();
                        if (mObj == null || mObj == DBNull.Value)
                            throw new InvalidOperationException("Không tìm thấy bản ghi chỉ số cần xóa.");
                        meterId = Convert.ToInt32(mObj);
                    }

                    using (SqlCommand invCmd = CreateTxCommand(
                        "SELECT COUNT(1) FROM dbo.invoices WHERE meter_reading_id = @id AND status <> 'cancelled'", conn, tx))
                    {
                        invCmd.Parameters.AddWithValue("@id", readingId);
                        if (Convert.ToInt32(invCmd.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Không thể xóa bản ghi chỉ số đã lập hóa đơn.");
                    }

                    using (SqlCommand anyInvCmd = CreateTxCommand(
                        "SELECT COUNT(1) FROM dbo.invoices WHERE meter_reading_id = @id", conn, tx))
                    {
                        anyInvCmd.Parameters.AddWithValue("@id", readingId);
                        if (Convert.ToInt32(anyInvCmd.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Bản ghi chỉ số đã gắn với lịch sử chứng từ (kể cả đã hủy). Hãy dùng chức năng 'Hủy hiệu lực chỉ số' để bảo toàn lịch sử.");
                    }

                    if (cap.HasMeterReplacementsTable)
                    {
                        using (SqlCommand relRepl = CreateTxCommand(
                            "UPDATE dbo.meter_replacements SET consumed_in_reading_id = NULL WHERE consumed_in_reading_id = @rid;", conn, tx))
                        {
                            relRepl.Parameters.AddWithValue("@rid", readingId);
                            relRepl.ExecuteNonQuery();
                        }
                    }

                    using (SqlCommand delCmd = CreateTxCommand("DELETE FROM dbo.meter_readings WHERE id = @id", conn, tx))
                    {
                        delCmd.Parameters.AddWithValue("@id", readingId);
                        delCmd.ExecuteNonQuery();
                    }

                    string activeCond = cap.HasReadingVoidColumns ? "AND is_voided = 0" : "";
                    using (SqlCommand syncCmd = CreateTxCommand(string.Format(@"
                        UPDATE dbo.water_meters
                        SET last_reading = ISNULL(
                            (SELECT TOP 1 current_reading FROM dbo.meter_readings WHERE water_meter_id = @mid {0} ORDER BY reading_date DESC, id DESC),
                            initial_reading)
                        WHERE id = @mid;", activeCond), conn, tx))
                    {
                        syncCmd.Parameters.AddWithValue("@mid", meterId);
                        syncCmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    LogCurrentActor("Xóa bản ghi chỉ số #" + readingId, "reading", readingId);
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        // ===================== TARIFFS & MAKER-CHECKER =====================

        public static List<WaterTariff> GetTariffs()
        {
            RequireAuthenticated();
            bool hasApp = DbSchemaCapabilities.Current().HasTariffApprovalColumns;
            string sql = hasApp
                ? @"
                    SELECT t.id, t.tariff_code, t.tariff_name, t.customer_type_id,
                           ct.type_name AS customer_type_name, t.tax_rate, t.env_fee_rate,
                           t.effective_from, t.effective_to, t.status,
                           t.approval_status, t.created_by, uc.full_name AS created_by_name,
                           t.approved_by, ua.full_name AS approved_by_name, t.approved_at, t.approval_note
                    FROM dbo.water_tariffs t
                    INNER JOIN dbo.customer_types ct ON ct.id = t.customer_type_id
                    LEFT JOIN dbo.users uc ON uc.id = t.created_by
                    LEFT JOIN dbo.users ua ON ua.id = t.approved_by
                    ORDER BY t.id DESC;"
                : @"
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
                    ApprovalStatus = hasApp ? DbHelper.SafeString(r, "approval_status") : "approved",
                    CreatedBy = hasApp && r["created_by"] != DBNull.Value ? (int?)DbHelper.SafeInt(r, "created_by") : null,
                    CreatedByName = hasApp ? DbHelper.SafeString(r, "created_by_name") : string.Empty,
                    ApprovedBy = hasApp && r["approved_by"] != DBNull.Value ? (int?)DbHelper.SafeInt(r, "approved_by") : null,
                    ApprovedByName = hasApp ? DbHelper.SafeString(r, "approved_by_name") : string.Empty,
                    ApprovedAt = hasApp ? DbHelper.SafeNullableDate(r, "approved_at") : null,
                    ApprovalNote = hasApp ? DbHelper.SafeString(r, "approval_note") : string.Empty,
                    Tiers = tierMap.ContainsKey(id) ? tierMap[id] : new List<TariffTier>()
                });
            }
            return list;
        }

        public static WaterTariff GetActiveTariffForCustomerType(int customerTypeId, DateTime? targetDate)
        {
            RequireAuthenticated();
            DateTime checkDate = targetDate.HasValue ? targetDate.Value.Date : DateTime.Today;
            bool hasApp = DbSchemaCapabilities.Current().HasTariffApprovalColumns;
            bool makerChecker = GetSettings().EnableMakerChecker && hasApp;

            List<WaterTariff> all = GetTariffs();
            List<WaterTariff> matching = all
                .Where(t =>
                    t.CustomerTypeId == customerTypeId &&
                    string.Equals(t.Status, "active", StringComparison.OrdinalIgnoreCase) &&
                    (!makerChecker || string.Equals(t.ApprovalStatus, "approved", StringComparison.OrdinalIgnoreCase)) &&
                    t.EffectiveFrom.Date <= checkDate &&
                    (!t.EffectiveTo.HasValue || t.EffectiveTo.Value.Date >= checkDate))
                .OrderByDescending(t => t.EffectiveFrom.Date)
                .ThenByDescending(t => t.Id)
                .ToList();

            return matching.FirstOrDefault();
        }

        public static int CreateTariff(WaterTariff model)
        {
            RequireRole("admin", "accountant");
            if (model == null || string.IsNullOrWhiteSpace(model.TariffCode) || string.IsNullOrWhiteSpace(model.TariffName))
                throw new ArgumentException("Mã biểu giá và tên biểu giá không được để trống.");
            if (model.TaxRate < 0 || model.TaxRate > 1m || model.EnvFeeRate < 0 || model.EnvFeeRate > 1m)
                throw new ArgumentException("Thuế VAT và phí BVMT không hợp lệ (tỷ lệ phải trong [0..1]).");
            if (model.EffectiveTo.HasValue && model.EffectiveTo.Value.Date < model.EffectiveFrom.Date)
                throw new ArgumentException("Ngày kết thúc hiệu lực phải lớn hơn hoặc bằng ngày bắt đầu.");

            string err = BillingCalculator.ValidateContiguousTiers(model.Tiers);
            if (!string.IsNullOrEmpty(err)) throw new ArgumentException(err);

            DbSchemaCapabilities cap = DbSchemaCapabilities.Current();
            bool requireApproval = cap.HasTariffApprovalColumns && GetSettings().EnableMakerChecker;
            string initialApproval = requireApproval ? "pending" : "approved";
            int? uid = AuthService.CurrentUser != null ? (int?)AuthService.CurrentUser.Id : null;

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    using (SqlCommand dup = CreateTxCommand("SELECT COUNT(1) FROM dbo.water_tariffs WHERE tariff_code = @c", conn, tx))
                    {
                        dup.Parameters.AddWithValue("@c", model.TariffCode.Trim());
                        if (Convert.ToInt32(dup.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Mã biểu giá đã tồn tại.");
                    }

                    // Kiểm tra chồng lấn thời gian hiệu lực với các biểu giá đang active (không phải rejected)
                    string overlapSql = cap.HasTariffApprovalColumns
                        ? @"SELECT TOP 1 tariff_code FROM dbo.water_tariffs WITH (UPDLOCK, HOLDLOCK)
                            WHERE customer_type_id = @tid
                              AND status = 'active'
                              AND approval_status <> 'rejected'
                              AND effective_from <= @newTo
                              AND ISNULL(effective_to, '9999-12-31') >= @newFrom;"
                        : @"SELECT TOP 1 tariff_code FROM dbo.water_tariffs WITH (UPDLOCK, HOLDLOCK)
                            WHERE customer_type_id = @tid
                              AND status = 'active'
                              AND effective_from <= @newTo
                              AND ISNULL(effective_to, '9999-12-31') >= @newFrom;";

                    using (SqlCommand ovCmd = CreateTxCommand(overlapSql, conn, tx))
                    {
                        ovCmd.Parameters.AddWithValue("@tid", model.CustomerTypeId);
                        ovCmd.Parameters.AddWithValue("@newFrom", model.EffectiveFrom.Date);
                        ovCmd.Parameters.AddWithValue("@newTo", model.EffectiveTo.HasValue ? model.EffectiveTo.Value.Date : new DateTime(9999, 12, 31));
                        object conflict = ovCmd.ExecuteScalar();
                        if (conflict != null && conflict != DBNull.Value)
                        {
                            throw new InvalidOperationException(string.Format(
                                "Khoảng thời gian hiệu lực bị chồng lấn với biểu giá đang hoạt động ({0}). Hãy đặt ngày kết thúc cho biểu giá cũ hoặc ngừng kích hoạt trước.",
                                Convert.ToString(conflict)));
                        }
                    }

                    int newId;
                    string insSql = cap.HasTariffApprovalColumns
                        ? @"INSERT INTO dbo.water_tariffs (tariff_code, tariff_name, customer_type_id, tax_rate, env_fee_rate, effective_from, effective_to, status, approval_status, created_by)
                            VALUES (@code, @name, @typeId, @tax, @env, @from, @to, 'active', @appStatus, @uid);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);"
                        : @"INSERT INTO dbo.water_tariffs (tariff_code, tariff_name, customer_type_id, tax_rate, env_fee_rate, effective_from, effective_to, status)
                            VALUES (@code, @name, @typeId, @tax, @env, @from, @to, 'active');
                            SELECT CAST(SCOPE_IDENTITY() AS INT);";

                    using (SqlCommand cmd = CreateTxCommand(insSql, conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@code", model.TariffCode.Trim());
                        cmd.Parameters.AddWithValue("@name", model.TariffName.Trim());
                        cmd.Parameters.AddWithValue("@typeId", model.CustomerTypeId);
                        cmd.Parameters.AddWithValue("@tax", model.TaxRate);
                        cmd.Parameters.AddWithValue("@env", model.EnvFeeRate);
                        cmd.Parameters.AddWithValue("@from", model.EffectiveFrom.Date);
                        cmd.Parameters.AddWithValue("@to", model.EffectiveTo.HasValue ? (object)model.EffectiveTo.Value.Date : DBNull.Value);
                        if (cap.HasTariffApprovalColumns)
                        {
                            cmd.Parameters.AddWithValue("@appStatus", initialApproval);
                            cmd.Parameters.AddWithValue("@uid", uid.HasValue ? (object)uid.Value : DBNull.Value);
                        }
                        newId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    foreach (TariffTier tier in model.Tiers)
                    {
                        using (SqlCommand cmd = CreateTxCommand(@"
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
                    LogCurrentActor(
                        string.Format("Tạo biểu giá {0} ({1})", model.TariffCode.Trim(), requireApproval ? "chờ phê duyệt Maker-Checker" : "hiệu lực ngay"),
                        "tariff",
                        newId);
                    return newId;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static void ApproveTariff(int tariffId, string note)
        {
            RequireRole("admin", "manager");
            if (!DbSchemaCapabilities.Current().HasTariffApprovalColumns)
                throw new InvalidOperationException("Cơ sở dữ liệu chưa chạy migration 002 để hỗ trợ phê duyệt Maker-Checker.");

            UserInfo cur = AuthService.CurrentUser;
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    string approvalStatus;
                    int? createdBy = null;
                    string code;
                    using (SqlCommand chk = CreateTxCommand(
                        "SELECT approval_status, created_by, tariff_code FROM dbo.water_tariffs WITH (UPDLOCK, ROWLOCK) WHERE id = @id", conn, tx))
                    {
                        chk.Parameters.AddWithValue("@id", tariffId);
                        using (SqlDataReader r = chk.ExecuteReader())
                        {
                            if (!r.Read()) throw new InvalidOperationException("Không tìm thấy biểu giá.");
                            approvalStatus = r.GetString(0);
                            createdBy = r.IsDBNull(1) ? (int?)null : r.GetInt32(1);
                            code = r.GetString(2);
                        }
                    }

                    if (!string.Equals(approvalStatus, "pending", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Chỉ phê duyệt được biểu giá đang ở trạng thái Chờ duyệt.");

                    if (createdBy.HasValue && createdBy.Value == cur.Id)
                        throw new InvalidOperationException("Nguyên tắc Maker-Checker: Người lập biểu giá không được tự phê duyệt biểu giá của chính mình.");

                    using (SqlCommand upd = CreateTxCommand(@"
                        UPDATE dbo.water_tariffs
                        SET approval_status = 'approved', approved_by = @uid, approved_at = SYSDATETIME(), approval_note = @note
                        WHERE id = @id AND approval_status = 'pending';", conn, tx))
                    {
                        upd.Parameters.AddWithValue("@id", tariffId);
                        upd.Parameters.AddWithValue("@uid", cur.Id);
                        upd.Parameters.AddWithValue("@note", string.IsNullOrWhiteSpace(note) ? (object)DBNull.Value : note.Trim());
                        if (upd.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("Biểu giá đã thay đổi trạng thái ở phiên khác.");
                    }

                    tx.Commit();
                    LogCurrentActor("Phê duyệt biểu giá " + code, "tariff", tariffId, note);
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static void RejectTariff(int tariffId, string reason)
        {
            RequireRole("admin", "manager");
            if (!DbSchemaCapabilities.Current().HasTariffApprovalColumns)
                throw new InvalidOperationException("Cơ sở dữ liệu chưa chạy migration 002 để hỗ trợ từ chối Maker-Checker.");
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Vui lòng nhập lý do từ chối biểu giá.");

            UserInfo cur = AuthService.CurrentUser;
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    string approvalStatus;
                    int? createdBy = null;
                    string code;
                    using (SqlCommand chk = CreateTxCommand(
                        "SELECT approval_status, created_by, tariff_code FROM dbo.water_tariffs WITH (UPDLOCK, ROWLOCK) WHERE id = @id", conn, tx))
                    {
                        chk.Parameters.AddWithValue("@id", tariffId);
                        using (SqlDataReader r = chk.ExecuteReader())
                        {
                            if (!r.Read()) throw new InvalidOperationException("Không tìm thấy biểu giá.");
                            approvalStatus = r.GetString(0);
                            createdBy = r.IsDBNull(1) ? (int?)null : r.GetInt32(1);
                            code = r.GetString(2);
                        }
                    }

                    if (!string.Equals(approvalStatus, "pending", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Chỉ từ chối được biểu giá đang ở trạng thái Chờ duyệt.");

                    if (createdBy.HasValue && createdBy.Value == cur.Id)
                        throw new InvalidOperationException("Nguyên tắc Maker-Checker: Người lập biểu giá không tự từ chối phê duyệt; hãy ngừng kích hoạt nếu muốn hủy.");

                    using (SqlCommand upd = CreateTxCommand(@"
                        UPDATE dbo.water_tariffs
                        SET approval_status = 'rejected', status = 'inactive', approved_by = @uid, approved_at = SYSDATETIME(), approval_note = @note
                        WHERE id = @id AND approval_status = 'pending';", conn, tx))
                    {
                        upd.Parameters.AddWithValue("@id", tariffId);
                        upd.Parameters.AddWithValue("@uid", cur.Id);
                        upd.Parameters.AddWithValue("@note", reason.Trim());
                        upd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    LogCurrentActor("Từ chối biểu giá " + code + " (" + reason.Trim() + ")", "tariff", tariffId);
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

            if (nextStatus == "active" && DbSchemaCapabilities.Current().HasTariffApprovalColumns && GetSettings().EnableMakerChecker)
            {
                object appObj = DbHelper.ExecuteScalar("SELECT approval_status FROM dbo.water_tariffs WHERE id = @id", new SqlParameter("@id", id));
                string app = Convert.ToString(appObj);
                if (!string.Equals(app, "approved", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Không thể kích hoạt biểu giá chưa được phê duyệt (Maker-Checker).");
            }

            DbHelper.ExecuteNonQuery("UPDATE dbo.water_tariffs SET status = @status WHERE id = @id",
                new SqlParameter("@id", id),
                new SqlParameter("@status", nextStatus));
            LogCurrentActor((nextStatus == "active" ? "Kích hoạt biểu giá #" : "Ngừng áp dụng biểu giá #") + id, "tariff", id);
        }

        // ===================== INVOICES & MAKER-CHECKER CANCELLATION =====================

        public static List<Invoice> GetInvoices()
        {
            RequireAuthenticated();
            DataTable dt = DbHelper.QueryTable("SELECT * FROM dbo.vw_InvoiceSummary ORDER BY id DESC");
            List<Invoice> list = new List<Invoice>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(MapInvoiceRow(r));
            }
            return list;
        }

        public static PagedResult<Invoice> GetInvoicesPaged(string keyword, string periodCode, string status, int pageIndex, int pageSize)
        {
            RequireAuthenticated();
            if (pageIndex < 1) pageIndex = 1;
            if (pageSize < 1) pageSize = 50;

            List<string> whereParts = new List<string>();
            List<SqlParameter> pms = new List<SqlParameter>();

            if (!string.IsNullOrWhiteSpace(periodCode) && !string.Equals(periodCode, "all", StringComparison.OrdinalIgnoreCase))
            {
                whereParts.Add("period = @period");
                pms.Add(new SqlParameter("@period", periodCode.Trim()));
            }
            if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "all", StringComparison.OrdinalIgnoreCase))
            {
                whereParts.Add("status = @st");
                pms.Add(new SqlParameter("@st", status.Trim()));
            }
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                whereParts.Add("(invoice_code LIKE @kw OR customer_code LIKE @kw OR customer_name LIKE @kw OR customer_phone LIKE @kw)");
                pms.Add(new SqlParameter("@kw", "%" + keyword.Trim() + "%"));
            }

            string whereSql = whereParts.Count > 0 ? "WHERE " + string.Join(" AND ", whereParts) : "";
            int total = Convert.ToInt32(DbHelper.ExecuteScalar("SELECT COUNT(1) FROM dbo.vw_InvoiceSummary " + whereSql, pms.Select(CloneParam).ToArray()));

            pms.Add(new SqlParameter("@offset", (pageIndex - 1) * pageSize));
            pms.Add(new SqlParameter("@limit", pageSize));
            DataTable dt = DbHelper.QueryTable(string.Format(
                "SELECT * FROM dbo.vw_InvoiceSummary {0} ORDER BY id DESC OFFSET @offset ROWS FETCH NEXT @limit ROWS ONLY;",
                whereSql), pms.ToArray());

            List<Invoice> list = new List<Invoice>();
            foreach (DataRow r in dt.Rows) list.Add(MapInvoiceRow(r));
            return new PagedResult<Invoice>
            {
                Items = list,
                TotalCount = total,
                PageIndex = pageIndex,
                PageSize = pageSize
            };
        }

        public static Invoice GetInvoiceById(int invoiceId)
        {
            RequireAuthenticated();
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

            if (DbSchemaCapabilities.Current().HasInvoiceApprovalColumns)
            {
                DataTable appDt = DbHelper.QueryTable(@"
                    SELECT i.created_by, i.cancel_requested_by, ur.full_name AS req_name, i.cancel_requested_at, i.cancel_reason,
                           i.cancel_approved_by, ua.full_name AS app_name, i.cancel_approved_at, i.e_invoice_provider
                    FROM dbo.invoices i
                    LEFT JOIN dbo.users ur ON ur.id = i.cancel_requested_by
                    LEFT JOIN dbo.users ua ON ua.id = i.cancel_approved_by
                    WHERE i.id = @id;", new SqlParameter("@id", invoiceId));
                if (appDt.Rows.Count > 0)
                {
                    DataRow ar = appDt.Rows[0];
                    inv.CreatedBy = ar["created_by"] != DBNull.Value ? (int?)DbHelper.SafeInt(ar, "created_by") : null;
                    inv.CancelRequestedBy = ar["cancel_requested_by"] != DBNull.Value ? (int?)DbHelper.SafeInt(ar, "cancel_requested_by") : null;
                    inv.CancelRequestedByName = DbHelper.SafeString(ar, "req_name");
                    inv.CancelRequestedAt = DbHelper.SafeNullableDate(ar, "cancel_requested_at");
                    inv.CancelReason = DbHelper.SafeString(ar, "cancel_reason");
                    inv.CancelApprovedBy = ar["cancel_approved_by"] != DBNull.Value ? (int?)DbHelper.SafeInt(ar, "cancel_approved_by") : null;
                    inv.CancelApprovedByName = DbHelper.SafeString(ar, "app_name");
                    inv.CancelApprovedAt = DbHelper.SafeNullableDate(ar, "cancel_approved_at");
                    inv.EInvoiceProvider = DbHelper.SafeString(ar, "e_invoice_provider");
                }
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
                CustomerTaxCode = DbHelper.SafeString(r, "customer_tax_code"),
                CustomerCitizenId = DbHelper.SafeString(r, "customer_citizen_id"),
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
                ApprovalStatus = r.Table.Columns.Contains("approval_status") ? DbHelper.SafeString(r, "approval_status") : "approved",
                EInvoiceStatus = r.Table.Columns.Contains("e_invoice_status") ? DbHelper.SafeString(r, "e_invoice_status") : "not_issued",
                EInvoiceLookupCode = r.Table.Columns.Contains("e_invoice_lookup_code") ? DbHelper.SafeString(r, "e_invoice_lookup_code") : string.Empty,
                Note = DbHelper.SafeString(r, "note")
            };
        }

        public static BillingPreviewResult PreviewInvoiceForReading(int readingId)
        {
            RequireAuthenticated();
            bool hasVoid = DbSchemaCapabilities.Current().HasReadingVoidColumns;
            string sql = hasVoid
                ? @"
                    SELECT mr.consumption, mr.reading_date, c.customer_type_id, mr.is_voided
                    FROM dbo.meter_readings mr
                    INNER JOIN dbo.water_meters wm ON wm.id = mr.water_meter_id
                    INNER JOIN dbo.customers c ON c.id = wm.customer_id
                    WHERE mr.id = @id"
                : @"
                    SELECT mr.consumption, mr.reading_date, c.customer_type_id
                    FROM dbo.meter_readings mr
                    INNER JOIN dbo.water_meters wm ON wm.id = mr.water_meter_id
                    INNER JOIN dbo.customers c ON c.id = wm.customer_id
                    WHERE mr.id = @id";

            DataTable dt = DbHelper.QueryTable(sql, new SqlParameter("@id", readingId));
            if (dt.Rows.Count == 0) throw new InvalidOperationException("Không tìm thấy bản ghi chỉ số.");
            if (hasVoid && DbHelper.SafeBool(dt.Rows[0], "is_voided"))
                throw new InvalidOperationException("Bản ghi chỉ số đã bị hủy hiệu lực.");

            decimal consumption = DbHelper.SafeDecimal(dt.Rows[0], "consumption");
            DateTime rDate = DbHelper.SafeDate(dt.Rows[0], "reading_date");
            int cTypeId = DbHelper.SafeInt(dt.Rows[0], "customer_type_id");

            WaterTariff tariff = GetActiveTariffForCustomerType(cTypeId, rDate);
            if (tariff == null)
            {
                throw new InvalidOperationException(string.Format(
                    "Không tìm thấy biểu giá đã phê duyệt và đang hiệu lực tại ngày {0:dd/MM/yyyy} cho nhóm khách hàng này.", rDate));
            }

            return BillingCalculator.CalculateWaterBill(consumption, tariff);
        }

        public static int CreateInvoiceFromReading(int readingId, DateTime dueDate, string initialStatus, string note)
        {
            RequireRole("admin", "accountant");
            string status = string.IsNullOrEmpty(initialStatus) ? "issued" : initialStatus;
            if (status != "issued" && status != "draft")
                throw new ArgumentException("Trạng thái khởi tạo chứng từ chỉ nhận issued hoặc draft.");

            DbSchemaCapabilities cap = DbSchemaCapabilities.Current();
            int? uid = AuthService.CurrentUser != null ? (int?)AuthService.CurrentUser.Id : null;

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    int customerId;
                    int periodId;
                    int customerTypeId;
                    decimal prev;
                    decimal curr;
                    decimal cons;
                    DateTime rDate;
                    bool isVoided = false;
                    string custStatus;

                    string readSql = cap.HasReadingVoidColumns
                        ? @"
                            SELECT mr.billing_period_id, mr.previous_reading, mr.current_reading, mr.consumption, mr.reading_date, mr.is_voided,
                                   wm.customer_id, c.customer_type_id, c.status
                            FROM dbo.meter_readings mr WITH (UPDLOCK, ROWLOCK)
                            INNER JOIN dbo.water_meters wm ON wm.id = mr.water_meter_id
                            INNER JOIN dbo.customers c ON c.id = wm.customer_id
                            WHERE mr.id = @id"
                        : @"
                            SELECT mr.billing_period_id, mr.previous_reading, mr.current_reading, mr.consumption, mr.reading_date, CAST(0 AS BIT) AS is_voided,
                                   wm.customer_id, c.customer_type_id, c.status
                            FROM dbo.meter_readings mr WITH (UPDLOCK, ROWLOCK)
                            INNER JOIN dbo.water_meters wm ON wm.id = mr.water_meter_id
                            INNER JOIN dbo.customers c ON c.id = wm.customer_id
                            WHERE mr.id = @id";

                    using (SqlCommand rCmd = CreateTxCommand(readSql, conn, tx))
                    {
                        rCmd.Parameters.AddWithValue("@id", readingId);
                        using (SqlDataReader rdr = rCmd.ExecuteReader())
                        {
                            if (!rdr.Read()) throw new InvalidOperationException("Không tìm thấy bản ghi chỉ số nước.");
                            periodId = rdr.GetInt32(0);
                            prev = rdr.GetDecimal(1);
                            curr = rdr.GetDecimal(2);
                            cons = rdr.GetDecimal(3);
                            rDate = rdr.GetDateTime(4);
                            isVoided = rdr.GetBoolean(5);
                            customerId = rdr.GetInt32(6);
                            customerTypeId = rdr.GetInt32(7);
                            custStatus = rdr.GetString(8);
                        }
                    }

                    if (isVoided)
                        throw new InvalidOperationException("Chỉ số nước này đã bị hủy hiệu lực, không thể lập chứng từ.");
                    if (!string.Equals(custStatus, "active", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Khách hàng đã ngừng hoạt động, không thể lập chứng từ.");

                    using (SqlCommand dupCmd = CreateTxCommand(
                        "SELECT COUNT(1) FROM dbo.invoices WITH (UPDLOCK, HOLDLOCK) WHERE meter_reading_id = @rid AND status <> 'cancelled'", conn, tx))
                    {
                        dupCmd.Parameters.AddWithValue("@rid", readingId);
                        if (Convert.ToInt32(dupCmd.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Bản ghi chỉ số này đã được lập chứng từ trước đó.");
                    }

                    WaterTariff tariff = GetActiveTariffForCustomerType(customerTypeId, rDate);
                    if (tariff == null)
                    {
                        throw new InvalidOperationException(string.Format(
                            "Không tìm thấy biểu giá đã phê duyệt và còn hiệu lực tại ngày {0:dd/MM/yyyy} cho nhóm khách hàng này.", rDate));
                    }

                    BillingPreviewResult calc = BillingCalculator.CalculateWaterBill(cons, tariff);

                    string code;
                    if (cap.HasSequences)
                    {
                        using (SqlCommand seqCmd = CreateTxCommand("SELECT NEXT VALUE FOR dbo.seq_invoice_code", conn, tx))
                        {
                            long seqVal = Convert.ToInt64(seqCmd.ExecuteScalar());
                            code = string.Format("HD-{0:yyyyMM}-{1:D6}", DateTime.Today, seqVal);
                        }
                    }
                    else
                    {
                        code = string.Format("HD-{0:yyyyMM}-{1}", DateTime.Today, Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant());
                    }

                    string insertInvSql = cap.HasInvoiceApprovalColumns
                        ? @"
                            INSERT INTO dbo.invoices (
                                invoice_code, customer_id, meter_reading_id, billing_period_id, tariff_id,
                                previous_reading, current_reading, consumption,
                                water_amount, tax_amount, env_fee_amount, total_amount, paid_amount,
                                issue_date, due_date, status, approval_status, created_by, e_invoice_status, note
                            ) VALUES (
                                @code, @cid, @rid, @pid, @tid,
                                @prev, @curr, @cons,
                                @water, @tax, @env, @total, 0,
                                CAST(GETDATE() AS DATE), @due, @status, 'approved', @uid, 'not_issued', @note
                            );
                            SELECT CAST(SCOPE_IDENTITY() AS INT);"
                        : @"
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
                            SELECT CAST(SCOPE_IDENTITY() AS INT);";

                    int invoiceId;
                    using (SqlCommand cmd = CreateTxCommand(insertInvSql, conn, tx))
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
                        if (cap.HasInvoiceApprovalColumns)
                        {
                            cmd.Parameters.AddWithValue("@uid", uid.HasValue ? (object)uid.Value : DBNull.Value);
                        }
                        cmd.Parameters.AddWithValue("@note", string.IsNullOrWhiteSpace(note) ? (object)DBNull.Value : note.Trim());
                        invoiceId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    foreach (InvoiceDetail det in calc.Details)
                    {
                        using (SqlCommand dCmd = CreateTxCommand(@"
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
                    LogCurrentActor(string.Format("Lập chứng từ {0} ({1:#,##0} đ)", code, calc.TotalAmount), "invoice", invoiceId);
                    return invoiceId;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static void RequestInvoiceCancel(int invoiceId, string reason)
        {
            RequireRole("admin", "accountant");
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Vui lòng nhập lý do đề nghị hủy chứng từ.");
            if (!DbSchemaCapabilities.Current().HasInvoiceApprovalColumns)
                throw new InvalidOperationException("Cơ sở dữ liệu chưa chạy migration 002 để hỗ trợ quy trình đề nghị hủy Maker-Checker.");

            UserInfo cur = AuthService.CurrentUser;
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    string status;
                    decimal paidAmount;
                    string approvalStatus;
                    string code;
                    using (SqlCommand chk = CreateTxCommand(
                        "SELECT status, paid_amount, approval_status, invoice_code FROM dbo.invoices WITH (UPDLOCK, ROWLOCK) WHERE id = @id", conn, tx))
                    {
                        chk.Parameters.AddWithValue("@id", invoiceId);
                        using (SqlDataReader r = chk.ExecuteReader())
                        {
                            if (!r.Read()) throw new InvalidOperationException("Không tìm thấy chứng từ.");
                            status = r.GetString(0);
                            paidAmount = r.GetDecimal(1);
                            approvalStatus = r.GetString(2);
                            code = r.GetString(3);
                        }
                    }

                    if (status == "cancelled" || status == "paid")
                        throw new InvalidOperationException("Không thể đề nghị hủy chứng từ đã thanh toán hoặc đã hủy.");
                    if (paidAmount > 0m)
                        throw new InvalidOperationException("Không thể hủy chứng từ đã phát sinh thu tiền.");
                    if (string.Equals(approvalStatus, "cancel_pending", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Chứng từ này đã có yêu cầu hủy đang chờ quản lý phê duyệt.");

                    using (SqlCommand upd = CreateTxCommand(@"
                        UPDATE dbo.invoices
                        SET approval_status = 'cancel_pending', cancel_requested_by = @uid, cancel_requested_at = SYSDATETIME(), cancel_reason = @reason
                        WHERE id = @id AND paid_amount = 0 AND status NOT IN ('paid', 'cancelled');", conn, tx))
                    {
                        upd.Parameters.AddWithValue("@id", invoiceId);
                        upd.Parameters.AddWithValue("@uid", cur.Id);
                        upd.Parameters.AddWithValue("@reason", reason.Trim());
                        if (upd.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("Dữ liệu chứng từ vừa bị thay đổi bởi giao dịch khác.");
                    }

                    tx.Commit();
                    LogCurrentActor("Gửi yêu cầu hủy chứng từ " + code + " (" + reason.Trim() + ")", "invoice", invoiceId);
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static void ApproveInvoiceCancel(int invoiceId, string note)
        {
            RequireRole("admin", "manager");
            if (!DbSchemaCapabilities.Current().HasInvoiceApprovalColumns)
                throw new InvalidOperationException("Cơ sở dữ liệu chưa chạy migration 002 để hỗ trợ phê duyệt hủy Maker-Checker.");

            UserInfo cur = AuthService.CurrentUser;
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    string status;
                    decimal paidAmount;
                    string approvalStatus;
                    int? requestedBy = null;
                    string code;
                    using (SqlCommand chk = CreateTxCommand(
                        "SELECT status, paid_amount, approval_status, cancel_requested_by, invoice_code FROM dbo.invoices WITH (UPDLOCK, ROWLOCK) WHERE id = @id", conn, tx))
                    {
                        chk.Parameters.AddWithValue("@id", invoiceId);
                        using (SqlDataReader r = chk.ExecuteReader())
                        {
                            if (!r.Read()) throw new InvalidOperationException("Không tìm thấy chứng từ.");
                            status = r.GetString(0);
                            paidAmount = r.GetDecimal(1);
                            approvalStatus = r.GetString(2);
                            requestedBy = r.IsDBNull(3) ? (int?)null : r.GetInt32(3);
                            code = r.GetString(4);
                        }
                    }

                    if (!string.Equals(approvalStatus, "cancel_pending", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Chứng từ không ở trạng thái Chờ duyệt hủy.");
                    if (requestedBy.HasValue && requestedBy.Value == cur.Id)
                        throw new InvalidOperationException("Nguyên tắc Maker-Checker: Người gửi yêu cầu hủy không được tự phê duyệt hủy chính chứng từ này.");
                    if (status == "paid" || status == "cancelled" || paidAmount > 0m)
                        throw new InvalidOperationException("Không thể phê duyệt hủy vì chứng từ đã phát sinh thanh toán hoặc đã hủy.");

                    using (SqlCommand upd = CreateTxCommand(@"
                        UPDATE dbo.invoices
                        SET status = 'cancelled',
                            approval_status = 'cancel_approved',
                            cancel_approved_by = @uid,
                            cancel_approved_at = SYSDATETIME(),
                            note = CASE WHEN @note IS NULL THEN note ELSE ISNULL(note + N' | ', N'') + @note END
                        WHERE id = @id AND paid_amount = 0 AND status = @expectedStatus AND approval_status = 'cancel_pending';", conn, tx))
                    {
                        upd.Parameters.AddWithValue("@id", invoiceId);
                        upd.Parameters.AddWithValue("@uid", cur.Id);
                        upd.Parameters.AddWithValue("@expectedStatus", status);
                        upd.Parameters.AddWithValue("@note", string.IsNullOrWhiteSpace(note) ? (object)DBNull.Value : "Duyệt hủy: " + note.Trim());
                        if (upd.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("Không thể hủy chứng từ do dữ liệu vừa thay đổi đồng thời.");
                    }

                    tx.Commit();
                    LogCurrentActor("Phê duyệt hủy chứng từ " + code, "invoice", invoiceId, note);
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static void RejectInvoiceCancel(int invoiceId, string reason)
        {
            RequireRole("admin", "manager");
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Vui lòng nhập lý do từ chối yêu cầu hủy.");
            if (!DbSchemaCapabilities.Current().HasInvoiceApprovalColumns)
                throw new InvalidOperationException("Cơ sở dữ liệu chưa chạy migration 002.");

            UserInfo cur = AuthService.CurrentUser;
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    string approvalStatus;
                    int? requestedBy = null;
                    string code;
                    using (SqlCommand chk = CreateTxCommand(
                        "SELECT approval_status, cancel_requested_by, invoice_code FROM dbo.invoices WITH (UPDLOCK, ROWLOCK) WHERE id = @id", conn, tx))
                    {
                        chk.Parameters.AddWithValue("@id", invoiceId);
                        using (SqlDataReader r = chk.ExecuteReader())
                        {
                            if (!r.Read()) throw new InvalidOperationException("Không tìm thấy chứng từ.");
                            approvalStatus = r.GetString(0);
                            requestedBy = r.IsDBNull(1) ? (int?)null : r.GetInt32(1);
                            code = r.GetString(2);
                        }
                    }

                    if (!string.Equals(approvalStatus, "cancel_pending", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Chứng từ không ở trạng thái Chờ duyệt hủy.");
                    if (requestedBy.HasValue && requestedBy.Value == cur.Id)
                        throw new InvalidOperationException("Nguyên tắc Maker-Checker: Người gửi yêu cầu không tự từ chối phê duyệt.");

                    using (SqlCommand upd = CreateTxCommand(@"
                        UPDATE dbo.invoices
                        SET approval_status = 'cancel_rejected', cancel_approved_by = @uid, cancel_approved_at = SYSDATETIME()
                        WHERE id = @id AND approval_status = 'cancel_pending';", conn, tx))
                    {
                        upd.Parameters.AddWithValue("@id", invoiceId);
                        upd.Parameters.AddWithValue("@uid", cur.Id);
                        upd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    LogCurrentActor("Từ chối yêu cầu hủy chứng từ " + code + " (" + reason.Trim() + ")", "invoice", invoiceId);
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
                throw new ArgumentException("Trạng thái chứng từ không hợp lệ.");

            DbSchemaCapabilities cap = DbSchemaCapabilities.Current();
            if (nextStatus == "cancelled" && cap.HasInvoiceApprovalColumns && GetSettings().EnableMakerChecker)
            {
                throw new InvalidOperationException("Quy trình Maker-Checker đang bật: Vui lòng thực hiện 'Đề nghị hủy' và 'Quản lý phê duyệt hủy' thay vì hủy trực tiếp một bước.");
            }

            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    string currentStatus;
                    decimal paidAmount;
                    using (SqlCommand sel = CreateTxCommand(
                        "SELECT status, paid_amount FROM dbo.invoices WITH (UPDLOCK, ROWLOCK) WHERE id = @id", conn, tx))
                    {
                        sel.Parameters.AddWithValue("@id", invoiceId);
                        using (SqlDataReader rdr = sel.ExecuteReader())
                        {
                            if (!rdr.Read()) throw new InvalidOperationException("Không tìm thấy chứng từ.");
                            currentStatus = rdr.GetString(0);
                            paidAmount = rdr.GetDecimal(1);
                        }
                    }

                    if (currentStatus == "cancelled" || currentStatus == "paid")
                        throw new InvalidOperationException("Không thể thay đổi trạng thái chứng từ đã thanh toán hoặc đã hủy.");

                    if (nextStatus == "cancelled" && paidAmount > 0m)
                        throw new InvalidOperationException("Không thể hủy chứng từ đã phát sinh thanh toán.");

                    if (nextStatus == "issued" && currentStatus != "draft")
                        throw new InvalidOperationException("Chỉ phát hành được chứng từ ở trạng thái bản nháp.");

                    string updateSql = nextStatus == "cancelled"
                        ? "UPDATE dbo.invoices SET status = @status WHERE id = @id AND status = @curStatus AND paid_amount = 0;"
                        : "UPDATE dbo.invoices SET status = @status WHERE id = @id AND status = @curStatus;";

                    using (SqlCommand upd = CreateTxCommand(updateSql, conn, tx))
                    {
                        upd.Parameters.AddWithValue("@id", invoiceId);
                        upd.Parameters.AddWithValue("@status", nextStatus);
                        upd.Parameters.AddWithValue("@curStatus", currentStatus);
                        if (upd.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("Trạng thái chứng từ vừa thay đổi ở giao dịch khác, vui lòng tải lại.");
                    }

                    tx.Commit();
                    LogCurrentActor("Đổi trạng thái chứng từ #" + invoiceId + " -> " + nextStatus, "invoice", invoiceId);
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static int MarkOverdueInvoices()
        {
            RequireRole("admin", "accountant", "manager");
            bool hasApp = DbSchemaCapabilities.Current().HasInvoiceApprovalColumns;
            string cond = hasApp ? "AND approval_status <> 'cancel_pending'" : "";
            string sql = string.Format(@"
                UPDATE dbo.invoices
                SET status = 'overdue'
                WHERE status IN ('issued', 'unpaid', 'partial')
                  AND due_date IS NOT NULL
                  AND due_date < CAST(GETDATE() AS DATE)
                  {0};", cond);
            int affected = DbHelper.ExecuteNonQuery(sql);
            LogCurrentActor(string.Format("Rà soát quá hạn: chuyển {0} chứng từ sang trạng thái quá hạn", affected), "invoice", null);
            return affected;
        }

        // ===================== PAYMENTS & DEBTS =====================

        public static List<Payment> GetPayments()
        {
            RequireAuthenticated();
            const string sql = @"
                SELECT p.id, p.transaction_code, p.invoice_id, i.invoice_code, c.full_name AS customer_name,
                       p.amount, p.payment_method, p.paid_at, ISNULL(u.full_name, N'Hệ thống') AS collector_name, p.note
                FROM dbo.payments p
                INNER JOIN dbo.invoices i ON i.id = p.invoice_id
                INNER JOIN dbo.customers c ON c.id = i.customer_id
                LEFT JOIN dbo.users u ON u.id = p.collected_by
                ORDER BY p.id DESC;";
            DataTable dt = DbHelper.QueryTable(sql);
            return MapPayments(dt);
        }

        public static PagedResult<Payment> GetPaymentsPaged(string keyword, int pageIndex, int pageSize)
        {
            RequireAuthenticated();
            if (pageIndex < 1) pageIndex = 1;
            if (pageSize < 1) pageSize = 50;

            string whereSql = string.IsNullOrWhiteSpace(keyword)
                ? ""
                : "WHERE (p.transaction_code LIKE @kw OR i.invoice_code LIKE @kw OR c.full_name LIKE @kw)";
            SqlParameter[] countParams = string.IsNullOrWhiteSpace(whereSql)
                ? new SqlParameter[0]
                : new[] { new SqlParameter("@kw", "%" + keyword.Trim() + "%") };

            string countSql = @"
                SELECT COUNT(1)
                FROM dbo.payments p
                INNER JOIN dbo.invoices i ON i.id = p.invoice_id
                INNER JOIN dbo.customers c ON c.id = i.customer_id " + whereSql;
            int total = Convert.ToInt32(DbHelper.ExecuteScalar(countSql, countParams));

            List<SqlParameter> pms = new List<SqlParameter>();
            if (!string.IsNullOrWhiteSpace(whereSql)) pms.Add(new SqlParameter("@kw", "%" + keyword.Trim() + "%"));
            pms.Add(new SqlParameter("@offset", (pageIndex - 1) * pageSize));
            pms.Add(new SqlParameter("@limit", pageSize));

            string dataSql = string.Format(@"
                SELECT p.id, p.transaction_code, p.invoice_id, i.invoice_code, c.full_name AS customer_name,
                       p.amount, p.payment_method, p.paid_at, ISNULL(u.full_name, N'Hệ thống') AS collector_name, p.note
                FROM dbo.payments p
                INNER JOIN dbo.invoices i ON i.id = p.invoice_id
                INNER JOIN dbo.customers c ON c.id = i.customer_id
                LEFT JOIN dbo.users u ON u.id = p.collected_by
                {0}
                ORDER BY p.id DESC
                OFFSET @offset ROWS FETCH NEXT @limit ROWS ONLY;", whereSql);

            DataTable dt = DbHelper.QueryTable(dataSql, pms.ToArray());
            return new PagedResult<Payment>
            {
                Items = MapPayments(dt),
                TotalCount = total,
                PageIndex = pageIndex,
                PageSize = pageSize
            };
        }

        private static List<Payment> MapPayments(DataTable dt)
        {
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
                cmd.CommandTimeout = DbHelper.CommandTimeoutSeconds;
                cmd.Parameters.AddWithValue("@invoice_id", invoiceId);
                cmd.Parameters.AddWithValue("@amount", amount);
                cmd.Parameters.AddWithValue("@payment_method", string.IsNullOrEmpty(method) ? "bank_transfer" : method);
                cmd.Parameters.AddWithValue("@collected_by", collectorId.HasValue ? (object)collectorId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@note", string.IsNullOrWhiteSpace(note) ? (object)DBNull.Value : note.Trim());

                SqlParameter outParam = new SqlParameter("@transaction_code", SqlDbType.VarChar, 40);
                outParam.Direction = ParameterDirection.Output;
                cmd.Parameters.Add(outParam);

                cmd.ExecuteNonQuery();
                string txCode = Convert.ToString(outParam.Value);
                LogCurrentActor(string.Format("Ghi nhận thu tiền {0} ({1:#,##0} đ) cho HĐ #{2}", txCode, amount, invoiceId), "payment", invoiceId);
                return txCode;
            }
        }

        public static List<DebtRow> GetDebtRows()
        {
            RequireAuthenticated();
            DataTable dt = DbHelper.QueryTable("SELECT * FROM dbo.vw_DebtAging ORDER BY overdue_days DESC, remaining_amount DESC");
            return MapDebts(dt);
        }

        public static PagedResult<DebtRow> GetDebtRowsPaged(string keyword, int pageIndex, int pageSize)
        {
            RequireAuthenticated();
            if (pageIndex < 1) pageIndex = 1;
            if (pageSize < 1) pageSize = 50;

            string whereSql = string.IsNullOrWhiteSpace(keyword)
                ? ""
                : "WHERE (invoice_code LIKE @kw OR customer_code LIKE @kw OR customer_name LIKE @kw OR customer_phone LIKE @kw)";
            SqlParameter[] cp = string.IsNullOrWhiteSpace(whereSql)
                ? new SqlParameter[0]
                : new[] { new SqlParameter("@kw", "%" + keyword.Trim() + "%") };
            int total = Convert.ToInt32(DbHelper.ExecuteScalar("SELECT COUNT(1) FROM dbo.vw_DebtAging " + whereSql, cp));

            List<SqlParameter> pms = new List<SqlParameter>();
            if (!string.IsNullOrWhiteSpace(whereSql)) pms.Add(new SqlParameter("@kw", "%" + keyword.Trim() + "%"));
            pms.Add(new SqlParameter("@offset", (pageIndex - 1) * pageSize));
            pms.Add(new SqlParameter("@limit", pageSize));

            DataTable dt = DbHelper.QueryTable(string.Format(
                "SELECT * FROM dbo.vw_DebtAging {0} ORDER BY overdue_days DESC, remaining_amount DESC OFFSET @offset ROWS FETCH NEXT @limit ROWS ONLY;",
                whereSql), pms.ToArray());

            return new PagedResult<DebtRow>
            {
                Items = MapDebts(dt),
                TotalCount = total,
                PageIndex = pageIndex,
                PageSize = pageSize
            };
        }

        private static List<DebtRow> MapDebts(DataTable dt)
        {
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

        // ===================== DASHBOARD & REPORTS =====================

        public static DashboardSummary GetDashboardSummary()
        {
            return GetDashboardSummary("all");
        }

        public static DashboardSummary GetDashboardSummary(string periodFilter)
        {
            RequireAuthenticated();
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
            RequireAuthenticated();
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
            RequireAuthenticated();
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
            RequireRole("admin", "manager", "accountant");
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
            RequireAuthenticated();
            if (DbSchemaCapabilities.Current().HasAuditLogsTable)
            {
                DataTable aDt = DbHelper.QueryTable(@"
                    SELECT TOP 15 id, ISNULL(username, N'Hệ thống') AS actor_name, ISNULL(user_role, '') AS user_role,
                           action, entity_name, entity_id, summary, details, machine_name, created_at
                    FROM dbo.audit_logs
                    ORDER BY id DESC;");
                if (aDt.Rows.Count > 0)
                {
                    List<ActivityLog> dbLogs = new List<ActivityLog>();
                    foreach (DataRow r in aDt.Rows)
                    {
                        dbLogs.Add(new ActivityLog
                        {
                            Id = Convert.ToInt64(r["id"]),
                            ActorName = DbHelper.SafeString(r, "actor_name"),
                            UserRole = DbHelper.SafeString(r, "user_role"),
                            Action = DbHelper.SafeString(r, "summary"),
                            EntityType = DbHelper.SafeString(r, "entity_name"),
                            EntityId = DbHelper.SafeString(r, "entity_id"),
                            Summary = DbHelper.SafeString(r, "summary"),
                            Details = DbHelper.SafeString(r, "details"),
                            MachineName = DbHelper.SafeString(r, "machine_name"),
                            CreatedAt = DbHelper.SafeDate(r, "created_at")
                        });
                    }
                    return dbLogs;
                }
            }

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
                           N'Lập chứng từ ' + i.invoice_code + N' cho ' + c.full_name AS action,
                           'invoice' AS entity_type, i.created_at
                    FROM dbo.invoices i
                    INNER JOIN dbo.customers c ON c.id = i.customer_id
                    UNION ALL
                    SELECT mr.id, ISNULL(u.full_name, N'Nhân viên ghi số') AS actor_name,
                           N'Ghi chỉ số ' + wm.meter_code + N' (' + CAST(CAST(mr.consumption AS DECIMAL(12,2)) AS NVARCHAR(20)) + N' m³)' AS action,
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

            list.Sort(delegate(ActivityLog a, ActivityLog b) { return b.CreatedAt.CompareTo(a.CreatedAt); });
            if (list.Count > 15) list.RemoveRange(15, list.Count - 15);
            return list;
        }

        // ===================== USERS & RBAC =====================

        public static List<UserInfo> GetUsers()
        {
            RequireRole("admin");
            bool hasSec = DbSchemaCapabilities.Current().HasUsersSecurityColumns;
            string sql = hasSec
                ? @"
                    SELECT u.id, u.username, u.full_name, u.email, u.role_id, r.role_code, r.role_name, u.status, u.last_login,
                           u.failed_login_count, u.locked_until, u.must_change_password
                    FROM dbo.users u
                    INNER JOIN dbo.roles r ON r.id = u.role_id
                    ORDER BY u.id ASC;"
                : @"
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
                    LastLogin = DbHelper.SafeNullableDate(r, "last_login"),
                    FailedLoginCount = hasSec ? DbHelper.SafeInt(r, "failed_login_count") : 0,
                    LockedUntil = hasSec ? DbHelper.SafeNullableDate(r, "locked_until") : null,
                    MustChangePassword = hasSec && DbHelper.SafeBool(r, "must_change_password")
                });
            }
            return list;
        }

        public static DataTable GetRolesTable()
        {
            RequireRole("admin");
            return DbHelper.QueryTable("SELECT id, role_code, role_name FROM dbo.roles ORDER BY id ASC");
        }

        public static void CreateUser(string username, string password, string fullName, string email, int roleId)
        {
            RequireRole("admin");
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(fullName))
                throw new ArgumentException("Vui lòng nhập đầy đủ tên đăng nhập và họ tên.");

            string cleanUser = username.Trim();
            string err;
            if (!PasswordHasher.ValidatePasswordStrength(password, cleanUser, out err))
                throw new ArgumentException(err);

            object dup = DbHelper.ExecuteScalar("SELECT COUNT(1) FROM dbo.users WHERE username = @u",
                new SqlParameter("@u", cleanUser));
            if (Convert.ToInt32(dup) > 0) throw new InvalidOperationException("Tên đăng nhập đã tồn tại.");

            int iterations = GetSettings().Pbkdf2Iterations;
            string hash = PasswordHasher.HashPassword(password, iterations);
            bool hasSec = DbSchemaCapabilities.Current().HasUsersSecurityColumns;
            string sql = hasSec
                ? @"INSERT INTO dbo.users (username, password_hash, full_name, email, role_id, status, must_change_password, password_changed_at)
                    VALUES (@u, @h, @name, @email, @rid, 'active', 1, SYSDATETIME());
                    SELECT CAST(SCOPE_IDENTITY() AS INT);"
                : @"INSERT INTO dbo.users (username, password_hash, full_name, email, role_id, status)
                    VALUES (@u, @h, @name, @email, @rid, 'active');
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

            int newId = Convert.ToInt32(DbHelper.ExecuteScalar(sql,
                new SqlParameter("@u", cleanUser),
                new SqlParameter("@h", hash),
                new SqlParameter("@name", fullName.Trim()),
                new SqlParameter("@email", string.IsNullOrWhiteSpace(email) ? (object)DBNull.Value : email.Trim()),
                new SqlParameter("@rid", roleId)));
            LogCurrentActor("Tạo tài khoản " + cleanUser + " (" + fullName.Trim() + ")", "user", newId);
        }

        public static void UpdateUser(int id, string fullName, string email, int roleId, string status)
        {
            RequireRole("admin");
            if (string.IsNullOrWhiteSpace(fullName))
                throw new ArgumentException("Họ và tên không được để trống.");
            if (status != "active" && status != "inactive")
                throw new ArgumentException("Trạng thái tài khoản không hợp lệ.");

            UserInfo cur = AuthService.CurrentUser;
            string newRoleCode = Convert.ToString(DbHelper.ExecuteScalar("SELECT role_code FROM dbo.roles WHERE id = @rid", new SqlParameter("@rid", roleId)));

            if (cur != null && cur.Id == id)
            {
                if (status != "active")
                    throw new InvalidOperationException("Không thể tự khóa tài khoản quản trị đang đăng nhập.");
                if (!string.Equals(newRoleCode, "admin", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Không thể tự hạ quyền tài khoản quản trị đang đăng nhập.");
            }

            if (status != "active" || !string.Equals(newRoleCode, "admin", StringComparison.OrdinalIgnoreCase))
            {
                int otherActiveAdmins = Convert.ToInt32(DbHelper.ExecuteScalar(@"
                    SELECT COUNT(1)
                    FROM dbo.users u
                    INNER JOIN dbo.roles r ON r.id = u.role_id
                    WHERE r.role_code = 'admin' AND u.status = 'active' AND u.id <> @id;",
                    new SqlParameter("@id", id)));
                if (otherActiveAdmins == 0)
                    throw new InvalidOperationException("Phải giữ ít nhất một tài khoản Quản trị hệ thống đang hoạt động.");
            }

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
            string targetUser = Convert.ToString(DbHelper.ExecuteScalar("SELECT username FROM dbo.users WHERE id = @id", new SqlParameter("@id", id)));
            if (string.IsNullOrWhiteSpace(targetUser))
                throw new InvalidOperationException("Không tìm thấy tài khoản.");

            string err;
            if (!PasswordHasher.ValidatePasswordStrength(newPassword, targetUser, out err))
                throw new ArgumentException(err);

            int iterations = GetSettings().Pbkdf2Iterations;
            string hash = PasswordHasher.HashPassword(newPassword, iterations);
            bool hasSec = DbSchemaCapabilities.Current().HasUsersSecurityColumns;

            if (hasSec)
            {
                DbHelper.ExecuteNonQuery(
                    "UPDATE dbo.users SET password_hash = @h, failed_login_count = 0, locked_until = NULL, must_change_password = 1, password_changed_at = SYSDATETIME(), updated_at = SYSDATETIME() WHERE id = @id",
                    new SqlParameter("@id", id),
                    new SqlParameter("@h", hash));
            }
            else
            {
                DbHelper.ExecuteNonQuery(
                    "UPDATE dbo.users SET password_hash = @h, updated_at = SYSDATETIME() WHERE id = @id",
                    new SqlParameter("@id", id),
                    new SqlParameter("@h", hash));
            }
            LogCurrentActor("Đặt lại mật khẩu tài khoản " + targetUser + " (#" + id + ")", "user", id);
        }

        public static void UnlockUserAccount(int id)
        {
            RequireRole("admin");
            if (!DbSchemaCapabilities.Current().HasUsersSecurityColumns) return;
            DbHelper.ExecuteNonQuery(
                "UPDATE dbo.users SET failed_login_count = 0, locked_until = NULL, updated_at = SYSDATETIME() WHERE id = @id",
                new SqlParameter("@id", id));
            LogCurrentActor("Mở khóa đăng nhập cho tài khoản #" + id, "user", id);
        }

        // ===================== CENTRALIZED SETTINGS =====================

        public static SystemSettingsModel GetSettings()
        {
            NameValueCollection cfg = ConfigurationManager.AppSettings;
            SystemSettingsModel model = new SystemSettingsModel
            {
                CompanyName = cfg["companyName"] ?? "Công ty Cấp nước Sạch AquaBill Hà Nội",
                TaxCode = cfg["taxCode"] ?? "0109876543",
                Hotline = cfg["hotline"] ?? "1900 6868",
                Address = cfg["address"] ?? "Số 10 Nguyễn Văn Huyên, Cầu Giấy, Hà Nội",
                DefaultVat = ParseDecimal(cfg["defaultVat"], 5m),
                DefaultEnvFee = ParseDecimal(cfg["defaultEnvFee"], 10m),
                DueDays = ParseInt(cfg["dueDays"], 15),
                AnomalyThresholdMultiplier = ParseDecimal(cfg["anomalyThresholdMultiplier"], 2.5m),
                EnableAnomalyWarning = ParseBool(cfg["enableAnomalyWarning"], true),
                EnableMakerChecker = ParseBool(cfg["enableMakerChecker"], true),
                AllowRememberPassword = ParseBool(cfg["AllowRememberPassword"], false),
                MaxLoginFailedAttempts = ParseInt(cfg["MaxLoginFailedAttempts"], 5),
                LockoutMinutes = ParseInt(cfg["LockoutMinutes"], 15),
                Pbkdf2Iterations = Math.Max(10000, ParseInt(cfg["Pbkdf2Iterations"], PasswordHasher.DefaultPbkdf2Iterations)),
                SqlCommandTimeoutSeconds = DbHelper.CommandTimeoutSeconds
            };

            try
            {
                if (DbSchemaCapabilities.Current().HasSystemSettingsTable)
                {
                    DataTable dt = DbHelper.QueryTable("SELECT setting_key, setting_value FROM dbo.system_settings;");
                    foreach (DataRow r in dt.Rows)
                    {
                        string k = DbHelper.SafeString(r, "setting_key");
                        string v = DbHelper.SafeString(r, "setting_value");
                        switch (k)
                        {
                            case "companyName": if (!string.IsNullOrWhiteSpace(v)) model.CompanyName = v; break;
                            case "taxCode": if (!string.IsNullOrWhiteSpace(v)) model.TaxCode = v; break;
                            case "hotline": if (!string.IsNullOrWhiteSpace(v)) model.Hotline = v; break;
                            case "address": if (!string.IsNullOrWhiteSpace(v)) model.Address = v; break;
                            case "defaultVat": model.DefaultVat = ParseDecimal(v, model.DefaultVat); break;
                            case "defaultEnvFee": model.DefaultEnvFee = ParseDecimal(v, model.DefaultEnvFee); break;
                            case "dueDays": model.DueDays = ParseInt(v, model.DueDays); break;
                            case "anomalyThresholdMultiplier": model.AnomalyThresholdMultiplier = ParseDecimal(v, model.AnomalyThresholdMultiplier); break;
                            case "enableAnomalyWarning": model.EnableAnomalyWarning = ParseBool(v, model.EnableAnomalyWarning); break;
                            case "enableMakerChecker": model.EnableMakerChecker = ParseBool(v, model.EnableMakerChecker); break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("AppRepositories.GetSettings", "Không thể đọc cấu hình từ bảng dbo.system_settings, dùng App.config.", ex);
            }

            return model;
        }

        public static void SaveSettings(SystemSettingsModel s, int? userId)
        {
            RequireRole("admin");
            if (s == null || string.IsNullOrWhiteSpace(s.CompanyName))
                throw new ArgumentException("Tên đơn vị cấp nước không được để trống.");
            if (s.DefaultVat < 0 || s.DefaultEnvFee < 0 || s.DueDays <= 0 || s.AnomalyThresholdMultiplier < 1)
                throw new ArgumentException("Thông số thuế, phí, hạn thanh toán hoặc hệ số cảnh báo không hợp lệ.");

            if (DbSchemaCapabilities.Current().HasSystemSettingsTable)
            {
                using (SqlConnection conn = DbHelper.CreateConnection())
                using (SqlTransaction tx = conn.BeginTransaction())
                {
                    try
                    {
                        UpsertDbSetting(conn, tx, "companyName", s.CompanyName ?? string.Empty, userId);
                        UpsertDbSetting(conn, tx, "taxCode", s.TaxCode ?? string.Empty, userId);
                        UpsertDbSetting(conn, tx, "hotline", s.Hotline ?? string.Empty, userId);
                        UpsertDbSetting(conn, tx, "address", s.Address ?? string.Empty, userId);
                        UpsertDbSetting(conn, tx, "defaultVat", s.DefaultVat.ToString("0.##", CultureInfo.InvariantCulture), userId);
                        UpsertDbSetting(conn, tx, "defaultEnvFee", s.DefaultEnvFee.ToString("0.##", CultureInfo.InvariantCulture), userId);
                        UpsertDbSetting(conn, tx, "dueDays", s.DueDays.ToString(CultureInfo.InvariantCulture), userId);
                        UpsertDbSetting(conn, tx, "anomalyThresholdMultiplier", s.AnomalyThresholdMultiplier.ToString("0.##", CultureInfo.InvariantCulture), userId);
                        UpsertDbSetting(conn, tx, "enableAnomalyWarning", s.EnableAnomalyWarning ? "true" : "false", userId);
                        UpsertDbSetting(conn, tx, "enableMakerChecker", s.EnableMakerChecker ? "true" : "false", userId);
                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }

            // Đồng bộ sang App.config cục bộ nếu thư mục cài đặt có quyền ghi (không lỗi nếu chỉ đọc)
            try
            {
                Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                SetConfigKey(config, "companyName", s.CompanyName ?? string.Empty);
                SetConfigKey(config, "taxCode", s.TaxCode ?? string.Empty);
                SetConfigKey(config, "hotline", s.Hotline ?? string.Empty);
                SetConfigKey(config, "address", s.Address ?? string.Empty);
                SetConfigKey(config, "defaultVat", s.DefaultVat.ToString("0.##", CultureInfo.InvariantCulture));
                SetConfigKey(config, "defaultEnvFee", s.DefaultEnvFee.ToString("0.##", CultureInfo.InvariantCulture));
                SetConfigKey(config, "dueDays", s.DueDays.ToString(CultureInfo.InvariantCulture));
                SetConfigKey(config, "anomalyThresholdMultiplier", s.AnomalyThresholdMultiplier.ToString("0.##", CultureInfo.InvariantCulture));
                SetConfigKey(config, "enableAnomalyWarning", s.EnableAnomalyWarning ? "true" : "false");
                SetConfigKey(config, "enableMakerChecker", s.EnableMakerChecker ? "true" : "false");
                config.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");
            }
            catch (Exception ex)
            {
                AppLogger.Warn("AppRepositories.SaveSettings", "Không thể ghi đồng bộ App.config (đã lưu vào CSDL nếu khả dụng).", ex);
            }

            LogCurrentActor("Cập nhật cài đặt hệ thống (VAT/BVMT/Hạn TT/Ngưỡng cảnh báo/Maker-Checker)", "settings", userId);
        }

        private static void UpsertDbSetting(SqlConnection conn, SqlTransaction tx, string key, string value, int? userId)
        {
            using (SqlCommand cmd = CreateTxCommand(@"
                MERGE dbo.system_settings AS tgt
                USING (SELECT @k AS setting_key) AS src
                ON (tgt.setting_key = src.setting_key)
                WHEN MATCHED THEN
                    UPDATE SET setting_value = @v, updated_by = @uid, updated_at = SYSDATETIME()
                WHEN NOT MATCHED THEN
                    INSERT (setting_key, setting_value, updated_by, updated_at)
                    VALUES (@k, @v, @uid, SYSDATETIME());", conn, tx))
            {
                cmd.Parameters.AddWithValue("@k", key);
                cmd.Parameters.AddWithValue("@v", value ?? string.Empty);
                cmd.Parameters.AddWithValue("@uid", userId.HasValue ? (object)userId.Value : DBNull.Value);
                cmd.ExecuteNonQuery();
            }
        }

        private static void SetConfigKey(Configuration config, string key, string value)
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

        private static decimal ParseDecimal(string raw, decimal fallback)
        {
            decimal val;
            return decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out val) ? val : fallback;
        }

        private static int ParseInt(string raw, int fallback)
        {
            int val;
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out val) ? val : fallback;
        }

        private static bool ParseBool(string raw, bool fallback)
        {
            bool val;
            return bool.TryParse(raw, out val) ? val : fallback;
        }

        private static SqlParameter CloneParam(SqlParameter src)
        {
            return new SqlParameter(src.ParameterName, src.Value);
        }
    }
}
