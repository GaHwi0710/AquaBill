using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Reports;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class ReportsControl : UserControl
    {
        private DataGridView grid;
        private List<RevenueRow> rows = new List<RevenueRow>();

        public ReportsControl()
        {
            BackColor = UiTheme.Background;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            Panel header = UiTheme.CreateHeaderBanner("Báo cáo thống kê & Crystal Reports 2022", "Tổng hợp doanh thu, sản lượng, công nợ từ SQL Server Views và xuất/in qua Crystal Report.");

            Panel toolbar = new Panel { Dock = DockStyle.Top, Height = 48 };

            Button btnCrystalRev = new Button { Text = "In Báo cáo Doanh thu (Crystal)", Width = 215, Location = new Point(0, 6) };
            UiTheme.StylePrimaryButton(btnCrystalRev);
            btnCrystalRev.Click += delegate
            {
                try { CrystalReportService.PreviewRevenueReport(); }
                catch (Exception ex) { MessageBox.Show("Lỗi mở báo cáo doanh thu: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };

            Button btnCrystalDebt = new Button { Text = "In Báo cáo Công nợ (Crystal)", Width = 205, Location = new Point(225, 6) };
            UiTheme.StyleSecondaryButton(btnCrystalDebt);
            btnCrystalDebt.Click += delegate
            {
                try { CrystalReportService.PreviewDebtReport(); }
                catch (Exception ex) { MessageBox.Show("Lỗi mở báo cáo công nợ: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };

            Button btnExportCsv = new Button { Text = "Xuất Excel/CSV", Width = 130, Location = new Point(440, 6) };
            UiTheme.StyleSecondaryButton(btnExportCsv);
            btnExportCsv.Click += OnExportCsvClick;

            toolbar.Controls.AddRange(new Control[] { btnCrystalRev, btnCrystalDebt, btnExportCsv });

            grid = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleGrid(grid);

            Controls.Add(grid);
            Controls.Add(toolbar);
            Controls.Add(header);
        }

        private void LoadData()
        {
            try
            {
                rows = AppRepositories.GetMonthlyRevenue();
                grid.Rows.Clear();
                grid.Columns.Clear();
                grid.Columns.Add("Period", "Kỳ");
                grid.Columns.Add("Type", "Nhóm khách hàng");
                grid.Columns.Add("Count", "Số HĐ");
                grid.Columns.Add("Cons", "Sản lượng (m³)");
                grid.Columns.Add("Water", "Tiền nước");
                grid.Columns.Add("Tax", "VAT");
                grid.Columns.Add("Env", "Phí BVMT");
                grid.Columns.Add("Billed", "Phải thu");
                grid.Columns.Add("Collected", "Đã thu");
                grid.Columns.Add("Outstanding", "Còn nợ");

                foreach (RevenueRow r in rows)
                {
                    grid.Rows.Add(r.Period, r.CustomerTypeName, r.InvoiceCount,
                        string.Format("{0:N0}", r.TotalConsumption),
                        string.Format("{0:N0}", r.TotalWaterAmount),
                        string.Format("{0:N0}", r.TotalTaxAmount),
                        string.Format("{0:N0}", r.TotalEnvFeeAmount),
                        string.Format("{0:N0}", r.TotalBilled),
                        string.Format("{0:N0}", r.TotalCollected),
                        string.Format("{0:N0}", r.TotalOutstanding));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải báo cáo doanh thu: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnExportCsvClick(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "CSV File (*.csv)|*.csv", FileName = "AquaBill_BaoCaoDoanhThu.csv" })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;
                try
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("Ky,NhomKH,SoHD,SanLuongM3,TienNuoc,VAT,PhiBVMT,PhaiThu,DaThu,ConNo");
                    foreach (RevenueRow r in rows)
                    {
                        sb.AppendLine(string.Format("{0},{1},{2},{3},{4},{5},{6},{7},{8},{9}",
                            r.Period, r.CustomerTypeName, r.InvoiceCount, r.TotalConsumption,
                            r.TotalWaterAmount, r.TotalTaxAmount, r.TotalEnvFeeAmount,
                            r.TotalBilled, r.TotalCollected, r.TotalOutstanding));
                    }
                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show("Đã xuất file CSV thành công!", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Không thể ghi file CSV: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
