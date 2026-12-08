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
        private UiPagerBar pager;
        private int currentPage = 1;
        private const int PageSize = 50;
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
                "AquaBill  /  Nghiệp vụ  /  Phiếu báo & Hóa đơn",
                "Quản lý Phiếu báo tiền nước & Chứng từ",
                "Lập chứng từ từ chỉ số chờ xử lý, phát hành, kiểm soát hủy Maker–Checker và xem trước bản in nội bộ.");

            ErpCard toolbar = new ErpCard { Dock = DockStyle.Top };
            Panel spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };
            FlowLayoutPanel flow = UiTheme.CreateToolbarFlow(toolbar);

            txtSearch = new TextBox();
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã chứng từ, khách hàng...");
            txtSearch.TextChanged += delegate { currentPage = 1; LoadData(); };
            ErpCard searchWrap = UiTheme.CreateInputWrapper(txtSearch, 195, new Padding(0, 2, 8, 2));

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
            cboStatus.SelectedIndexChanged += delegate { currentPage = 1; LoadData(); };
            ErpCard statusWrap = UiTheme.CreateComboWrapper(cboStatus, 154, new Padding(0, 2, 8, 2));

            ErpButton btnCreate = new ErpButton { Text = "Lập phiếu", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Plus, Width = 104, Margin = new Padding(0, 2, 8, 2) };
            btnCreate.Enabled = AuthService.HasRole("admin", "accountant");
            btnCreate.Click += delegate { OpenCreateDialog(); };

            ErpButton btnPrint = new ErpButton { Text = "Xem & In", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Printer, Width = 100, Margin = new Padding(0, 2, 8, 2) };
            btnPrint.Click += OnPrintClick;

            ErpButton btnExcel = new ErpButton { Text = "Xuất Excel", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.BarChart, Width = 106, Margin = new Padding(0, 2, 8, 2) };
            btnExcel.Click += OnExportExcelClick;

            ErpButton btnIssue = new ErpButton { Text = "Phát hành", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Invoice, Width = 100, Margin = new Padding(0, 2, 8, 2) };
            btnIssue.Enabled = AuthService.HasRole("admin", "accountant");
            btnIssue.Click += OnIssueClick;

            ErpButton btnReqCancel = new ErpButton { Text = "Đề nghị hủy", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Trash, Width = 114, Margin = new Padding(0, 2, 8, 2) };
            btnReqCancel.Enabled = AuthService.HasRole("admin", "accountant");
            btnReqCancel.Click += OnRequestCancelClick;

            ErpButton btnCancel = new ErpButton { Text = "Duyệt hủy", Kind = ErpButtonKind.Danger, Icon = ErpIcon.Shield, Width = 106, Margin = new Padding(0, 2, 8, 2) };
            btnCancel.Enabled = AuthService.HasRole("admin", "manager");
            btnCancel.Click += OnCancelClick;

            ErpButton btnPeriods = new ErpButton { Text = "Kỳ & Quá hạn", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Settings, Width = 122, Margin = new Padding(0, 2, 8, 2) };
            btnPeriods.Enabled = AuthService.HasRole("admin", "accountant", "manager");
            btnPeriods.Click += delegate
            {
                using (BillingPeriodsDialog dlg = new BillingPeriodsDialog())
                {
                    dlg.ShowDialog(this);
                    LoadData();
                }
            };

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Width = 96, Margin = new Padding(0, 2, 4, 2) };
            btnRefresh.Click += delegate { LoadData(); };

            flow.Controls.AddRange(new Control[] { searchWrap, statusWrap, btnCreate, btnPrint, btnExcel, btnIssue, btnReqCancel, btnCancel, btnPeriods, btnRefresh });
            UiTheme.RegisterFlexToolbarControl(toolbar, flow, searchWrap, 195, 420);

            grid = new DataGridView();
            UiTheme.StyleGrid(grid);
            ErpCard gridCard = UiTheme.WrapGridInCard(grid);
            pager = new UiPagerBar();
            pager.PageChanged += delegate(int nextPage) { currentPage = nextPage; LoadData(); };
            gridCard.Controls.Add(pager);

            Controls.Add(gridCard);
            Controls.Add(spacer);
            Controls.Add(toolbar);
            Controls.Add(header);
        }

        private void LoadData()
        {
            string kw = txtSearch != null ? txtSearch.Text : string.Empty;
            string st = cboStatus != null ? UiTheme.GetOptionValue(cboStatus, "all") : "all";
            int page = currentPage;
            UiTheme.RunAsync(
                this,
                delegate { return AppRepositories.GetInvoicesPaged(kw, "all", st, page, PageSize); },
                delegate(PagedResult<Invoice> data)
                {
                    allInvoices = data.Items ?? new List<Invoice>();
                    pager.SetState(data.PageIndex, data.PageSize, data.TotalCount);
                    BindGrid();
                },
                delegate(Exception ex)
                {
                    UiTheme.ShowMessage("Lỗi tải danh sách hóa đơn: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private void BindGrid()
        {
            grid.Rows.Clear();
            grid.Columns.Clear();
            grid.Columns.Add("Id", "ID");
            grid.Columns["Id"].Visible = false;
            grid.Columns.Add("Code", "Mã chứng từ");
            grid.Columns.Add("Customer", "Khách hàng");
            grid.Columns.Add("Period", "Kỳ");
            grid.Columns.Add("Cons", "Tiêu thụ (m³)");
            grid.Columns.Add("Total", "Tổng tiền (đ)");
            grid.Columns.Add("Paid", "Đã trả (đ)");
            grid.Columns.Add("Remain", "Còn nợ (đ)");
            grid.Columns.Add("Status", "Trạng thái");
            grid.Columns.Add("Approval", "Duyệt / HĐĐT");

            UiTheme.SetGridCol(grid, "Code", 118f, 112);
            UiTheme.SetGridCol(grid, "Customer", 136f, 116);
            UiTheme.SetGridCol(grid, "Period", 64f, 60);
            UiTheme.SetGridCol(grid, "Cons", 80f, 70);
            UiTheme.SetGridCol(grid, "Total", 92f, 80);
            UiTheme.SetGridCol(grid, "Paid", 80f, 70);
            UiTheme.SetGridCol(grid, "Remain", 80f, 70);
            UiTheme.SetGridCol(grid, "Status", 114f, 100);
            UiTheme.SetGridCol(grid, "Approval", 122f, 108);

            grid.Columns["Cons"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["Total"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["Paid"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["Remain"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            foreach (Invoice i in allInvoices)
            {
                string einvLabel = i.EInvoiceStatus == "issued" ? "Đã phát hành HĐĐT" : "Phiếu báo nội bộ";
                string appLabel = string.Equals(i.ApprovalStatus, "approved", StringComparison.OrdinalIgnoreCase)
                    ? einvLabel
                    : UiTheme.TranslateApprovalStatus(i.ApprovalStatus);

                grid.Rows.Add(i.Id, i.InvoiceCode, i.CustomerName, i.Period, i.Consumption,
                    string.Format("{0:N0}", i.TotalAmount),
                    string.Format("{0:N0}", i.PaidAmount),
                    string.Format("{0:N0}", i.RemainingAmount),
                    UiTheme.TranslateInvoiceStatus(i.Status),
                    appLabel);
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
            string kw = (txtSearch.Text ?? string.Empty).Trim();
            string st = UiTheme.GetOptionValue(cboStatus, "all");

            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Excel Workbook (*.xlsx)|*.xlsx", FileName = "AquaBill_BangKeHoaDon.xlsx" })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;
                string path = sfd.FileName;
                List<ExcelColumnDef> cols = new List<ExcelColumnDef>
                {
                    new ExcelColumnDef("Mã chứng từ", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((Invoice)x).InvoiceCode),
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
                        List<Invoice> snapshot = AppRepositories.GetInvoicesPaged(kw, "all", st, 1, 5000).Items;
                        if (snapshot.Count == 0)
                            throw new InvalidOperationException("Không có dòng nào phù hợp bộ lọc hiện tại.");
                        ExcelService.ExportWorkbook(path, "BẢNG KÊ CHỨNG TỪ TIỀN NƯỚC (NỘI BỘ)",
                            string.Format("Ngày xuất: {0:dd/MM/yyyy HH:mm} | Tổng số chứng từ: {1}", DateTime.Now, snapshot.Count), cols, snapshot);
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

        private void OnRequestCancelClick(object sender, EventArgs e)
        {
            Invoice sel = GetSelected();
            if (sel == null) return;
            if (!AquaBill.WinForms.Data.DbSchemaCapabilities.Current().HasInvoiceApprovalColumns)
            {
                UiTheme.ShowMessage("Cơ sở dữ liệu chưa nâng cấp migration 002 để dùng quy trình đề nghị hủy Maker–Checker.", "AquaBill");
                return;
            }
            string reason;
            if (!UiTheme.ShowInputPrompt(this, "Đề nghị hủy chứng từ " + sel.InvoiceCode, "Nhập lý do đề nghị hủy *:", out reason, true))
                return;
            try
            {
                AppRepositories.RequestInvoiceCancel(sel.Id, reason);
                UiTheme.ShowMessage("Đã gửi yêu cầu hủy " + sel.InvoiceCode + " chờ Quản lý phê duyệt (Maker–Checker).", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage(ex.Message, "Không thể gửi yêu cầu hủy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            Invoice sel = GetSelected();
            if (sel == null) return;
            if (sel.Status == "cancelled") { UiTheme.ShowMessage("Chứng từ này đã bị hủy trước đó.", "AquaBill"); return; }
            if (sel.Status == "paid" || sel.PaidAmount > 0m) { UiTheme.ShowMessage("Không thể hủy chứng từ đã phát sinh thanh toán.", "AquaBill"); return; }

            bool useMakerChecker = AquaBill.WinForms.Data.DbSchemaCapabilities.Current().HasInvoiceApprovalColumns
                && AppRepositories.GetSettings().EnableMakerChecker;

            if (useMakerChecker)
            {
                if (!string.Equals(sel.ApprovalStatus, "cancel_pending", StringComparison.OrdinalIgnoreCase))
                {
                    UiTheme.ShowMessage("Quy trình Maker–Checker đang bật: Cần Kế toán gửi 'Đề nghị hủy' trước khi Quản lý phê duyệt.", "Maker–Checker");
                    return;
                }

                DialogResult dr = UiTheme.ShowMessage(
                    string.Format("Xử lý yêu cầu hủy chứng từ {0}?\n• Chọn YES để PHÊ DUYỆT HỦY.\n• Chọn NO để TỪ CHỐI yêu cầu hủy.\n• Chọn CANCEL để đóng.", sel.InvoiceCode),
                    "Phê duyệt hủy Maker–Checker",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question);
                if (dr == DialogResult.Cancel) return;

                if (dr == DialogResult.Yes)
                {
                    string note;
                    if (!UiTheme.ShowInputPrompt(this, "Phê duyệt hủy " + sel.InvoiceCode, "Ghi chú phê duyệt hủy (tùy chọn):", out note, false)) return;
                    try
                    {
                        AppRepositories.ApproveInvoiceCancel(sel.Id, note);
                        UiTheme.ShowMessage("Đã phê duyệt hủy chứng từ " + sel.InvoiceCode + ".", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        LoadData();
                    }
                    catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Không thể phê duyệt hủy", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                }
                else
                {
                    string rejReason;
                    if (!UiTheme.ShowInputPrompt(this, "Từ chối hủy " + sel.InvoiceCode, "Lý do từ chối yêu cầu hủy *:", out rejReason, true)) return;
                    try
                    {
                        AppRepositories.RejectInvoiceCancel(sel.Id, rejReason);
                        UiTheme.ShowMessage("Đã từ chối yêu cầu hủy " + sel.InvoiceCode + ".", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        LoadData();
                    }
                    catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Không thể từ chối", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                }
                return;
            }

            if (UiTheme.ShowMessage("Xác nhận hủy chứng từ " + sel.InvoiceCode + "?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                AppRepositories.UpdateInvoiceStatus(sel.Id, "cancelled");
                UiTheme.ShowMessage("Đã hủy chứng từ " + sel.InvoiceCode + ".", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                        sb.AppendLine(string.Format("Lượng tiêu thụ   : {0:#,##0.##} m³", p.Consumption));
                        sb.AppendLine("--------------------------------------------------");
                        foreach (InvoiceDetail d in p.Details)
                        {
                            sb.AppendLine(string.Format("  Bậc {0} ({1}): {2:#,##0.##} m³ x {3:N0}đ = {4:N0} đ", d.TierOrder, d.RangeLabel, d.Quantity, d.UnitPrice, d.Amount));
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
                    btnConfirm.Enabled = false;
                    try
                    {
                        AppRepositories.CreateInvoiceFromReading(opt.Id, dtDue.Value, UiTheme.GetOptionValue(cboInit, "issued"), "");
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Lỗi lập hóa đơn"); }
                    finally
                    {
                        if (!dlg.IsDisposed) btnConfirm.Enabled = true;
                    }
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
