using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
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
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            Panel header = UiTheme.CreateHeaderBanner("Quản lý hóa đơn tiền nước", "Lập hóa đơn từ chỉ số chờ xử lý, phát hành, hủy và in hóa đơn qua Crystal Report / PrintPreview.");

            Panel toolbar = new Panel { Dock = DockStyle.Top, Height = 46 };
            txtSearch = new TextBox { Width = 220, Location = new Point(0, 8) };
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã hóa đơn, khách hàng...");
            txtSearch.TextChanged += delegate { BindGrid(); };

            cboStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(230, 8), Width = 145 };
            cboStatus.Items.AddRange(new object[] { "Tất cả", "draft", "issued", "unpaid", "partial", "paid", "overdue", "cancelled" });
            cboStatus.SelectedIndex = 0;
            cboStatus.SelectedIndexChanged += delegate { BindGrid(); };

            Button btnCreate = new Button { Text = "+ Lập hóa đơn", Width = 130, Location = new Point(386, 5) };
            UiTheme.StylePrimaryButton(btnCreate);
            btnCreate.Enabled = AuthService.HasRole("admin", "accountant");
            btnCreate.Click += delegate { OpenCreateDialog(); };

            Button btnPrint = new Button { Text = "Xem & In HĐ", Width = 115, Location = new Point(524, 5) };
            UiTheme.StyleSecondaryButton(btnPrint);
            btnPrint.Click += OnPrintClick;

            Button btnIssue = new Button { Text = "Phát hành", Width = 96, Location = new Point(647, 5) };
            UiTheme.StyleSecondaryButton(btnIssue);
            btnIssue.Enabled = AuthService.HasRole("admin", "accountant");
            btnIssue.Click += OnIssueClick;

            Button btnCancel = new Button { Text = "Hủy HĐ", Width = 86, Location = new Point(751, 5) };
            UiTheme.StyleDangerButton(btnCancel);
            btnCancel.Enabled = AuthService.HasRole("admin", "accountant");
            btnCancel.Click += OnCancelClick;

            toolbar.Controls.AddRange(new Control[] { txtSearch, cboStatus, btnCreate, btnPrint, btnIssue, btnCancel });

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
                allInvoices = AppRepositories.GetInvoices();
                BindGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải danh sách hóa đơn: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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

            foreach (Invoice i in filtered)
            {
                grid.Rows.Add(i.Id, i.InvoiceCode, i.CustomerName, i.Period,
                    i.Consumption,
                    string.Format("{0:N0}", i.TotalAmount),
                    string.Format("{0:N0}", i.PaidAmount),
                    string.Format("{0:N0}", i.RemainingAmount),
                    i.Status);
            }
        }

        private Invoice GetSelected()
        {
            if (grid.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một hóa đơn.", "AquaBill");
                return null;
            }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            return allInvoices.FirstOrDefault(x => x.Id == id);
        }

        private void OnPrintClick(object sender, EventArgs e)
        {
            Invoice sel = GetSelected();
            if (sel == null) return;
            try
            {
                CrystalReportService.PreviewInvoice(sel.Id);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi mở bản in hóa đơn: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnIssueClick(object sender, EventArgs e)
        {
            Invoice sel = GetSelected();
            if (sel == null) return;
            if (sel.Status != "draft")
            {
                MessageBox.Show("Chỉ phát hành được hóa đơn ở trạng thái draft.", "AquaBill");
                return;
            }
            try
            {
                AppRepositories.UpdateInvoiceStatus(sel.Id, "issued");
                MessageBox.Show("Đã phát hành hóa đơn " + sel.InvoiceCode + " thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể phát hành hóa đơn: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            Invoice sel = GetSelected();
            if (sel == null) return;
            if (MessageBox.Show("Xác nhận hủy hóa đơn " + sel.InvoiceCode + "?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                AppRepositories.UpdateInvoiceStatus(sel.Id, "cancelled");
                MessageBox.Show("Đã hủy hóa đơn " + sel.InvoiceCode + ".", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Không thể hủy");
            }
        }

        private void OpenCreateDialog()
        {
            List<MeterReading> pending = AppRepositories.GetReadings().Where(r => !r.Invoiced).ToList();
            if (pending.Count == 0)
            {
                MessageBox.Show("Hiện không có bản ghi chỉ số nào chờ lập hóa đơn.", "AquaBill");
                return;
            }

            using (Form dlg = new Form())
            {
                dlg.Text = "Lập hóa đơn tiền nước mới";
                dlg.Width = 540;
                dlg.Height = 440;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;

                Label l1 = new Label { Text = "Bản ghi chỉ số *", Location = new Point(20, 22), AutoSize = true };
                ComboBox cboRead = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(160, 18), Width = 340 };
                foreach (MeterReading r in pending)
                {
                    cboRead.Items.Add(new ReadingOption { Id = r.Id, Label = string.Format("{0} - {1} ({2} m³ | {3})", r.MeterCode, r.CustomerName, r.Consumption, r.Period) });
                }
                cboRead.DisplayMember = "Label";
                cboRead.SelectedIndex = 0;

                Label l2 = new Label { Text = "Trạng thái khởi tạo", Location = new Point(20, 62), AutoSize = true };
                ComboBox cboInit = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(160, 58), Width = 160 };
                cboInit.Items.AddRange(new object[] { "issued", "draft" });
                cboInit.SelectedIndex = 0;

                Label l3 = new Label { Text = "Hạn thanh toán", Location = new Point(20, 102), AutoSize = true };
                DateTimePicker dtDue = new DateTimePicker { Location = new Point(160, 98), Width = 160, Value = DateTime.Today.AddDays(15), Format = DateTimePickerFormat.Short };

                TextBox txtPreview = new TextBox { Location = new Point(20, 140), Size = new Size(480, 195), Multiline = true, ReadOnly = true, BackColor = Color.FromArgb(248, 250, 252), Font = new Font("Consolas", 9.5f) };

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

                Button btnConfirm = new Button { Text = "Xác nhận lập hóa đơn", Location = new Point(320, 352), Width = 180 };
                UiTheme.StylePrimaryButton(btnConfirm);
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
                if (dlg.ShowDialog() == DialogResult.OK) LoadData();
            }
        }

        private class ReadingOption
        {
            public int Id { get; set; }
            public string Label { get; set; }
        }
    }
}
