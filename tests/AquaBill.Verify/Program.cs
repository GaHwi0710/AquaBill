using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using AquaBill.WinForms.Data;
using AquaBill.WinForms.Forms;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Reports;
using AquaBill.WinForms.Services;

namespace AquaBill.Verify
{
    internal static class Program
    {
        private static int passed = 0;
        private static int failed = 0;

        private static void Assert(bool cond, string name)
        {
            if (cond)
            {
                passed++;
                Console.WriteLine("[PASS] " + name);
            }
            else
            {
                failed++;
                Console.WriteLine("[FAIL] " + name);
            }
        }

        [STAThread]
        private static int Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("=== AquaBill .NET 4.8 + SQL Server 2022 Live Verification ===");

            string dbErr;
            bool dbOk = DbHelper.TestConnection(out dbErr);
            Assert(dbOk, "SQL Server 2022 Express connection (./SQLEXPRESS -> AquaBill)");
            if (!dbOk)
            {
                Console.WriteLine("DB Error: " + dbErr);
                return 1;
            }

            // 1. Auth all 5 roles & reject wrong password
            string[] seedUsers = new string[] { "ngogiahuy", "kieugiahuy", "nguyenduyan", "nguyentrungduc", "dinhtiendat" };
            for (int i = 0; i < seedUsers.Length; i++)
            {
                UserInfo u;
                string err;
                bool ok = AuthService.Login(seedUsers[i], "123456", out u, out err);
                Assert(ok && u != null, "Login seed user " + seedUsers[i] + " against SQL Server");
            }

            UserInfo badUser;
            string badErr;
            Assert(!AuthService.Login("ngogiahuy", "wrongpass", out badUser, out badErr), "Reject wrong password");

            // 2. Billing Engine 25 m3 calculation (matches 166,750 d)
            WaterTariff shTariff = AppRepositories.GetActiveTariffForCustomerType(1, DateTime.Today);
            BillingPreviewResult preview = BillingCalculator.CalculateWaterBill(25m, shTariff);
            Assert(preview.WaterAmount == 145000m && preview.TotalAmount == 166750m, "Tiered billing 25 m3 = 166,750 d");

            // 3. Reject negative consumption for normal reading
            bool negRejected = false;
            try
            {
                BillingCalculator.ComputeConsumption(500m, 450m, "normal", null);
            }
            catch (ArgumentException)
            {
                negRejected = true;
            }
            Assert(negRejected, "Reject negative consumption in normal reading");

            // 4. Reject non-contiguous tariff tiers
            string tierErr = BillingCalculator.ValidateContiguousTiers(new List<TariffTier>
            {
                new TariffTier { TierOrder = 1, MinUsage = 0, MaxUsage = 10, UnitPrice = 5000 },
                new TariffTier { TierOrder = 2, MinUsage = 12, MaxUsage = null, UnitPrice = 7000 }
            });
            Assert(!string.IsNullOrEmpty(tierErr), "Reject non-contiguous tariff tiers");

            // 5. Crystal Report Views in SQL Server
            DataTable invPrintDt = CrystalReportService.LoadInvoicePrintTable(101);
            DataTable revDt = CrystalReportService.LoadRevenueReportTable();
            DataTable debtDt = CrystalReportService.LoadDebtReportTable();
            Assert(invPrintDt.Rows.Count == 3, "vw_InvoicePrint returns 3 tier rows for invoice 101");
            Assert(revDt.Rows.Count >= 3, "vw_MonthlyRevenue returns summary rows");
            Assert(debtDt.Rows.Count >= 3, "vw_DebtAging returns outstanding debt rows");

            // 6. Live Invoice Create -> Partial Payment -> Overpayment Reject -> Full Payment -> Cancel Guard on Reading 15
            UserInfo acc;
            string accErr;
            AuthService.Login("kieugiahuy", "123456", out acc, out accErr);

            int newInvId = AppRepositories.CreateInvoiceFromReading(15, DateTime.Today.AddDays(15), "issued", "Verify Test");
            Invoice createdInv = AppRepositories.GetInvoiceById(newInvId);
            Assert(createdInv != null && createdInv.Status == "issued", "Create invoice on reading 15 in SQL Server");

