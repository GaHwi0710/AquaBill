using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class ReportsControl : UserControl
    {
        private ComboBox cboPeriod;
        private ComboBox cboGroup;
        private KpiCard kpiVolume;
        private KpiCard kpiBilled;
        private KpiCard kpiCollected;
        private KpiCard kpiOutstanding;
        private DataGridView grid;
        private List<RevenueRow> allRows = new List<RevenueRow>();
        private List<RevenueRow> filteredRows = new List<RevenueRow>();
        private bool isInitializing = true;

        public ReportsControl()
        {
            BackColor = UiTheme.Background;
            DoubleBuffered = true;
            BuildUi();
            isInitializing = false;
            LoadData();
        }

        private void BuildUi()
        {
            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Báo cáo  /  Thống kê doanh thu",
                "Thống kê doanh thu & Sản lượng nước",
                "Phân tích doanh thu, sản lượng, thuế VAT, phí BVMT theo kỳ và nhóm khách hàng từ SQL Server.");

            ErpCard toolbar = new ErpCard { Dock = DockStyle.Top };
            Panel spacer1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };
            FlowLayoutPanel flow = UiTheme.CreateToolbarFlow(toolbar);

            Label lPeriod = new Label { Text = "Kỳ:", Font = UiTheme.FontBold, ForeColor = UiTheme.TextSecondary, AutoSize = true, Margin = new Padding(0, 10, 6, 2) };
            cboPeriod = new ComboBox();
            cboPeriod.SelectedIndexChanged += delegate { if (!isInitializing) ApplyFilters(); };
            ErpCard periodWrap = UiTheme.CreateComboWrapper(cboPeriod, 140, new Padding(0, 2, 12, 2));

            Label lGroup = new Label { Text = "Nhóm KH:", Font = UiTheme.FontBold, ForeColor = UiTheme.TextSecondary, AutoSize = true, Margin = new Padding(0, 10, 6, 2) };
            cboGroup = new ComboBox();
            cboGroup.SelectedIndexChanged += delegate { if (!isInitializing) ApplyFilters(); };
            ErpCard groupWrap = UiTheme.CreateComboWrapper(cboGroup, 195, new Padding(0, 2, 12, 2));

            ErpButton btnExportExcel = new ErpButton { Text = "Xuất tệp Excel (.xlsx)", Kind = ErpButtonKind.Primary, Icon = ErpIcon.BarChart, Width = 172, Margin = new Padding(0, 2, 8, 2) };
            btnExportExcel.Click += OnExportExcelClick;

            ErpButton btnExportCsv = new ErpButton { Text = "Xuất tệp CSV", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Invoice, Width = 122, Margin = new Padding(0, 2, 8, 2) };
            btnExportCsv.Click += OnExportCsvClick;

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Width = 104, Margin = new Padding(0, 2, 4, 2) };
            btnRefresh.Click += delegate { LoadData(); };

            flow.Controls.AddRange(new Control[] { lPeriod, periodWrap, lGroup, groupWrap, btnExportExcel, btnExportCsv, btnRefresh });
            UiTheme.RegisterFlexToolbarControl(toolbar, flow, groupWrap, 195, 340);

            int kpiH = Math.Max(134, TextRenderer.MeasureText("Ag", UiTheme.FontTitle).Height * 2 + 76);
            TableLayoutPanel kpiRow = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = kpiH,
                ColumnCount = 4,
                RowCount = 1,
                BackColor = UiTheme.Background,
                Padding = new Padding(0, 2, 0, 2)
            };
            for (int i = 0; i < 4; i++)
            {
                kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            }

            kpiVolume = new KpiCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), TitleText = "Tổng sản lượng tiêu thụ", IconType = ErpIcon.Gauge, AccentColor = UiTheme.Primary };
            kpiBilled = new KpiCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), TitleText = "Tổng doanh thu phải thu", IconType = ErpIcon.Invoice, AccentColor = UiTheme.Accent };
            kpiCollected = new KpiCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), TitleText = "Tổng tiền đã thu", IconType = ErpIcon.CreditCard, AccentColor = UiTheme.Success };
            kpiOutstanding = new KpiCard { Dock = DockStyle.Fill, Margin = new Padding(0), TitleText = "Còn nợ & Tỷ lệ thu", IconType = ErpIcon.AlertClock, AccentColor = UiTheme.Danger };

            kpiRow.Controls.Add(kpiVolume, 0, 0);
            kpiRow.Controls.Add(kpiBilled, 1, 0);
            kpiRow.Controls.Add(kpiCollected, 2, 0);
            kpiRow.Controls.Add(kpiOutstanding, 3, 0);

            Panel spacer2 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };

            grid = new DataGridView();
            UiTheme.StyleGrid(grid);
            ErpCard gridCard = UiTheme.WrapGridInCard(grid);

            Controls.Add(gridCard);
            Controls.Add(spacer2);
            Controls.Add(kpiRow);
            Controls.Add(spacer1);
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
                    allRows = data;
                    PopulateFilterOptions();
                    ApplyFilters();
                },
                delegate(Exception ex)
                {
                    UiTheme.ShowMessage("Lỗi tải thống kê doanh thu: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private void PopulateFilterOptions()
        {
            isInitializing = true;
            string prevPeriod = cboPeriod.SelectedItem as string;
            string prevGroup = cboGroup.SelectedItem as string;

            cboPeriod.Items.Clear();
            cboPeriod.Items.Add("Tất cả kỳ");
            foreach (string p in allRows.Select(r => r.Period).Distinct().OrderByDescending(x => x))
            {
                cboPeriod.Items.Add(p);
            }
            cboPeriod.SelectedIndex = !string.IsNullOrEmpty(prevPeriod) && cboPeriod.Items.Contains(prevPeriod)
                ? cboPeriod.Items.IndexOf(prevPeriod) : 0;

            cboGroup.Items.Clear();
            cboGroup.Items.Add("Tất cả nhóm KH");
            foreach (string g in allRows.Select(r => r.CustomerTypeName).Distinct().OrderBy(x => x))
            {
                cboGroup.Items.Add(g);
            }
            cboGroup.SelectedIndex = !string.IsNullOrEmpty(prevGroup) && cboGroup.Items.Contains(prevGroup)
                ? cboGroup.Items.IndexOf(prevGroup) : 0;
            isInitializing = false;
        }

        private void ApplyFilters()
        {
            string selPeriod = cboPeriod.SelectedIndex > 0 ? Convert.ToString(cboPeriod.SelectedItem) : null;
            string selGroup = cboGroup.SelectedIndex > 0 ? Convert.ToString(cboGroup.SelectedItem) : null;

            filteredRows = allRows.Where(r =>
                (string.IsNullOrEmpty(selPeriod) || r.Period == selPeriod) &&
                (string.IsNullOrEmpty(selGroup) || r.CustomerTypeName == selGroup)
            ).ToList();

            int totalInv = filteredRows.Sum(r => r.InvoiceCount);
            decimal totalCons = filteredRows.Sum(r => r.TotalConsumption);
            decimal totalBilled = filteredRows.Sum(r => r.TotalBilled);
            decimal totalCollected = filteredRows.Sum(r => r.TotalCollected);
            decimal totalOut = filteredRows.Sum(r => r.TotalOutstanding);
            decimal collectRate = totalBilled > 0m ? (totalCollected * 100m / totalBilled) : 0m;

            kpiVolume.ValueText = string.Format("{0:N0} m³", totalCons);
            kpiVolume.SubtitleText = string.Format("Tổng số {0:N0} hóa đơn", totalInv);
            kpiBilled.ValueText = string.Format("{0:N0} đ", totalBilled);
            kpiBilled.SubtitleText = "Đã gồm VAT + phí BVMT";
            kpiCollected.ValueText = string.Format("{0:N0} đ", totalCollected);
            kpiCollected.SubtitleText = string.Format("Tỷ lệ thu hồi: {0:0.0}%", collectRate);
            kpiOutstanding.ValueText = string.Format("{0:N0} đ", totalOut);
            kpiOutstanding.SubtitleText = totalOut > 0m ? "Cần theo dõi thu hồi" : "Đã thu đủ 100%";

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

            UiTheme.SetGridCol(grid, "Period", 72f, 64);
            UiTheme.SetGridCol(grid, "Type", 162f, 128);
            UiTheme.SetGridCol(grid, "Count", 62f, 52);
            UiTheme.SetGridCol(grid, "Cons", 108f, 78);
            UiTheme.SetGridCol(grid, "Water", 92f, 78);
            UiTheme.SetGridCol(grid, "Tax", 72f, 66);
            UiTheme.SetGridCol(grid, "Env", 84f, 74);
            UiTheme.SetGridCol(grid, "Billed", 92f, 78);
            UiTheme.SetGridCol(grid, "Collected", 92f, 78);
            UiTheme.SetGridCol(grid, "Outstanding", 92f, 78);

            for (int i = 2; i < grid.Columns.Count; i++)
            {
                grid.Columns[i].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }

            foreach (RevenueRow r in filteredRows)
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

        private void OnExportExcelClick(object sender, EventArgs e)
        {
            if (filteredRows == null || filteredRows.Count == 0)
            {
                UiTheme.ShowMessage("Không có dữ liệu thống kê doanh thu để xuất Excel.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Excel Workbook (*.xlsx)|*.xlsx", FileName = "AquaBill_ThongKeDoanhThu.xlsx" })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;
                List<RevenueRow> snapshot = new List<RevenueRow>(filteredRows);
                string path = sfd.FileName;
                List<ExcelColumnDef> cols = new List<ExcelColumnDef>
                {
                    new ExcelColumnDef("Kỳ", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((RevenueRow)x).Period),
                    new ExcelColumnDef("Nhóm khách hàng", ExcelCellFormat.Text, ExcelAlign.Left, false, x => ((RevenueRow)x).CustomerTypeName),
                    new ExcelColumnDef("Số HĐ", ExcelCellFormat.Integer, ExcelAlign.Right, true, x => ((RevenueRow)x).InvoiceCount),
                    new ExcelColumnDef("Sản lượng (m³)", ExcelCellFormat.Quantity, ExcelAlign.Right, true, x => ((RevenueRow)x).TotalConsumption),
                    new ExcelColumnDef("Tiền nước (đ)", ExcelCellFormat.Currency, ExcelAlign.Right, true, x => ((RevenueRow)x).TotalWaterAmount),
                    new ExcelColumnDef("VAT (đ)", ExcelCellFormat.Currency, ExcelAlign.Right, true, x => ((RevenueRow)x).TotalTaxAmount),
                    new ExcelColumnDef("Phí BVMT (đ)", ExcelCellFormat.Currency, ExcelAlign.Right, true, x => ((RevenueRow)x).TotalEnvFeeAmount),
                    new ExcelColumnDef("Phải thu (đ)", ExcelCellFormat.Currency, ExcelAlign.Right, true, x => ((RevenueRow)x).TotalBilled),
                    new ExcelColumnDef("Đã thu (đ)", ExcelCellFormat.Currency, ExcelAlign.Right, true, x => ((RevenueRow)x).TotalCollected),
                    new ExcelColumnDef("Còn nợ (đ)", ExcelCellFormat.Currency, ExcelAlign.Right, true, x => ((RevenueRow)x).TotalOutstanding)
                };

                UiTheme.RunAsync(
                    this,
                    delegate
                    {
                        ExcelService.ExportWorkbook(path, "THỐNG KÊ DOANH THU NƯỚC SẠCH",
                            string.Format("Ngày xuất: {0:dd/MM/yyyy HH:mm} | Tổng số dòng: {1}", DateTime.Now, snapshot.Count), cols, snapshot);
                        return true;
                    },
                    delegate
                    {
                        UiTheme.ShowMessage("Đã xuất file Excel (.xlsx) thành công!\n" + path, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    },
                    delegate(Exception ex)
                    {
                        UiTheme.ShowMessage(ex.Message, "Lỗi xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    });
            }
        }

        private void OnExportCsvClick(object sender, EventArgs e)
        {
            if (filteredRows == null || filteredRows.Count == 0)
            {
                UiTheme.ShowMessage("Không có dữ liệu thống kê doanh thu để xuất.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "CSV File (*.csv)|*.csv", FileName = "AquaBill_ThongKeDoanhThu.csv" })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;
                try
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("Ky,NhomKH,SoHD,SanLuongM3,TienNuoc,VAT,PhiBVMT,PhaiThu,DaThu,ConNo");
                    foreach (RevenueRow r in filteredRows)
                    {
                        sb.AppendLine(string.Format("{0},{1},{2},{3},{4},{5},{6},{7},{8},{9}",
                            UiTheme.CsvEscape(r.Period), UiTheme.CsvEscape(r.CustomerTypeName), r.InvoiceCount, r.TotalConsumption,
                            r.TotalWaterAmount, r.TotalTaxAmount, r.TotalEnvFeeAmount,
                            r.TotalBilled, r.TotalCollected, r.TotalOutstanding));
                    }
                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    UiTheme.ShowMessage("Đã xuất file CSV thành công!", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    UiTheme.ShowMessage("Không thể ghi file CSV: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
