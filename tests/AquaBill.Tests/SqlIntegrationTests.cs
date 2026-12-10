using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AquaBill.WinForms.Data;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.Tests
{
    public static class SqlIntegrationTests
    {
        private static readonly string MasterConnStr = @"Data Source=.\SQLEXPRESS;Initial Catalog=master;Integrated Security=True;TrustServerCertificate=True;";
        private static string _createdTestDbName;
        private static string _testConnStr;

        private static string LocateDatabaseDir()
        {
            DirectoryInfo dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, "database", "migrations", "001_baseline_schema.sql");
                if (File.Exists(candidate))
                {
                    return Path.Combine(dir.FullName, "database");
                }
                dir = dir.Parent;
            }
            throw new FileNotFoundException("Không tìm thấy thư mục database/migrations từ " + AppDomain.CurrentDomain.BaseDirectory);
        }

        private static void ExecuteSqlScriptBatches(SqlConnection conn, string filePath)
        {
            Assert.IsFalse(conn.Database.Equals("AquaBill", StringComparison.OrdinalIgnoreCase),
                "BỊ CHẶN AN TOÀN: Không được phép chạy test integration script lên DB thật AquaBill!");

            string script = File.ReadAllText(filePath);
            string[] batches = Regex.Split(script, @"^\s*GO\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            foreach (string rawBatch in batches)
            {
                string batch = rawBatch.Trim();
                if (string.IsNullOrWhiteSpace(batch)) continue;
                using (SqlCommand cmd = new SqlCommand(batch, conn))
                {
                    cmd.CommandTimeout = 60;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static void SetupDisposableDatabase()
        {
            string uniqueDbName = "AquaBill_Test_" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            string escapedDbName = uniqueDbName.Replace("]", "]]");

            using (SqlConnection master = new SqlConnection(MasterConnStr))
            {
                master.Open();
                using (SqlCommand chkExists = new SqlCommand("SELECT DB_ID(@db);", master))
                {
                    chkExists.Parameters.AddWithValue("@db", uniqueDbName);
                    object existingId = chkExists.ExecuteScalar();
                    if (existingId != null && existingId != DBNull.Value)
                    {
                        throw new InvalidOperationException("Cơ sở dữ liệu tạm '" + uniqueDbName + "' đã tồn tại trước khi kiểm thử, từ chối ghi đè.");
                    }
                }

                using (SqlCommand createCmd = new SqlCommand("CREATE DATABASE [" + escapedDbName + "];", master))
                {
                    createCmd.CommandTimeout = 60;
                    createCmd.ExecuteNonQuery();
                }

                // Chỉ ghi nhận tên DB cần dọn sau khi CREATE DATABASE tạo mới thành công bởi chính lượt chạy này
                _createdTestDbName = uniqueDbName;
                _testConnStr = string.Format(@"Data Source=.\SQLEXPRESS;Initial Catalog={0};Integrated Security=True;TrustServerCertificate=True;", uniqueDbName);
            }

            string dbDir = LocateDatabaseDir();
            using (SqlConnection conn = new SqlConnection(_testConnStr))
            {
                conn.Open();
                Assert.AreEqual(_createdTestDbName, conn.Database);

                ExecuteSqlScriptBatches(conn, Path.Combine(dbDir, "migrations", "001_baseline_schema.sql"));
                ExecuteSqlScriptBatches(conn, Path.Combine(dbDir, "migrations", "002_enterprise_hardening.sql"));
                ExecuteSqlScriptBatches(conn, Path.Combine(dbDir, "migrations", "003_views_and_procedures.sql"));
                ExecuteSqlScriptBatches(conn, Path.Combine(dbDir, "migrations", "004_exclude_cancel_pending_debts.sql"));

                // Kiểm chứng idempotency: chạy lại migration 002, 003 và 004 lần thứ hai phải thành công không lỗi
                ExecuteSqlScriptBatches(conn, Path.Combine(dbDir, "migrations", "002_enterprise_hardening.sql"));
                ExecuteSqlScriptBatches(conn, Path.Combine(dbDir, "migrations", "003_views_and_procedures.sql"));
                ExecuteSqlScriptBatches(conn, Path.Combine(dbDir, "migrations", "004_exclude_cancel_pending_debts.sql"));

                // Nạp dữ liệu danh mục cơ bản & dữ liệu test tổng hợp (không đụng DB thật)
                ExecuteSqlScriptBatches(conn, Path.Combine(dbDir, "migrations", "001_baseline_schema.sql")); // kiểm lại an toàn không DROP
                using (SqlCommand seedCmd = new SqlCommand(@"
                    INSERT INTO dbo.roles (role_code, role_name) VALUES
                    ('admin', N'Quản trị'), ('staff', N'CSKH'), ('reader', N'Ghi chỉ số'),
                    ('accountant', N'Kế toán'), ('manager', N'Quản lý');

                    INSERT INTO dbo.customer_types (type_code, type_name) VALUES
                    ('SH', N'Sinh hoạt'), ('SX', N'Sản xuất');

                    DECLARE @LegacyHash VARCHAR(255) = 'SHA256:' + LOWER(CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', N'AquaBill@2026:T3stPass#99'), 2));
                    DECLARE @StrongHash VARCHAR(255) = @LegacyHash;
                    INSERT INTO dbo.users (username, password_hash, full_name, email, role_id, status, must_change_password)
                    SELECT 'test_admin',      @StrongHash, N'Admin Test',   'admin@test.local', id, 'active', 0 FROM dbo.roles WHERE role_code='admin';
                    INSERT INTO dbo.users (username, password_hash, full_name, email, role_id, status, must_change_password)
                    SELECT 'test_accountant', @StrongHash, N'Kế toán Test', 'acc@test.local',   id, 'active', 0 FROM dbo.roles WHERE role_code='accountant';
                    INSERT INTO dbo.users (username, password_hash, full_name, email, role_id, status, must_change_password)
                    SELECT 'test_manager',    @StrongHash, N'Quản lý Test', 'mgr@test.local',   id, 'active', 0 FROM dbo.roles WHERE role_code='manager';
                    INSERT INTO dbo.users (username, password_hash, full_name, email, role_id, status, must_change_password)
                    SELECT 'test_reader',     @StrongHash, N'Ghi số Test',  'rdr@test.local',   id, 'active', 0 FROM dbo.roles WHERE role_code='reader';
                    INSERT INTO dbo.users (username, password_hash, full_name, email, role_id, status, must_change_password)
                    SELECT 'test_staff',      @StrongHash, N'CSKH Test',    'stf@test.local',   id, 'active', 0 FROM dbo.roles WHERE role_code='staff';
                    INSERT INTO dbo.users (username, password_hash, full_name, email, role_id, status, must_change_password)
                    SELECT 'test_lockout',    @LegacyHash, N'Lockout Test', 'lock@test.local',  id, 'active', 0 FROM dbo.roles WHERE role_code='reader';

                    INSERT INTO dbo.system_settings (setting_key, setting_value) VALUES
                    ('anomalyThresholdMultiplier', '2.5'),
                    ('enableAnomalyWarning', 'true'),
                    ('enableMakerChecker', 'true'),
                    ('dueDays', '15');", conn))
                {
                    seedCmd.ExecuteNonQuery();
                }
            }

            DbHelper.SetConnectionStringOverrideForTesting(_testConnStr);
            Assert.IsTrue(DbSchemaCapabilities.Current().IsV2FullyMigrated, "Schema v2 phải đầy đủ tất cả bảng/cột nâng cấp.");
        }

        private static void TeardownDisposableDatabase()
        {
            try { AuthService.Logout(); } catch { }
            DbHelper.SetConnectionStringOverrideForTesting(null);

            string dbToDrop = _createdTestDbName;
            _createdTestDbName = null;
            _testConnStr = null;
            if (string.IsNullOrWhiteSpace(dbToDrop) || dbToDrop.Equals("AquaBill", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string escapedDb = dbToDrop.Replace("]", "]]");
            try
            {
                SqlConnection.ClearAllPools();
                using (SqlConnection master = new SqlConnection(MasterConnStr))
                {
                    master.Open();
                    using (SqlCommand cmd = new SqlCommand(string.Format(@"
                        IF DB_ID(@db) IS NOT NULL
                        BEGIN
                            ALTER DATABASE [{0}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                            DROP DATABASE [{0}];
                        END", escapedDb), master))
                    {
                        cmd.Parameters.AddWithValue("@db", dbToDrop);
                        cmd.CommandTimeout = 60;
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("  [WARN] Không dọn được DB tạm '" + dbToDrop + "': " + ex.Message);
            }
        }

        private static UserInfo LoginAs(string username, string password = "T3stPass#99")
        {
            UserInfo u;
            string err;
            bool ok = AuthService.Login(username, password, out u, out err);
            Assert.IsTrue(ok, "Đăng nhập " + username + " thất bại: " + err);
            return u;
        }

        public static void Register(TestRunner runner)
        {
            runner.Add("Integration.FullSuiteOnDisposableDatabase", delegate
            {
                SetupDisposableDatabase();
                try
                {
                    // 1. Auto-upgrade hash SHA256 -> PBKDF2-SHA256 & brute-force lockout
                    UserInfo lockedUser;
                    string err;
                    Assert.IsTrue(AuthService.Login("test_lockout", "T3stPass#99", out lockedUser, out err));
                    string upgradedHash = Convert.ToString(DbHelper.ExecuteScalar("SELECT password_hash FROM dbo.users WHERE username='test_lockout'"));
                    Assert.IsTrue(upgradedHash.StartsWith("PBKDF2-SHA256$", StringComparison.Ordinal), "Đăng nhập lần đầu phải tự nâng cấp từ SHA256 sang PBKDF2-SHA256.");
                    AuthService.Logout();

                    for (int i = 0; i < 5; i++)
                    {
                        UserInfo dummy;
                        Assert.IsFalse(AuthService.Login("test_lockout", "WrongPwd!" + i, out dummy, out err));
                    }
                    UserInfo afterLock;
                    Assert.IsFalse(AuthService.Login("test_lockout", "T3stPass#99", out afterLock, out err));
                    Assert.IsTrue(err.Contains("tạm khóa"), "Sau 5 lần sai phải khóa tạm: " + err);

                    // 2. RBAC & Admin self-protection & ChangePassword
                    UserInfo reader = LoginAs("test_reader");
                    Assert.Throws<UnauthorizedAccessException>(() => AppRepositories.GetUsers());
                    Assert.Throws<UnauthorizedAccessException>(() => AppRepositories.MarkOverdueInvoices());

                    UserInfo admin = LoginAs("test_admin");
                    Assert.Throws<InvalidOperationException>(() => AppRepositories.UpdateUser(admin.Id, admin.FullName, admin.Email, admin.RoleId, "inactive"));
                    Assert.IsTrue(AuthService.ChangePassword("T3stPass#99", "AdminNew#2026", out err), err);
                    AuthService.Logout();
                    UserInfo reLogin;
                    Assert.IsTrue(AuthService.Login("test_admin", "AdminNew#2026", out reLogin, out err), err);

                    // 3. Customers & WaterMeters & Tariffs Maker-Checker + Strict Effective Date + Overlap
                    LoginAs("test_staff");
                    int shTypeId = AppRepositories.GetCustomerTypes()[0].Id;
                    AppRepositories.SaveCustomer(new Customer
                    {
                        CustomerCode = "KH-T01",
                        FullName = "Hộ Thử Nghiệm 1",
                        Phone = "0911111111",
                        Address = "Hà Nội",
                        TaxCode = "",
                        CitizenId = "001099000111",
                        CustomerTypeId = shTypeId,
                        RegisteredAt = DateTime.Today,
                        Status = "active"
                    }, true);
                    AppRepositories.SaveCustomer(new Customer
                    {
                        CustomerCode = "KH-INACT",
                        FullName = "Hộ Đã Ngừng",
                        Phone = "0922222222",
                        Address = "Hà Nội",
                        CustomerTypeId = shTypeId,
                        RegisteredAt = DateTime.Today,
                        Status = "inactive"
                    }, true);

                    List<Customer> allCust = AppRepositories.GetCustomers();
                    Customer activeCust = allCust.Find(c => c.CustomerCode == "KH-T01");
                    Customer inactiveCust = allCust.Find(c => c.CustomerCode == "KH-INACT");
                    Assert.AreEqual("001099000111", activeCust.CitizenId);

                    AppRepositories.SaveWaterMeter(new WaterMeter
                    {
                        MeterCode = "DH-T01",
                        SerialNumber = "SN-T01",
                        CustomerId = activeCust.Id,
                        InstalledAt = new DateTime(2026, 1, 1),
                        InitialReading = 100m,
                        Status = "active"
                    }, true);
                    WaterMeter meter1 = AppRepositories.GetWaterMeters().Find(m => m.MeterCode == "DH-T01");

                    // Kế toán tạo biểu giá 2026 (ở trạng thái pending vì Maker-Checker bật)
                    LoginAs("test_accountant");
                    int tariffId = AppRepositories.CreateTariff(new WaterTariff
                    {
                        TariffCode = "BG-TEST-2026",
                        TariffName = "Biểu giá test 2026",
                        CustomerTypeId = shTypeId,
                        TaxRate = 0.05m,
                        EnvFeeRate = 0.10m,
                        EffectiveFrom = new DateTime(2026, 1, 1),
                        EffectiveTo = new DateTime(2026, 12, 31),
                        Tiers = new List<TariffTier>
                        {
                            new TariffTier { TierOrder = 1, MinUsage = 0m, MaxUsage = 10m, UnitPrice = 5000m },
                            new TariffTier { TierOrder = 2, MinUsage = 10m, MaxUsage = 20m, UnitPrice = 6000m },
                            new TariffTier { TierOrder = 3, MinUsage = 20m, MaxUsage = null, UnitPrice = 7000m }
                        }
                    });
                    // Biểu giá chưa duyệt không thể chọn để tính tiền
                    Assert.IsNull(AppRepositories.GetActiveTariffForCustomerType(shTypeId, new DateTime(2026, 5, 1)));
                    // Kế toán không có quyền phê duyệt -> UnauthorizedAccessException
                    Assert.Throws<UnauthorizedAccessException>(() => AppRepositories.ApproveTariff(tariffId, "Không đủ quyền"));

                    // Admin lập biểu giá khác -> Admin KHÔNG được tự phê duyệt chính mình (chống self-approval ngay cả với Admin)
                    LoginAs("test_admin", "AdminNew#2026");
                    int sxTypeId = AppRepositories.GetCustomerTypes()[1].Id;
                    int sxTariffId = AppRepositories.CreateTariff(new WaterTariff
                    {
                        TariffCode = "BG-SX-TEST",
                        TariffName = "Sản xuất test 2026",
                        CustomerTypeId = sxTypeId,
                        TaxRate = 0.05m,
                        EnvFeeRate = 0.00m,
                        EffectiveFrom = new DateTime(2026, 1, 1),
                        EffectiveTo = null,
                        Tiers = new List<TariffTier> { new TariffTier { TierOrder = 1, MinUsage = 0m, MaxUsage = null, UnitPrice = 9500m } }
                    });
                    Assert.Throws<InvalidOperationException>(() => AppRepositories.ApproveTariff(sxTariffId, "Tự duyệt"));

                    // Ban quản lý phê duyệt biểu giá của Kế toán & Admin -> có hiệu lực
                    LoginAs("test_manager");
                    AppRepositories.ApproveTariff(tariffId, "Đã duyệt bởi BQL");
                    AppRepositories.ApproveTariff(sxTariffId, "Đã duyệt bởi BQL");
                    WaterTariff approvedTariff = AppRepositories.GetActiveTariffForCustomerType(shTypeId, new DateTime(2026, 5, 1));
                    Assert.IsNotNull(approvedTariff);
                    // Kiểm tra ngày ngoài hiệu lực (2027) -> không tự fall back mù sang biểu giá 2026!
                    Assert.IsNull(AppRepositories.GetActiveTariffForCustomerType(shTypeId, new DateTime(2027, 2, 1)));

                    // Tạo biểu giá chồng lấn thời gian -> bị từ chối
                    LoginAs("test_accountant");
                    Assert.Throws<InvalidOperationException>(() => AppRepositories.CreateTariff(new WaterTariff
                    {
                        TariffCode = "BG-OVERLAP",
                        TariffName = "Chồng lấn",
                        CustomerTypeId = shTypeId,
                        TaxRate = 0.05m,
                        EnvFeeRate = 0.10m,
                        EffectiveFrom = new DateTime(2026, 6, 1),
                        EffectiveTo = null,
                        Tiers = new List<TariffTier> { new TariffTier { TierOrder = 1, MinUsage = 0m, MaxUsage = null, UnitPrice = 6000m } }
                    }));

                    // 4. Ghi chỉ số, cảnh báo bất thường 2.5x, hủy chứng từ Maker-Checker, Void chỉ số & ghi lại
                    LoginAs("test_reader");
                    int r1 = AppRepositories.RecordReading("01/2026", meter1.Id, 100m, 120m, "normal", null, new DateTime(2026, 1, 31), AuthService.CurrentUser.Id, "Kỳ 1");
                    int r2 = AppRepositories.RecordReading("02/2026", meter1.Id, 120m, 140m, "normal", null, new DateTime(2026, 2, 28), AuthService.CurrentUser.Id, "Kỳ 2");
                    ConsumptionAnomalyCheckResult anomNormal = AppRepositories.CheckConsumptionAnomaly(meter1.Id, 40m); // 2x TB 20m3 -> OK
                    Assert.IsFalse(anomNormal.IsAnomaly);
                    ConsumptionAnomalyCheckResult anomHigh = AppRepositories.CheckConsumptionAnomaly(meter1.Id, 60m); // 3x TB 20m3 -> Cảnh báo!
                    Assert.IsTrue(anomHigh.IsAnomaly);

                    // Ghi kỳ 03/2026 bị nhầm số để kiểm thử luồng Hủy HĐ + Void Reading + Ghi lại cùng kỳ 03/2026
                    int r3Wrong = AppRepositories.RecordReading("03/2026", meter1.Id, 140m, 190m, "normal", null, new DateTime(2026, 3, 31), AuthService.CurrentUser.Id, "Ghi nhầm 50m3");

                    LoginAs("test_accountant");
                    int invWrong = AppRepositories.CreateInvoiceFromReading(r3Wrong, new DateTime(2026, 4, 15), "issued", "HĐ nhầm");
                    Invoice loadedWrong = AppRepositories.GetInvoiceById(invWrong);
                    Assert.IsTrue(loadedWrong.InvoiceCode.StartsWith("HD-", StringComparison.Ordinal));

                    // Kế toán không được tự gọi UpdateInvoiceStatus("cancelled") (chỉ gửi Đề nghị hủy)
                    Assert.Throws<UnauthorizedAccessException>(() => AppRepositories.UpdateInvoiceStatus(invWrong, "cancelled"));
                    AppRepositories.RequestInvoiceCancel(invWrong, "Nhân viên đọc nhầm số 190 thay vì 155");

                    List<DebtRow> debtsWhileCancelPending = AppRepositories.GetDebtRows();
                    Assert.IsFalse(debtsWhileCancelPending.Exists(d => d.InvoiceId == invWrong), "Hóa đơn chờ hủy không được xuất hiện trong danh sách công nợ.");
                    PagedResult<DebtRow> pagedDebts = AppRepositories.GetDebtRowsPaged(null, 1, 200);
                    Assert.IsFalse(pagedDebts.Items.Exists(d => d.InvoiceId == invWrong), "Hóa đơn chờ hủy không được xuất hiện trong công nợ phân trang.");
                    Assert.AreEqual(debtsWhileCancelPending.Count, pagedDebts.TotalCount, "Bộ đếm công nợ phải khớp danh sách sau khi loại hóa đơn chờ hủy.");
                    DataTable debtReport = AquaBill.WinForms.Reports.CrystalReportService.LoadDebtReportTable();
                    Assert.IsFalse(debtReport.Select("invoice_id = " + invWrong).Length > 0, "Báo cáo công nợ không được chứa hóa đơn chờ hủy.");

                    // Kế toán gửi yêu cầu hủy không được tự phê duyệt và không thể thu tiền khi đang cancel_pending
                    Assert.Throws<UnauthorizedAccessException>(() => AppRepositories.ApproveInvoiceCancel(invWrong, "Tự duyệt"));
                    Assert.Throws<SqlException>(() => AppRepositories.RecordPayment(invWrong, 1000m, "cash", AuthService.CurrentUser.Id, "Thử thu khi đang chờ hủy"));

                    // Ngay cả Ban quản lý không thể hủy trực tiếp 1 bước khi Maker-Checker bật
                    LoginAs("test_manager");
                    Assert.Throws<InvalidOperationException>(() => AppRepositories.UpdateInvoiceStatus(invWrong, "cancelled"));
                    AppRepositories.ApproveInvoiceCancel(invWrong, "Xác nhận sai số");
                    Assert.AreEqual("cancelled", AppRepositories.GetInvoiceById(invWrong).Status);

                    // Hủy hiệu lực chỉ số r3Wrong và ghi lại chỉ số đúng cho CHÍNH ĐỒNG HỒ VÀ KỲ 03/2026
                    LoginAs("test_reader");
                    AppRepositories.VoidReading(r3Wrong, "Nhập lại số đúng");
                    int r3Fixed = AppRepositories.RecordReading("03/2026", meter1.Id, 140m, 155m, "normal", null, new DateTime(2026, 3, 31), AuthService.CurrentUser.Id, "Số đúng 15m3");
                    Assert.IsTrue(r3Fixed > r3Wrong);

                    // 5. Thay đồng hồ giữa kỳ & cộng dồn sản lượng đồng hồ cũ vào kỳ kế tiếp
                    LoginAs("test_staff");
                    // meter1 last_reading đang là 155; khách dùng thêm 12m3 (tới 167) rồi thay sang DH-T01-R với chỉ số đầu 0
                    AppRepositories.ReplaceWaterMeter(meter1.Id, "DH-T01-R", "SN-T01-R", 167m, 0m, "Hư hỏng giữa kỳ", AuthService.CurrentUser.Id);
                    WaterMeter meter2 = AppRepositories.GetWaterMeters().Find(m => m.MeterCode == "DH-T01-R");
                    Assert.AreEqual(12m, AppRepositories.GetPendingReplacementConsumption(meter2.Id));

                    LoginAs("test_reader");
                    // Không được ghi lên đồng hồ đã thay
                    Assert.Throws<InvalidOperationException>(() => AppRepositories.RecordReading("04/2026", meter1.Id, 167m, 170m, "normal", null, new DateTime(2026, 4, 30), AuthService.CurrentUser.Id, ""));
                    // Ghi kỳ 04/2026 trên đồng hồ mới 0 -> 15m3 => tự cộng dồn 12m3 cũ = 27m3!
                    int r4 = AppRepositories.RecordReading("04/2026", meter2.Id, 0m, 15m, "normal", null, new DateTime(2026, 4, 30), AuthService.CurrentUser.Id, "Thay giữa kỳ");
                    MeterReading mr4 = AppRepositories.GetReadings().Find(x => x.Id == r4);
                    Assert.AreEqual("replacement", mr4.ReadingType);
                    Assert.AreEqual(12m, mr4.ReplacementOldConsumption);
                    Assert.AreEqual(27m, mr4.Consumption);
                    Assert.AreEqual(0m, AppRepositories.GetPendingReplacementConsumption(meter2.Id));

                    // 6. Lập hóa đơn & thanh toán đồng thời bằng SEQUENCE + chặn hủy sau thu tiền
                    LoginAs("test_accountant");
                    int inv4 = AppRepositories.CreateInvoiceFromReading(r4, DateTime.Today.AddDays(-1), "issued", "HĐ kỳ 4");
                    Invoice invObj = AppRepositories.GetInvoiceById(inv4);
                    Assert.AreEqual(27m, invObj.Consumption);

                    // Thanh toán song song nhiều luồng nhỏ -> tổng không được vượt quá TotalAmount và không trùng TransactionCode
                    decimal stepPay = 10000m;
                    List<Task<string>> payTasks = new List<Task<string>>();
                    for (int p = 0; p < 5; p++)
                    {
                        int captureAccId = AuthService.CurrentUser.Id;
                        payTasks.Add(Task.Run(() => AppRepositories.RecordPayment(inv4, stepPay, "bank_transfer", captureAccId, "TT song song")));
                    }
                    Task.WaitAll(payTasks.ToArray());
                    HashSet<string> txCodes = new HashSet<string>();
                    foreach (Task<string> t in payTasks) Assert.IsTrue(txCodes.Add(t.Result), "Mã giao dịch thanh toán không được trùng.");

                    Invoice afterPay = AppRepositories.GetInvoiceById(inv4);
                    Assert.AreEqual(50000m, afterPay.PaidAmount);
                    Assert.AreEqual("partial", afterPay.Status);

                    // Đã thu tiền -> chặn đề nghị hủy
                    Assert.Throws<InvalidOperationException>(() => AppRepositories.RequestInvoiceCancel(inv4, "Thử hủy sau thu"));

                    // MarkOverdueInvoices hoạt động (vì dueDate = Today - 1)
                    int overdueCnt = AppRepositories.MarkOverdueInvoices();
                    Assert.IsTrue(overdueCnt >= 1);
                    Assert.AreEqual("overdue", AppRepositories.GetInvoiceById(inv4).Status);

                    // 7. Kiểm tra phân trang SQL & Audit Log DB
                    PagedResult<Customer> pagedCust = AppRepositories.GetCustomersPaged(null, null, "all", 1, 1);
                    Assert.AreEqual(2, pagedCust.TotalCount);
                    Assert.AreEqual(1, pagedCust.Items.Count);
                    List<ActivityLog> logs = AppRepositories.GetRecentActivities();
                    Assert.IsTrue(logs.Count > 0, "Audit log SQL phải ghi nhận lịch sử thao tác.");

                    // 8. Bảo đảm database thật AquaBill hoàn toàn nguyên vẹn
                    string realHashCheck = @"Data Source=.\SQLEXPRESS;Initial Catalog=AquaBill;Integrated Security=True;TrustServerCertificate=True;";
                    DbHelper.SetConnectionStringOverrideForTesting(realHashCheck);
                    object realDbExists = DbHelper.ExecuteScalar("SELECT DB_ID(N'AquaBill')");
                    Assert.IsNotNull(realDbExists, "DB thật AquaBill vẫn phải tồn tại nguyên vẹn.");
                }
                finally
                {
                    TeardownDisposableDatabase();
                }
            });
        }
    }
}
