using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using AquaBill.WinForms.Data;
using AquaBill.WinForms.Forms;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Reports
{
    public static class CrystalReportService
    {
        public static DataTable LoadInvoicePrintTable(int invoiceId)
        {
            return DbHelper.QueryTable(
                "SELECT * FROM dbo.vw_InvoicePrint WHERE invoice_id = @id ORDER BY tier_order ASC",
                new SqlParameter("@id", invoiceId));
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
                "SELECT invoice_code, CONVERT(VARCHAR(10), issue_date, 103) AS issue_date_text, customer_name, period, consumption, water_amount, tax_amount, env_fee_amount, total_amount " +
                "FROM dbo.vw_InvoiceSummary WHERE status <> 'cancelled' ORDER BY issue_date DESC, id DESC");
        }

        public static PrintDocument CreateInvoicePrintDocument(int invoiceId)
        {
            DataTable dt = LoadInvoicePrintTable(invoiceId);
            if (dt.Rows.Count == 0)
            {
                return null;
            }
            return BuildInvoiceDocument(dt);
        }

        public static PrintDocument CreateRevenuePrintDocument()
        {
            DataTable dt = LoadRevenueReportTable();
            return BuildTableDocument("BÁO CÁO DOANH THU TIỀN NƯỚC THEO KỲ", dt,
                new string[] { "period", "customer_type_name", "invoice_count", "total_consumption", "total_water_amount", "total_tax_amount", "total_env_fee_amount", "total_billed", "total_collected", "total_outstanding" },
                new string[] { "Kỳ", "Nhóm khách hàng", "Số HĐ", "Sản lượng (m³)", "Tiền nước", "VAT", "BVMT", "Phải thu", "Đã thu", "Còn nợ" });
        }

        public static PrintDocument CreateDebtPrintDocument()
        {
            DataTable dt = LoadDebtReportTable();
            return BuildTableDocument("BÁO CÁO CÔNG NỢ KHÁCH HÀNG THEO TUỔI NỢ", dt,
                new string[] { "invoice_code", "customer_name", "period", "total_amount", "paid_amount", "remaining_amount", "overdue_days", "aging_bucket" },
                new string[] { "Mã HĐ", "Khách hàng", "Kỳ", "Tổng tiền", "Đã trả", "Còn nợ", "Quá hạn (ngày)", "Nhóm tuổi nợ" });
        }

        public static PrintDocument CreateVatSalesLedgerDocument()
        {
            DataTable dt = LoadVatSalesLedgerTable();
            return BuildTableDocument("BẢNG KÊ HÓA ĐƠN BÁN RA (CHỊU THUẾ GTGT 5%)", dt,
                new string[] { "invoice_code", "issue_date_text", "customer_name", "period", "consumption", "water_amount", "tax_amount", "env_fee_amount", "total_amount" },
                new string[] { "Số HĐ", "Ngày PH", "Khách hàng", "Kỳ", "SL (m³)", "Doanh số chưa thuế", "Thuế GTGT 5%", "Phí BVMT", "Tổng tiền" });
        }

        public static PrintDocument CreatePaymentReceiptDocument(Payment payment, Invoice invoice)
        {
            return BuildPaymentReceiptDocument(payment, invoice);
        }

        public static PrintDocument CreateDebtNoticeDocument(DebtRow debt, Invoice invoice)
        {
            return BuildDebtNoticeDocument(debt, invoice);
        }

        public static PrintDocument CreateRegistrationFormDocument(Customer customer)
        {
            if (customer == null) return null;
            WaterMeter meter = FindPrimaryMeterForCustomer(customer.Id);
            List<CustomerType> types = AppRepositories.GetCustomerTypes();
            return BuildRegistrationFormDocument(customer, meter, types);
        }

        public static PrintDocument CreateWaterContractDocument(Customer customer)
        {
            if (customer == null) return null;
            WaterMeter meter = FindPrimaryMeterForCustomer(customer.Id);
            return BuildWaterContractDocument(customer, meter);
        }

        public static PrintDocument CreateReadingBookDocument(List<MeterReading> readings)
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("stt", typeof(int));
            dt.Columns.Add("period", typeof(string));
            dt.Columns.Add("meter_code", typeof(string));
            dt.Columns.Add("customer_name", typeof(string));
            dt.Columns.Add("prev_reading", typeof(decimal));
            dt.Columns.Add("curr_reading", typeof(decimal));
            dt.Columns.Add("consumption", typeof(decimal));
            dt.Columns.Add("reading_type", typeof(string));
            dt.Columns.Add("invoiced_text", typeof(string));

            int idx = 1;
            if (readings != null)
            {
                foreach (MeterReading r in readings)
                {
                    dt.Rows.Add(
                        idx++,
                        r.Period ?? string.Empty,
                        r.MeterCode ?? string.Empty,
                        r.CustomerName ?? string.Empty,
                        r.PreviousReading,
                        r.CurrentReading,
                        r.Consumption,
                        UiTheme.TranslateReadingType(r.ReadingType),
                        r.Invoiced ? "Đã lập HĐ" : "Chờ lập HĐ");
                }
            }

            return BuildTableDocument(
                "SỔ GHI CHỈ SỐ ĐỒNG HỒ NƯỚC",
                dt,
                new string[] { "stt", "period", "meter_code", "customer_name", "prev_reading", "curr_reading", "consumption", "reading_type", "invoiced_text" },
                new string[] { "STT", "Kỳ ghi", "Mã ĐH", "Khách hàng", "Chỉ số cũ", "Chỉ số mới", "Tiêu thụ (m³)", "Loại ghi", "Trạng thái HĐ" });
        }

        public static void PreviewInvoice(int invoiceId)
        {
            DataTable dt = LoadInvoicePrintTable(invoiceId);
            if (dt.Rows.Count == 0)
            {
                UiTheme.ShowMessage("Không có dữ liệu chi tiết để in hóa đơn.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (TryOpenCrystalViewer("rptHoaDonNuoc.rpt", dt, "In Hóa Đơn Tiền Nước"))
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

            ShowBuiltInTablePreview("BÁO CÁO DOANH THU TIỀN NƯỚC THEO KỲ", dt,
                new string[] { "period", "customer_type_name", "invoice_count", "total_consumption", "total_water_amount", "total_tax_amount", "total_env_fee_amount", "total_billed", "total_collected", "total_outstanding" },
                new string[] { "Kỳ", "Nhóm khách hàng", "Số HĐ", "Sản lượng (m³)", "Tiền nước", "VAT", "BVMT", "Phải thu", "Đã thu", "Còn nợ" });
        }

        public static void PreviewDebtReport()
        {
            DataTable dt = LoadDebtReportTable();
            if (TryOpenCrystalViewer("rptCongNo.rpt", dt, "Báo Cáo Công Nợ Quá Hạn"))
            {
                return;
            }

            ShowBuiltInTablePreview("BÁO CÁO CÔNG NỢ KHÁCH HÀNG THEO TUỔI NỢ", dt,
                new string[] { "invoice_code", "customer_name", "period", "total_amount", "paid_amount", "remaining_amount", "overdue_days", "aging_bucket" },
                new string[] { "Mã HĐ", "Khách hàng", "Kỳ", "Tổng tiền", "Đã trả", "Còn nợ", "Quá hạn (ngày)", "Nhóm tuổi nợ" });
        }

        public static void PreviewVatSalesLedger()
        {
            using (PrintDocument doc = CreateVatSalesLedgerDocument())
            using (PrintPreviewDialog dlg = new PrintPreviewDialog())
            {
                dlg.Document = doc;
                dlg.Width = 1080;
                dlg.Height = 740;
                dlg.Text = "Bảng kê Hóa đơn Bán ra (GTGT 5%) - Xem trước bản in";
                dlg.ShowDialog();
            }
        }

        public static void PreviewPaymentReceipt(Payment payment)
        {
            if (payment == null) return;
            Invoice inv = AppRepositories.GetInvoiceById(payment.InvoiceId);
            using (PrintDocument doc = CreatePaymentReceiptDocument(payment, inv))
            using (PrintPreviewDialog dlg = new PrintPreviewDialog())
            {
                dlg.Document = doc;
                dlg.Width = 960;
                dlg.Height = 720;
                dlg.Text = "Biên lai Thu tiền (Mẫu số 06-TT) - " + payment.TransactionCode;
                dlg.ShowDialog();
            }
        }

        public static void PreviewDebtNotice(DebtRow debt)
        {
            if (debt == null) return;
            Invoice inv = AppRepositories.GetInvoiceById(debt.InvoiceId);
            using (PrintDocument doc = CreateDebtNoticeDocument(debt, inv))
            using (PrintPreviewDialog dlg = new PrintPreviewDialog())
            {
                dlg.Document = doc;
                dlg.Width = 960;
                dlg.Height = 740;
                dlg.Text = "Giấy báo nợ tiền nước - " + debt.InvoiceCode;
                dlg.ShowDialog();
            }
        }

        public static void PreviewReadingBook(List<MeterReading> readings)
        {
            if (readings == null || readings.Count == 0)
            {
                UiTheme.ShowMessage("Không có dữ liệu chỉ số để in sổ ghi chỉ số.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (PrintDocument doc = CreateReadingBookDocument(readings))
            using (PrintPreviewDialog dlg = new PrintPreviewDialog())
            {
                dlg.Document = doc;
                dlg.Width = 1080;
                dlg.Height = 740;
                dlg.Text = "Sổ ghi chỉ số đồng hồ nước - Xem trước bản in";
                dlg.ShowDialog();
            }
        }

        public static void PreviewRegistrationForm(Customer customer)
        {
            if (customer == null) return;
            using (PrintDocument doc = CreateRegistrationFormDocument(customer))
            using (PrintPreviewDialog dlg = new PrintPreviewDialog())
            {
                dlg.Document = doc;
                dlg.Width = 960;
                dlg.Height = 760;
                dlg.Text = "Phiếu đăng ký sử dụng nước sạch - " + customer.CustomerCode;
                dlg.ShowDialog();
            }
        }

        public static void PreviewWaterContract(Customer customer)
        {
            if (customer == null) return;
            using (PrintDocument doc = CreateWaterContractDocument(customer))
            using (PrintPreviewDialog dlg = new PrintPreviewDialog())
            {
                dlg.Document = doc;
                dlg.Width = 960;
                dlg.Height = 760;
                dlg.Text = "Hợp đồng dịch vụ cấp nước - " + customer.CustomerCode;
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

        private static PrintDocument BuildInvoiceDocument(DataTable dt)
        {
            DataRow head = dt.Rows[0];
            SystemSettingsModel cfg = AppRepositories.GetSettings();

            PrintDocument doc = new PrintDocument();
            doc.PrintPage += delegate(object sender, PrintPageEventArgs e)
            {
                Graphics g = e.Graphics;
                using (Font titleFont = new Font("Segoe UI", 16f, FontStyle.Bold))
                using (Font h2Font = new Font("Segoe UI", 11.5f, FontStyle.Bold))
                using (Font bodyFont = new Font("Segoe UI", 10f, FontStyle.Regular))
                using (Font boldFont = new Font("Segoe UI", 10f, FontStyle.Bold))
                using (Brush dark = new SolidBrush(UiTheme.TextPrimary))
                using (Brush primary = new SolidBrush(UiTheme.Primary))
                using (Brush muted = new SolidBrush(UiTheme.TextSecondary))
                using (Brush headerFill = new SolidBrush(Color.FromArgb(241, 245, 249)))
                using (Brush totalFill = new SolidBrush(Color.FromArgb(240, 253, 250)))
                using (Pen linePen = new Pen(UiTheme.Border))
                {
                    float x = 56f;
                    float y = 52f;
                    float right = e.PageBounds.Width - 56f;
                    float width = Math.Max(420f, right - x);

                    g.DrawString(cfg.CompanyName, h2Font, primary, x, y);
                    y += 24f;
                    g.DrawString(string.Format("MST: {0}  |  Tổng đài: {1}  |  {2}", cfg.TaxCode, cfg.Hotline, cfg.Address), bodyFont, muted, x, y);
                    y += 30f;

                    g.DrawLine(linePen, x, y, right, y);
                    y += 18f;

                    g.DrawString("HÓA ĐƠN TIỀN NƯỚC SẠCH", titleFont, dark, x, y);
                    y += 32f;
                    g.DrawString(string.Format("Mã hóa đơn: {0}   |   Kỳ: {1}   |   Trạng thái: {2}",
                        DbHelper.SafeString(head, "invoice_code"),
                        DbHelper.SafeString(head, "period"),
                        UiTheme.TranslateInvoiceStatus(DbHelper.SafeString(head, "status"))), boldFont, dark, x, y);
                    y += 28f;

                    g.DrawString(string.Format("Khách hàng: {0} ({1})", DbHelper.SafeString(head, "customer_name"), DbHelper.SafeString(head, "customer_code")), bodyFont, dark, x, y);
                    y += 22f;
                    g.DrawString(string.Format("Nhóm đối tượng: {0}   |   SĐT: {1}", DbHelper.SafeString(head, "customer_type_name"), DbHelper.SafeString(head, "customer_phone")), bodyFont, dark, x, y);
                    y += 22f;
                    g.DrawString(string.Format("Địa chỉ: {0}", DbHelper.SafeString(head, "customer_address")), bodyFont, dark, x, y);
                    y += 28f;

                    g.DrawString(string.Format("Chỉ số đầu kỳ: {0:N0} m³   ->   Chỉ số cuối kỳ: {1:N0} m³   |   Tiêu thụ: {2:N0} m³",
                        DbHelper.SafeDecimal(head, "previous_reading"),
                        DbHelper.SafeDecimal(head, "current_reading"),
                        DbHelper.SafeDecimal(head, "consumption")), boldFont, primary, x, y);
                    y += 32f;

                    g.FillRectangle(headerFill, x, y, width, 28f);
                    g.DrawRectangle(linePen, x, y, width, 28f);
                    g.DrawString("Bậc", boldFont, dark, x + 10, y + 5);
                    g.DrawString("Mức tiêu thụ", boldFont, dark, x + 78, y + 5);
                    g.DrawString("Sản lượng", boldFont, dark, x + width * 0.48f, y + 5);
                    g.DrawString("Đơn giá", boldFont, dark, x + width * 0.65f, y + 5);
                    g.DrawString("Thành tiền", boldFont, dark, x + width * 0.82f, y + 5);
                    y += 28f;

                    foreach (DataRow row in dt.Rows)
                    {
                        g.DrawRectangle(linePen, x, y, width, 26f);
                        g.DrawString("Bậc " + DbHelper.SafeInt(row, "tier_order"), bodyFont, dark, x + 10, y + 4);
                        g.DrawString(DbHelper.SafeString(row, "range_label"), bodyFont, dark, x + 78, y + 4);
                        g.DrawString(string.Format("{0:N0} m³", DbHelper.SafeDecimal(row, "quantity")), bodyFont, dark, x + width * 0.48f, y + 4);
                        g.DrawString(string.Format("{0:N0} đ", DbHelper.SafeDecimal(row, "unit_price")), bodyFont, dark, x + width * 0.65f, y + 4);
                        g.DrawString(string.Format("{0:N0} đ", DbHelper.SafeDecimal(row, "tier_amount")), boldFont, dark, x + width * 0.82f, y + 4);
                        y += 26f;
                    }

                    y += 20f;
                    g.FillRectangle(totalFill, x, y, width, 174f);
                    g.DrawRectangle(linePen, x, y, width, 174f);
                    float ty = y + 12f;
                    decimal totalAmount = DbHelper.SafeDecimal(head, "total_amount");
                    g.DrawString(string.Format("Tiền nước trước thuế: {0:N0} đ", DbHelper.SafeDecimal(head, "water_amount")), bodyFont, dark, x + 16, ty);
                    ty += 24f;
                    g.DrawString(string.Format("Thuế GTGT (VAT): {0:N0} đ", DbHelper.SafeDecimal(head, "tax_amount")), bodyFont, dark, x + 16, ty);
                    ty += 24f;
                    g.DrawString(string.Format("Phí bảo vệ môi trường: {0:N0} đ", DbHelper.SafeDecimal(head, "env_fee_amount")), bodyFont, dark, x + 16, ty);
                    ty += 28f;
                    g.DrawString(string.Format("TỔNG TIỀN THANH TOÁN: {0:N0} đ", totalAmount), titleFont, primary, x + 16, ty);
                    ty += 26f;
                    g.DrawString(string.Format("Bằng chữ: {0}", UiTheme.FormatMoneyInWords(totalAmount)), bodyFont, dark, new RectangleF(x + 16, ty, width - 32, 22f));
                    ty += 24f;
                    g.DrawString(string.Format("Đã thanh toán: {0:N0} đ   |   Còn nợ: {1:N0} đ",
                        DbHelper.SafeDecimal(head, "paid_amount"),
                        DbHelper.SafeDecimal(head, "remaining_amount")), boldFont, dark, x + 16, ty);
                }
                e.HasMorePages = false;
            };
            return doc;
        }

        private static PrintDocument BuildPaymentReceiptDocument(Payment payment, Invoice invoice)
        {
            SystemSettingsModel cfg = AppRepositories.GetSettings();
            PrintDocument doc = new PrintDocument();
            doc.PrintPage += delegate(object sender, PrintPageEventArgs e)
            {
                Graphics g = e.Graphics;
                using (Font titleFont = new Font("Segoe UI", 16f, FontStyle.Bold))
                using (Font h2Font = new Font("Segoe UI", 11.5f, FontStyle.Bold))
                using (Font bodyFont = new Font("Segoe UI", 10.5f, FontStyle.Regular))
                using (Font italicFont = new Font("Segoe UI", 9.5f, FontStyle.Italic))
                using (Font boldFont = new Font("Segoe UI", 10.5f, FontStyle.Bold))
                using (Brush dark = new SolidBrush(UiTheme.TextPrimary))
                using (Brush primary = new SolidBrush(UiTheme.Primary))
                using (Brush muted = new SolidBrush(UiTheme.TextSecondary))
                using (Brush boxFill = new SolidBrush(Color.FromArgb(248, 250, 252)))
                using (Pen linePen = new Pen(UiTheme.Border))
                {
                    float x = 56f;
                    float y = 52f;
                    float right = e.PageBounds.Width - 56f;
                    float width = Math.Max(420f, right - x);

                    g.DrawString(cfg.CompanyName, h2Font, primary, x, y);
                    g.DrawString("Mẫu số: 06 - TT", boldFont, dark, right - 150f, y);
                    y += 22f;
                    g.DrawString(string.Format("Địa chỉ: {0}", cfg.Address), bodyFont, muted, x, y);
                    g.DrawString("(Ban hành theo Thông tư BTC)", italicFont, muted, right - 190f, y);
                    y += 20f;
                    g.DrawString(string.Format("MST: {0}  |  Tổng đài: {1}", cfg.TaxCode, cfg.Hotline), bodyFont, muted, x, y);
                    y += 26f;

                    g.DrawLine(linePen, x, y, right, y);
                    y += 22f;

                    StringFormat centerFmt = new StringFormat { Alignment = StringAlignment.Center };
                    g.DrawString("BIÊN LAI THU TIỀN", titleFont, dark, new RectangleF(x, y, width, 30f), centerFmt);
                    y += 30f;
                    g.DrawString(string.Format("Ngày {0:dd} tháng {0:MM} năm {0:yyyy}", payment.PaidAt), italicFont, dark, new RectangleF(x, y, width, 22f), centerFmt);
                    y += 26f;
                    g.DrawString(string.Format("Số biên lai: {0}   |   Hóa đơn: {1}", payment.TransactionCode, payment.InvoiceCode), boldFont, primary, new RectangleF(x, y, width, 24f), centerFmt);
                    y += 36f;

                    g.FillRectangle(boxFill, x, y, width, 225f);
                    g.DrawRectangle(linePen, x, y, width, 225f);
                    float iy = y + 18f;
                    float ix = x + 18f;
                    float iw = width - 36f;

                    string customerAddr = invoice != null && !string.IsNullOrEmpty(invoice.CustomerAddress) ? invoice.CustomerAddress : "(Chưa cập nhật địa chỉ)";
                    string periodText = invoice != null && !string.IsNullOrEmpty(invoice.Period) ? invoice.Period : "-";
                    string methodText = UiTheme.TranslatePaymentMethod(payment.PaymentMethod);

                    g.DrawString(string.Format("Họ và tên người nộp: {0}", payment.CustomerName), boldFont, dark, ix, iy);
                    iy += 28f;
                    g.DrawString(string.Format("Địa chỉ: {0}", customerAddr), bodyFont, dark, new RectangleF(ix, iy, iw, 24f));
                    iy += 28f;
                    g.DrawString(string.Format("Nội dung thu: Thu tiền nước sạch kỳ {0} (Hóa đơn {1})", periodText, payment.InvoiceCode), bodyFont, dark, new RectangleF(ix, iy, iw, 24f));
                    iy += 28f;
                    g.DrawString(string.Format("Hình thức thanh toán: {0}", methodText), bodyFont, dark, ix, iy);
                    iy += 28f;
                    g.DrawString(string.Format("Số tiền thu: {0:N0} đ", payment.Amount), titleFont, primary, ix, iy);
                    iy += 30f;
                    g.DrawString(string.Format("Viết bằng chữ: {0}", UiTheme.FormatMoneyInWords(payment.Amount)), italicFont, dark, new RectangleF(ix, iy, iw, 36f));

                    y += 250f;
                    if (!string.IsNullOrWhiteSpace(payment.Note))
                    {
                        g.DrawString("Ghi chú: " + payment.Note, bodyFont, muted, new RectangleF(x, y, width, 24f));
                        y += 34f;
                    }

                    g.DrawString("Người nộp tiền", boldFont, dark, new RectangleF(x + 30f, y, 200f, 22f), centerFmt);
                    g.DrawString("Người thu tiền", boldFont, dark, new RectangleF(right - 230f, y, 200f, 22f), centerFmt);
                    y += 22f;
                    g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(x + 30f, y, 200f, 20f), centerFmt);
                    g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(right - 230f, y, 200f, 20f), centerFmt);
                    y += 72f;
                    g.DrawString(payment.CustomerName, bodyFont, dark, new RectangleF(x + 30f, y, 200f, 22f), centerFmt);
                    g.DrawString(payment.CollectorName ?? string.Empty, bodyFont, dark, new RectangleF(right - 230f, y, 200f, 22f), centerFmt);
                }
                e.HasMorePages = false;
            };
            return doc;
        }

        private static PrintDocument BuildDebtNoticeDocument(DebtRow debt, Invoice invoice)
        {
            SystemSettingsModel cfg = AppRepositories.GetSettings();
            PrintDocument doc = new PrintDocument();
            doc.PrintPage += delegate(object sender, PrintPageEventArgs e)
            {
                Graphics g = e.Graphics;
                using (Font titleFont = new Font("Segoe UI", 16f, FontStyle.Bold))
                using (Font h2Font = new Font("Segoe UI", 11f, FontStyle.Bold))
                using (Font bodyFont = new Font("Segoe UI", 10.5f, FontStyle.Regular))
                using (Font italicFont = new Font("Segoe UI", 9.5f, FontStyle.Italic))
                using (Font boldFont = new Font("Segoe UI", 10.5f, FontStyle.Bold))
                using (Brush dark = new SolidBrush(UiTheme.TextPrimary))
                using (Brush primary = new SolidBrush(UiTheme.Primary))
                using (Brush danger = new SolidBrush(UiTheme.Danger))
                using (Brush muted = new SolidBrush(UiTheme.TextSecondary))
                using (Brush boxFill = new SolidBrush(Color.FromArgb(254, 242, 242)))
                using (Pen linePen = new Pen(UiTheme.Border))
                {
                    float x = 56f;
                    float y = 52f;
                    float right = e.PageBounds.Width - 56f;
                    float width = Math.Max(420f, right - x);
                    StringFormat centerFmt = new StringFormat { Alignment = StringAlignment.Center };

                    g.DrawString(cfg.CompanyName.ToUpperInvariant(), boldFont, primary, new RectangleF(x, y, width * 0.48f, 44f));
                    g.DrawString("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM\nĐộc lập – Tự do – Hạnh phúc", boldFont, dark, new RectangleF(x + width * 0.48f, y, width * 0.52f, 44f), centerFmt);
                    y += 48f;
                    g.DrawString(string.Format("Số: GBN-{0}", debt.InvoiceCode), bodyFont, muted, x, y);
                    g.DrawString(string.Format("Ngày {0:dd} tháng {0:MM} năm {0:yyyy}", DateTime.Now), italicFont, muted, new RectangleF(x + width * 0.48f, y, width * 0.52f, 22f), centerFmt);
                    y += 28f;

                    g.DrawLine(linePen, x, y, right, y);
                    y += 22f;

                    g.DrawString("GIẤY BÁO NỢ TIỀN NƯỚC", titleFont, danger, new RectangleF(x, y, width, 30f), centerFmt);
                    y += 40f;

                    string customerAddr = invoice != null && !string.IsNullOrEmpty(invoice.CustomerAddress) ? invoice.CustomerAddress : "(Theo hồ sơ khách hàng)";
                    string dueText = debt.DueDate.HasValue ? debt.DueDate.Value.ToString("dd/MM/yyyy") : "-";
                    string overdueText = debt.OverdueDays > 0
                        ? string.Format("Quá hạn {0} ngày ({1})", debt.OverdueDays, UiTheme.GetDebtAgingBucket(debt.OverdueDays))
                        : "Chưa đến hạn thanh toán";

                    g.DrawString(string.Format("Kính gửi khách hàng: {0} ({1})", debt.CustomerName, debt.CustomerCode), boldFont, dark, x, y);
                    y += 24f;
                    g.DrawString(string.Format("Nhóm đối tượng: {0}   |   SĐT: {1}", debt.CustomerTypeName, debt.CustomerPhone), bodyFont, dark, x, y);
                    y += 24f;
                    g.DrawString(string.Format("Địa chỉ: {0}", customerAddr), bodyFont, dark, new RectangleF(x, y, width, 24f));
                    y += 32f;

                    g.DrawString(string.Format("{0} xin thông báo khoản công nợ tiền nước sạch của Quý khách tính đến ngày {1:dd/MM/yyyy} như sau:", cfg.CompanyName, DateTime.Now),
                        bodyFont, dark, new RectangleF(x, y, width, 42f));
                    y += 48f;

                    g.FillRectangle(boxFill, x, y, width, 198f);
                    g.DrawRectangle(linePen, x, y, width, 198f);
                    float by = y + 16f;
                    float bx = x + 18f;
                    float bw = width - 36f;

                    g.DrawString(string.Format("Hóa đơn: {0}   |   Kỳ tính tiền: {1}", debt.InvoiceCode, debt.Period), boldFont, dark, bx, by);
                    by += 26f;
                    g.DrawString(string.Format("Tổng tiền hóa đơn: {0:N0} đ   |   Đã thanh toán: {1:N0} đ", debt.TotalAmount, debt.PaidAmount), bodyFont, dark, bx, by);
                    by += 26f;
                    g.DrawString(string.Format("Số tiền còn nợ: {0:N0} VNĐ", debt.RemainingAmount), titleFont, danger, bx, by);
                    by += 30f;
                    g.DrawString(string.Format("Số tiền bằng chữ: {0}", UiTheme.FormatMoneyInWords(debt.RemainingAmount)), italicFont, dark, new RectangleF(bx, by, bw, 32f));
                    by += 34f;
                    g.DrawString(string.Format("Thời hạn thanh toán: {0}   ({1})", dueText, overdueText), boldFont, dark, bx, by);
                    by += 26f;
                    g.DrawString(string.Format("Hình thức thanh toán: Tiền mặt tại quầy hoặc Chuyển khoản (Tổng đài hỗ trợ: {0})", cfg.Hotline), bodyFont, muted, new RectangleF(bx, by, bw, 22f));

                    y += 228f;
                    g.DrawString("Kính đề nghị Quý khách thanh toán đúng hạn để đảm bảo việc cung cấp nước sạch liên tục. Trân trọng!",
                        bodyFont, dark, new RectangleF(x, y, width, 36f));
                    y += 52f;

                    float colW = width / 3f;
                    g.DrawString("NGƯỜI LẬP", boldFont, dark, new RectangleF(x, y, colW, 22f), centerFmt);
                    g.DrawString("KẾ TOÁN TRƯỞNG", boldFont, dark, new RectangleF(x + colW, y, colW, 22f), centerFmt);
                    g.DrawString("GIÁM ĐỐC", boldFont, dark, new RectangleF(x + colW * 2f, y, colW, 22f), centerFmt);
                    y += 22f;
                    g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(x, y, colW, 20f), centerFmt);
                    g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(x + colW, y, colW, 20f), centerFmt);
                    g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(x + colW * 2f, y, colW, 20f), centerFmt);
                }
                e.HasMorePages = false;
            };
            return doc;
        }

        private static PrintDocument BuildRegistrationFormDocument(Customer customer, WaterMeter meter, List<CustomerType> customerTypes)
        {
            SystemSettingsModel cfg = AppRepositories.GetSettings();
            PrintDocument doc = new PrintDocument();
            doc.PrintPage += delegate(object sender, PrintPageEventArgs e)
            {
                Graphics g = e.Graphics;
                using (Font titleFont = new Font("Segoe UI", 15f, FontStyle.Bold))
                using (Font subFont = new Font("Segoe UI", 10.5f, FontStyle.Bold))
                using (Font bodyFont = new Font("Segoe UI", 10f, FontStyle.Regular))
                using (Font smallFont = new Font("Segoe UI", 9f, FontStyle.Regular))
                using (Font italicFont = new Font("Segoe UI", 9.5f, FontStyle.Italic))
                using (Brush dark = new SolidBrush(UiTheme.TextPrimary))
                using (Brush primary = new SolidBrush(UiTheme.Primary))
                using (Brush muted = new SolidBrush(UiTheme.TextSecondary))
                using (Brush boxFill = new SolidBrush(Color.FromArgb(248, 250, 252)))
                using (Pen linePen = new Pen(UiTheme.Border))
                using (Pen boxPen = new Pen(UiTheme.TextPrimary, 1.2f))
                {
                    float x = 56f;
                    float y = 44f;
                    float right = e.PageBounds.Width - 56f;
                    float width = Math.Max(420f, right - x);
                    StringFormat centerFmt = new StringFormat { Alignment = StringAlignment.Center };

                    g.DrawString(cfg.CompanyName.ToUpperInvariant(), subFont, primary, new RectangleF(x, y, width * 0.48f, 36f));
                    g.DrawString("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM\nĐộc lập – Tự do – Hạnh phúc", subFont, dark, new RectangleF(x + width * 0.48f, y, width * 0.52f, 40f), centerFmt);
                    y += 44f;

                    g.DrawString(string.Format("MST: {0}  |  Tổng đài: {1}", cfg.TaxCode, cfg.Hotline), smallFont, muted, x, y);
                    g.DrawString("Mẫu: BM.KT.03.01", smallFont, muted, new RectangleF(x + width * 0.48f, y, width * 0.52f, 20f), centerFmt);
                    y += 22f;
                    g.DrawString(string.Format("Ngày tiếp nhận: {0:dd/MM/yyyy}   |   Mã KH: {1}", customer.RegisteredAt, customer.CustomerCode), bodyFont, dark, x, y);
                    y += 24f;
                    g.DrawLine(linePen, x, y, right, y);
                    y += 18f;

                    g.DrawString("PHIẾU ĐĂNG KÝ SỬ DỤNG NƯỚC SẠCH", titleFont, primary, new RectangleF(x, y, width, 28f), centerFmt);
                    y += 32f;
                    g.DrawString(string.Format("Kính gửi: {0}", cfg.CompanyName), subFont, dark, new RectangleF(x, y, width, 22f), centerFmt);
                    y += 32f;

                    g.DrawString(string.Format("Họ tên / Tên đơn vị đăng ký: {0}", customer.FullName), bodyFont, dark, new RectangleF(x, y, width, 22f));
                    y += 24f;
                    g.DrawString(string.Format("Điện thoại liên hệ: {0}     |     Email: {1}",
                        customer.Phone ?? string.Empty,
                        string.IsNullOrWhiteSpace(customer.Email) ? "(Chưa cung cấp)" : customer.Email), bodyFont, dark, new RectangleF(x, y, width, 22f));
                    y += 24f;
                    g.DrawString(string.Format("Địa chỉ lắp đặt & sử dụng nước: {0}", customer.Address), bodyFont, dark, new RectangleF(x, y, width, 34f));
                    y += 38f;

                    g.DrawString("Đối tượng đăng ký sử dụng nước (đánh dấu nhóm áp giá tương ứng):", subFont, dark, x, y);
                    y += 24f;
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
                            y += 24f;
                        }
                    }
                    else
                    {
                        g.DrawString("• Nhóm đối tượng: " + customer.CustomerTypeName, bodyFont, dark, x + 18f, y);
                        y += 24f;
                    }

                    y += 6f;
                    g.DrawString("Tôi / Đơn vị cam kết thực hiện đúng quy định của Nhà nước, các điều khoản hợp đồng dịch vụ cấp nước và thanh toán tiền nước đầy đủ, đúng kỳ hạn.",
                        italicFont, dark, new RectangleF(x, y, width, 36f));
                    y += 42f;

                    g.DrawString(string.Format("Hà Nội, ngày {0:dd} tháng {0:MM} năm {0:yyyy}", customer.RegisteredAt),
                        italicFont, muted, new RectangleF(x + width * 0.5f, y, width * 0.5f, 20f), centerFmt);
                    y += 20f;
                    g.DrawString("NGƯỜI ĐĂNG KÝ", subFont, dark, new RectangleF(x + width * 0.5f, y, width * 0.5f, 22f), centerFmt);
                    y += 20f;
                    g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(x + width * 0.5f, y, width * 0.5f, 18f), centerFmt);
                    y += 46f;
                    g.DrawString(customer.FullName, subFont, dark, new RectangleF(x + width * 0.5f, y, width * 0.5f, 22f), centerFmt);
                    y += 32f;

                    g.FillRectangle(boxFill, x, y, width, 152f);
                    g.DrawRectangle(linePen, x, y, width, 152f);
                    float bx = x + 16f;
                    float by = y + 12f;
                    float bw = width - 32f;
                    g.DrawString("PHẦN ĐƠN VỊ CẤP NƯỚC XÁC NHẬN & LẮP ĐẶT ĐỒNG HỒ", subFont, primary, bx, by);
                    by += 26f;
                    string meterCode = meter != null ? meter.MeterCode : "(Chưa gắn đồng hồ)";
                    string serial = meter != null ? meter.SerialNumber : "-";
                    string installDate = meter != null ? meter.InstalledAt.ToString("dd/MM/yyyy") : "-";
                    string initRead = meter != null ? string.Format("{0:N0} m³", meter.InitialReading) : "-";
                    g.DrawString(string.Format("- Mã đồng hồ nước: {0}     |     Số seri: {1}", meterCode, serial), bodyFont, dark, bx, by);
                    by += 24f;
                    g.DrawString(string.Format("- Ngày lắp đặt: {0}     |     Chỉ số bàn giao ban đầu: {1}", installDate, initRead), bodyFont, dark, bx, by);
                    by += 24f;
                    g.DrawString(string.Format("- Tình trạng hồ sơ trên hệ thống AquaBill: {0}", UiTheme.TranslateActiveStatus(customer.Status)), bodyFont, dark, bx, by);
                    by += 24f;
                    g.DrawString(string.Format("- Ghi chú kỹ thuật: {0}", meter != null && !string.IsNullOrWhiteSpace(meter.Note) ? meter.Note : "Đủ điều kiện cấp nước và ghi chỉ số định kỳ."),
                        bodyFont, muted, new RectangleF(bx, by, bw, 32f));

                    y += 172f;
                    g.DrawString("NHÂN VIÊN CSKH / KHẢO SÁT", subFont, dark, new RectangleF(x + 20f, y, 220f, 22f), centerFmt);
                    g.DrawString("ĐẠI DIỆN ĐƠN VỊ CẤP NƯỚC", subFont, dark, new RectangleF(right - 240f, y, 220f, 22f), centerFmt);
                    y += 20f;
                    g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(x + 20f, y, 220f, 18f), centerFmt);
                    g.DrawString("(Ký, đóng dấu)", italicFont, muted, new RectangleF(right - 240f, y, 220f, 18f), centerFmt);
                }
                e.HasMorePages = false;
            };
            return doc;
        }

        private static PrintDocument BuildWaterContractDocument(Customer customer, WaterMeter meter)
        {
            SystemSettingsModel cfg = AppRepositories.GetSettings();
            PrintDocument doc = new PrintDocument();
            doc.PrintPage += delegate(object sender, PrintPageEventArgs e)
            {
                Graphics g = e.Graphics;
                using (Font titleFont = new Font("Segoe UI", 15f, FontStyle.Bold))
                using (Font subFont = new Font("Segoe UI", 10.5f, FontStyle.Bold))
                using (Font bodyFont = new Font("Segoe UI", 9.8f, FontStyle.Regular))
                using (Font italicFont = new Font("Segoe UI", 9.2f, FontStyle.Italic))
                using (Brush dark = new SolidBrush(UiTheme.TextPrimary))
                using (Brush primary = new SolidBrush(UiTheme.Primary))
                using (Brush muted = new SolidBrush(UiTheme.TextSecondary))
                using (Brush boxFill = new SolidBrush(Color.FromArgb(240, 253, 250)))
                using (Pen linePen = new Pen(UiTheme.Border))
                {
                    float x = 56f;
                    float y = 42f;
                    float right = e.PageBounds.Width - 56f;
                    float width = Math.Max(420f, right - x);
                    StringFormat centerFmt = new StringFormat { Alignment = StringAlignment.Center };

                    g.DrawString("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM\nĐộc lập – Tự do – Hạnh phúc", subFont, dark, new RectangleF(x, y, width, 40f), centerFmt);
                    y += 46f;
                    g.DrawString("HỢP ĐỒNG DỊCH VỤ CẤP NƯỚC", titleFont, primary, new RectangleF(x, y, width, 28f), centerFmt);
                    y += 28f;
                    g.DrawString(string.Format("Số: HĐN-{0}/{1:yyyy}", customer.CustomerCode, customer.RegisteredAt),
                        subFont, dark, new RectangleF(x, y, width, 22f), centerFmt);
                    y += 26f;

                    g.DrawString("Căn cứ Bộ luật Dân sự số 91/2015/QH13 của Quốc hội nước CHXHCN Việt Nam;\nCăn cứ Nghị định số 117/2007/NĐ-CP và Thông tư số 01/2008/TT-BXD về sản xuất, cung cấp và tiêu thụ nước sạch;\nCăn cứ Phiếu đăng ký sử dụng nước sạch và kết quả khảo sát lắp đặt đồng hồ nước,",
                        italicFont, muted, new RectangleF(x, y, width, 54f));
                    y += 58f;

                    g.DrawString(string.Format("Hôm nay, ngày {0:dd} tháng {0:MM} năm {0:yyyy}, tại trụ sở {1}, chúng tôi gồm:", customer.RegisteredAt, cfg.CompanyName),
                        bodyFont, dark, new RectangleF(x, y, width, 34f));
                    y += 38f;

                    g.FillRectangle(boxFill, x, y, width, 96f);
                    g.DrawRectangle(linePen, x, y, width, 96f);
                    float ay = y + 10f;
                    g.DrawString("I. BÊN CUNG CẤP DỊCH VỤ (GỌI TẮT LÀ BÊN A)", subFont, primary, x + 14f, ay);
                    ay += 22f;
                    g.DrawString(string.Format("Đơn vị cấp nước: {0}     |     MST: {1}", cfg.CompanyName, cfg.TaxCode), bodyFont, dark, x + 14f, ay);
                    ay += 20f;
                    g.DrawString(string.Format("Trụ sở: {0}", cfg.Address), bodyFont, dark, new RectangleF(x + 14f, ay, width - 28f, 20f));
                    ay += 20f;
                    g.DrawString(string.Format("Điện thoại hỗ trợ: {0}     |     Đại diện ký kết: Giám đốc / Người được ủy quyền", cfg.Hotline), bodyFont, dark, x + 14f, ay);
                    y += 108f;

                    g.DrawString("II. KHÁCH HÀNG SỬ DỤNG NƯỚC (GỌI TẮT LÀ BÊN B)", subFont, primary, x, y);
                    y += 22f;
                    g.DrawString(string.Format("Chủ hộ / Đơn vị: {0}     |     Mã khách hàng: {1}", customer.FullName, customer.CustomerCode), bodyFont, dark, x, y);
                    y += 20f;
                    g.DrawString(string.Format("Nhóm đối tượng: {0}     |     SĐT: {1}", customer.CustomerTypeName, customer.Phone ?? string.Empty), bodyFont, dark, x, y);
                    y += 20f;
                    g.DrawString(string.Format("Địa chỉ sử dụng nước: {0}", customer.Address), bodyFont, dark, new RectangleF(x, y, width, 24f));
                    y += 26f;
                    g.DrawLine(linePen, x, y, right, y);
                    y += 14f;

                    string meterCode = meter != null ? meter.MeterCode : "(Theo biên bản lắp đặt)";
                    string serial = meter != null ? meter.SerialNumber : "-";
                    string installDate = meter != null ? meter.InstalledAt.ToString("dd/MM/yyyy") : "-";
                    string initRead = meter != null ? string.Format("{0:N0} m³", meter.InitialReading) : "0 m³";

                    g.DrawString("Điều 1. Nội dung hợp đồng và thông số đồng hồ đo nước", subFont, dark, x, y);
                    y += 22f;
                    g.DrawString(string.Format("Bên A đồng ý cung cấp nước sạch cho Bên B tại địa chỉ {0} qua đồng hồ đo nước mã {1} (Seri: {2}, lắp đặt ngày {3}, chỉ số bàn giao: {4}).",
                        customer.Address, meterCode, serial, installDate, initRead), bodyFont, dark, new RectangleF(x, y, width, 42f));
                    y += 48f;

                    g.DrawString("Điều 2. Biểu giá tiền nước, thuế phí và thanh toán", subFont, dark, x, y);
                    y += 22f;
                    g.DrawString(string.Format("- Giá nước áp dụng theo biểu giá bậc thang hiện hành của nhóm đối tượng \"{0}\", cộng thuế GTGT {1:N0}% và phí bảo vệ môi trường {2:N0}%.",
                        customer.CustomerTypeName, cfg.DefaultVat, cfg.DefaultEnvFee), bodyFont, dark, new RectangleF(x, y, width, 38f));
                    y += 40f;
                    g.DrawString(string.Format("- Chỉ số được ghi định kỳ hằng tháng; Bên B thanh toán trong vòng {0} ngày kể từ ngày phát hành hóa đơn bằng tiền mặt, chuyển khoản hoặc ví điện tử.",
                        cfg.DueDays), bodyFont, dark, new RectangleF(x, y, width, 38f));
                    y += 44f;

                    g.DrawString("Điều 3. Quyền, nghĩa vụ và hiệu lực hợp đồng", subFont, dark, x, y);
                    y += 22f;
                    g.DrawString("Bên A đảm bảo chất lượng, áp lực nước sạch và thông báo kịp thời khi tạm ngừng cấp nước; Bên B có trách nhiệm bảo vệ đồng hồ, không tự ý tháo dỡ kẹp chì và thanh toán đúng hạn. Hợp đồng được lập thành 02 bản có giá trị pháp lý như nhau, mỗi bên giữ 01 bản.",
                        bodyFont, dark, new RectangleF(x, y, width, 58f));
                    y += 72f;

                    g.DrawString("ĐẠI DIỆN BÊN B (KHÁCH HÀNG)", subFont, dark, new RectangleF(x + 20f, y, 230f, 22f), centerFmt);
                    g.DrawString("ĐẠI DIỆN BÊN A (ĐƠN VỊ CẤP NƯỚC)", subFont, dark, new RectangleF(right - 250f, y, 230f, 22f), centerFmt);
                    y += 20f;
                    g.DrawString("(Ký, ghi rõ họ tên)", italicFont, muted, new RectangleF(x + 20f, y, 230f, 18f), centerFmt);
                    g.DrawString("(Ký, ghi rõ họ tên, đóng dấu)", italicFont, muted, new RectangleF(right - 250f, y, 230f, 18f), centerFmt);
                    y += 58f;
                    g.DrawString(customer.FullName, subFont, dark, new RectangleF(x + 20f, y, 230f, 22f), centerFmt);
                    g.DrawString(cfg.CompanyName, bodyFont, primary, new RectangleF(right - 270f, y, 270f, 22f), centerFmt);
                }
                e.HasMorePages = false;
            };
            return doc;
        }

        private static void ShowBuiltInInvoicePreview(DataTable dt)
        {
            using (PrintDocument doc = BuildInvoiceDocument(dt))
            using (PrintPreviewDialog dlg = new PrintPreviewDialog())
            {
                dlg.Document = doc;
                dlg.Width = 980;
                dlg.Height = 740;
                dlg.Text = "Xem trước & In Hóa đơn Tiền nước";
                dlg.ShowDialog();
            }
        }

        private static PrintDocument BuildTableDocument(string title, DataTable dt, string[] cols, string[] headers)
        {
            SystemSettingsModel cfg = AppRepositories.GetSettings();
            int currentRow = 0;
            int pageNumber = 0;
            PrintDocument doc = new PrintDocument();
            doc.DefaultPageSettings.Landscape = true;
            doc.BeginPrint += delegate { currentRow = 0; pageNumber = 0; };
            doc.PrintPage += delegate(object sender, PrintPageEventArgs e)
            {
                pageNumber++;
                Graphics g = e.Graphics;
                using (Font titleFont = new Font("Segoe UI", 14.5f, FontStyle.Bold))
                using (Font boldFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                using (Font bodyFont = new Font("Segoe UI", 9f, FontStyle.Regular))
                using (Brush dark = new SolidBrush(UiTheme.TextPrimary))
                using (Brush primary = new SolidBrush(UiTheme.Primary))
                using (Brush muted = new SolidBrush(UiTheme.TextSecondary))
                using (Brush headerFill = new SolidBrush(Color.FromArgb(241, 245, 249)))
                using (Brush altFill = new SolidBrush(Color.FromArgb(250, 252, 254)))
                using (Pen linePen = new Pen(UiTheme.Border))
                {
                    float x = 44f;
                    float y = 40f;
                    g.DrawString(cfg.CompanyName, boldFont, primary, x, y);
                    y += 20f;
                    g.DrawString(title, titleFont, dark, x, y);
                    y += 28f;
                    g.DrawString(string.Format("Ngày xuất: {0:dd/MM/yyyy HH:mm}  |  Tổng số dòng: {1}", DateTime.Now, dt.Rows.Count), bodyFont, muted, x, y);
                    y += 26f;

                    float usableWidth = Math.Max(400f, e.PageBounds.Width - 88f);
                    float colWidth = usableWidth / cols.Length;
                    g.FillRectangle(headerFill, x, y, usableWidth, 28f);
                    g.DrawRectangle(linePen, x, y, usableWidth, 28f);
                    for (int c = 0; c < headers.Length; c++)
                    {
                        g.DrawString(headers[c], boldFont, dark, new RectangleF(x + c * colWidth + 6, y + 6, colWidth - 10, 20f));
                    }
                    y += 28f;

                    float bottomLimit = e.PageBounds.Height - 58f;
                    while (currentRow < dt.Rows.Count)
                    {
                        if (y + 24f > bottomLimit)
                        {
                            g.DrawString("Trang " + pageNumber, bodyFont, muted, x + usableWidth - 65f, e.PageBounds.Height - 36f);
                            e.HasMorePages = true;
                            return;
                        }

                        if (currentRow % 2 == 1)
                        {
                            g.FillRectangle(altFill, x, y, usableWidth, 24f);
                        }
                        g.DrawRectangle(linePen, x, y, usableWidth, 24f);

                        DataRow row = dt.Rows[currentRow];
                        for (int c = 0; c < cols.Length; c++)
                        {
                            object val = row[cols[c]];
                            string text = (val is decimal || val is double || val is int)
                                ? string.Format("{0:N0}", val)
                                : Convert.ToString(val);
                            g.DrawString(text, bodyFont, dark, new RectangleF(x + c * colWidth + 6, y + 4, colWidth - 10, 18f));
                        }
                        y += 24f;
                        currentRow++;
                    }
                    g.DrawString("Trang " + pageNumber, bodyFont, muted, x + usableWidth - 65f, e.PageBounds.Height - 36f);
                    e.HasMorePages = false;
                }
            };
            return doc;
        }

        private static void ShowBuiltInTablePreview(string title, DataTable dt, string[] cols, string[] headers)
        {
            using (PrintDocument doc = BuildTableDocument(title, dt, cols, headers))
            using (PrintPreviewDialog dlg = new PrintPreviewDialog())
            {
                dlg.Document = doc;
                dlg.Width = 1060;
                dlg.Height = 740;
                dlg.Text = title + " - Xem trước bản in";
                dlg.ShowDialog();
            }
        }
    }
}
