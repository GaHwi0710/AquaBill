using System;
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
            return DbHelper.QueryTable("SELECT * FROM dbo.vw_DebtAging ORDER BY overdue_days DESC, remaining_amount DESC");
        }

        public static void PreviewInvoice(int invoiceId)
        {
            DataTable dt = LoadInvoicePrintTable(invoiceId);
            if (dt.Rows.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu chi tiết để in hóa đơn.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                new string[] { "Kỳ", "Nhóm KH", "Số HĐ", "Sản lượng (m³)", "Tiền nước", "VAT", "BVMT", "Phải thu", "Đã thu", "Còn nợ" });
        }

        public static void PreviewDebtReport()
        {
            DataTable dt = LoadDebtReportTable();
            if (TryOpenCrystalViewer("rptCongNo.rpt", dt, "Báo Cáo Công Nợ Quá Hạn"))
            {
                return;
            }

            ShowBuiltInTablePreview("BÁO CÁO CÔNG NỢ KHÁCH HÀNG", dt,
                new string[] { "invoice_code", "customer_name", "period", "total_amount", "paid_amount", "remaining_amount", "overdue_days" },
                new string[] { "Mã HĐ", "Khách hàng", "Kỳ", "Tổng tiền", "Đã trả", "Còn nợ", "Quá hạn (ngày)" });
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

        private static void ShowBuiltInInvoicePreview(DataTable dt)
        {
            DataRow head = dt.Rows[0];
            SystemSettingsModel cfg = AppRepositories.GetSettings();

            using (PrintDocument doc = new PrintDocument())
            {
                doc.PrintPage += delegate(object sender, PrintPageEventArgs e)
                {
                    Graphics g = e.Graphics;
                    using (Font titleFont = new Font("Segoe UI", 15f, FontStyle.Bold))
                    using (Font h2Font = new Font("Segoe UI", 11f, FontStyle.Bold))
                    using (Font bodyFont = new Font("Segoe UI", 10f, FontStyle.Regular))
                    using (Font boldFont = new Font("Segoe UI", 10f, FontStyle.Bold))
                    using (Brush dark = new SolidBrush(UiTheme.TextPrimary))
                    using (Brush primary = new SolidBrush(UiTheme.Primary))
                    using (Brush muted = new SolidBrush(UiTheme.TextSecondary))
                    using (Brush headerFill = new SolidBrush(Color.FromArgb(241, 245, 249)))
                    using (Pen linePen = new Pen(UiTheme.Border))
                    {
                        float x = 50f;
                        float y = 50f;
                        float right = e.MarginBounds.Right;

                        g.DrawString(cfg.CompanyName, h2Font, primary, x, y);
                        y += 22f;
                        g.DrawString(string.Format("MST: {0} | Tổng đài: {1} | {2}", cfg.TaxCode, cfg.Hotline, cfg.Address), bodyFont, muted, x, y);
                        y += 32f;

                        g.DrawLine(linePen, x, y, right, y);
                        y += 16f;

                        g.DrawString("HÓA ĐƠN TIỀN NƯỚC SẠCH", titleFont, dark, x, y);
                        y += 28f;
                        g.DrawString(string.Format("Mã hóa đơn: {0}   |   Kỳ: {1}   |   Trạng thái: {2}",
                            DbHelper.SafeString(head, "invoice_code"),
                            DbHelper.SafeString(head, "period"),
                            UiTheme.TranslateInvoiceStatus(DbHelper.SafeString(head, "status"))), boldFont, dark, x, y);
                        y += 28f;

                        g.DrawString(string.Format("Khách hàng: {0} ({1})", DbHelper.SafeString(head, "customer_name"), DbHelper.SafeString(head, "customer_code")), bodyFont, dark, x, y);
                        y += 20f;
                        g.DrawString(string.Format("Nhóm: {0}   |   SĐT: {1}", DbHelper.SafeString(head, "customer_type_name"), DbHelper.SafeString(head, "customer_phone")), bodyFont, dark, x, y);
                        y += 20f;
                        g.DrawString(string.Format("Địa chỉ: {0}", DbHelper.SafeString(head, "customer_address")), bodyFont, dark, x, y);
                        y += 26f;

                        g.DrawString(string.Format("Chỉ số đầu kỳ: {0:N0} m³   ->   Chỉ số cuối kỳ: {1:N0} m³   |   Tiêu thụ: {2:N0} m³",
                            DbHelper.SafeDecimal(head, "previous_reading"),
                            DbHelper.SafeDecimal(head, "current_reading"),
                            DbHelper.SafeDecimal(head, "consumption")), boldFont, primary, x, y);
                        y += 30f;

                        g.FillRectangle(headerFill, x, y, right - x, 26f);
                        g.DrawString("Bậc", boldFont, dark, x + 8, y + 4);
                        g.DrawString("Mức tiêu thụ", boldFont, dark, x + 70, y + 4);
                        g.DrawString("Sản lượng", boldFont, dark, x + 260, y + 4);
                        g.DrawString("Đơn giá", boldFont, dark, x + 365, y + 4);
                        g.DrawString("Thành tiền", boldFont, dark, x + 480, y + 4);
                        y += 30f;

                        foreach (DataRow row in dt.Rows)
                        {
                            g.DrawString("Bậc " + DbHelper.SafeInt(row, "tier_order"), bodyFont, dark, x + 8, y);
                            g.DrawString(DbHelper.SafeString(row, "range_label"), bodyFont, dark, x + 70, y);
                            g.DrawString(string.Format("{0:N0} m³", DbHelper.SafeDecimal(row, "quantity")), bodyFont, dark, x + 260, y);
                            g.DrawString(string.Format("{0:N0} đ", DbHelper.SafeDecimal(row, "unit_price")), bodyFont, dark, x + 365, y);
                            g.DrawString(string.Format("{0:N0} đ", DbHelper.SafeDecimal(row, "tier_amount")), boldFont, dark, x + 480, y);
                            y += 24f;
                        }

                        y += 14f;
                        g.DrawLine(linePen, x, y, right, y);
                        y += 14f;

                        g.DrawString(string.Format("Tiền nước trước thuế: {0:N0} đ", DbHelper.SafeDecimal(head, "water_amount")), bodyFont, dark, x, y);
                        y += 22f;
                        g.DrawString(string.Format("Thuế VAT: {0:N0} đ", DbHelper.SafeDecimal(head, "tax_amount")), bodyFont, dark, x, y);
                        y += 22f;
                        g.DrawString(string.Format("Phí bảo vệ môi trường: {0:N0} đ", DbHelper.SafeDecimal(head, "env_fee_amount")), bodyFont, dark, x, y);
                        y += 28f;
                        g.DrawString(string.Format("TỔNG TIỀN THANH TOÁN: {0:N0} đ", DbHelper.SafeDecimal(head, "total_amount")), titleFont, primary, x, y);
                        y += 28f;
                        g.DrawString(string.Format("Đã thanh toán: {0:N0} đ   |   Còn nợ: {1:N0} đ",
                            DbHelper.SafeDecimal(head, "paid_amount"),
                            DbHelper.SafeDecimal(head, "remaining_amount")), boldFont, dark, x, y);
                    }
                    e.HasMorePages = false;
                };

                using (PrintPreviewDialog dlg = new PrintPreviewDialog())
                {
                    dlg.Document = doc;
                    dlg.Width = 960;
                    dlg.Height = 720;
                    dlg.Text = "Xem trước & In Hóa đơn Tiền nước";
                    dlg.ShowDialog();
                }
            }
        }

        private static void ShowBuiltInTablePreview(string title, DataTable dt, string[] cols, string[] headers)
        {
            int currentRow = 0;
            int pageNumber = 0;
            using (PrintDocument doc = new PrintDocument())
            {
                doc.DefaultPageSettings.Landscape = true;
                doc.BeginPrint += delegate { currentRow = 0; pageNumber = 0; };
                doc.PrintPage += delegate(object sender, PrintPageEventArgs e)
                {
                    pageNumber++;
                    Graphics g = e.Graphics;
                    using (Font titleFont = new Font("Segoe UI", 14f, FontStyle.Bold))
                    using (Font boldFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                    using (Font bodyFont = new Font("Segoe UI", 9f, FontStyle.Regular))
                    using (Brush dark = new SolidBrush(UiTheme.TextPrimary))
                    using (Brush primary = new SolidBrush(UiTheme.Primary))
                    using (Brush muted = new SolidBrush(UiTheme.TextSecondary))
                    using (Brush headerFill = new SolidBrush(Color.FromArgb(241, 245, 249)))
                    {
                        float x = 40f;
                        float y = 40f;
                        g.DrawString(title, titleFont, primary, x, y);
                        y += 28f;
                        g.DrawString(string.Format("Ngày xuất: {0:dd/MM/yyyy HH:mm} | Tổng số dòng: {1}", DateTime.Now, dt.Rows.Count), bodyFont, dark, x, y);
                        y += 28f;

                        float usableWidth = Math.Max(400f, e.PageBounds.Width - 80f);
                        float colWidth = usableWidth / cols.Length;
                        g.FillRectangle(headerFill, x, y, usableWidth, 24f);
                        for (int c = 0; c < headers.Length; c++)
                        {
                            g.DrawString(headers[c], boldFont, dark, new RectangleF(x + c * colWidth + 4, y + 4, colWidth - 6, 20f));
                        }
                        y += 28f;

                        float bottomLimit = e.PageBounds.Height - 55f;
                        while (currentRow < dt.Rows.Count)
                        {
                            if (y + 22f > bottomLimit)
                            {
                                g.DrawString("Trang " + pageNumber, bodyFont, muted, usableWidth - 20f, e.PageBounds.Height - 36f);
                                e.HasMorePages = true;
                                return;
                            }

                            DataRow row = dt.Rows[currentRow];
                            for (int c = 0; c < cols.Length; c++)
                            {
                                object val = row[cols[c]];
                                string text = (val is decimal || val is double || val is int)
                                    ? string.Format("{0:N0}", val)
                                    : Convert.ToString(val);
                                g.DrawString(text, bodyFont, dark, new RectangleF(x + c * colWidth + 4, y, colWidth - 6, 20f));
                            }
                            y += 22f;
                            currentRow++;
                        }
                        g.DrawString("Trang " + pageNumber, bodyFont, muted, usableWidth - 20f, e.PageBounds.Height - 36f);
                        e.HasMorePages = false;
                    }
                };

                using (PrintPreviewDialog dlg = new PrintPreviewDialog())
                {
                    dlg.Document = doc;
                    dlg.Width = 1040;
                    dlg.Height = 720;
                    dlg.Text = title + " - Xem trước bản in";
                    dlg.ShowDialog();
                }
            }
        }
    }
}
