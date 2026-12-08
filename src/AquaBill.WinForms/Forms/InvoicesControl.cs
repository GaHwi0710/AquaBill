using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Reports;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class InvoicesControl : UserControl
    {
        private DataGridView grid;
        private TextBox txtSearch;
        private ComboBox cboStatus;
        private List<Invoice> allInvoices = new List<Invoice>();

        public InvoicesControl()
        {
            BackColor = UiTheme.Background;
            DoubleBuffered = true;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Nghiệp vụ  /  Hóa đơn tiền nước",
                "Quản lý hóa đơn tiền nước",
                "Lập hóa đơn từ chỉ số chờ xử lý, phát hành, duyệt hủy và xem trước / in hóa đơn.");

            ErpCard toolbar = new ErpCard { Dock = DockStyle.Top };
            Panel spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };
            FlowLayoutPanel flow = UiTheme.CreateToolbarFlow(toolbar);

            txtSearch = new TextBox();
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã hóa đơn, khách hàng...");
            txtSearch.TextChanged += delegate { BindGrid(); };
            ErpCard searchWrap = UiTheme.CreateInputWrapper(txtSearch, 200, new Padding(0, 2, 8, 2));

            cboStatus = new ComboBox();
            cboStatus.Items.AddRange(new object[] {
                new UiTheme.UiOption("all", "Tất cả trạng thái"),
                new UiTheme.UiOption("draft", "Bản nháp"),
                new UiTheme.UiOption("issued", "Đã phát hành"),
                new UiTheme.UiOption("unpaid", "Chưa thanh toán"),
                new UiTheme.UiOption("partial", "Trả một phần"),
                new UiTheme.UiOption("paid", "Đã thanh toán"),
                new UiTheme.UiOption("overdue", "Quá hạn"),
                new UiTheme.UiOption("cancelled", "Đã hủy")
            });
            cboStatus.SelectedIndex = 0;
            cboStatus.SelectedIndexChanged += delegate { BindGrid(); };
            ErpCard statusWrap = UiTheme.CreateComboWrapper(cboStatus, 165, new Padding(0, 2, 8, 2));

            ErpButton btnCreate = new ErpButton { Text = "Lập HĐ", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Plus, Width = 104, Margin = new Padding(0, 2, 8, 2) };
            btnCreate.Enabled = AuthService.HasRole("admin", "accountant");
            btnCreate.Click += delegate { OpenCreateDialog(); };

            ErpButton btnPrint = new ErpButton { Text = "Xem & In", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Printer, Width = 106, Margin = new Padding(0, 2, 8, 2) };
            btnPrint.Click += OnPrintClick;

            ErpButton btnExcel = new ErpButton { Text = "Xuất Excel", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.BarChart, Width = 112, Margin = new Padding(0, 2, 8, 2) };
            btnExcel.Click += OnExportExcelClick;

            ErpButton btnIssue = new ErpButton { Text = "Phát hành", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Invoice, Width = 106, Margin = new Padding(0, 2, 8, 2) };
            btnIssue.Enabled = AuthService.HasRole("admin", "accountant");
            btnIssue.Click += OnIssueClick;

            ErpButton btnCancel = new ErpButton { Text = "Duyệt hủy HĐ", Kind = ErpButtonKind.Danger, Icon = ErpIcon.Trash, Width = 122, Margin = new Padding(0, 2, 8, 2) };
            btnCancel.Enabled = AuthService.HasRole("admin", "manager");
            btnCancel.Click += OnCancelClick;

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Width = 100, Margin = new Padding(0, 2, 4, 2) };
            btnRefresh.Click += delegate { LoadData(); };

            flow.Controls.AddRange(new Control[] { searchWrap, statusWrap, btnCreate, btnPrint, btnExcel, btnIssue, btnCancel, btnRefresh });
            UiTheme.RegisterFlexToolbarControl(toolbar, flow, searchWrap, 200, 440);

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
                delegate { return AppRepositories.GetInvoices(); },
                delegate(List<Invoice> data)
                {
                    allInvoices = data;
                    BindGrid();
                },
                delegate(Exception ex)
                {
                    UiTheme.ShowMessage("Lỗi tải danh sách hóa đơn: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private void BindGrid()
        {
            string q = (txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            string st = UiTheme.GetOptionValue(cboStatus, "all");

            List<Invoice> filtered = allInvoices.Where(i =>
                (string.IsNullOrEmpty(q) || i.InvoiceCode.ToLowerInvariant().Contains(q) || i.CustomerName.ToLowerInvariant().Contains(q)) &&
                (st == "all" || i.Status == st)
            ).ToList();

            grid.Rows.Clear();
            grid.Columns.Clear();
            grid.Columns.Add("Id", "ID");
            grid.Columns["Id"].Visible = false;
            grid.Columns.Add("Code", "Mã hóa đơn");
            grid.Columns.Add("Customer", "Khách hàng");
            grid.Columns.Add("Period", "Kỳ");
            grid.Columns.Add("Cons", "Tiêu thụ (m³)");
            grid.Columns.Add("Total", "Tổng tiền (đ)");
            grid.Columns.Add("Paid", "Đã trả (đ)");
            grid.Columns.Add("Remain", "Còn nợ (đ)");
            grid.Columns.Add("Status", "Trạng thái");

            UiTheme.SetGridCol(grid, "Code", 122f, 118);
            UiTheme.SetGridCol(grid, "Customer", 142f, 124);
            UiTheme.SetGridCol(grid, "Period", 66f, 64);
            UiTheme.SetGridCol(grid, "Cons", 86f, 76);
            UiTheme.SetGridCol(grid, "Total", 96f, 84);
            UiTheme.SetGridCol(grid, "Paid", 84f, 74);
            UiTheme.SetGridCol(grid, "Remain", 84f, 74);
            UiTheme.SetGridCol(grid, "Status", 126f, 112);

            grid.Columns["Cons"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["Total"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["Paid"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["Remain"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            foreach (Invoice i in filtered)
            {
                grid.Rows.Add(i.Id, i.InvoiceCode, i.CustomerName, i.Period, i.Consumption,
                    string.Format("{0:N0}", i.TotalAmount),
                    string.Format("{0:N0}", i.PaidAmount),
                    string.Format("{0:N0}", i.RemainingAmount),
                    UiTheme.TranslateInvoiceStatus(i.Status));
            }
        }

        private Invoice GetSelected()
        {
            if (grid.SelectedRows.Count == 0) { UiTheme.ShowMessage("Vui lòng chọn một hóa đơn.", "AquaBill"); return null; }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            return allInvoices.FirstOrDefault(x => x.Id == id);
        }

        private void OnPrintClick(object sender, EventArgs e)
        {
            Invoice sel = GetSelected();
            if (sel == null) return;
            try { CrystalReportService.PreviewInvoice(sel.Id); }
            catch (Exception ex) { UiTheme.ShowMessage("Lỗi mở bản in hóa đơn: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void OnExportExcelClick(object sender, EventArgs e)
        {
            if (allInvoices == null || allInvoices.Count == 0)
            {
                UiTheme.ShowMessage("Không có hóa đơn để xuất Excel.", "AquaBill");
                return;
            }
            string q = (txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            string st = UiTheme.GetOptionValue(cboStatus, "all");
            List<Invoice> snapshot = allInvoices.Where(i =>
                (string.IsNullOrEmpty(q) || i.InvoiceCode.ToLowerInvariant().Contains(q) || i.CustomerName.ToLowerInvariant().Contains(q)) &&
                (st == "all" || i.Status == st)
            ).ToList();
            if (snapshot.Count == 0) { UiTheme.ShowMessage("Không có dòng nào phù hợp bộ lọc hiện tại.", "AquaBill"); return; }

            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Excel Workbook (*.xlsx)|*.xlsx", FileName = "AquaBill_BangKeHoaDon.xlsx" })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;
                string path = sfd.FileName;
                List<ExcelColumnDef> cols = new List<ExcelColumnDef>
                {
                    new ExcelColumnDef("Mã hóa đơn", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((Invoice)x).InvoiceCode),
                    new ExcelColumnDef("Mã KH", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((Invoice)x).CustomerCode),
                    new ExcelColumnDef("Khách hàng", ExcelCellFormat.Text, ExcelAlign.Left, false, x => ((Invoice)x).CustomerName),
                    new ExcelColumnDef("Kỳ", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((Invoice)x).Period),
                    new ExcelColumnDef("Tiêu thụ (m³)", ExcelCellFormat.Quantity, ExcelAlign.Right, true, x => ((Invoice)x).Consumption),
                    new ExcelColumnDef("Tiền nước (đ)", ExcelCellFormat.Currency, ExcelAlign.Right, true, x => ((Invoice)x).WaterAmount),
                    new ExcelColumnDef("VAT (đ)", ExcelCellFormat.Currency, ExcelAlign.Right, true, x => ((Invoice)x).TaxAmount),
                    new ExcelColumnDef("Phí BVMT (đ)", ExcelCellFormat.Currency, ExcelAlign.Right, true, x => ((Invoice)x).EnvFeeAmount),
                    new ExcelColumnDef("Tổng tiền (đ)", ExcelCellFormat.Currency, ExcelAlign.Right, true, x => ((Invoice)x).TotalAmount),
                    new ExcelColumnDef("Đã trả (đ)", ExcelCellFormat.Currency, ExcelAlign.Right, true, x => ((Invoice)x).PaidAmount),
                    new ExcelColumnDef("Còn nợ (đ)", ExcelCellFormat.Currency, ExcelAlign.Right, true, x => ((Invoice)x).RemainingAmount),
                    new ExcelColumnDef("Ngày lập", ExcelCellFormat.Date, ExcelAlign.Center, false, x => ((Invoice)x).IssueDate),
                    new ExcelColumnDef("Trạng thái", ExcelCellFormat.Text, ExcelAlign.Center, false, x => UiTheme.TranslateInvoiceStatus(((Invoice)x).Status))
                };

                UiTheme.RunAsync(
                    this,
                    delegate
                    {
                        ExcelService.ExportWorkbook(path, "BẢNG KÊ HÓA ĐƠN TIỀN NƯỚC",
                            string.Format("Ngày xuất: {0:dd/MM/yyyy HH:mm} | Tổng số hóa đơn: {1}", DateTime.Now, snapshot.Count), cols, snapshot);
                        return true;
                    },
                    delegate
                    {
                        UiTheme.ShowMessage("Đã xuất file Excel hóa đơn (.xlsx) thành công!\n" + path, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    },
                    delegate(Exception ex)
                    {
                        UiTheme.ShowMessage(ex.Message, "Lỗi xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    });
            }
        }

        private void OnIssueClick(object sender, EventArgs e)
        {
            Invoice sel = GetSelected();
            if (sel == null) return;
            if (sel.Status != "draft") { UiTheme.ShowMessage("Chỉ phát hành được hóa đơn ở trạng thái bản nháp.", "AquaBill"); return; }
            try
            {
                AppRepositories.UpdateInvoiceStatus(sel.Id, "issued");
                UiTheme.ShowMessage("Đã phát hành hóa đơn " + sel.InvoiceCode + " thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex) { UiTheme.ShowMessage("Không thể phát hành hóa đơn: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            Invoice sel = GetSelected();
            if (sel == null) return;
            if (sel.Status == "cancelled") { UiTheme.ShowMessage("Hóa đơn này đã bị hủy trước đó.", "AquaBill"); return; }
            if (sel.Status == "paid" || sel.PaidAmount > 0m) { UiTheme.ShowMessage("Không thể hủy hóa đơn đã phát sinh thanh toán.", "AquaBill"); return; }
            if (UiTheme.ShowMessage("Xác nhận hủy hóa đơn " + sel.InvoiceCode + "?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                AppRepositories.UpdateInvoiceStatus(sel.Id, "cancelled");
                UiTheme.ShowMessage("Đã hủy hóa đơn " + sel.InvoiceCode + ".", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Không thể hủy"); }
        }

        private void OpenCreateDialog()
        {
            List<MeterReading> pending;
            int dueDays;
            try
            {
                pending = AppRepositories.GetReadings().Where(r => !r.Invoiced).ToList();
                dueDays = AppRepositories.GetSettings().DueDays;
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi tải danh sách chỉ số chờ lập hóa đơn: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (pending.Count == 0) { UiTheme.ShowMessage("Hiện không có bản ghi chỉ số nào chờ lập hóa đơn.", "AquaBill"); return; }

            using (Form dlg = new Form())
            {
                dlg.Text = "Lập hóa đơn tiền nước mới";
                dlg.Width = 570;
                dlg.Height = 445;
                UiTheme.StyleModalDialog(dlg);

                Label l1 = new Label { Text = "Bản ghi chỉ số *", Location = new Point(20, 22), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboRead = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(185, 18), Width = 345 };
                foreach (MeterReading r in pending)
                {
                    cboRead.Items.Add(new ReadingOption { Id = r.Id, Label = string.Format("{0} - {1} ({2} m³ | {3})", r.MeterCode, r.CustomerName, r.Consumption, r.Period) });
                }
                cboRead.DisplayMember = "Label";
                cboRead.SelectedIndex = 0;

                Label l2 = new Label { Text = "Trạng thái khởi tạo", Location = new Point(20, 62), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboInit = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(185, 58), Width = 220 };
                cboInit.Items.AddRange(new object[] {
                    new UiTheme.UiOption("issued", "Phát hành ngay"),
                    new UiTheme.UiOption("draft", "Lưu bản nháp")
                });
                cboInit.SelectedIndex = 0;

                Label l3 = new Label { Text = "Hạn thanh toán", Location = new Point(20, 102), AutoSize = true, Font = UiTheme.FontBold };
                DateTimePicker dtDue = new DateTimePicker { Location = new Point(185, 98), Width = 220, Value = DateTime.Today.AddDays(dueDays > 0 ? dueDays : 15), Format = DateTimePickerFormat.Short };

                TextBox txtPreview = new TextBox { Location = new Point(20, 140), Size = new Size(510, 195), Multiline = true, ScrollBars = ScrollBars.Vertical, ReadOnly = true, BackColor = UiTheme.SurfaceTintSoft, ForeColor = UiTheme.TextPrimary, Font = new Font("Consolas", 9.5f), BorderStyle = BorderStyle.FixedSingle };

                Action updatePreview = delegate
                {
                    ReadingOption opt = cboRead.SelectedItem as ReadingOption;
                    if (opt == null) return;
                    try
                    {
                        BillingPreviewResult p = AppRepositories.PreviewInvoiceForReading(opt.Id);
                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine(string.Format("Biểu giá áp dụng : {0} ({1})", p.TariffCode, p.TariffName));
                        sb.AppendLine(string.Format("Lượng tiêu thụ   : {0:N0} m³", p.Consumption));
                        sb.AppendLine("--------------------------------------------------");
                        foreach (InvoiceDetail d in p.Details)
                        {
                            sb.AppendLine(string.Format("  Bậc {0} ({1}): {2:N0} m³ x {3:N0}đ = {4:N0} đ", d.TierOrder, d.RangeLabel, d.Quantity, d.UnitPrice, d.Amount));
                        }
                        sb.AppendLine("--------------------------------------------------");
                        sb.AppendLine(string.Format("Tiền nước        : {0:N0} đ", p.WaterAmount));
                        sb.AppendLine(string.Format("VAT ({0:0.##}%)        : {1:N0} đ", p.TaxRate * 100m, p.TaxAmount));
                        sb.AppendLine(string.Format("Phí BVMT ({0:0.##}%)  : {1:N0} đ", p.EnvFeeRate * 100m, p.EnvFeeAmount));
                        sb.AppendLine(string.Format("TỔNG THANH TOÁN  : {0:N0} đ", p.TotalAmount));
                        txtPreview.Text = sb.ToString();
                    }
                    catch (Exception ex) { txtPreview.Text = ex.Message; }
                };

                cboRead.SelectedIndexChanged += delegate { updatePreview(); };
                updatePreview();

                ErpButton btnConfirm = new ErpButton { Text = "Xác nhận lập hóa đơn", Kind = ErpButtonKind.Primary, Width = 188 };
                UiTheme.AlignBottomRight(dlg, btnConfirm, 350, 24);
                btnConfirm.Click += delegate
                {
                    ReadingOption opt = cboRead.SelectedItem as ReadingOption;
                    if (opt == null) return;
                    try
                    {
                        AppRepositories.CreateInvoiceFromReading(opt.Id, dtDue.Value, UiTheme.GetOptionValue(cboInit, "issued"), "");
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Lỗi lập hóa đơn"); }
                };

                dlg.Controls.AddRange(new Control[] { l1, cboRead, l2, cboInit, l3, dtDue, txtPreview, btnConfirm });
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    UiTheme.ShowMessage("Đã lập hóa đơn thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
            }
        }

        private class ReadingOption
        {
            public int Id { get; set; }
            public string Label { get; set; }
        }
    }
}
