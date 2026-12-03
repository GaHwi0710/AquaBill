using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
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
            DoubleBuffered = true;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Báo cáo  /  Thống kê & Crystal Reports 2022",
                "Báo cáo thống kê & Crystal Reports 2022",
                "Tổng hợp doanh thu, sản lượng, công nợ từ SQL Server Views và xem trước / in ấn qua Crystal Reports Adapter.");

            ErpCard toolbar = new ErpCard { Dock = DockStyle.Top, Height = 56, Padding = new Padding(12, 10, 12, 10) };
            Panel spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };

            ErpButton btnCrystalRev = new ErpButton { Text = "In Báo cáo Doanh thu (Crystal)", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Printer, Location = new Point(12, 10), Width = 224 };
            btnCrystalRev.Click += delegate
            {
                try { CrystalReportService.PreviewRevenueReport(); }
                catch (Exception ex) { MessageBox.Show("Lỗi mở báo cáo doanh thu: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };

            ErpButton btnCrystalDebt = new ErpButton { Text = "In Báo cáo Công nợ (Crystal)", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Printer, Location = new Point(246, 10), Width = 216 };
            btnCrystalDebt.Click += delegate
            {
                try { CrystalReportService.PreviewDebtReport(); }
                catch (Exception ex) { MessageBox.Show("Lỗi mở báo cáo công nợ: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };

            ErpButton btnExportCsv = new ErpButton { Text = "Xuất CSV", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.BarChart, Location = new Point(472, 10), Width = 112 };
            btnExportCsv.Click += OnExportCsvClick;

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Location = new Point(594, 10), Width = 106 };
            btnRefresh.Click += delegate { LoadData(); };

            toolbar.Controls.AddRange(new Control[] { btnCrystalRev, btnCrystalDebt, btnExportCsv, btnRefresh });

            grid = new DataGridView();
            UiTheme.StyleGrid(grid);
            ErpCard gridCard = UiTheme.WrapGridInCard(grid);

            Controls.Add(gridCard);
            Controls.Add(spacer);
            Controls.Add(toolbar);
            Controls.Add(header);
        }

        private void LoadData()
        {
            UiTheme.RunAsync(
                this,
                delegate { return AppRepositories.GetMonthlyRevenue(); },
                delegate(List<RevenueRow> data)
                {
                    rows = data;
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

                    grid.Columns["Period"].FillWeight = 62f;
                    grid.Columns["Type"].FillWeight = 165f;
                    grid.Columns["Count"].FillWeight = 55f;
                    grid.Columns["Cons"].FillWeight = 95f;
                    grid.Columns["Water"].FillWeight = 95f;
                    grid.Columns["Tax"].FillWeight = 75f;
                    grid.Columns["Env"].FillWeight = 80f;
                    grid.Columns["Billed"].FillWeight = 95f;
                    grid.Columns["Collected"].FillWeight = 90f;
                    grid.Columns["Outstanding"].FillWeight = 95f;

                    for (int i = 2; i < grid.Columns.Count; i++)
                    {
                        grid.Columns[i].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    }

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
                },
                delegate(Exception ex)
                {
                    MessageBox.Show("Lỗi tải báo cáo doanh thu: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private void OnExportCsvClick(object sender, EventArgs e)
        {
            if (rows == null || rows.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu báo cáo doanh thu để xuất.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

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
                            UiTheme.CsvEscape(r.Period), UiTheme.CsvEscape(r.CustomerTypeName), r.InvoiceCount, r.TotalConsumption,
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