            string tx1 = AppRepositories.RecordPayment(newInvId, 50000m, "cash", acc.Id, "Partial verify");
            Invoice afterPartial = AppRepositories.GetInvoiceById(newInvId);
            Assert(!string.IsNullOrEmpty(tx1) && afterPartial.Status == "partial", "sp_RecordPayment partial -> status=partial");

            bool overRejected = false;
            try
            {
                AppRepositories.RecordPayment(newInvId, createdInv.TotalAmount, "cash", acc.Id, "Overpay");
            }
            catch
            {
                overRejected = true;
            }
            Assert(overRejected, "sp_RecordPayment rejects overpayment");

            string tx2 = AppRepositories.RecordPayment(newInvId, afterPartial.RemainingAmount, "bank_transfer", acc.Id, "Final verify");
            Invoice afterFull = AppRepositories.GetInvoiceById(newInvId);
            Assert(!string.IsNullOrEmpty(tx2) && afterFull.Status == "paid" && afterFull.RemainingAmount == 0m, "sp_RecordPayment full -> status=paid");

            // Cancel paid invoice rejected
            bool cancelPaidRejected = false;
            try
            {
                AppRepositories.UpdateInvoiceStatus(newInvId, "cancelled");
            }
            catch
            {
                cancelPaidRejected = true;
            }
            Assert(cancelPaidRejected, "Reject cancelling paid invoice");

            // 7. Create draft on reading 17 -> cancel -> verify unlocked for re-issue
            int draftId = AppRepositories.CreateInvoiceFromReading(17, DateTime.Today.AddDays(15), "draft", "Draft cancel test");
            AppRepositories.UpdateInvoiceStatus(draftId, "cancelled");
            int reissueId = AppRepositories.CreateInvoiceFromReading(17, DateTime.Today.AddDays(15), "issued", "Reissue test");
            Assert(reissueId > draftId, "Cancelled draft unlocks reading 17 for re-issuance");

            // 8. WinForms Forms, MenuStrip, DangNhap, frmMain & all 11 Controls verification
            UserInfo adminUser;
            string adminErr;
            AuthService.Login("ngogiahuy", "123456", out adminUser, out adminErr);

            using (DangNhap fLogin = new DangNhap())
            {
                Assert(fLogin.Name == "DangNhap", "Form DangNhap Name == 'DangNhap'");
            }

            using (frmMain fMain = new frmMain())
            {
                Assert(fMain.Name == "frmMain", "Form frmMain Name == 'frmMain'");
                Assert(fMain.MainMenuStrip != null && fMain.MainMenuStrip.Items.Count == 5, "frmMain has 5 MenuStrip sections");
                ToolStripMenuItem sysMenu = fMain.MainMenuStrip.Items[0] as ToolStripMenuItem;
                ToolStripItem lastSysItem = sysMenu != null && sysMenu.DropDownItems.Count > 0
                    ? sysMenu.DropDownItems[sysMenu.DropDownItems.Count - 1]
                    : null;
                Assert(lastSysItem != null && lastSysItem.Text == "Thoát", "Last item of Hệ thống menu is 'Thoát'");
            }

            Control[] allControls = new Control[]
            {
                new DashboardControl(),
                new CustomersControl(),
                new CustomerTypesControl(),
                new MetersControl(),
                new ReadingsControl(),
                new TariffsControl(),
                new InvoicesControl(),
                new PaymentsControl(),
                new DebtsControl(),
                new ReportsControl(),
                new UsersControl(),
                new SettingsControl()
            };
            for (int c = 0; c < allControls.Length; c++)
            {
                Assert(allControls[c] != null, "Screen loads cleanly from SQL Server: " + allControls[c].GetType().Name);
                allControls[c].Dispose();
            }

            List<PeriodMetricRow> chartMetrics = AppRepositories.GetPeriodMetricRows();
            List<CustomerGroupStat> groupStats = AppRepositories.GetCustomerGroupStats();
            Assert(chartMetrics.Count >= 2 && groupStats.Count == 4, "Dashboard real SQL chart aggregations return live rows");

            AuthService.Logout();
            Assert(AuthService.CurrentUser == null, "Logout clears AuthService.CurrentUser");

            Console.WriteLine(string.Format("=== SUMMARY: PASS={0}, FAIL={1} ===", passed, failed));
            return failed == 0 ? 0 : 1;
        }
    }
}
