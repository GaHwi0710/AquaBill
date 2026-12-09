using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Data;
using AquaBill.WinForms.Forms;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Reports
{
    public static class CrystalReportService
    {
        private class InvoiceExtraMeta
        {
            public string MeterCode { get; set; }
            public decimal TaxRate { get; set; }
            public decimal EnvFeeRate { get; set; }
            public string Note { get; set; }
        }

        private sealed class ReportColumnSpec
        {
            public string Key { get; set; }
            public string Header { get; set; }
            public float Weight { get; set; }
            public StringAlignment Alignment { get; set; }
            public bool IsNumeric { get; set; }
            public bool IsSum { get; set; }

            public ReportColumnSpec(string key, string header, float weight, StringAlignment alignment, bool isNumeric, bool isSum)
            {
                Key = key;
                Header = header;
                Weight = weight;
                Alignment = alignment;
                IsNumeric = isNumeric;
                IsSum = isSum;
            }
        }

        public static DataTable LoadInvoicePrintTable(int invoiceId)
        {
            return DbHelper.QueryTable(
                "SELECT * FROM dbo.vw_InvoicePrint WHERE invoice_id = @id ORDER BY tier_order ASC",
                new SqlParameter("@id", invoiceId));
        }

        private static InvoiceExtraMeta LoadInvoiceExtraMeta(int invoiceId, SystemSettingsModel cfg)
        {
            InvoiceExtraMeta meta = new InvoiceExtraMeta
            {
                MeterCode = "-",
                TaxRate = cfg.DefaultVat / 100m,
                EnvFeeRate = cfg.DefaultEnvFee / 100m,
                Note = string.Empty
            };
            try
            {
                DataTable dt = DbHelper.QueryTable(
                    "SELECT wm.meter_code, wt.tax_rate, wt.env_fee_rate, i.note " +
                    "FROM dbo.invoices i " +
                    "LEFT JOIN dbo.meter_readings mr ON mr.id = i.meter_reading_id " +
                    "LEFT JOIN dbo.water_meters wm ON wm.id = mr.water_meter_id " +
                    "LEFT JOIN dbo.water_tariffs wt ON wt.id = i.tariff_id " +
                    "WHERE i.id = @id",
                    new SqlParameter("@id", invoiceId));
                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    string mc = DbHelper.SafeString(r, "meter_code");
                    if (!string.IsNullOrEmpty(mc)) meta.MeterCode = mc;
                    if (r["tax_rate"] != DBNull.Value) meta.TaxRate = DbHelper.SafeDecimal(r, "tax_rate");
                    if (r["env_fee_rate"] != DBNull.Value) meta.EnvFeeRate = DbHelper.SafeDecimal(r, "env_fee_rate");
                    meta.Note = DbHelper.SafeString(r, "note");
                }
            }
            catch
            {
            }
            return meta;
        }

        public static DataTable LoadRevenueReportTable()
        {
            return DbHelper.QueryTable("SELECT * FROM dbo.vw_MonthlyRevenue ORDER BY period DESC, total_billed DESC");
        }

        public static DataTable LoadDebtReportTable()
        {
            DataTable dt = DbHelper.QueryTable("SELECT * FROM dbo.vw_DebtAging ORDER BY overdue_days DESC, remaining_amount DESC");
            if (!dt.Columns.Contains("aging_bucket"))
            {
                dt.Columns.Add("aging_bucket", typeof(string));
            }
            foreach (DataRow row in dt.Rows)
            {
                row["aging_bucket"] = UiTheme.GetDebtAgingBucket(DbHelper.SafeInt(row, "overdue_days"));
            }
            return dt;
        }

        public static DataTable LoadVatSalesLedgerTable()
        {
            return DbHelper.QueryTable(
                "SELECT invoice_code, CONVERT(VARCHAR(10), issue_date, 103) AS issue_date_text, issue_date, customer_code, customer_name, period, consumption, water_amount, tax_amount, env_fee_amount, total_amount " +
                "FROM dbo.vw_InvoiceSummary WHERE status <> 'cancelled' ORDER BY issue_date DESC, id DESC");
        }

        public sealed class AquaPrintSource
        {
            public string DocumentName { get; set; }
            public bool Landscape { get; set; }
            public Action BeginPrintAction { get; set; }
            public PrintPageEventHandler PrintPageHandler { get; set; }

            public int PageWidthDisplay { get { return Landscape ? 1169 : 827; } }
            public int PageHeightDisplay { get { return Landscape ? 827 : 1169; } }

            public List<Bitmap> RenderPages(float dpiScale)
            {
                if (dpiScale < 1.0f) dpiScale = 1.5f;
                int wDisp = PageWidthDisplay;
                int hDisp = PageHeightDisplay;
                int bmpW = Math.Max(100, (int)Math.Round(wDisp * dpiScale));
                int bmpH = Math.Max(100, (int)Math.Round(hDisp * dpiScale));

                List<Bitmap> pages = new List<Bitmap>();
                if (PrintPageHandler == null) return pages;

                if (BeginPrintAction != null) BeginPrintAction();

                Rectangle bounds = new Rectangle(0, 0, wDisp, hDisp);
                const int safetyMaxPages = 60;
                for (int i = 0; i < safetyMaxPages; i++)
                {
                    Bitmap bmp = new Bitmap(bmpW, bmpH);
                    bmp.SetResolution(100f, 100f);
                    bool hasMore = false;
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.White);
                        g.PageUnit = GraphicsUnit.Pixel;
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.ScaleTransform(dpiScale, dpiScale);

                        PrintPageEventArgs args = new PrintPageEventArgs(g, bounds, bounds, null);
                        args.HasMorePages = false;
                        PrintPageHandler(this, args);
                        hasMore = args.HasMorePages;
                    }
                    pages.Add(bmp);
                    if (!hasMore) break;
                }
                return pages;
            }

            public PrintDocument ToPrintDocument()
            {
                PrintDocument doc = new PrintDocument();
                if (!string.IsNullOrEmpty(DocumentName)) doc.DocumentName = DocumentName;
                if (Landscape)
                {
                    doc.DefaultPageSettings.Landscape = true;
                }
                if (BeginPrintAction != null)
                {
                    doc.BeginPrint += delegate { BeginPrintAction(); };
                }
                if (PrintPageHandler != null)
                {
                    doc.PrintPage += PrintPageHandler;
                }
                return doc;
            }
        }

        public static bool HasInstalledPrinters()
        {
            try
            {
                return PrinterSettings.InstalledPrinters != null && PrinterSettings.InstalledPrinters.Count > 0;
            }
            catch
            {
                return false;
            }
        }

        public static AquaPrintSource CreateInvoicePrintSource(int invoiceId)
        {
            DataTable dt = LoadInvoicePrintTable(invoiceId);
            if (dt.Rows.Count == 0)
            {
                return null;
            }
            return BuildInvoiceSource(dt);
        }

        public static AquaPrintSource CreateRevenuePrintSource()
        {
            return BuildRevenueReportSource(LoadRevenueReportTable());
        }

        public static AquaPrintSource CreateDebtPrintSource()
        {
            return BuildDebtReportSource(LoadDebtReportTable());
        }

        public static AquaPrintSource CreateVatSalesLedgerSource()
        {
            return BuildVatSalesLedgerSource(LoadVatSalesLedgerTable());
        }

        public static AquaPrintSource CreatePaymentReceiptSource(Payment payment, Invoice invoice)
        {
            return BuildPaymentReceiptSource(payment, invoice);
        }

        public static AquaPrintSource CreateCashReceiptSource(Payment payment, Invoice invoice)
        {
            return BuildCashReceiptSource(payment, invoice);
        }

        public static AquaPrintSource CreateDebtNoticeSource(DebtRow debt, Invoice invoice)
        {
            return BuildDebtNoticeSource(debt, invoice);
        }

        public static AquaPrintSource CreateRegistrationFormSource(Customer customer)
        {
            if (customer == null) return null;
            WaterMeter meter = FindPrimaryMeterForCustomer(customer.Id);
            List<CustomerType> types = AppRepositories.GetCustomerTypes();
            return BuildRegistrationFormSource(customer, meter, types);
        }

        public static AquaPrintSource CreateWaterContractSource(Customer customer)
        {
            if (customer == null) return null;
            WaterMeter meter = FindPrimaryMeterForCustomer(customer.Id);
            return BuildWaterContractSource(customer, meter);
        }

        public static AquaPrintSource CreateReadingBookSource(List<MeterReading> readings)
        {
            return BuildReadingBookSource(readings);
        }

        public static PrintDocument CreateInvoicePrintDocument(int invoiceId)
        {
            AquaPrintSource src = CreateInvoicePrintSource(invoiceId);
            return src != null ? src.ToPrintDocument() : null;
        }

        public static PrintDocument CreateRevenuePrintDocument()
        {
            return CreateRevenuePrintSource().ToPrintDocument();
        }

        public static PrintDocument CreateDebtPrintDocument()
        {
            return CreateDebtPrintSource().ToPrintDocument();
        }

        public static PrintDocument CreateVatSalesLedgerDocument()
        {
            return CreateVatSalesLedgerSource().ToPrintDocument();
        }

        public static PrintDocument CreatePaymentReceiptDocument(Payment payment, Invoice invoice)
        {
            return CreatePaymentReceiptSource(payment, invoice).ToPrintDocument();
        }

        public static PrintDocument CreateCashReceiptDocument(Payment payment, Invoice invoice)
        {
            return CreateCashReceiptSource(payment, invoice).ToPrintDocument();
        }

        public static PrintDocument CreateDebtNoticeDocument(DebtRow debt, Invoice invoice)
        {
            return CreateDebtNoticeSource(debt, invoice).ToPrintDocument();
        }

        public static PrintDocument CreateRegistrationFormDocument(Customer customer)
        {
            AquaPrintSource src = CreateRegistrationFormSource(customer);
            return src != null ? src.ToPrintDocument() : null;
        }

        public static PrintDocument CreateWaterContractDocument(Customer customer)
        {
            AquaPrintSource src = CreateWaterContractSource(customer);
            return src != null ? src.ToPrintDocument() : null;
        }

        public static PrintDocument CreateReadingBookDocument(List<MeterReading> readings)
        {
            return CreateReadingBookSource(readings).ToPrintDocument();
        }

        public static void PreviewInvoice(int invoiceId)
        {
            DataTable dt = LoadInvoicePrintTable(invoiceId);
            if (dt.Rows.Count == 0)
            {
                UiTheme.ShowMessage("Không có dữ liệu chi tiết để in hóa đơn.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (TryOpenCrystalViewer("rptHoaDonNuoc.rpt", dt, "In Phiếu Báo Tiền Nước Nội Bộ"))
            {
                return;
            }

            ShowBuiltInInvoicePreview(dt);
        }

        public static void PreviewRevenueReport()
        {
            DataTable dt = LoadRevenueReportTable();
            if (TryOpenCrystalViewer("rptDoanhThuThang.rpt", dt, "Báo Cáo Doanh Thu Nước Sạch"))
            {
                return;
            }

            ShowPreviewDialog(CreateRevenuePrintSource(), "Báo cáo Tổng hợp Doanh thu & Sản lượng nước - Xem trước bản in", 1120, 760);
        }

        public static void PreviewDebtReport()
        {
            DataTable dt = LoadDebtReportTable();
            if (TryOpenCrystalViewer("rptCongNo.rpt", dt, "Báo Cáo Công Nợ Phải Thu"))
            {
                return;
            }

            ShowPreviewDialog(CreateDebtPrintSource(), "Báo cáo Công nợ phải thu theo tuổi nợ (TK 131) - Xem trước bản in", 1120, 760);
        }

        public static void PreviewVatSalesLedger()
        {
            ShowPreviewDialog(CreateVatSalesLedgerSource(), "Bảng kê chứng từ tiền nước đầu ra (Đối chiếu nội bộ) - Xem trước bản in", 1120, 760);
        }

        public static void PreviewPaymentReceipt(Payment payment)
        {
            if (payment == null) return;
            Invoice inv = AppRepositories.GetInvoiceById(payment.InvoiceId);
            ShowPreviewDialog(CreatePaymentReceiptSource(payment, inv), "Biên lai Thu tiền (Mẫu số 06-TT - TT 99/2025/TT-BTC) - " + payment.TransactionCode, 980, 760);
        }

        public static void PreviewCashReceipt(Payment payment)
        {
            if (payment == null) return;
            Invoice inv = AppRepositories.GetInvoiceById(payment.InvoiceId);
            ShowPreviewDialog(CreateCashReceiptSource(payment, inv), "Phiếu thu (Mẫu số 01-TT - TT 99/2025/TT-BTC) - " + payment.TransactionCode, 980, 760);
        }

        public static void PreviewDebtNotice(DebtRow debt)
        {
            if (debt == null) return;
            Invoice inv = AppRepositories.GetInvoiceById(debt.InvoiceId);
            ShowPreviewDialog(CreateDebtNoticeSource(debt, inv), "Thông báo nợ cước & Giấy báo nợ tiền nước - " + debt.InvoiceCode, 980, 780);
        }

        public static void PreviewReadingBook(List<MeterReading> readings)
        {
            if (readings == null || readings.Count == 0)
            {
                UiTheme.ShowMessage("Không có dữ liệu chỉ số để in sổ ghi chỉ số.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            ShowPreviewDialog(CreateReadingBookSource(readings), "Sổ ghi chỉ số đồng hồ nước - Xem trước bản in", 1120, 760);
        }

        public static void PreviewRegistrationForm(Customer customer)
        {
            if (customer == null) return;
            ShowPreviewDialog(CreateRegistrationFormSource(customer), "Phiếu đăng ký sử dụng nước sạch - " + customer.CustomerCode, 980, 780);
        }

        public static void PreviewWaterContract(Customer customer)
        {
            if (customer == null) return;
            ShowPreviewDialog(CreateWaterContractSource(customer), "Hợp đồng dịch vụ cấp nước - " + customer.CustomerCode, 980, 780);
        }

        public static bool SaveSourcePagesAsPng(AquaPrintSource source, string suggestedFileName)
        {
            if (source == null) return false;
            List<Bitmap> pages = source.RenderPages(1.8f);
            if (pages.Count == 0) return false;

            try
            {
                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Filter = "PNG Image (*.png)|*.png";
                    sfd.Title = "Lưu mẫu chứng từ / báo cáo thành ảnh PNG";
                    sfd.FileName = string.IsNullOrEmpty(suggestedFileName) ? "AquaBill_ChungTu.png" : suggestedFileName;
                    if (sfd.ShowDialog() != DialogResult.OK) return false;

                    string basePath = sfd.FileName;
                    if (pages.Count == 1)
                    {
                        pages[0].Save(basePath, System.Drawing.Imaging.ImageFormat.Png);
                        UiTheme.ShowMessage("Đã lưu chứng từ thành ảnh:\n" + basePath, "Xuất ảnh thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        string dir = Path.GetDirectoryName(basePath);
                        string stem = Path.GetFileNameWithoutExtension(basePath);
                        string ext = Path.GetExtension(basePath);
                        if (string.IsNullOrEmpty(ext)) ext = ".png";
                        for (int i = 0; i < pages.Count; i++)
                        {
                            string pagePath = Path.Combine(dir, string.Format("{0}_Trang{1}{2}", stem, i + 1, ext));
                            pages[i].Save(pagePath, System.Drawing.Imaging.ImageFormat.Png);
                        }
                        UiTheme.ShowMessage(string.Format("Đã lưu {0} trang báo cáo vào thư mục:\n{1}", pages.Count, dir), "Xuất ảnh thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Không thể lưu ảnh: " + ex.Message, "Lỗi xuất ảnh", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally
            {
                foreach (Bitmap bmp in pages)
                {
                    if (bmp != null) bmp.Dispose();
                }
            }
        }

        public static void PrintSourceWithFallback(AquaPrintSource source, string suggestedFileName)
        {
            if (source == null) return;
            if (!HasInstalledPrinters())
            {
                DialogResult ans = UiTheme.ShowMessage(
                    "Máy tính hiện chưa cài đặt máy in nào (kể cả máy in PDF ảo nên không thể gửi lệnh in trực tiếp).\n\nBạn có muốn xuất chứng từ / báo cáo này ra ảnh PNG độ phân giải cao để lưu hoặc gửi in không?",
                    "Chưa có máy in",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information);
                if (ans == DialogResult.Yes)
                {
                    SaveSourcePagesAsPng(source, suggestedFileName);
                }
                return;
            }

            try
            {
                using (PrintDocument doc = source.ToPrintDocument())
                using (PrintDialog dlg = new PrintDialog())
                {
                    dlg.Document = doc;
                    dlg.UseEXDialog = true;
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        doc.Print();
                    }
                }
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Không thể thực hiện in: " + ex.Message, "Lỗi in ấn", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public static void ShowPreviewDialog(AquaPrintSource source, string title, int width, int height)
        {
            if (source == null) return;
            List<Bitmap> pages = source.RenderPages(1.6f);

            using (Form dlg = new Form())
            {
                dlg.Text = string.IsNullOrEmpty(title) ? "Xem trước chứng từ & báo cáo - AquaBill" : title;
                dlg.StartPosition = FormStartPosition.CenterScreen;
                dlg.Size = new Size(Math.Max(820, width), Math.Max(580, height));
                dlg.MinimumSize = new Size(740, 520);
                dlg.BackColor = UiTheme.Background;
                dlg.Font = UiTheme.FontBody;

                Panel topBar = new Panel
                {
                    Dock = DockStyle.Top,
                    Height = 54,
                    BackColor = UiTheme.Surface,
                    Padding = new Padding(14, 9, 14, 9)
                };
                topBar.Paint += delegate(object s, PaintEventArgs pe)
                {
                    using (Pen p = new Pen(UiTheme.Border))
                    {
                        pe.Graphics.DrawLine(p, 0, topBar.Height - 1, topBar.Width, topBar.Height - 1);
                    }
                };

                Label lblPageInfo = new Label
                {
                    Text = string.Format("Tổng số trang: {0} ({1})", pages.Count, source.Landscape ? "Khổ ngang A4" : "Khổ dọc A4"),
                    Font = UiTheme.FontBold,
                    ForeColor = UiTheme.TextPrimary,
                    AutoSize = false,
                    AutoEllipsis = true,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleLeft
                };

                FlowLayoutPanel actions = new FlowLayoutPanel
                {
                    Dock = DockStyle.Right,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    WrapContents = false,
                    FlowDirection = FlowDirection.LeftToRight,
                    BackColor = Color.Transparent
                };

                ComboBox cboScale = new ComboBox();
                cboScale.Items.AddRange(new object[] { "Tự động vừa trang", "100%", "125%", "150%", "75%" });
                cboScale.SelectedIndex = 0;
                int zoomW = Math.Max(212, TextRenderer.MeasureText("Tự động vừa trang", UiTheme.FontBody).Width + 72);
                ErpCard scaleWrap = UiTheme.CreateComboWrapper(cboScale, zoomW, new Padding(0, 0, 10, 0));

                ErpButton btnExportPng = new ErpButton
                {
                    Text = "Lưu ảnh (.png)",
                    Kind = ErpButtonKind.Secondary,
                    Icon = ErpIcon.Invoice,
                    Height = 36,
                    Margin = new Padding(0, 0, 8, 0)
                };
                ErpButton btnPrint = new ErpButton
                {
                    Text = "In chứng từ",
                    Kind = ErpButtonKind.Primary,
                    Icon = ErpIcon.Printer,
                    Height = 36,
                    Margin = new Padding(0, 0, 8, 0)
                };
                ErpButton btnClose = new ErpButton
                {
                    Text = "Đóng",
                    Kind = ErpButtonKind.Secondary,
                    Height = 36,
                    Margin = new Padding(0)
                };

                actions.Controls.Add(scaleWrap);
                actions.Controls.Add(btnExportPng);
                actions.Controls.Add(btnPrint);
                actions.Controls.Add(btnClose);
                topBar.Controls.Add(lblPageInfo);
                topBar.Controls.Add(actions);

                SoftwarePrintPreviewControl viewer = new SoftwarePrintPreviewControl
                {
                    Dock = DockStyle.Fill,
                    AutoZoom = true
                };
                viewer.SetPages(pages);

                cboScale.SelectedIndexChanged += delegate
                {
                    string sel = cboScale.SelectedItem != null ? cboScale.SelectedItem.ToString() : "Tự động vừa trang";
                    if (sel == "100%") { viewer.AutoZoom = false; viewer.Zoom = 1.0; }
                    else if (sel == "125%") { viewer.AutoZoom = false; viewer.Zoom = 1.25; }
                    else if (sel == "150%") { viewer.AutoZoom = false; viewer.Zoom = 1.5; }
                    else if (sel == "75%") { viewer.AutoZoom = false; viewer.Zoom = 0.75; }
                    else { viewer.AutoZoom = true; }
                };
                btnExportPng.Click += delegate { SaveSourcePagesAsPng(source, source.DocumentName); };
                btnPrint.Click += delegate { PrintSourceWithFallback(source, source.DocumentName); };
                btnClose.Click += delegate { dlg.Close(); };

                dlg.Controls.Add(viewer);
                dlg.Controls.Add(topBar);
                dlg.ShowDialog();
            }
        }

        private static WaterMeter FindPrimaryMeterForCustomer(int customerId)
        {
            List<WaterMeter> meters = AppRepositories.GetWaterMeters();
            WaterMeter fallback = null;
            foreach (WaterMeter m in meters)
            {
                if (m.CustomerId != customerId) continue;
                if (string.Equals(m.Status, "active", StringComparison.OrdinalIgnoreCase))
                {
                    return m;
                }
                if (fallback == null) fallback = m;
            }
            return fallback;
        }

        private static bool TryOpenCrystalViewer(string rptFileName, DataTable sourceTable, string dialogTitle)
        {
            string flag = ConfigurationManager.AppSettings["UseCrystalReports"];
            if (!string.Equals(flag, "true", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string folder = ConfigurationManager.AppSettings["CrystalReportFolder"] ?? "Reports";
            string rptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, folder, rptFileName);
            if (!File.Exists(rptPath))
            {
                return false;
            }

            try
            {
                Assembly engineAsm = Assembly.Load("CrystalDecisions.CrystalReports.Engine");
                Assembly formsAsm = Assembly.Load("CrystalDecisions.Windows.Forms");
                Type docType = engineAsm.GetType("CrystalDecisions.CrystalReports.Engine.ReportDocument");
                Type viewerType = formsAsm.GetType("CrystalDecisions.Windows.Forms.CrystalReportViewer");
                if (docType == null || viewerType == null) return false;

                object rptDoc = Activator.CreateInstance(docType);
                try
                {
                    docType.GetMethod("Load", new Type[] { typeof(string) }).Invoke(rptDoc, new object[] { rptPath });
                    docType.GetMethod("SetDataSource", new Type[] { typeof(DataTable) }).Invoke(rptDoc, new object[] { sourceTable });

                    Control viewer = (Control)Activator.CreateInstance(viewerType);
                    viewer.Dock = DockStyle.Fill;
                    viewerType.GetProperty("ReportSource").SetValue(viewer, rptDoc, null);

                    using (Form f = new Form())
                    {
                        f.Text = dialogTitle + " (Crystal Reports 2022)";
                        f.Width = 1080;
                        f.Height = 760;
                        f.StartPosition = FormStartPosition.CenterParent;
                        f.Controls.Add(viewer);
                        f.ShowDialog();
                    }
                    return true;
                }
                finally
                {
                    IDisposable disp = rptDoc as IDisposable;
                    if (disp != null) disp.Dispose();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Crystal Reports fallback: " + ex.Message);
                return false;
            }
        }

        private static string FormatInvoiceSymbol(DateTime issueDate)
        {
            return "NOI-BO";
        }

        // =========================================================================
        // 1. PHIẾU BÁO TIỀN NƯỚC & BẢNG KÊ CHI TIẾT (TÀI LIỆU NỘI BỘ - KHÔNG PHẢI HĐĐT)
        // =========================================================================
        private static AquaPrintSource BuildInvoiceSource(DataTable dt)
        {
            DataRow head = dt.Rows[0];
            SystemSettingsModel cfg = AppRepositories.GetSettings();
            int invoiceId = DbHelper.SafeInt(head, "invoice_id");
            InvoiceExtraMeta meta = LoadInvoiceExtraMeta(invoiceId, cfg);

            AquaPrintSource doc = new AquaPrintSource
            {
                DocumentName = "PhieuBaoTienNuoc_" + DbHelper.SafeString(head, "invoice_code"),
                Landscape = false
            };
            doc.PrintPageHandler = delegate(object sender, PrintPageEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                using (Font titleFont = new Font("Segoe UI", 14.0f, FontStyle.Bold))
                using (Font h2Font = new Font("Segoe UI", 10.5f, FontStyle.Bold))
                using (Font bodyFont = new Font("Segoe UI", 9.5f, FontStyle.Regular))
                using (Font smallFont = new Font("Segoe UI", 8.5f, FontStyle.Regular))
                using (Font italicFont = new Font("Segoe UI", 9f, FontStyle.Italic))
                using (Font boldFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                using (Brush dark = new SolidBrush(UiTheme.TextPrimary))
                using (Brush primary = new SolidBrush(UiTheme.Primary))
                using (Brush primaryDark = new SolidBrush(UiTheme.PrimaryDark))
                using (Brush danger = new SolidBrush(UiTheme.Danger))
                using (Brush success = new SolidBrush(UiTheme.Success))
                using (Brush muted = new SolidBrush(UiTheme.TextSecondary))
                using (Brush headerFill = new SolidBrush(UiTheme.SurfaceTint))
                using (Brush totalFill = new SolidBrush(UiTheme.SurfaceTintSoft))
                using (Brush warnFill = new SolidBrush(Color.FromArgb(255, 251, 235)))
                using (Pen outerPen = new Pen(UiTheme.Primary, 1.5f))
                using (Pen linePen = new Pen(UiTheme.BorderStrong, 1f))
                using (Pen warnPen = new Pen(Color.FromArgb(217, 119, 6), 1.2f))
                using (StringFormat centerFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                using (StringFormat leftCenterFmt = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
                using (StringFormat rightCenterFmt = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
                {
                    float x = 44f;
                    float y = 40f;
                    float right = e.PageBounds.Width - 44f;
                    float width = Math.Max(480f, right - x);
                    float pageBottom = e.PageBounds.Height - 40f;

                    g.DrawRectangle(outerPen, x, y, width, pageBottom - y);

                    float pad = 14f;
                    float innerX = x + pad;
                    float innerW = width - pad * 2f;
                    float cy = y + 14f;

                    DateTime issueDate = DbHelper.SafeDate(head, "issue_date");
                    if (issueDate == DateTime.MinValue) issueDate = DateTime.Now;
                    DateTime? dueDate = DbHelper.SafeNullableDate(head, "due_date");
                    string invCode = DbHelper.SafeString(head, "invoice_code");

                    // Logo giọt nước + thông tin đơn vị cấp nước
                    RectangleF logoBox = new RectangleF(innerX, cy + 2f, 44f, 44f);
                    using (GraphicsPath gp = VectorIcons.CreateRoundRect(logoBox, 10f))
                    using (LinearGradientBrush lbr = new LinearGradientBrush(logoBox, UiTheme.Primary, UiTheme.Accent, 45f))
                    {
                        g.FillPath(lbr, gp);
                    }
                    VectorIcons.Draw(g, ErpIcon.Drop, new RectangleF(logoBox.X + 10f, logoBox.Y + 10f, 24f, 24f), Color.White, 2f);

                    float centerBlockX = innerX + 52f;
                    float rightBoxW = 204f;
                    float centerBlockW = innerW - 52f - rightBoxW - 10f;

                    g.DrawString(cfg.CompanyName.ToUpperInvariant(), h2Font, primaryDark, new RectangleF(centerBlockX, cy, centerBlockW, 20f));
                    g.DrawString(string.Format("Địa chỉ: {0}", cfg.Address), smallFont, muted, new RectangleF(centerBlockX, cy + 20f, centerBlockW, 18f));
                    g.DrawString(string.Format("MST: {0}   |   Tổng đài CSKH: {1}", cfg.TaxCode, cfg.Hotline), smallFont, muted, new RectangleF(centerBlockX, cy + 36f, centerBlockW, 18f));

                    // Khung chứng từ nội bộ
                    float rBoxX = innerX + innerW - rightBoxW;
                    g.FillRectangle(totalFill, rBoxX, cy, rightBoxW, 74f);
                    g.DrawRectangle(linePen, rBoxX, cy, rightBoxW, 74f);
                    g.DrawString("TÀI LIỆU NỘI BỘ", smallFont, danger, rBoxX + 8f, cy + 6f);
                    g.DrawString("Loại: Phiếu báo tiền nước", boldFont, dark, rBoxX + 8f, cy + 22f);
                    g.DrawString(string.Format("Số phiếu: {0}", invCode), boldFont, primaryDark, rBoxX + 8f, cy + 38f);
                    g.DrawString(string.Format("Mã KH: {0}", DbHelper.SafeString(head, "customer_code")), smallFont, muted, rBoxX + 8f, cy + 54f);

                    cy += 64f;
                    g.DrawString("PHIẾU BÁO TIỀN NƯỚC & BẢNG KÊ CHI TIẾT", titleFont, primaryDark, new RectangleF(innerX, cy, innerW - rightBoxW - 10f, 26f), centerFmt);
                    cy += 24f;
                    g.DrawString("(Tài liệu nội bộ – KHÔNG PHẢI HÓA ĐƠN ĐIỆN TỬ GTGT HỢP PHÁP)", italicFont, danger, new RectangleF(innerX, cy, innerW - rightBoxW - 10f, 18f), centerFmt);
                    cy += 18f;
                    g.DrawString(string.Format("Ngày {0:dd} tháng {0:MM} năm {0:yyyy}", issueDate), italicFont, dark, new RectangleF(innerX, cy, innerW, 18f), centerFmt);
                    cy += 24f;

                    // Khối Thông tin khách hàng
                    string taxOrCid = !string.IsNullOrWhiteSpace(DbHelper.SafeString(head, "customer_tax_code"))
                        ? ("MST KH: " + DbHelper.SafeString(head, "customer_tax_code"))
                        : (!string.IsNullOrWhiteSpace(DbHelper.SafeString(head, "customer_citizen_id"))
                            ? ("CCCD: " + DbHelper.SafeString(head, "customer_citizen_id"))
                            : "MST/CCCD: (Chưa cập nhật)");
                    float custBoxH = 78f;
                    g.DrawRectangle(linePen, innerX, cy, innerW, custBoxH);
                    g.DrawString(string.Format("Khách hàng / Đơn vị: {0}", DbHelper.SafeString(head, "customer_name")), boldFont, dark, innerX + 10f, cy + 7f);
                    g.DrawString(string.Format("Nhóm: {0}  |  {1}", DbHelper.SafeString(head, "customer_type_name"), taxOrCid), bodyFont, primaryDark, innerX + innerW * 0.50f, cy + 7f);
                    g.DrawString(string.Format("Địa chỉ sử dụng nước: {0}", DbHelper.SafeString(head, "customer_address")), bodyFont, dark, new RectangleF(innerX + 10f, cy + 28f, innerW - 20f, 20f));
                    g.DrawString(string.Format("Điện thoại: {0}     |     Biểu giá áp dụng: {1} ({2})",
                        DbHelper.SafeString(head, "customer_phone"),
                        DbHelper.SafeString(head, "tariff_code"),
                        DbHelper.SafeString(head, "tariff_name")), smallFont, muted, innerX + 10f, cy + 52f);
                    cy += custBoxH + 8f;

                    // Bảng chỉ số tiêu thụ
                    float[] meterCols = { innerW * 0.16f, innerW * 0.14f, innerW * 0.17f, innerW * 0.17f, innerW * 0.18f, innerW * 0.18f };
                    string[] meterHdrs = { "Mã đồng hồ", "Kỳ cước", "Chỉ số cũ (m³)", "Chỉ số mới (m³)", "Tiêu thụ (m³)", "Hạn thanh toán" };
                    string[] meterVals = {
                        meta.MeterCode,
                        DbHelper.SafeString(head, "period"),
                        string.Format("{0:#,##0.##}", DbHelper.SafeDecimal(head, "previous_reading")),
                        string.Format("{0:#,##0.##}", DbHelper.SafeDecimal(head, "current_reading")),
                        string.Format("{0:#,##0.##}", DbHelper.SafeDecimal(head, "consumption")),
                        dueDate.HasValue ? dueDate.Value.ToString("dd/MM/yyyy") : "-"
                    };
                    float mx = innerX;
                    g.FillRectangle(headerFill, innerX, cy, innerW, 24f);
                    for (int c = 0; c < meterCols.Length; c++)
                    {
                        g.DrawRectangle(linePen, mx, cy, meterCols[c], 24f);
                        g.DrawRectangle(linePen, mx, cy + 24f, meterCols[c], 24f);
                        g.DrawString(meterHdrs[c], smallFont, primaryDark, new RectangleF(mx + 4f, cy, meterCols[c] - 8f, 24f), centerFmt);
                        g.DrawString(meterVals[c], c == 4 ? boldFont : bodyFont, c == 4 ? primary : dark, new RectangleF(mx + 4f, cy + 24f, meterCols[c] - 8f, 24f), centerFmt);
                        mx += meterCols[c];
                    }
                    cy += 56f;

                    // Bảng chi tiết tiền nước theo bậc lũy tiến
                    float[] tierCols = { innerW * 0.08f, innerW * 0.36f, innerW * 0.10f, innerW * 0.14f, innerW * 0.15f, innerW * 0.17f };
                    string[] tierHdrs = { "STT", "Mức tiêu thụ (Bậc giá lũy tiến)", "ĐVT", "Sản lượng", "Đơn giá (đ)", "Thành tiền (đ)" };
                    float tx = innerX;
                    g.FillRectangle(headerFill, innerX, cy, innerW, 26f);
                    for (int c = 0; c < tierCols.Length; c++)
                    {
                        g.DrawRectangle(linePen, tx, cy, tierCols[c], 26f);
                        g.DrawString(tierHdrs[c], boldFont, primaryDark, new RectangleF(tx + 4f, cy, tierCols[c] - 8f, 26f), centerFmt);
                        tx += tierCols[c];
                    }
                    cy += 26f;

                    int stt = 1;
                    foreach (DataRow row in dt.Rows)
                    {
                        float rowH = 25f;
                        tx = innerX;
                        int tierOrd = DbHelper.SafeInt(row, "tier_order");
                        string tierDesc = tierOrd > 0
                            ? string.Format("Bậc {0}: {1}", tierOrd, DbHelper.SafeString(row, "range_label"))
                            : "Không phát sinh tiêu thụ (0 m³)";
                        string[] vals = {
                            stt.ToString(),
                            tierDesc,
                            "m³",
                            string.Format("{0:#,##0.##}", DbHelper.SafeDecimal(row, "quantity")),
                            string.Format("{0:#,##0.##}", DbHelper.SafeDecimal(row, "unit_price")),
                            string.Format("{0:#,##0}", DbHelper.SafeDecimal(row, "tier_amount"))
                        };
                        StringAlignment[] aligns = {
                            StringAlignment.Center, StringAlignment.Near, StringAlignment.Center,
                            StringAlignment.Far, StringAlignment.Far, StringAlignment.Far
                        };
                        for (int c = 0; c < tierCols.Length; c++)
                        {
                            g.DrawRectangle(linePen, tx, cy, tierCols[c], rowH);
                            StringFormat fmt = aligns[c] == StringAlignment.Center ? centerFmt : (aligns[c] == StringAlignment.Far ? rightCenterFmt : leftCenterFmt);
                            g.DrawString(vals[c], c == 5 ? boldFont : bodyFont, dark, new RectangleF(tx + 6f, cy, tierCols[c] - 12f, rowH), fmt);
                            tx += tierCols[c];
                        }
                        cy += rowH;
                        stt++;
                    }

                    // Khối tổng hợp tiền thuế, phí BVMT (theo cấu hình biểu giá đã duyệt) và tổng thanh toán
                    float leftInfoW = innerW * 0.44f;
                    float labelColW = innerW * 0.39f;
                    float valColW = innerW - leftInfoW - labelColW;

                    decimal waterAmount = DbHelper.SafeDecimal(head, "water_amount");
                    decimal taxAmount = DbHelper.SafeDecimal(head, "tax_amount");
                    decimal envFeeAmount = DbHelper.SafeDecimal(head, "env_fee_amount");
                    decimal totalAmount = DbHelper.SafeDecimal(head, "total_amount");
                    decimal paidAmount = DbHelper.SafeDecimal(head, "paid_amount");
                    decimal remainingAmount = DbHelper.SafeDecimal(head, "remaining_amount");

                    string[] sumLabels = {
                        "Cộng tiền nước sạch (chưa thuế GTGT):",
                        string.Format("Thuế suất GTGT ({0:0.##}%) – Tiền thuế GTGT:", meta.TaxRate * 100m),
                        string.Format("Phí BVMT nước thải ({0:0.##}% theo biểu giá):", meta.EnvFeeRate * 100m),
                        "TỔNG CỘNG TIỀN THANH TOÁN:"
                    };
                    string[] sumVals = {
                        string.Format("{0:N0} đ", waterAmount),
                        string.Format("{0:N0} đ", taxAmount),
                        string.Format("{0:N0} đ", envFeeAmount),
                        string.Format("{0:N0} đ", totalAmount)
                    };

                    float sumStartY = cy;
                    for (int r = 0; r < sumLabels.Length; r++)
                    {
                        float rh = (r == 3) ? 28f : 23f;
                        if (r == 3)
                        {
                            g.FillRectangle(headerFill, innerX + leftInfoW, cy, labelColW + valColW, rh);
                        }
                        g.DrawRectangle(linePen, innerX + leftInfoW, cy, labelColW, rh);
                        g.DrawRectangle(linePen, innerX + leftInfoW + labelColW, cy, valColW, rh);
                        g.DrawString(sumLabels[r], r == 3 ? boldFont : bodyFont, r == 3 ? primaryDark : dark,
                            new RectangleF(innerX + leftInfoW + 8f, cy, labelColW - 14f, rh), leftCenterFmt);
                        g.DrawString(sumVals[r], r == 3 ? h2Font : boldFont, r == 3 ? primaryDark : dark,
                            new RectangleF(innerX + leftInfoW + labelColW + 6f, cy, valColW - 14f, rh), rightCenterFmt);
                        cy += rh;
                    }

                    // Ô trái song song phần tổng tiền: Trạng thái & Thanh toán
                    float sumBoxH = cy - sumStartY;
                    g.DrawRectangle(linePen, innerX, sumStartY, leftInfoW, sumBoxH);
                    g.DrawString(string.Format("Trạng thái: {0}", UiTheme.TranslateInvoiceStatus(DbHelper.SafeString(head, "status"))),
                        boldFont, primaryDark, innerX + 10f, sumStartY + 10f);
                    g.DrawString(string.Format("Đã thanh toán: {0:N0} đ", paidAmount), bodyFont, dark, innerX + 10f, sumStartY + 34f);
                    g.DrawString(string.Format("Số tiền còn nợ: {0:N0} đ", remainingAmount),
                        boldFont, remainingAmount > 0m ? danger : success, innerX + 10f, sumStartY + 56f);

                    // Dòng số tiền bằng chữ
                    g.FillRectangle(totalFill, innerX, cy, innerW, 28f);
                    g.DrawRectangle(linePen, innerX, cy, innerW, 28f);
                    g.DrawString(string.Format("Số tiền viết bằng chữ: {0}", UiTheme.FormatMoneyInWords(totalAmount)),
                        italicFont, primaryDark, new RectangleF(innerX + 10f, cy, innerW - 20f, 28f), leftCenterFmt);
                    cy += 42f;

                    // Khung xác nhận nội bộ (KHÔNG hiển thị dấu ký số giả)
                    float leftSigW = innerW * 0.45f;
                    g.DrawString("NGƯỜI NHẬN / KHÁCH HÀNG", boldFont, dark, new RectangleF(innerX, cy, leftSigW, 20f), centerFmt);
                    g.DrawString("(Ký, ghi rõ họ tên khi đối chiếu)", italicFont, muted, new RectangleF(innerX, cy + 20f, leftSigW, 18f), centerFmt);

                    float signBoxW = innerW * 0.50f;
                    float signBoxX = innerX + innerW - signBoxW;
                    g.DrawString("ĐƠN VỊ CẤP NƯỚC / NGƯỜI LẬP PHIẾU", boldFont, dark, new RectangleF(signBoxX, cy, signBoxW, 20f), centerFmt);
                    g.FillRectangle(warnFill, signBoxX, cy + 24f, signBoxW, 64f);
                    g.DrawRectangle(warnPen, signBoxX, cy + 24f, signBoxW, 64f);
                    g.DrawString("PHIẾU BÁO NỘI BỘ (CHƯA KÝ SỐ HĐĐT)", boldFont, danger, signBoxX + 12f, cy + 31f);
                    g.DrawString("Chứng từ này chỉ phục vụ thông báo & đối chiếu thu nội bộ.", smallFont, dark, new RectangleF(signBoxX + 12f, cy + 49f, signBoxW - 24f, 18f));
                    g.DrawString("Chưa tích hợp nhà cung cấp HĐĐT theo NĐ 70/2025/NĐ-CP.", smallFont, muted, new RectangleF(signBoxX + 12f, cy + 66f, signBoxW - 24f, 18f));

                    g.DrawString("Lưu ý: Thuế GTGT (5% theo Luật 48/2024/QH15) & phí BVMT theo từng đối tượng cần Kế toán đơn vị phê duyệt chính thức.",
                        smallFont, muted, new RectangleF(innerX, pageBottom - 26f, innerW, 18f), centerFmt);
                }
                e.HasMorePages = false;
            };
            return doc;
        }

        // =========================================================================
        // 2. BÁO CÁO DOANH THU & SẢN LƯỢNG (CHUẨN BCTC - THÔNG TƯ 99/2025/TT-BTC)
        // =========================================================================
        private static AquaPrintSource BuildRevenueReportSource(DataTable dt)
        {
            ReportColumnSpec[] cols = new ReportColumnSpec[]
            {
                new ReportColumnSpec("stt", "STT", 42f, StringAlignment.Center, false, false),
                new ReportColumnSpec("period", "Kỳ", 64f, StringAlignment.Center, false, false),
                new ReportColumnSpec("customer_type_name", "Nhóm khách hàng", 155f, StringAlignment.Near, false, false),
                new ReportColumnSpec("invoice_count", "Số HĐ", 54f, StringAlignment.Far, true, true),
                new ReportColumnSpec("total_consumption", "Sản lượng (m³)", 88f, StringAlignment.Far, true, true),
                new ReportColumnSpec("total_water_amount", "Tiền nước (đ)", 96f, StringAlignment.Far, true, true),
                new ReportColumnSpec("total_tax_amount", "VAT 5% (đ)", 82f, StringAlignment.Far, true, true),
                new ReportColumnSpec("total_env_fee_amount", "Phí BVMT (đ)", 86f, StringAlignment.Far, true, true),
                new ReportColumnSpec("total_billed", "Phải thu (đ)", 98f, StringAlignment.Far, true, true),
                new ReportColumnSpec("total_collected", "Đã thu (đ)", 96f, StringAlignment.Far, true, true),
                new ReportColumnSpec("total_outstanding", "Còn nợ (đ)", 96f, StringAlignment.Far, true, true)
            };
            return BuildStructuredLedgerSource(
                dt,
                cols,
                "BÁO CÁO TỔNG HỢP DOANH THU & SẢN LƯỢNG NƯỚC SẠCH",
                "Đơn vị tính: Đồng Việt Nam (VNĐ), m³",
                "Báo cáo quản trị doanh thu",
                "(Tham chiếu Thông tư số 99/2025/TT-BTC ngày 27/10/2025 của Bộ Tài chính)",
                "Người lập biểu",
                "Kế toán trưởng",
                "Giám đốc",
                string.Empty);
        }

        // =========================================================================
        // 3. BÁO CÁO CÔNG NỢ PHẢI THU THEO TUỔI NỢ (TK 131 - MẪU S31-DN TT 99/2025/TT-BTC)
        // =========================================================================
        private static AquaPrintSource BuildDebtReportSource(DataTable dt)
        {
            ReportColumnSpec[] cols = new ReportColumnSpec[]
            {
                new ReportColumnSpec("stt", "STT", 42f, StringAlignment.Center, false, false),
                new ReportColumnSpec("invoice_code", "Mã hóa đơn", 104f, StringAlignment.Center, false, false),
                new ReportColumnSpec("customer_code", "Mã KH", 64f, StringAlignment.Center, false, false),
                new ReportColumnSpec("customer_name", "Tên khách hàng (TK 131)", 168f, StringAlignment.Near, false, false),
                new ReportColumnSpec("period", "Kỳ HĐ", 62f, StringAlignment.Center, false, false),
                new ReportColumnSpec("total_amount", "Phải thu (đ)", 94f, StringAlignment.Far, true, true),
                new ReportColumnSpec("paid_amount", "Đã thu (đ)", 88f, StringAlignment.Far, true, true),
                new ReportColumnSpec("remaining_amount", "Còn nợ (đ)", 94f, StringAlignment.Far, true, true),
                new ReportColumnSpec("overdue_days", "Quá hạn (ngày)", 80f, StringAlignment.Far, true, false),
                new ReportColumnSpec("aging_bucket", "Nhóm tuổi nợ", 104f, StringAlignment.Center, false, false)
            };
            return BuildStructuredLedgerSource(
                dt,
                cols,
                "BÁO CÁO TỔNG HỢP CÔNG NỢ PHẢI THU KHÁCH HÀNG THEO TUỔI NỢ",
                "Theo dõi chi tiết tài khoản 131 – Phải thu của khách hàng",
                "Mẫu số: S31-DN (Tham chiếu TK 131)",
                "(Ban hành theo Thông tư số 99/2025/TT-BTC ngày 27/10/2025 của Bộ Tài chính)",
                "Người lập biểu",
                "Kế toán trưởng",
                "Giám đốc",
                string.Empty);
        }

        // =========================================================================
        // 4. BẢNG KÊ CHỨNG TỪ TÍNH TIỀN NƯỚC (ĐỐI CHIẾU NỘI BỘ - KHÔNG THAY THẾ BẢNG KÊ THUẾ)
        // =========================================================================
        private static AquaPrintSource BuildVatSalesLedgerSource(DataTable dt)
        {
            if (!dt.Columns.Contains("invoice_symbol"))
            {
                dt.Columns.Add("invoice_symbol", typeof(string));
                foreach (DataRow r in dt.Rows)
                {
                    DateTime d = DbHelper.SafeDate(r, "issue_date");
                    if (d == DateTime.MinValue) d = DateTime.Now;
                    r["invoice_symbol"] = FormatInvoiceSymbol(d);
                }
            }

            ReportColumnSpec[] cols = new ReportColumnSpec[]
            {
                new ReportColumnSpec("stt", "STT", 40f, StringAlignment.Center, false, false),
                new ReportColumnSpec("invoice_symbol", "Phân loại", 76f, StringAlignment.Center, false, false),
                new ReportColumnSpec("invoice_code", "Số chứng từ", 110f, StringAlignment.Center, false, false),
                new ReportColumnSpec("issue_date_text", "Ngày lập", 78f, StringAlignment.Center, false, false),
                new ReportColumnSpec("customer_name", "Tên khách hàng", 164f, StringAlignment.Near, false, false),
                new ReportColumnSpec("period", "Kỳ", 58f, StringAlignment.Center, false, false),
                new ReportColumnSpec("consumption", "SL (m³)", 68f, StringAlignment.Far, true, true),
                new ReportColumnSpec("water_amount", "Tiền nước chưa thuế", 104f, StringAlignment.Far, true, true),
                new ReportColumnSpec("tax_amount", "Thuế GTGT (5%)", 90f, StringAlignment.Far, true, true),
                new ReportColumnSpec("env_fee_amount", "Phí BVMT", 84f, StringAlignment.Far, true, true),
                new ReportColumnSpec("total_amount", "Tổng thanh toán", 104f, StringAlignment.Far, true, true)
            };
            return BuildStructuredLedgerSource(
                dt,
                cols,
                "BẢNG KÊ CHỨNG TỪ TÍNH TIỀN NƯỚC ĐẦU RA (ĐỐI CHIẾU NỘI BỘ)",
                "Tổng hợp phiếu báo tiền nước phát sinh trong hệ thống (không thay thế bảng kê thuế từ hệ thống HĐĐT)",
                "BẢNG KÊ NỘI BỘ",
                "(Đối chiếu nội bộ; phát hành HĐĐT cần tích hợp nhà cung cấp theo NĐ 70/2025/NĐ-CP)",
                "Người lập bảng kê",
                "Kế toán trưởng",
                "Người đại diện theo pháp luật",
                "Ghi chú: Thuế GTGT 5% (Luật 48/2024/QH15) & phí BVMT nước thải sinh hoạt (NĐ 53/2020/NĐ-CP) cần đối chiếu quyết định của HĐND tỉnh và Kế toán trưởng.");
        }

        // =========================================================================
        // 5. SỔ GHI CHỈ SỐ ĐỒNG HỒ NƯỚC (CHUẨN MẪU THỰC TẾ ẢNH 5)
        // =========================================================================
        private static AquaPrintSource BuildReadingBookSource(List<MeterReading> readings)
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("customer_code", typeof(string));
            dt.Columns.Add("customer_name", typeof(string));
            dt.Columns.Add("customer_address", typeof(string));
            dt.Columns.Add("meter_code", typeof(string));
            dt.Columns.Add("period", typeof(string));
            dt.Columns.Add("prev_reading", typeof(decimal));
            dt.Columns.Add("curr_reading", typeof(decimal));
            dt.Columns.Add("consumption", typeof(decimal));
            dt.Columns.Add("note_status", typeof(string));

            Dictionary<int, Customer> customerMap = new Dictionary<int, Customer>();
            try
            {
                foreach (Customer c in AppRepositories.GetCustomers())
                {
                    if (!customerMap.ContainsKey(c.Id))
                    {
                        customerMap[c.Id] = c;
                    }
                }
            }
            catch
            {
            }

            string periodLabel = "Tất cả kỳ";
            string staffLabel = "Tổ ghi chỉ số";
            if (readings != null && readings.Count > 0)
            {
                HashSet<string> periods = new HashSet<string>();
                HashSet<string> staffs = new HashSet<string>();
                foreach (MeterReading r in readings)
                {
                    if (!string.IsNullOrEmpty(r.Period)) periods.Add(r.Period);
                    if (!string.IsNullOrEmpty(r.StaffName)) staffs.Add(r.StaffName);

                    Customer cust;
                    customerMap.TryGetValue(r.CustomerId, out cust);
                    string cCode = cust != null ? cust.CustomerCode : ("KH-" + r.CustomerId);
                    string cAddr = cust != null && !string.IsNullOrEmpty(cust.Address) ? cust.Address : "-";
                    string noteTxt = UiTheme.TranslateReadingType(r.ReadingType) + " (" + (r.Invoiced ? "Đã lập HĐ" : "Chờ lập HĐ") + ")";

                    dt.Rows.Add(
                        cCode,
                        r.CustomerName ?? string.Empty,
                        cAddr,
                        r.MeterCode ?? string.Empty,
                        r.Period ?? string.Empty,
                        r.PreviousReading,
                        r.CurrentReading,
                        r.Consumption,
                        noteTxt);
                }
                if (periods.Count == 1)
                {
                    foreach (string p in periods) periodLabel = p;
                }
                if (staffs.Count == 1)
                {
                    foreach (string s in staffs) staffLabel = s;
                }
            }

            ReportColumnSpec[] cols = new ReportColumnSpec[]
            {
                new ReportColumnSpec("stt", "STT", 40f, StringAlignment.Center, false, false),
                new ReportColumnSpec("customer_code", "Mã KH", 64f, StringAlignment.Center, false, false),
                new ReportColumnSpec("customer_name", "Họ tên khách hàng", 145f, StringAlignment.Near, false, false),
                new ReportColumnSpec("customer_address", "Địa chỉ sử dụng nước", 175f, StringAlignment.Near, false, false),
                new ReportColumnSpec("meter_code", "Mã ĐH", 74f, StringAlignment.Center, false, false),
                new ReportColumnSpec("period", "Kỳ", 58f, StringAlignment.Center, false, false),
                new ReportColumnSpec("prev_reading", "CS kỳ trước (m³)", 88f, StringAlignment.Far, true, false),
                new ReportColumnSpec("curr_reading", "CS kỳ này (m³)", 86f, StringAlignment.Far, true, false),
                new ReportColumnSpec("consumption", "Tiêu thụ (m³)", 84f, StringAlignment.Far, true, true),
                new ReportColumnSpec("note_status", "Ghi chú / Trạng thái", 150f, StringAlignment.Near, false, false)
            };

            string subtitle = string.Format("Kỳ ghi chỉ số: {0}   |   Tuyến đọc: Toàn tuyến cấp nước   |   Nhân viên ghi: {1}", periodLabel, staffLabel);
            return BuildStructuredLedgerSource(
                dt,
                cols,
                "SỔ GHI CHỈ SỐ ĐỒNG HỒ NƯỚC",
                subtitle,
                "Biểu mẫu nghiệp vụ ghi chỉ số",
                "(Theo kỳ ghi chỉ số định kỳ)",
                "Nhân viên ghi chỉ số",
                "Đại diện khách hàng (nếu có)",
                "Tổ trưởng / Kiểm soát",
                "Ghi chú: Lượng tiêu thụ = Chỉ số kỳ này − Chỉ số kỳ trước (hoặc tính theo quy tắc quay vòng / thay đồng hồ).");
        }

        // =========================================================================
        // 6. PHIẾU ĐĂNG KÝ SỬ DỤNG NƯỚC SẠCH
        // =========================================================================
        private static AquaPrintSource BuildRegistrationFormSource(Customer customer, WaterMeter meter, List<CustomerType> customerTypes)
        {
            SystemSettingsModel cfg = AppRepositories.GetSettings();
            AquaPrintSource doc = new AquaPrintSource
            {
                DocumentName = "PhieuDangKyNuoc_" + customer.CustomerCode,
                Landscape = false
            };
            doc.PrintPageHandler = delegate(object sender, PrintPageEventArgs e)
            {
                Graphics g = e.Graphics;
                using (Font titleFont = new Font("Segoe UI", 14.5f, FontStyle.Bold))
                using (Font subFont = new Font("Segoe UI", 10f, FontStyle.Bold))
                using (Font bodyFont = new Font("Segoe UI", 9.8f, FontStyle.Regular))
                using (Font smallFont = new Font("Segoe UI", 8.8f, FontStyle.Regular))
                using (Font italicFont = new Font("Segoe UI", 9.2f, FontStyle.Italic))
                using (Brush dark = new SolidBrush(UiTheme.TextPrimary))
                using (Brush primary = new SolidBrush(UiTheme.Primary))
                using (Brush primaryDark = new SolidBrush(UiTheme.PrimaryDark))
                using (Brush muted = new SolidBrush(UiTheme.TextSecondary))
                using (Brush boxFill = new SolidBrush(UiTheme.SurfaceTintSoft))
                using (Pen linePen = new Pen(UiTheme.BorderStrong))
                using (Pen boxPen = new Pen(UiTheme.PrimaryDark, 1.2f))
                using (StringFormat centerFmt = new StringFormat { Alignment = StringAlignment.Center })
                {
                    float x = 52f;
                    float y = 42f;
                    float right = e.PageBounds.Width - 52f;
                    float width = Math.Max(420f, right - x);

                    g.DrawString(cfg.CompanyName.ToUpperInvariant(), subFont, primaryDark, new RectangleF(x, y, width * 0.48f, 36f));
                    g.DrawString("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM\nĐộc lập – Tự do – Hạnh phúc", subFont, dark, new RectangleF(x + width * 0.48f, y, width * 0.52f, 38f), centerFmt);
                    y += 42f;

                    g.DrawString(string.Format("MST: {0}  |  Tổng đài: {1}", cfg.TaxCode, cfg.Hotline), smallFont, muted, x, y);
                    g.DrawString("Mẫu: BM.KT.03.01 (NĐ 117/2007 & Luật 19/2023)", smallFont, muted, new RectangleF(x + width * 0.48f, y, width * 0.52f, 20f), centerFmt);
                    y += 22f;
                    g.DrawString(string.Format("Ngày tiếp nhận: {0:dd/MM/yyyy}   |   Mã khách hàng: {1}", customer.RegisteredAt, customer.CustomerCode), bodyFont, dark, x, y);
                    y += 22f;
                    g.DrawLine(linePen, x, y, right, y);
                    y += 16f;

                    g.DrawString("PHIẾU ĐĂNG KÝ SỬ DỤNG NƯỚC SẠCH", titleFont, primary, new RectangleF(x, y, width, 26f), centerFmt);
                    y += 28f;
                    g.DrawString(string.Format("Kính gửi: {0}", cfg.CompanyName), subFont, dark, new RectangleF(x, y, width, 22f), centerFmt);
                    y += 28f;

                    g.DrawString(string.Format("1. Họ tên chủ hộ / Tên đơn vị đăng ký: {0}", customer.FullName), bodyFont, dark, new RectangleF(x, y, width, 22f));
                    y += 22f;
                    g.DrawString(string.Format("2. Điện thoại liên hệ: {0}     |     Email: {1}",
                        customer.Phone ?? string.Empty,
                        string.IsNullOrWhiteSpace(customer.Email) ? "(Chưa cung cấp)" : customer.Email), bodyFont, dark, new RectangleF(x, y, width, 22f));
                    y += 22f;
                    g.DrawString(string.Format("3. Địa chỉ lắp đặt & sử dụng nước: {0}", customer.Address), bodyFont, dark, new RectangleF(x, y, width, 34f));
                    y += 36f;

                    g.DrawString("4. Đối tượng đăng ký sử dụng nước (đánh dấu nhóm áp giá tương ứng):", subFont, dark, x, y);
                    y += 22f;
                    if (customerTypes != null && customerTypes.Count > 0)
                    {
                        foreach (CustomerType ct in customerTypes)
                        {
                            bool checkedItem = (ct.Id == customer.CustomerTypeId);
                            RectangleF cbRect = new RectangleF(x + 18f, y + 3f, 14f, 14f);
                            g.DrawRectangle(boxPen, cbRect.X, cbRect.Y, cbRect.Width, cbRect.Height);
                            if (checkedItem)
                            {
                                g.DrawString("✓", subFont, primary, cbRect.X - 1f, cbRect.Y - 3f);
                            }
                            string label = string.Format("{0} ({1})", ct.Name, ct.Code);
                            g.DrawString(label, checkedItem ? subFont : bodyFont, dark, x + 42f, y);
                            y += 22f;
                        }
                    }
                    else
                    {
                        g.DrawString("• Nhóm đối tượng: " + customer.CustomerTypeName, bodyFont, dark, x + 18f, y);
                        y += 22f;
                    }

                    y += 6f;
                    g.DrawString("Tôi / Đơn vị cam kết sử dụng nước đúng mục đích, bảo vệ đồng hồ đo nước, thực hiện đúng quy định tại Nghị định 117/2007/NĐ-CP và thanh toán tiền nước đầy đủ, đúng kỳ hạn.",
                        italicFont, dark, new RectangleF(x, y, width, 36f));
                    y += 40f;

                    g.DrawString(string.Format("Ngày {0:dd} tháng {0:MM} năm {0:yyyy}", customer.RegisteredAt),
                        italicFont, muted, new RectangleF(x + width * 0.5f, y, width * 0.5f, 20f), centerFmt);
                    y += 20f;
                    g.DrawString("XÁC NHẬN ĐỊA PHƯƠNG / TỔ DP", subFont, dark, new RectangleF(x + 10f, y, width * 0.45f, 22f), centerFmt);
                    g.DrawString("NGƯỜI ĐĂNG KÝ", subFont, dark, new RectangleF(x + width * 0.5f, y, width * 0.5f, 22f), centerFmt);
                    y += 20f;
                    g.DrawString("(Nếu là hộ mới tách/chưa có sổ)", italicFont, muted, new RectangleF(x + 10f, y, width * 0.45f, 18f), centerFmt);
                    g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(x + width * 0.5f, y, width * 0.5f, 18f), centerFmt);
                    y += 42f;
                    g.DrawString(customer.FullName, subFont, dark, new RectangleF(x + width * 0.5f, y, width * 0.5f, 22f), centerFmt);
                    y += 30f;

                    g.FillRectangle(boxFill, x, y, width, 146f);
                    g.DrawRectangle(linePen, x, y, width, 146f);
                    float bx = x + 16f;
                    float by = y + 12f;
                    float bw = width - 32f;
                    g.DrawString("PHẦN ĐƠN VỊ CẤP NƯỚC KHẢO SÁT, XÁC NHẬN & LẮP ĐẶT ĐỒNG HỒ", subFont, primaryDark, bx, by);
                    by += 24f;
                    string meterCode = meter != null ? meter.MeterCode : "(Chưa gắn đồng hồ)";
                    string serial = meter != null ? meter.SerialNumber : "-";
                    string installDate = meter != null ? meter.InstalledAt.ToString("dd/MM/yyyy") : "-";
                    string initRead = meter != null ? string.Format("{0:#,##0.##} m³", meter.InitialReading) : "-";
                    g.DrawString(string.Format("- Mã đồng hồ nước: {0}     |     Số sê-ri: {1}", meterCode, serial), bodyFont, dark, bx, by);
                    by += 22f;
                    g.DrawString(string.Format("- Ngày lắp đặt: {0}     |     Chỉ số bàn giao ban đầu: {1}", installDate, initRead), bodyFont, dark, bx, by);
                    by += 22f;
                    g.DrawString(string.Format("- Tình trạng hồ sơ trên hệ thống AquaBill: {0}", UiTheme.TranslateActiveStatus(customer.Status)), bodyFont, dark, bx, by);
                    by += 22f;
                    g.DrawString(string.Format("- Ý kiến kỹ thuật / vị trí lắp đặt: {0}", meter != null && !string.IsNullOrWhiteSpace(meter.Note) ? meter.Note : "Đủ điều kiện cấp nước và ghi chỉ số định kỳ."),
                        bodyFont, muted, new RectangleF(bx, by, bw, 34f));

                    y += 164f;
                    float sigW = width * 0.48f;
                    g.DrawString("NHÂN VIÊN CSKH / KHẢO SÁT", subFont, dark, new RectangleF(x, y, sigW, 24f), centerFmt);
                    g.DrawString("ĐẠI DIỆN ĐƠN VỊ CẤP NƯỚC", subFont, dark, new RectangleF(right - sigW, y, sigW, 24f), centerFmt);
                    y += 22f;
                    g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(x, y, sigW, 18f), centerFmt);
                    g.DrawString("(Ký, đóng dấu)", italicFont, muted, new RectangleF(right - sigW, y, sigW, 18f), centerFmt);
                }
                e.HasMorePages = false;
            };
            return doc;
        }

        // =========================================================================
        // 7. HỢP ĐỒNG DỊCH VỤ CẤP NƯỚC (NĐ 117/2007, TT 01/2008, LUẬT 19/2023 & NĐ 55/2024)
        // =========================================================================
        private static AquaPrintSource BuildWaterContractSource(Customer customer, WaterMeter meter)
        {
            SystemSettingsModel cfg = AppRepositories.GetSettings();
            AquaPrintSource doc = new AquaPrintSource
            {
                DocumentName = "HopDongCapNuoc_" + customer.CustomerCode,
                Landscape = false
            };
            doc.PrintPageHandler = delegate(object sender, PrintPageEventArgs e)
            {
                Graphics g = e.Graphics;
                using (Font titleFont = new Font("Segoe UI", 14.5f, FontStyle.Bold))
                using (Font subFont = new Font("Segoe UI", 10f, FontStyle.Bold))
                using (Font bodyFont = new Font("Segoe UI", 9.6f, FontStyle.Regular))
                using (Font italicFont = new Font("Segoe UI", 9f, FontStyle.Italic))
                using (Brush dark = new SolidBrush(UiTheme.TextPrimary))
                using (Brush primary = new SolidBrush(UiTheme.Primary))
                using (Brush primaryDark = new SolidBrush(UiTheme.PrimaryDark))
                using (Brush muted = new SolidBrush(UiTheme.TextSecondary))
                using (Brush boxFill = new SolidBrush(UiTheme.SurfaceTintSoft))
                using (Pen linePen = new Pen(UiTheme.BorderStrong))
                using (StringFormat centerFmt = new StringFormat { Alignment = StringAlignment.Center })
                {
                    float x = 52f;
                    float y = 38f;
                    float right = e.PageBounds.Width - 52f;
                    float width = Math.Max(420f, right - x);

                    g.DrawString("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM\nĐộc lập – Tự do – Hạnh phúc", subFont, dark, new RectangleF(x, y, width, 38f), centerFmt);
                    y += 44f;
                    g.DrawString("HỢP ĐỒNG DỊCH VỤ CẤP NƯỚC", titleFont, primary, new RectangleF(x, y, width, 26f), centerFmt);
                    y += 26f;
                    g.DrawString(string.Format("Số: HĐN-{0}/{1:yyyy}", customer.CustomerCode, customer.RegisteredAt),
                        subFont, dark, new RectangleF(x, y, width, 22f), centerFmt);
                    y += 24f;

                    g.DrawString(
                        "Căn cứ Bộ luật Dân sự số 91/2015/QH13 và Luật Bảo vệ quyền lợi người tiêu dùng số 19/2023/QH15 (Nghị định 55/2024/NĐ-CP);\n" +
                        "Căn cứ Nghị định 117/2007/NĐ-CP, Nghị định 124/2011/NĐ-CP, Thông tư 01/2008/TT-BXD về sản xuất, cung cấp và tiêu thụ nước sạch;\n" +
                        "Căn cứ Nghị định 53/2020/NĐ-CP về phí BVMT nước thải và Phiếu đăng ký sử dụng nước sạch của khách hàng,",
                        italicFont, muted, new RectangleF(x, y, width, 54f));
                    y += 56f;

                    g.DrawString(string.Format("Hôm nay, ngày {0:dd} tháng {0:MM} năm {0:yyyy}, tại trụ sở {1}, chúng tôi gồm:", customer.RegisteredAt, cfg.CompanyName),
                        bodyFont, dark, new RectangleF(x, y, width, 32f));
                    y += 34f;

                    g.FillRectangle(boxFill, x, y, width, 92f);
                    g.DrawRectangle(linePen, x, y, width, 92f);
                    float ay = y + 9f;
                    g.DrawString("I. BÊN CUNG CẤP DỊCH VỤ (BÊN A)", subFont, primaryDark, x + 14f, ay);
                    ay += 21f;
                    g.DrawString(string.Format("Đơn vị cấp nước: {0}     |     MST: {1}", cfg.CompanyName, cfg.TaxCode), bodyFont, dark, x + 14f, ay);
                    ay += 20f;
                    g.DrawString(string.Format("Trụ sở: {0}", cfg.Address), bodyFont, dark, new RectangleF(x + 14f, ay, width - 28f, 20f));
                    ay += 20f;
                    g.DrawString(string.Format("Tổng đài CSKH: {0}     |     Đại diện ký kết: Giám đốc / Người được ủy quyền", cfg.Hotline), bodyFont, dark, x + 14f, ay);
                    y += 102f;

                    g.DrawString("II. KHÁCH HÀNG SỬ DỤNG NƯỚC (BÊN B)", subFont, primaryDark, x, y);
                    y += 21f;
                    g.DrawString(string.Format("Chủ hộ / Đơn vị: {0}     |     Mã khách hàng: {1}", customer.FullName, customer.CustomerCode), bodyFont, dark, x, y);
                    y += 20f;
                    g.DrawString(string.Format("Nhóm đối tượng: {0}     |     Điện thoại: {1}", customer.CustomerTypeName, customer.Phone ?? string.Empty), bodyFont, dark, x, y);
                    y += 20f;
                    g.DrawString(string.Format("Địa chỉ sử dụng nước: {0}", customer.Address), bodyFont, dark, new RectangleF(x, y, width, 24f));
                    y += 25f;
                    g.DrawLine(linePen, x, y, right, y);
                    y += 12f;

                    string meterCode = meter != null ? meter.MeterCode : "(Theo biên bản lắp đặt)";
                    string serial = meter != null ? meter.SerialNumber : "-";
                    string installDate = meter != null ? meter.InstalledAt.ToString("dd/MM/yyyy") : "-";
                    string initRead = meter != null ? string.Format("{0:#,##0.##} m³", meter.InitialReading) : "0 m³";

                    g.DrawString("Điều 1. Nội dung hợp đồng và thiết bị đo đếm nước", subFont, dark, x, y);
                    y += 20f;
                    g.DrawString(string.Format("Bên A cung cấp nước sạch đạt quy chuẩn kỹ thuật quốc gia cho Bên B tại địa chỉ {0} qua đồng hồ đo nước mã {1} (Số sê-ri: {2}, lắp đặt ngày {3}, chỉ số bàn giao: {4}).",
                        customer.Address, meterCode, serial, installDate, initRead), bodyFont, dark, new RectangleF(x, y, width, 40f));
                    y += 44f;

                    g.DrawString("Điều 2. Giá bán nước sạch, thuế phí và thanh toán", subFont, dark, x, y);
                    y += 20f;
                    g.DrawString(string.Format("- Đơn giá áp dụng theo biểu giá bậc thang hiện hành của nhóm đối tượng \"{0}\", cộng thuế GTGT {1:0.##}% và phí BVMT theo biểu giá đã duyệt {2:0.##}% (tham chiếu NĐ 53/2020/NĐ-CP).",
                        customer.CustomerTypeName, cfg.DefaultVat, cfg.DefaultEnvFee), bodyFont, dark, new RectangleF(x, y, width, 38f));
                    y += 38f;
                    g.DrawString(string.Format("- Chỉ số đồng hồ được ghi định kỳ hằng tháng; Bên B thanh toán trong vòng {0} ngày kể từ ngày phát hành thông báo tiền nước qua tiền mặt, chuyển khoản hoặc ví điện tử.",
                        cfg.DueDays), bodyFont, dark, new RectangleF(x, y, width, 38f));
                    y += 42f;

                    g.DrawString("Điều 3. Quyền, nghĩa vụ và hiệu lực hợp đồng", subFont, dark, x, y);
                    y += 20f;
                    g.DrawString("Bên A đảm bảo chất lượng, áp lực cấp nước liên tục và thông báo trước khi tạm ngừng cấp nước theo Luật 19/2023/QH15; Bên B có trách nhiệm bảo vệ đồng hồ, không tự ý tháo dỡ kẹp chì và thanh toán đúng hạn. Hợp đồng lập thành 02 bản có giá trị pháp lý như nhau.",
                        bodyFont, dark, new RectangleF(x, y, width, 54f));
                    y += 68f;

                    float sigW = width * 0.48f;
                    g.DrawString("ĐẠI DIỆN BÊN B (KHÁCH HÀNG)", subFont, dark, new RectangleF(x, y, sigW, 24f), centerFmt);
                    g.DrawString("ĐẠI DIỆN BÊN A (ĐƠN VỊ CẤP NƯỚC)", subFont, dark, new RectangleF(right - sigW, y, sigW, 24f), centerFmt);
                    y += 22f;
                    g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(x, y, sigW, 18f), centerFmt);
                    g.DrawString("(Ký, ghi rõ họ tên, đóng dấu)", italicFont, muted, new RectangleF(right - sigW, y, sigW, 18f), centerFmt);
                    y += 52f;
                    g.DrawString(customer.FullName, subFont, dark, new RectangleF(x, y, sigW, 24f), centerFmt);
                    g.DrawString(cfg.CompanyName, bodyFont, primary, new RectangleF(right - sigW, y, sigW, 24f), centerFmt);
                }
                e.HasMorePages = false;
            };
            return doc;
        }

        // =========================================================================
        // 8. BIÊN LAI THU TIỀN (MẪU SỐ 06-TT - THÔNG TƯ 99/2025/TT-BTC)
        // =========================================================================
        private static AquaPrintSource BuildPaymentReceiptSource(Payment payment, Invoice invoice)
        {
            SystemSettingsModel cfg = AppRepositories.GetSettings();
            AquaPrintSource doc = new AquaPrintSource
            {
                DocumentName = "BienLaiThuTien_" + (payment != null ? payment.TransactionCode : "BL"),
                Landscape = false
            };
            doc.PrintPageHandler = delegate(object sender, PrintPageEventArgs e)
            {
                Graphics g = e.Graphics;
                using (Font titleFont = new Font("Segoe UI", 16f, FontStyle.Bold))
                using (Font h2Font = new Font("Segoe UI", 11f, FontStyle.Bold))
                using (Font bodyFont = new Font("Segoe UI", 10.2f, FontStyle.Regular))
                using (Font smallFont = new Font("Segoe UI", 8.8f, FontStyle.Regular))
                using (Font italicFont = new Font("Segoe UI", 9.2f, FontStyle.Italic))
                using (Font boldFont = new Font("Segoe UI", 10.2f, FontStyle.Bold))
                using (Brush dark = new SolidBrush(UiTheme.TextPrimary))
                using (Brush primary = new SolidBrush(UiTheme.Primary))
                using (Brush primaryDark = new SolidBrush(UiTheme.PrimaryDark))
                using (Brush muted = new SolidBrush(UiTheme.TextSecondary))
                using (Brush boxFill = new SolidBrush(UiTheme.SurfaceTintSoft))
                using (Pen linePen = new Pen(UiTheme.BorderStrong))
                using (StringFormat centerFmt = new StringFormat { Alignment = StringAlignment.Center })
                {
                    float x = 54f;
                    float y = 48f;
                    float right = e.PageBounds.Width - 54f;
                    float width = Math.Max(420f, right - x);

                    float leftColW = width * 0.56f;
                    float rightColW = width - leftColW;

                    g.DrawString(cfg.CompanyName, h2Font, primaryDark, new RectangleF(x, y, leftColW, 24f));
                    g.DrawString("Mẫu số: 06 - TT", boldFont, dark, new RectangleF(x + leftColW, y, rightColW, 20f), centerFmt);
                    y += 20f;
                    g.DrawString(string.Format("Địa chỉ: {0}", cfg.Address), smallFont, muted, new RectangleF(x, y, leftColW, 20f));
                    g.DrawString("(Ban hành theo Thông tư số 99/2025/TT-BTC", italicFont, muted, new RectangleF(x + leftColW, y, rightColW, 18f), centerFmt);
                    y += 18f;
                    g.DrawString(string.Format("MST: {0}  |  Tổng đài: {1}", cfg.TaxCode, cfg.Hotline), smallFont, muted, new RectangleF(x, y, leftColW, 18f));
                    g.DrawString("ngày 27/10/2025 của Bộ Tài chính)", italicFont, muted, new RectangleF(x + leftColW, y, rightColW, 18f), centerFmt);
                    y += 26f;

                    g.DrawLine(linePen, x, y, right, y);
                    y += 22f;

                    g.DrawString("BIÊN LAI THU TIỀN", titleFont, primaryDark, new RectangleF(x, y, width, 30f), centerFmt);
                    y += 30f;
                    g.DrawString(string.Format("Ngày {0:dd} tháng {0:MM} năm {0:yyyy}", payment.PaidAt), italicFont, dark, new RectangleF(x, y, width, 22f), centerFmt);
                    y += 24f;
                    g.DrawString(string.Format("Quyển số: 01   |   Số biên lai: {0}   |   Hóa đơn: {1}", payment.TransactionCode, payment.InvoiceCode), boldFont, primary, new RectangleF(x, y, width, 24f), centerFmt);
                    y += 34f;

                    g.FillRectangle(boxFill, x, y, width, 250f);
                    g.DrawRectangle(linePen, x, y, width, 250f);
                    float iy = y + 18f;
                    float ix = x + 18f;
                    float iw = width - 36f;

                    string custCode = invoice != null && !string.IsNullOrEmpty(invoice.CustomerCode) ? invoice.CustomerCode : "-";
                    string customerAddr = invoice != null && !string.IsNullOrEmpty(invoice.CustomerAddress) ? invoice.CustomerAddress : "(Chưa cập nhật địa chỉ)";
                    string periodText = invoice != null && !string.IsNullOrEmpty(invoice.Period) ? invoice.Period : "-";
                    string methodText = UiTheme.TranslatePaymentMethod(payment.PaymentMethod);

                    g.DrawString(string.Format("Họ và tên người nộp tiền: {0}   (Mã KH: {1})", payment.CustomerName, custCode), boldFont, dark, new RectangleF(ix, iy, iw, 24f));
                    iy += 28f;
                    g.DrawString(string.Format("Địa chỉ / Đơn vị: {0}", customerAddr), bodyFont, dark, new RectangleF(ix, iy, iw, 24f));
                    iy += 28f;
                    g.DrawString(string.Format("Nội dung thu: Thu tiền nước sạch kỳ {0} (Theo hóa đơn {1})", periodText, payment.InvoiceCode), bodyFont, dark, new RectangleF(ix, iy, iw, 24f));
                    iy += 28f;
                    g.DrawString(string.Format("Hình thức thanh toán: {0}", methodText), bodyFont, dark, ix, iy);
                    iy += 30f;
                    g.DrawString(string.Format("Số tiền thu: {0:N0} VNĐ", payment.Amount), titleFont, primary, ix, iy);
                    iy += 32f;
                    g.DrawString(string.Format("Viết bằng chữ: {0}", UiTheme.FormatMoneyInWords(payment.Amount)), italicFont, dark, new RectangleF(ix, iy, iw, 38f));
                    iy += 38f;
                    g.DrawString("Lưu ý: Biên lai thu tiền dùng xác nhận đã nhận tiền thanh toán, không thay thế hóa đơn GTGT.", smallFont, muted, new RectangleF(ix, iy, iw, 22f));

                    y += 270f;
                    if (!string.IsNullOrWhiteSpace(payment.Note))
                    {
                        g.DrawString("Ghi chú giao dịch: " + payment.Note, bodyFont, muted, new RectangleF(x, y, width, 24f));
                        y += 32f;
                    }

                    g.DrawString("Người nộp tiền", boldFont, dark, new RectangleF(x + 30f, y, 220f, 22f), centerFmt);
                    g.DrawString("Người thu tiền", boldFont, dark, new RectangleF(right - 250f, y, 220f, 22f), centerFmt);
                    y += 22f;
                    g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(x + 30f, y, 220f, 20f), centerFmt);
                    g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(right - 250f, y, 220f, 20f), centerFmt);
                    y += 72f;
                    g.DrawString(payment.CustomerName, bodyFont, dark, new RectangleF(x + 30f, y, 220f, 22f), centerFmt);
                    g.DrawString(payment.CollectorName ?? string.Empty, bodyFont, dark, new RectangleF(right - 250f, y, 220f, 22f), centerFmt);
                }
                e.HasMorePages = false;
            };
            return doc;
        }

        // =========================================================================
        // 9. GIẤY BÁO NỢ & THÔNG BÁO THANH TOÁN TIỀN NƯỚC QUÁ HẠN
        // =========================================================================
        private static AquaPrintSource BuildDebtNoticeSource(DebtRow debt, Invoice invoice)
        {
            SystemSettingsModel cfg = AppRepositories.GetSettings();
            AquaPrintSource doc = new AquaPrintSource
            {
                DocumentName = "GiayBaoNo_" + (debt != null ? debt.InvoiceCode : "BN"),
                Landscape = false
            };
            doc.PrintPageHandler = delegate(object sender, PrintPageEventArgs e)
            {
                Graphics g = e.Graphics;
                using (Font titleFont = new Font("Segoe UI", 15.5f, FontStyle.Bold))
                using (Font h2Font = new Font("Segoe UI", 11f, FontStyle.Bold))
                using (Font bodyFont = new Font("Segoe UI", 10.2f, FontStyle.Regular))
                using (Font smallFont = new Font("Segoe UI", 8.8f, FontStyle.Regular))
                using (Font italicFont = new Font("Segoe UI", 9.4f, FontStyle.Italic))
                using (Font boldFont = new Font("Segoe UI", 10.2f, FontStyle.Bold))
                using (Brush dark = new SolidBrush(UiTheme.TextPrimary))
                using (Brush primaryDark = new SolidBrush(UiTheme.PrimaryDark))
                using (Brush danger = new SolidBrush(UiTheme.Danger))
                using (Brush muted = new SolidBrush(UiTheme.TextSecondary))
                using (Brush boxFill = new SolidBrush(Color.FromArgb(254, 242, 242)))
                using (Pen linePen = new Pen(UiTheme.BorderStrong))
                using (StringFormat centerFmt = new StringFormat { Alignment = StringAlignment.Center })
                {
                    float x = 54f;
                    float y = 48f;
                    float right = e.PageBounds.Width - 54f;
                    float width = Math.Max(420f, right - x);

                    g.DrawString(cfg.CompanyName.ToUpperInvariant(), boldFont, primaryDark, new RectangleF(x, y, width * 0.48f, 44f));
                    g.DrawString("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM\nĐộc lập – Tự do – Hạnh phúc", boldFont, dark, new RectangleF(x + width * 0.48f, y, width * 0.52f, 44f), centerFmt);
                    y += 46f;
                    g.DrawString(string.Format("Số: {0}/TB-CN", debt.InvoiceCode), bodyFont, muted, x, y);
                    g.DrawString(string.Format("Ngày {0:dd} tháng {0:MM} năm {0:yyyy}", DateTime.Now), italicFont, muted, new RectangleF(x + width * 0.48f, y, width * 0.52f, 22f), centerFmt);
                    y += 28f;

                    g.DrawLine(linePen, x, y, right, y);
                    y += 22f;

                    g.DrawString("THÔNG BÁO NỢ CƯỚC & GIẤY BÁO NỢ TIỀN NƯỚC", titleFont, danger, new RectangleF(x, y, width, 30f), centerFmt);
                    y += 38f;

                    string customerAddr = invoice != null && !string.IsNullOrEmpty(invoice.CustomerAddress) ? invoice.CustomerAddress : "(Theo hồ sơ khách hàng)";
                    string dueText = debt.DueDate.HasValue ? debt.DueDate.Value.ToString("dd/MM/yyyy") : "-";
                    string overdueText = debt.OverdueDays > 0
                        ? string.Format("Quá hạn {0} ngày ({1})", debt.OverdueDays, UiTheme.GetDebtAgingBucket(debt.OverdueDays))
                        : "Chưa đến hạn thanh toán";

                    g.DrawString(string.Format("Kính gửi Quý khách hàng: {0}   (Mã KH / Danh bộ: {1})", debt.CustomerName, debt.CustomerCode), boldFont, dark, x, y);
                    y += 24f;
                    g.DrawString(string.Format("Nhóm đối tượng: {0}   |   Điện thoại: {1}", debt.CustomerTypeName, debt.CustomerPhone), bodyFont, dark, x, y);
                    y += 24f;
                    g.DrawString(string.Format("Địa chỉ dùng nước: {0}", customerAddr), bodyFont, dark, new RectangleF(x, y, width, 24f));
                    y += 32f;

                    g.DrawString(string.Format("{0} xin trân trọng thông báo công nợ tiền nước sạch của Quý khách tính đến ngày {1:dd/MM/yyyy} như sau:", cfg.CompanyName, DateTime.Now),
                        bodyFont, dark, new RectangleF(x, y, width, 42f));
                    y += 46f;

                    g.FillRectangle(boxFill, x, y, width, 206f);
                    g.DrawRectangle(linePen, x, y, width, 206f);
                    float by = y + 16f;
                    float bx = x + 18f;
                    float bw = width - 36f;

                    g.DrawString(string.Format("Số hóa đơn: {0}   |   Kỳ hóa đơn: {1}", debt.InvoiceCode, debt.Period), boldFont, dark, bx, by);
                    by += 26f;
                    g.DrawString(string.Format("Tổng tiền hóa đơn: {0:N0} đ   |   Đã thanh toán: {1:N0} đ", debt.TotalAmount, debt.PaidAmount), bodyFont, dark, bx, by);
                    by += 26f;
                    g.DrawString(string.Format("Tổng số tiền còn nợ: {0:N0} VNĐ", debt.RemainingAmount), titleFont, danger, bx, by);
                    by += 30f;
                    g.DrawString(string.Format("Số tiền bằng chữ: {0}", UiTheme.FormatMoneyInWords(debt.RemainingAmount)), italicFont, dark, new RectangleF(bx, by, bw, 34f));
                    by += 36f;
                    g.DrawString(string.Format("Hạn thanh toán: {0}   ({1})", dueText, overdueText), boldFont, dark, bx, by);
                    by += 26f;
                    g.DrawString(string.Format("Hình thức thanh toán: Tiền mặt tại quầy, Chuyển khoản hoặc Ví điện tử (Tổng đài: {0})", cfg.Hotline), smallFont, muted, new RectangleF(bx, by, bw, 22f));

                    y += 228f;
                    g.DrawString(
                        "Đề nghị Quý khách hàng vui lòng thanh toán toàn bộ số tiền còn nợ trong thời hạn 05 ngày làm việc kể từ ngày nhận được thông báo này để đảm bảo việc cung cấp nước sạch liên tục theo Hợp đồng dịch vụ cấp nước.",
                        bodyFont, dark, new RectangleF(x, y, width, 50f));
                    y += 62f;

                    float colW = width / 3f;
                    g.DrawString("NGƯỜI LẬP", boldFont, dark, new RectangleF(x, y, colW, 22f), centerFmt);
                    g.DrawString("KẾ TOÁN TRƯỞNG", boldFont, dark, new RectangleF(x + colW, y, colW, 22f), centerFmt);
                    g.DrawString("GIÁM ĐỐC", boldFont, dark, new RectangleF(x + colW * 2f, y, colW, 22f), centerFmt);
                    y += 22f;
                    g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(x, y, colW, 20f), centerFmt);
                    g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(x + colW, y, colW, 20f), centerFmt);
                    g.DrawString("(Ký, đóng dấu)", italicFont, muted, new RectangleF(x + colW * 2f, y, colW, 20f), centerFmt);
                }
                e.HasMorePages = false;
            };
            return doc;
        }

        // =========================================================================
        // 10. PHIẾU THU TIỀN MẶT (MẪU SỐ 01-TT - THÔNG TƯ 99/2025/TT-BTC)
        // =========================================================================
        private static AquaPrintSource BuildCashReceiptSource(Payment payment, Invoice invoice)
        {
            SystemSettingsModel cfg = AppRepositories.GetSettings();
            AquaPrintSource doc = new AquaPrintSource
            {
                DocumentName = "PhieuThu_" + (payment != null ? payment.TransactionCode : "PT"),
                Landscape = false
            };
            doc.PrintPageHandler = delegate(object sender, PrintPageEventArgs e)
            {
                Graphics g = e.Graphics;
                using (Font titleFont = new Font("Segoe UI", 16f, FontStyle.Bold))
                using (Font h2Font = new Font("Segoe UI", 11f, FontStyle.Bold))
                using (Font bodyFont = new Font("Segoe UI", 10f, FontStyle.Regular))
                using (Font smallFont = new Font("Segoe UI", 8.8f, FontStyle.Regular))
                using (Font italicFont = new Font("Segoe UI", 9.2f, FontStyle.Italic))
                using (Font boldFont = new Font("Segoe UI", 10f, FontStyle.Bold))
                using (Brush dark = new SolidBrush(UiTheme.TextPrimary))
                using (Brush primary = new SolidBrush(UiTheme.Primary))
                using (Brush primaryDark = new SolidBrush(UiTheme.PrimaryDark))
                using (Brush muted = new SolidBrush(UiTheme.TextSecondary))
                using (Brush boxFill = new SolidBrush(UiTheme.SurfaceTintSoft))
                using (Pen linePen = new Pen(UiTheme.BorderStrong))
                using (StringFormat centerFmt = new StringFormat { Alignment = StringAlignment.Center })
                {
                    float x = 52f;
                    float y = 46f;
                    float right = e.PageBounds.Width - 52f;
                    float width = Math.Max(420f, right - x);

                    float leftColW = width * 0.56f;
                    float rightColW = width - leftColW;

                    g.DrawString(cfg.CompanyName, h2Font, primaryDark, new RectangleF(x, y, leftColW, 24f));
                    g.DrawString("Mẫu số: 01 - TT", boldFont, dark, new RectangleF(x + leftColW, y, rightColW, 20f), centerFmt);
                    y += 20f;
                    g.DrawString(string.Format("Địa chỉ: {0}", cfg.Address), smallFont, muted, new RectangleF(x, y, leftColW, 20f));
                    g.DrawString("(Ban hành theo Thông tư số 99/2025/TT-BTC", italicFont, muted, new RectangleF(x + leftColW, y, rightColW, 18f), centerFmt);
                    y += 18f;
                    g.DrawString(string.Format("MST: {0}  |  Tổng đài: {1}", cfg.TaxCode, cfg.Hotline), smallFont, muted, new RectangleF(x, y, leftColW, 18f));
                    g.DrawString("ngày 27/10/2025 của Bộ Tài chính)", italicFont, muted, new RectangleF(x + leftColW, y, rightColW, 18f), centerFmt);
                    y += 26f;

                    g.DrawLine(linePen, x, y, right, y);
                    y += 20f;

                    // Tiêu đề + Khung định khoản Nợ / Có (chuẩn Mẫu 01-TT)
                    float accBoxW = 160f;
                    g.DrawString("PHIẾU THU", titleFont, primaryDark, new RectangleF(x + 90f, y, width - 180f, 30f), centerFmt);
                    g.DrawString(string.Format("Ngày {0:dd} tháng {0:MM} năm {0:yyyy}", payment.PaidAt), italicFont, dark, new RectangleF(x + 90f, y + 30f, width - 180f, 20f), centerFmt);

                    string ptCode = "PT-" + payment.TransactionCode;
                    g.FillRectangle(boxFill, right - accBoxW, y, accBoxW, 74f);
                    g.DrawRectangle(linePen, right - accBoxW, y, accBoxW, 74f);
                    g.DrawString("Quyển số: 01", smallFont, dark, right - accBoxW + 8f, y + 5f);
                    g.DrawString("Số: " + ptCode, smallFont, primaryDark, right - accBoxW + 8f, y + 22f);
                    string debitAcc = string.Equals(payment.PaymentMethod, "cash", StringComparison.OrdinalIgnoreCase) ? "TK 111" : "TK 112";
                    g.DrawString("Nợ: " + debitAcc, boldFont, dark, right - accBoxW + 8f, y + 39f);
                    g.DrawString("Có: TK 131", boldFont, dark, right - accBoxW + 8f, y + 55f);

                    y += 88f;

                    string custCode = invoice != null && !string.IsNullOrEmpty(invoice.CustomerCode) ? invoice.CustomerCode : "-";
                    string customerAddr = invoice != null && !string.IsNullOrEmpty(invoice.CustomerAddress) ? invoice.CustomerAddress : "(Chưa cập nhật địa chỉ)";
                    string periodText = invoice != null && !string.IsNullOrEmpty(invoice.Period) ? invoice.Period : "-";
                    string methodText = UiTheme.TranslatePaymentMethod(payment.PaymentMethod);
                    string moneyWords = UiTheme.FormatMoneyInWords(payment.Amount);

                    g.FillRectangle(boxFill, x, y, width, 232f);
                    g.DrawRectangle(linePen, x, y, width, 232f);
                    float iy = y + 16f;
                    float ix = x + 16f;
                    float iw = width - 32f;

                    g.DrawString(string.Format("Họ và tên người nộp tiền: {0}   (Mã KH: {1})", payment.CustomerName, custCode), boldFont, dark, new RectangleF(ix, iy, iw, 24f));
                    iy += 28f;
                    g.DrawString(string.Format("Địa chỉ: {0}", customerAddr), bodyFont, dark, new RectangleF(ix, iy, iw, 24f));
                    iy += 28f;
                    g.DrawString(string.Format("Lý do nộp: Thu tiền nước sạch kỳ {0} – Hóa đơn số {1} ({2})", periodText, payment.InvoiceCode, methodText), bodyFont, dark, new RectangleF(ix, iy, iw, 24f));
                    iy += 28f;
                    g.DrawString(string.Format("Số tiền: {0:N0} VNĐ", payment.Amount), titleFont, primary, ix, iy);
                    iy += 32f;
                    g.DrawString(string.Format("(Viết bằng chữ): {0}", moneyWords), italicFont, dark, new RectangleF(ix, iy, iw, 34f));
                    iy += 36f;
                    g.DrawString(string.Format("Kèm theo: 01 chứng từ gốc (Hóa đơn {0} / Biên lai {1}).", payment.InvoiceCode, payment.TransactionCode), bodyFont, muted, new RectangleF(ix, iy, iw, 22f));

                    y += 252f;
                    g.DrawString(string.Format("Đã nhận đủ số tiền (viết bằng chữ): {0}", moneyWords), italicFont, primaryDark, new RectangleF(x, y, width, 24f));
                    y += 34f;

                    // 5 chữ ký chuẩn Mẫu 01-TT Thông tư 99/2025/TT-BTC
                    float sigW = width / 5f;
                    string[] sigTitles = { "Giám đốc", "Kế toán trưởng", "Người nộp tiền", "Người lập phiếu", "Thủ quỹ" };
                    for (int i = 0; i < 5; i++)
                    {
                        float sx = x + i * sigW;
                        g.DrawString(sigTitles[i], boldFont, dark, new RectangleF(sx, y, sigW, 20f), centerFmt);
                        g.DrawString("(Ký, họ tên)", italicFont, muted, new RectangleF(sx, y + 20f, sigW, 18f), centerFmt);
                    }
                    y += 92f;
                    g.DrawString(payment.CustomerName, smallFont, dark, new RectangleF(x + sigW * 2f, y, sigW, 20f), centerFmt);
                    g.DrawString(payment.CollectorName ?? string.Empty, smallFont, dark, new RectangleF(x + sigW * 3f, y, sigW, 20f), centerFmt);
                }
                e.HasMorePages = false;
            };
            return doc;
        }

        // =========================================================================
        // HELPER DỰNG BÁO CÁO BẢNG CHUẨN KẾ TOÁN (PHÂN CỘT THEO TRỌNG SỐ + TỔNG CỘNG GẠCH ĐÔI)
        // =========================================================================
        private static AquaPrintSource BuildStructuredLedgerSource(
            DataTable dt,
            ReportColumnSpec[] cols,
            string title,
            string subtitle,
            string formCode,
            string circularRef,
            string sigLeft,
            string sigMid,
            string sigRight,
            string footerNote)
        {
            SystemSettingsModel cfg = AppRepositories.GetSettings();
            int currentRow = 0;
            int pageNumber = 0;
            bool totalsDrawn = false;

            decimal[] sums = new decimal[cols.Length];
            if (dt != null)
            {
                foreach (DataRow row in dt.Rows)
                {
                    for (int c = 0; c < cols.Length; c++)
                    {
                        if (cols[c].IsSum && dt.Columns.Contains(cols[c].Key))
                        {
                            sums[c] += DbHelper.SafeDecimal(row, cols[c].Key);
                        }
                    }
                }
            }

            AquaPrintSource doc = new AquaPrintSource
            {
                DocumentName = string.IsNullOrEmpty(formCode) ? "BaoCao_AquaBill" : formCode,
                Landscape = true
            };
            doc.BeginPrintAction = delegate
            {
                currentRow = 0;
                pageNumber = 0;
                totalsDrawn = false;
            };

            doc.PrintPageHandler = delegate(object sender, PrintPageEventArgs e)
            {
                pageNumber++;
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                using (Font titleFont = new Font("Segoe UI", 14f, FontStyle.Bold))
                using (Font h2Font = new Font("Segoe UI", 10f, FontStyle.Bold))
                using (Font boldFont = new Font("Segoe UI", 8.8f, FontStyle.Bold))
                using (Font bodyFont = new Font("Segoe UI", 8.6f, FontStyle.Regular))
                using (Font smallFont = new Font("Segoe UI", 8f, FontStyle.Regular))
                using (Font italicFont = new Font("Segoe UI", 8.3f, FontStyle.Italic))
                using (Brush dark = new SolidBrush(UiTheme.TextPrimary))
                using (Brush primary = new SolidBrush(UiTheme.Primary))
                using (Brush primaryDark = new SolidBrush(UiTheme.PrimaryDark))
                using (Brush muted = new SolidBrush(UiTheme.TextSecondary))
                using (Brush headerFill = new SolidBrush(UiTheme.SurfaceTint))
                using (Brush totalFill = new SolidBrush(UiTheme.SurfaceTintSoft))
                using (Brush altFill = new SolidBrush(UiTheme.SurfaceAlt))
                using (Pen linePen = new Pen(UiTheme.BorderStrong))
                using (Pen doublePen = new Pen(UiTheme.PrimaryDark, 1.1f))
                using (StringFormat centerFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                using (StringFormat leftFmt = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
                using (StringFormat rightFmt = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
                {
                    float x = 40f;
                    float y = 34f;
                    float usableWidth = Math.Max(520f, e.PageBounds.Width - 80f);
                    float pageBottom = e.PageBounds.Height - 40f;

                    // Đầu trang chuẩn Thông tư: trái đơn vị, phải ký hiệu mẫu
                    float leftW = usableWidth * 0.56f;
                    float rightW = usableWidth - leftW;
                    g.DrawString(cfg.CompanyName.ToUpperInvariant(), boldFont, primaryDark, new RectangleF(x, y, leftW, 18f));
                    g.DrawString(formCode, boldFont, dark, new RectangleF(x + leftW, y, rightW, 18f), centerFmt);
                    y += 18f;
                    g.DrawString(string.Format("MST: {0}  |  Đ/c: {1}", cfg.TaxCode, cfg.Address), smallFont, muted, new RectangleF(x, y, leftW, 16f));
                    g.DrawString(circularRef, italicFont, muted, new RectangleF(x + leftW, y, rightW, 16f), centerFmt);
                    y += 22f;

                    g.DrawString(title, titleFont, primaryDark, new RectangleF(x, y, usableWidth, 24f), centerFmt);
                    y += 24f;
                    g.DrawString(string.Format("{0}   |   Ngày xuất: {1:dd/MM/yyyy HH:mm}   |   Tổng số dòng: {2}", subtitle, DateTime.Now, dt != null ? dt.Rows.Count : 0),
                        italicFont, muted, new RectangleF(x, y, usableWidth, 18f), centerFmt);
                    y += 24f;

                    // Tính độ rộng từng cột theo tỷ lệ weight
                    float totalWeight = 0f;
                    for (int c = 0; c < cols.Length; c++) totalWeight += cols[c].Weight;
                    float[] colWidths = new float[cols.Length];
                    for (int c = 0; c < cols.Length; c++) colWidths[c] = usableWidth * (cols[c].Weight / totalWeight);

                    // Tiêu đề bảng (tự giãn chiều cao nếu nhãn 2 dòng)
                    float hdrH = 34f;
                    for (int c = 0; c < cols.Length; c++)
                    {
                        SizeF hSz = g.MeasureString(cols[c].Header, boldFont, (int)Math.Max(24f, colWidths[c] - 8f));
                        hdrH = Math.Max(hdrH, (float)Math.Ceiling(hSz.Height) + 10f);
                    }
                    float cx = x;
                    g.FillRectangle(headerFill, x, y, usableWidth, hdrH);
                    for (int c = 0; c < cols.Length; c++)
                    {
                        g.DrawRectangle(linePen, cx, y, colWidths[c], hdrH);
                        g.DrawString(cols[c].Header, boldFont, primaryDark, new RectangleF(cx + 4f, y + 2f, colWidths[c] - 8f, hdrH - 4f), centerFmt);
                        cx += colWidths[c];
                    }
                    y += hdrH;

                    int rowCount = dt != null ? dt.Rows.Count : 0;
                    string[] cellTexts = new string[cols.Length];
                    while (currentRow < rowCount)
                    {
                        DataRow row = dt.Rows[currentRow];
                        float rowH = 26f;
                        for (int c = 0; c < cols.Length; c++)
                        {
                            string text;
                            if (cols[c].Key == "stt")
                            {
                                text = (currentRow + 1).ToString();
                            }
                            else if (dt.Columns.Contains(cols[c].Key))
                            {
                                object val = row[cols[c].Key];
                                text = (cols[c].IsNumeric && (val is decimal || val is double || val is int || val is long))
                                    ? string.Format("{0:#,##0.##}", val)
                                    : Convert.ToString(val);
                            }
                            else
                            {
                                text = string.Empty;
                            }
                            cellTexts[c] = text ?? string.Empty;
                            SizeF cellSz = g.MeasureString(cellTexts[c], bodyFont, (int)Math.Max(24f, colWidths[c] - 10f));
                            rowH = Math.Max(rowH, (float)Math.Ceiling(cellSz.Height) + 10f);
                        }

                        if (y + rowH > pageBottom - 24f)
                        {
                            g.DrawString("Trang " + pageNumber, smallFont, muted, new RectangleF(x, pageBottom, usableWidth, 18f), rightFmt);
                            e.HasMorePages = true;
                            return;
                        }

                        if (currentRow % 2 == 1)
                        {
                            g.FillRectangle(altFill, x, y, usableWidth, rowH);
                        }

                        cx = x;
                        for (int c = 0; c < cols.Length; c++)
                        {
                            g.DrawRectangle(linePen, cx, y, colWidths[c], rowH);
                            StringFormat fmt = cols[c].Alignment == StringAlignment.Center ? centerFmt : (cols[c].Alignment == StringAlignment.Far ? rightFmt : leftFmt);
                            g.DrawString(cellTexts[c], bodyFont, dark, new RectangleF(cx + 5f, y + 3f, colWidths[c] - 10f, rowH - 6f), fmt);
                            cx += colWidths[c];
                        }
                        y += rowH;
                        currentRow++;
                    }

                    // Kiểm tra chỗ cho dòng tổng cộng + chữ ký (khoảng 145px)
                    if (!totalsDrawn)
                    {
                        bool hasAnySum = false;
                        for (int c = 0; c < cols.Length; c++) if (cols[c].IsSum) hasAnySum = true;

                        float needH = (hasAnySum ? 32f : 0f) + (!string.IsNullOrEmpty(footerNote) ? 24f : 0f) + 120f;
                        if (y + needH > pageBottom)
                        {
                            g.DrawString("Trang " + pageNumber, smallFont, muted, new RectangleF(x, pageBottom, usableWidth, 18f), rightFmt);
                            e.HasMorePages = true;
                            return;
                        }

                        if (hasAnySum)
                        {
                            float sumH = 30f;
                            g.FillRectangle(totalFill, x, y, usableWidth, sumH);

                            // Gộp các cột chữ đầu bảng thành 1 ô rộng để đặt nhãn "TỔNG CỘNG" không bị xuống dòng/cắt dấu
                            int firstNumericCol = 0;
                            while (firstNumericCol < cols.Length && !cols[firstNumericCol].IsNumeric)
                            {
                                firstNumericCol++;
                            }
                            if (firstNumericCol < 1) firstNumericCol = 1;

                            float mergedLabelW = 0f;
                            for (int c = 0; c < firstNumericCol; c++) mergedLabelW += colWidths[c];
                            g.DrawRectangle(linePen, x, y, mergedLabelW, sumH);
                            g.DrawString("TỔNG CỘNG", boldFont, primaryDark, new RectangleF(x + 6f, y + 2f, mergedLabelW - 12f, sumH - 4f), centerFmt);

                            cx = x + mergedLabelW;
                            for (int c = firstNumericCol; c < cols.Length; c++)
                            {
                                g.DrawRectangle(linePen, cx, y, colWidths[c], sumH);
                                if (cols[c].IsSum)
                                {
                                    g.DrawString(string.Format("{0:#,##0.##}", sums[c]), boldFont, primaryDark,
                                        new RectangleF(cx + 5f, y + 1f, colWidths[c] - 10f, sumH - 6f), rightFmt);
                                    // Đường gạch đôi chuẩn kế toán dưới số tổng cộng
                                    g.DrawLine(doublePen, cx + 4f, y + sumH - 5f, cx + colWidths[c] - 4f, y + sumH - 5f);
                                    g.DrawLine(doublePen, cx + 4f, y + sumH - 2.2f, cx + colWidths[c] - 4f, y + sumH - 2.2f);
                                }
                                cx += colWidths[c];
                            }
                            y += sumH;
                        }

                        if (!string.IsNullOrEmpty(footerNote))
                        {
                            y += 8f;
                            g.DrawString(footerNote, italicFont, muted, new RectangleF(x, y, usableWidth, 18f), leftFmt);
                            y += 18f;
                        }

                        y += 16f;
                        float sigColW = usableWidth / 3f;
                        g.DrawString(sigLeft, boldFont, dark, new RectangleF(x, y, sigColW, 18f), centerFmt);
                        g.DrawString(sigMid, boldFont, dark, new RectangleF(x + sigColW, y, sigColW, 18f), centerFmt);
                        g.DrawString(sigRight, boldFont, dark, new RectangleF(x + sigColW * 2f, y, sigColW, 18f), centerFmt);
                        y += 18f;
                        g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(x, y, sigColW, 16f), centerFmt);
                        g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(x + sigColW, y, sigColW, 16f), centerFmt);
                        g.DrawString("(Ký, ghi rõ họ tên, đóng dấu)", italicFont, muted, new RectangleF(x + sigColW * 2f, y, sigColW, 16f), centerFmt);

                        totalsDrawn = true;
                    }

                    g.DrawString("Trang " + pageNumber, smallFont, muted, new RectangleF(x, pageBottom, usableWidth, 18f), rightFmt);
                    e.HasMorePages = false;
                }
            };
            return doc;
        }

        private static void ShowBuiltInInvoicePreview(DataTable dt)
        {
            ShowPreviewDialog(BuildInvoiceSource(dt), "Xem trước & In Phiếu báo tiền nước (Tài liệu nội bộ)", 1000, 760);
        }
    }
}
