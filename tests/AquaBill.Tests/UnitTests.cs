using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using AquaBill.WinForms.Data;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.Tests
{
    public static class UnitTests
    {
        private static WaterTariff BuildResidentialTariff2026()
        {
            return new WaterTariff
            {
                Id = 1,
                TariffCode = "BG-SH-2026",
                TariffName = "Sinh hoạt 2026",
                CustomerTypeId = 1,
                TaxRate = 0.05m,
                EnvFeeRate = 0.10m,
                EffectiveFrom = new DateTime(2026, 1, 1),
                Status = "active",
                ApprovalStatus = "approved",
                Tiers = new List<TariffTier>
                {
                    new TariffTier { TierOrder = 1, MinUsage = 0m, MaxUsage = 10m, UnitPrice = 5000m },
                    new TariffTier { TierOrder = 2, MinUsage = 10m, MaxUsage = 20m, UnitPrice = 6000m },
                    new TariffTier { TierOrder = 3, MinUsage = 20m, MaxUsage = 30m, UnitPrice = 7000m },
                    new TariffTier { TierOrder = 4, MinUsage = 30m, MaxUsage = null, UnitPrice = 8000m }
                }
            };
        }

        public static void Register(TestRunner runner)
        {
            runner.Add("Unit.BillingCalculator.ZeroConsumption", delegate
            {
                BillingPreviewResult r = BillingCalculator.CalculateWaterBill(0m, BuildResidentialTariff2026());
                Assert.AreEqual(0m, r.WaterAmount);
                Assert.AreEqual(0m, r.TaxAmount);
                Assert.AreEqual(0m, r.EnvFeeAmount);
                Assert.AreEqual(0m, r.TotalAmount);
                Assert.AreEqual(0, r.Details.Count);
            });

            runner.Add("Unit.BillingCalculator.Exact25CubicMetersSeedVerification", delegate
            {
                BillingPreviewResult r = BillingCalculator.CalculateWaterBill(25m, BuildResidentialTariff2026());
                Assert.AreEqual(145000m, r.WaterAmount);
                Assert.AreEqual(7250m, r.TaxAmount);
                Assert.AreEqual(14500m, r.EnvFeeAmount);
                Assert.AreEqual(166750m, r.TotalAmount);
                Assert.AreEqual(3, r.Details.Count);
                Assert.AreEqual(50000m, r.Details[0].Amount);
                Assert.AreEqual(60000m, r.Details[1].Amount);
                Assert.AreEqual(35000m, r.Details[2].Amount);
            });

            runner.Add("Unit.BillingCalculator.BoundariesAndDecimalsAndLargeVolume", delegate
            {
                WaterTariff t = BuildResidentialTariff2026();
                Assert.AreEqual(50000m, BillingCalculator.CalculateWaterBill(10m, t).WaterAmount);
                Assert.AreEqual(110000m, BillingCalculator.CalculateWaterBill(20m, t).WaterAmount);
                Assert.AreEqual(180000m, BillingCalculator.CalculateWaterBill(30m, t).WaterAmount);

                BillingPreviewResult dec = BillingCalculator.CalculateWaterBill(10.5m, t);
                Assert.AreEqual(53000m, dec.WaterAmount);

                BillingPreviewResult large = BillingCalculator.CalculateWaterBill(100000m, t);
                decimal expectedWater = (10m * 5000m) + (10m * 6000m) + (10m * 7000m) + (99970m * 8000m);
                Assert.AreEqual(expectedWater, large.WaterAmount);
                Assert.IsTrue(large.TotalAmount > large.WaterAmount);
            });

            runner.Add("Unit.BillingCalculator.InvalidTariffAndConsumptionRejected", delegate
            {
                WaterTariff t = BuildResidentialTariff2026();
                Assert.Throws<ArgumentException>(() => BillingCalculator.CalculateWaterBill(-1m, t));

                t.TaxRate = 5m; // nhầm phần trăm thay vì tỷ lệ thập phân 0.05
                Assert.Throws<ArgumentException>(() => BillingCalculator.CalculateWaterBill(10m, t));

                WaterTariff gap = BuildResidentialTariff2026();
                gap.Tiers[1].MinUsage = 12m; // đứt quãng 10..12
                Assert.IsNotNull(BillingCalculator.ValidateContiguousTiers(gap.Tiers));
                Assert.Throws<InvalidOperationException>(() => BillingCalculator.CalculateWaterBill(15m, gap));
            });

            runner.Add("Unit.BillingCalculator.RolloverAndReplacementConsumption", delegate
            {
                Assert.AreEqual(25m, BillingCalculator.ComputeConsumption(100m, 125m, "normal", null));
                Assert.Throws<ArgumentException>(() => BillingCalculator.ComputeConsumption(125m, 100m, "normal", null));
                Assert.AreEqual(25m, BillingCalculator.ComputeConsumption(9990m, 15m, "rollover", 10000m));
                Assert.AreEqual(27.5m, BillingCalculator.ComputeConsumption(0m, 15.5m, "replacement", null, 12.0m));
                Assert.Throws<ArgumentException>(() => BillingCalculator.ComputeConsumption(10m, 5m, "replacement", null, 12.0m));
            });

            runner.Add("Unit.PasswordHasher.Pbkdf2Sha256AndLegacyUpgradeDetection", delegate
            {
                string h1 = PasswordHasher.HashPassword("AquaB1ll@2026");
                string h2 = PasswordHasher.HashPassword("AquaB1ll@2026");
                Assert.IsTrue(h1.StartsWith("PBKDF2-SHA256$120000$", StringComparison.Ordinal));
                Assert.IsTrue(h1 != h2, "Salt phải là ngẫu nhiên duy nhất cho mỗi lần băm.");
                Assert.IsTrue(PasswordHasher.VerifyPassword("AquaB1ll@2026", h1));
                Assert.IsFalse(PasswordHasher.VerifyPassword("WrongPass123", h1));
                Assert.IsFalse(PasswordHasher.NeedsUpgrade(h1));

                Assert.IsTrue(PasswordHasher.NeedsUpgrade("SHA256:834a200000000000000000000000000000000000000000000000000000000000"));
                Assert.IsTrue(PasswordHasher.NeedsUpgrade("PBKDF2$10000$AAAA$BBBB"));
            });

            runner.Add("Unit.PasswordHasher.StrengthPolicy", delegate
            {
                string err;
                Assert.IsFalse(PasswordHasher.ValidatePasswordStrength("123456", "an.nv", out err));
                Assert.IsFalse(PasswordHasher.ValidatePasswordStrength("admin123", "admin", out err));
                Assert.IsFalse(PasswordHasher.ValidatePasswordStrength("Short1A", "u1", out err));
                Assert.IsFalse(PasswordHasher.ValidatePasswordStrength("nouppercase1", "u1", out err));
                Assert.IsFalse(PasswordHasher.ValidatePasswordStrength("NOLOWERCASE1", "u1", out err));
                Assert.IsFalse(PasswordHasher.ValidatePasswordStrength("NoDigitsHere", "u1", out err));
                Assert.IsFalse(PasswordHasher.ValidatePasswordStrength("SecretAdmin1", "admin", out err));
                Assert.IsTrue(PasswordHasher.ValidatePasswordStrength("StrongPass2026!", "admin", out err), err);
            });

            runner.Add("Unit.ExcelService.ExportRoundtripFormulaGuardAndMacroBlock", delegate
            {
                string tmpDir = Path.Combine(Path.GetTempPath(), "AquaBill_Unit_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tmpDir);
                try
                {
                    string xlsxPath = Path.Combine(tmpDir, "test_export.xlsx");
                    List<Customer> sample = new List<Customer>
                    {
                        new Customer { CustomerCode = "KH-01", FullName = "=CMD|' /C calc'!A0", Phone = "0912345678" },
                        new Customer { CustomerCode = "KH-02", FullName = "Công ty Nước", Phone = "+8490999888" }
                    };
                    List<ExcelColumnDef> cols = new List<ExcelColumnDef>
                    {
                        new ExcelColumnDef("Mã KH", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((Customer)x).CustomerCode),
                        new ExcelColumnDef("Tên KH", ExcelCellFormat.Text, ExcelAlign.Left, false, x => ((Customer)x).FullName),
                        new ExcelColumnDef("SĐT", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((Customer)x).Phone)
                    };

                    ExcelService.ExportWorkbook(xlsxPath, "TEST_SHEET", "Phụ đề", cols, sample);
                    Assert.IsTrue(File.Exists(xlsxPath));

                    // Kiểm tra XML trong .xlsx có tiền tố nháy đơn chống CSV/Formula Injection
                    using (ZipArchive zip = ZipFile.OpenRead(xlsxPath))
                    {
                        ZipArchiveEntry sheet = zip.GetEntry("xl/worksheets/sheet1.xml");
                        Assert.IsNotNull(sheet);
                        using (StreamReader sr = new StreamReader(sheet.Open(), Encoding.UTF8))
                        {
                            string xml = sr.ReadToEnd();
                            Assert.IsTrue(xml.Contains("&apos;=CMD|"), "Giá trị bắt đầu bằng '=' phải được thoát an toàn khi xuất Excel.");
                            Assert.IsTrue(xml.Contains("&apos;+8490999888"), "Giá trị bắt đầu bằng '+' phải được thoát an toàn.");
                        }
                    }

                    // Đọc lại bằng ReadSpreadsheetFile phải khôi phục chuỗi gốc sạch sẽ
                    ExcelSheetResult readBack = ExcelService.ReadSpreadsheetFile(xlsxPath);
                    Assert.AreEqual(2, readBack.Rows.Count);
                    Assert.AreEqual("=CMD|' /C calc'!A0", readBack.Rows[0][1]);

                    // Chặn tệp .xlsm và chặn tệp giả danh .xlsx nhưng chứa vbaProject.bin
                    string xlsmPath = Path.Combine(tmpDir, "macro.xlsm");
                    File.Copy(xlsxPath, xlsmPath);
                    Assert.Throws<InvalidOperationException>(() => ExcelService.ReadSpreadsheetFile(xlsmPath));

                    string fakeXlsx = Path.Combine(tmpDir, "macro_hidden.xlsx");
                    File.Copy(xlsxPath, fakeXlsx);
                    using (ZipArchive zip = ZipFile.Open(fakeXlsx, ZipArchiveMode.Update))
                    {
                        ZipArchiveEntry vba = zip.CreateEntry("xl/vbaProject.bin");
                        using (StreamWriter sw = new StreamWriter(vba.Open())) sw.Write("dummy");
                    }
                    Assert.Throws<InvalidOperationException>(() => ExcelService.ReadSpreadsheetFile(fakeXlsx));

                    // Chặn CSV vượt 5.000 dòng
                    string bigCsv = Path.Combine(tmpDir, "big.csv");
                    StringBuilder csv = new StringBuilder();
                    csv.AppendLine("MaKH,TenKH");
                    for (int i = 0; i < 5005; i++) csv.AppendFormat("KH-{0},Khach {0}\r\n", i);
                    File.WriteAllText(bigCsv, csv.ToString(), Encoding.UTF8);
                    Assert.Throws<InvalidOperationException>(() => ExcelService.ReadSpreadsheetFile(bigCsv));
                }
                finally
                {
                    try { Directory.Delete(tmpDir, true); } catch { }
                }
            });

            runner.Add("Unit.EInvoiceProvider.BlocksWhenUnconfigured", delegate
            {
                Assert.IsFalse(EInvoiceService.CurrentProvider.IsConfigured);
                EInvoiceIssueResult res = EInvoiceService.CurrentProvider.IssueEInvoice(new Invoice { InvoiceCode = "HD-01" }, new SystemSettingsModel());
                Assert.IsFalse(res.IsConfigured);
                Assert.IsFalse(res.Success);
                Assert.AreEqual("not_issued", res.Status);
                Assert.IsTrue(!string.IsNullOrWhiteSpace(res.ErrorMessage));
            });
        }
    }
}
