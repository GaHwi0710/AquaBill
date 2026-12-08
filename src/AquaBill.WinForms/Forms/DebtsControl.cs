using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Reports;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class DebtsControl : UserControl
    {
        private DataGridView grid;
        private TextBox txtSearch;
        private Label lblSummary;
        private List<DebtRow> rows = new List<DebtRow>();

        public DebtsControl()
        {
            BackColor = UiTheme.Background;
            DoubleBuffered = true;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Nghiệp vụ  /  Công nợ quá hạn",
                "Theo dõi & Thu hồi công nợ",
                "Tổng hợp hóa đơn còn dư nợ, thu nợ nhanh và in báo cáo công nợ.");

            ErpCard toolbar = new ErpCard { Dock = DockStyle.Top };
            Panel spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };

            Panel summaryBar = new Panel { Dock = DockStyle.Top, Height = Math.Max(28, TextRenderer.MeasureText("ĐÁgpy", UiTheme.FontBold).Height + 10), BackColor = UiTheme.Surface };
            lblSummary = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Padding = new Padding(2, 2, 2, 0), Font = UiTheme.FontBold, ForeColor = UiTheme.Danger };
            summaryBar.Controls.Add(lblSummary);
            toolbar.Controls.Add(summaryBar);

            FlowLayoutPanel flow = UiTheme.CreateToolbarFlow(toolbar);

            txtSearch = new TextBox();
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã hóa đơn, khách hàng...");
            txtSearch.TextChanged += delegate { BindGrid(); };
            ErpCard searchWrap = UiTheme.CreateInputWrapper(txtSearch, 230, new Padding(0, 2, 8, 2));

            ErpButton btnCollect = new ErpButton { Text = "Thu nợ hóa đơn chọn", Kind = ErpButtonKind.Primary, Icon = ErpIcon.CreditCard, Width = 170, Margin = new Padding(0, 2, 8, 2) };
            btnCollect.Enabled = AuthService.HasRole("admin", "accountant");
            btnCollect.Click += OnCollectClick;

            ErpButton btnDebtNotice = new ErpButton { Text = "In giấy báo nợ", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Printer, Width = 148, Margin = new Padding(0, 2, 8, 2) };
            btnDebtNotice.Click += OnPrintDebtNoticeClick;

            ErpButton btnPrint = new ErpButton { Text = "In BC công nợ", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Printer, Width = 136, Margin = new Padding(0, 2, 8, 2) };
            btnPrint.Click += delegate
            {
                try { CrystalReportService.PreviewDebtReport(); }
                catch (Exception ex) { UiTheme.ShowMessage("Lỗi mở báo cáo: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };

            ErpButton btnExcel = new ErpButton { Text = "Xuất Excel", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.BarChart, Width = 114, Margin = new Padding(0, 2, 8, 2) };
            btnExcel.Click += OnExportExcelClick;

            ErpButton btnCsv = new ErpButton { Text = "Xuất CSV", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Invoice, Width = 100, Margin = new Padding(0, 2, 8, 2) };
            btnCsv.Click += OnExportCsvClick;

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Width = 100, Margin = new Padding(0, 2, 4, 2) };
            btnRefresh.Click += delegate { LoadData(); };

            flow.Controls.AddRange(new Control[] { searchWrap, btnCollect, btnDebtNotice, btnPrint, btnExcel, btnCsv, btnRefresh });
            UiTheme.RegisterFlexToolbarControl(toolbar, flow, searchWrap, 230, 440);

            grid = new DataGridView();
            UiTheme.StyleGrid(grid);
            grid.DefaultCellStyle.Padding = new Padding(4, 5, 4, 5);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 5, 4, 5);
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
                delegate { return AppRepositories.GetDebtRows(); },
                delegate(List<DebtRow> data)
                {
                    rows = data;
                    decimal totalDebt = rows.Sum(r => r.RemainingAmount);
                    int overdue = rows.Count(r => r.OverdueDays > 0 || r.Status == "overdue");
                    lblSummary.Text = string.Format("Tổng dư nợ hiện tại: {0:N0} đ   •   {1} hóa đơn đang nợ ({2} hóa đơn quá hạn)", totalDebt, rows.Count, overdue);
                    BindGrid();
                },
                delegate(Exception ex)
                {
                    UiTheme.ShowMessage("Lỗi tải công nợ: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private void OnExportExcelClick(object sender, EventArgs e)
        {
            if (rows == null || rows.Count == 0)
            {
                UiTheme.ShowMessage("Không có công nợ để xuất Excel.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Excel Workbook (*.xlsx)|*.xlsx", FileName = "AquaBill_CongNo.xlsx" })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;
                List<DebtRow> snapshot = new List<DebtRow>(rows);
                string path = sfd.FileName;
                List<ExcelColumnDef> cols = new List<ExcelColumnDef>
                {
                    new ExcelColumnDef("Mã HĐ", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((DebtRow)x).InvoiceCode),
                    new ExcelColumnDef("Mã KH", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((DebtRow)x).CustomerCode),
                    new ExcelColumnDef("Khách hàng", ExcelCellFormat.Text, ExcelAlign.Left, false, x => ((DebtRow)x).CustomerName),
                    new ExcelColumnDef("Kỳ", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((DebtRow)x).Period),
                    new ExcelColumnDef("Tổng tiền (đ)", ExcelCellFormat.Currency, ExcelAlign.Right, true, x => ((DebtRow)x).TotalAmount),
                    new ExcelColumnDef("Đã trả (đ)", ExcelCellFormat.Currency, ExcelAlign.Right, true, x => ((DebtRow)x).PaidAmount),
                    new ExcelColumnDef("Còn nợ (đ)", ExcelCellFormat.Currency, ExcelAlign.Right, true, x => ((DebtRow)x).RemainingAmount),
                    new ExcelColumnDef("Hạn TT", ExcelCellFormat.Date, ExcelAlign.Center, false, x => ((DebtRow)x).DueDate.HasValue ? (object)((DebtRow)x).DueDate.Value : null),
                    new ExcelColumnDef("Trạng thái", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((DebtRow)x).Status),
                    new ExcelColumnDef("Quá hạn (ngày)", ExcelCellFormat.Integer, ExcelAlign.Right, false, x => ((DebtRow)x).OverdueDays),
                    new ExcelColumnDef("Nhóm tuổi nợ", ExcelCellFormat.Text, ExcelAlign.Center, false, x => UiTheme.GetDebtAgingBucket(((DebtRow)x).OverdueDays))
                };

                UiTheme.RunAsync(
                    this,
                    delegate
                    {
                        ExcelService.ExportWorkbook(path, "BÁO CÁO CÔNG NỢ KHÁCH HÀNG",
                            string.Format("Ngày xuất: {0:dd/MM/yyyy HH:mm} | Tổng hóa đơn nợ: {1}", DateTime.Now, snapshot.Count), cols, snapshot);
                        return true;
                    },
                    delegate
                    {
                        UiTheme.ShowMessage("Đã xuất file Excel công nợ (.xlsx) thành công!\n" + path, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    },
                    delegate(Exception ex)
                    {
                        UiTheme.ShowMessage(ex.Message, "Lỗi xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    });
            }
        }

        private void OnExportCsvClick(object sender, EventArgs e)
        {
            if (rows == null || rows.Count == 0)
            {
                UiTheme.ShowMessage("Không có công nợ để xuất CSV.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "CSV File (*.csv)|*.csv", FileName = "AquaBill_CongNo.csv" })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;
                try
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("MaHD,MaKH,KhachHang,Ky,TongTien,DaTra,ConNo,HanTT,TrangThai,QuaHanNgay");
                    foreach (DebtRow r in rows)
                    {
                        sb.AppendLine(string.Format("{0},{1},{2},{3},{4},{5},{6},{7},{8},{9}",
                            UiTheme.CsvEscape(r.InvoiceCode), UiTheme.CsvEscape(r.CustomerCode), UiTheme.CsvEscape(r.CustomerName),
                            UiTheme.CsvEscape(r.Period), r.TotalAmount, r.PaidAmount, r.RemainingAmount,
                            r.DueDate.HasValue ? r.DueDate.Value.ToString("dd/MM/yyyy") : "", UiTheme.CsvEscape(r.Status), r.OverdueDays));
                    }
                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    UiTheme.ShowMessage("Đã xuất báo cáo công nợ CSV thành công!", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    UiTheme.ShowMessage("Không thể ghi file CSV: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void BindGrid()
        {
            string q = (txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            List<DebtRow> filtered = rows.Where(r =>
                string.IsNullOrEmpty(q) || r.InvoiceCode.ToLowerInvariant().Contains(q) || r.CustomerName.ToLowerInvariant().Contains(q)
            ).ToList();

            grid.Rows.Clear();
            grid.Columns.Clear();
            grid.Columns.Add("Id", "Id");
            grid.Columns["Id"].Visible = false;
            grid.Columns.Add("Code", "Mã HĐ");
            grid.Columns.Add("Cust", "Khách hàng");
            grid.Columns.Add("Period", "Kỳ");
            grid.Columns.Add("Total", "Tổng tiền");
            grid.Columns.Add("Paid", "Đã trả");
            grid.Columns.Add("Remain", "Còn nợ");
            grid.Columns.Add("Due", "Hạn TT");
            grid.Columns.Add("Status", "Trạng thái");
            grid.Columns.Add("Overdue", "Quá hạn (ngày)");
            grid.Columns.Add("Aging", "Nhóm tuổi nợ");

            UiTheme.SetGridCol(grid, "Code", 122f, 112);
            UiTheme.SetGridCol(grid, "Cust", 128f, 108);
            UiTheme.SetGridCol(grid, "Period", 68f, 64);
            UiTheme.SetGridCol(grid, "Total", 84f, 72);
            UiTheme.SetGridCol(grid, "Paid", 66f, 56);
            UiTheme.SetGridCol(grid, "Remain", 84f, 72);
            UiTheme.SetGridCol(grid, "Due", 94f, 88);
            UiTheme.SetGridCol(grid, "Status", 104f, 86);
            UiTheme.SetGridCol(grid, "Overdue", 72f, 58);
            UiTheme.SetGridCol(grid, "Aging", 104f, 82);

            grid.Columns["Total"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["Paid"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["Remain"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["Overdue"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            foreach (DebtRow r in filtered)
            {
                grid.Rows.Add(r.InvoiceId, r.InvoiceCode, r.CustomerName, r.Period,
                    string.Format("{0:N0}", r.TotalAmount),
                    string.Format("{0:N0}", r.PaidAmount),
                    string.Format("{0:N0}", r.RemainingAmount),
                    r.DueDate.HasValue ? r.DueDate.Value.ToString("dd/MM/yyyy") : "",
                    UiTheme.TranslateInvoiceStatus(r.Status),
                    r.OverdueDays,
                    UiTheme.GetDebtAgingBucket(r.OverdueDays));
            }
        }

        private void OnPrintDebtNoticeClick(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0)
            {
                UiTheme.ShowMessage("Vui lòng chọn một hóa đơn còn nợ để in giấy báo nợ.", "AquaBill");
                return;
            }
            int invId = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            DebtRow target = rows.FirstOrDefault(r => r.InvoiceId == invId);
            if (target == null) return;
            try
            {
                CrystalReportService.PreviewDebtNotice(target);
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi mở giấy báo nợ: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnCollectClick(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0) { UiTheme.ShowMessage("Vui lòng chọn hóa đơn cần thu nợ.", "AquaBill"); return; }
            int invId = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            DebtRow target = rows.FirstOrDefault(r => r.InvoiceId == invId);
            if (target == null) return;

            if (UiTheme.ShowMessage(string.Format("Xác nhận thu đủ số tiền còn nợ {0:N0} đ cho hóa đơn {1}?", target.RemainingAmount, target.InvoiceCode),
                "Thu nợ nhanh", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    int? uid = AuthService.CurrentUser != null ? (int?)AuthService.CurrentUser.Id : null;
                    string tx = AppRepositories.RecordPayment(target.InvoiceId, target.RemainingAmount, "cash", uid, "Thu nợ nhanh từ màn hình Công nợ");
                    UiTheme.ShowMessage("Thu nợ thành công! Mã GD: " + tx, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
                catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Lỗi"); }
            }
        }
    }
}
