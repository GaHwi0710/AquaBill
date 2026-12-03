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
                "Lập hóa đơn từ chỉ số chờ xử lý, phát hành, hủy và in hóa đơn qua Crystal Reports 2022.");

            ErpCard toolbar = new ErpCard { Dock = DockStyle.Top, Height = 56, Padding = new Padding(12, 10, 12, 10) };
            Panel spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };

            txtSearch = new TextBox { Width = 200, Location = new Point(12, 15), Font = UiTheme.FontBody, BorderStyle = BorderStyle.FixedSingle };
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã hóa đơn, khách hàng...");
            txtSearch.TextChanged += delegate { BindGrid(); };

            cboStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(220, 14), Width = 130, Font = UiTheme.FontBody };
            cboStatus.Items.AddRange(new object[] { "Tất cả", "draft", "issued", "unpaid", "partial", "paid", "overdue", "cancelled" });
            cboStatus.SelectedIndex = 0;
            cboStatus.SelectedIndexChanged += delegate { BindGrid(); };

            ErpButton btnCreate = new ErpButton { Text = "Lập hóa đơn", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Plus, Location = new Point(360, 10), Width = 128 };
            btnCreate.Enabled = AuthService.HasRole("admin", "accountant");
            btnCreate.Click += delegate { OpenCreateDialog(); };

            ErpButton btnPrint = new ErpButton { Text = "Xem & In HĐ", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Printer, Location = new Point(496, 10), Width = 122 };
            btnPrint.Click += OnPrintClick;

            ErpButton btnIssue = new ErpButton { Text = "Phát hành", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Invoice, Location = new Point(626, 10), Width = 112 };
            btnIssue.Enabled = AuthService.HasRole("admin", "accountant");
            btnIssue.Click += OnIssueClick;

            ErpButton btnCancel = new ErpButton { Text = "Hủy HĐ", Kind = ErpButtonKind.Danger, Icon = ErpIcon.Trash, Location = new Point(746, 10), Width = 96 };
            btnCancel.Enabled = AuthService.HasRole("admin", "accountant");
            btnCancel.Click += OnCancelClick;

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Location = new Point(850, 10), Width = 104 };
            btnRefresh.Click += delegate { LoadData(); };

            toolbar.Controls.AddRange(new Control[] { txtSearch, cboStatus, btnCreate, btnPrint, btnIssue, btnCancel, btnRefresh });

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
                    MessageBox.Show("Lỗi tải danh sách hóa đơn: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private void BindGrid()
        {
            string q = (txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            string st = cboStatus.SelectedIndex <= 0 ? "all" : Convert.ToString(cboStatus.SelectedItem);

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

            grid.Columns["Code"].FillWeight = 105f;
            grid.Columns["Customer"].FillWeight = 145f;
            grid.Columns["Period"].FillWeight = 62f;
            grid.Columns["Cons"].FillWeight = 82f;
            grid.Columns["Total"].FillWeight = 95f;
            grid.Columns["Paid"].FillWeight = 95f;
            grid.Columns["Remain"].FillWeight = 95f;
            grid.Columns["Status"].FillWeight = 72f;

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
                    i.Status);
            }
        }

        private Invoice GetSelected()
        {
            if (grid.SelectedRows.Count == 0) { MessageBox.Show("Vui lòng chọn một hóa đơn.", "AquaBill"); return null; }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            return allInvoices.FirstOrDefault(x => x.Id == id);
        }

        private void OnPrintClick(object sender, EventArgs e)
        {
            Invoice sel = GetSelected();
            if (sel == null) return;
            try { CrystalReportService.PreviewInvoice(sel.Id); }
            catch (Exception ex) { MessageBox.Show("Lỗi mở bản in hóa đơn: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void OnIssueClick(object sender, EventArgs e)
        {
            Invoice sel = GetSelected();
            if (sel == null) return;
            if (sel.Status != "draft") { MessageBox.Show("Chỉ phát hành được hóa đơn ở trạng thái draft.", "AquaBill"); return; }
            try
            {
                AppRepositories.UpdateInvoiceStatus(sel.Id, "issued");
                MessageBox.Show("Đã phát hành hóa đơn " + sel.InvoiceCode + " thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex) { MessageBox.Show("Không thể phát hành hóa đơn: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            Invoice sel = GetSelected();
            if (sel == null) return;
            if (sel.Status == "cancelled") { MessageBox.Show("Hóa đơn này đã bị hủy trước đó.", "AquaBill"); return; }
            if (sel.Status == "paid" || sel.PaidAmount > 0m) { MessageBox.Show("Không thể hủy hóa đơn đã phát sinh thanh toán.", "AquaBill"); return; }
            if (MessageBox.Show("Xác nhận hủy hóa đơn " + sel.InvoiceCode + "?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                AppRepositories.UpdateInvoiceStatus(sel.Id, "cancelled");
                MessageBox.Show("Đã hủy hóa đơn " + sel.InvoiceCode + ".", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Không thể hủy"); }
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
                MessageBox.Show("Lỗi tải danh sách chỉ số chờ lập hóa đơn: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (pending.Count == 0) { MessageBox.Show("Hiện không có bản ghi chỉ số nào chờ lập hóa đơn.", "AquaBill"); return; }

            using (Form dlg = new Form())
            {
                dlg.Text = "Lập hóa đơn tiền nước mới";
                dlg.Width = 540;
                dlg.Height = 440;
                UiTheme.StyleModalDialog(dlg);

                Label l1 = new Label { Text = "Bản ghi chỉ số *", Location = new Point(20, 22), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboRead = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(160, 18), Width = 340 };
                foreach (MeterReading r in pending)
                {
                    cboRead.Items.Add(new ReadingOption { Id = r.Id, Label = string.Format("{0} - {1} ({2} m³ | {3})", r.MeterCode, r.CustomerName, r.Consumption, r.Period) });
                }
                cboRead.DisplayMember = "Label";
                cboRead.SelectedIndex = 0;

                Label l2 = new Label { Text = "Trạng thái khởi tạo", Location = new Point(20, 62), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboInit = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(160, 58), Width = 160 };
                cboInit.Items.AddRange(new object[] { "issued", "draft" });
                cboInit.SelectedIndex = 0;

                Label l3 = new Label { Text = "Hạn thanh toán", Location = new Point(20, 102), AutoSize = true, Font = UiTheme.FontBold };
                DateTimePicker dtDue = new DateTimePicker { Location = new Point(160, 98), Width = 160, Value = DateTime.Today.AddDays(dueDays > 0 ? dueDays : 15), Format = DateTimePickerFormat.Short };

                TextBox txtPreview = new TextBox { Location = new Point(20, 140), Size = new Size(480, 195), Multiline = true, ReadOnly = true, BackColor = Color.White, Font = new Font("Consolas", 9.5f), BorderStyle = BorderStyle.FixedSingle };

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

                ErpButton btnConfirm = new ErpButton { Text = "Xác nhận lập hóa đơn", Kind = ErpButtonKind.Primary, Location = new Point(320, 350), Width = 180 };
                btnConfirm.Click += delegate
                {
                    ReadingOption opt = cboRead.SelectedItem as ReadingOption;
                    if (opt == null) return;
                    try
                    {
                        AppRepositories.CreateInvoiceFromReading(opt.Id, dtDue.Value, Convert.ToString(cboInit.SelectedItem), "");
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi lập hóa đơn"); }
                };

                dlg.Controls.AddRange(new Control[] { l1, cboRead, l2, cboInit, l3, dtDue, txtPreview, btnConfirm });
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    MessageBox.Show("Đã lập hóa đơn thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
