using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Reports;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class PaymentsControl : UserControl
    {
        private DataGridView grid;
        private TextBox txtSearch;
        private ComboBox cboMethod;
        private List<Payment> allPayments = new List<Payment>();

        public PaymentsControl()
        {
            BackColor = UiTheme.Background;
            DoubleBuffered = true;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Nghiệp vụ  /  Thanh toán",
                "Quản lý thanh toán",
                "Ghi nhận thu đủ hoặc một phần qua Stored Procedure sp_RecordPayment, tự động cập nhật trạng thái hóa đơn.");

            ErpCard toolbar = new ErpCard { Dock = DockStyle.Top };
            Panel spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };
            FlowLayoutPanel flow = UiTheme.CreateToolbarFlow(toolbar);

            txtSearch = new TextBox();
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã GD, mã HĐ, khách hàng...");
            txtSearch.TextChanged += delegate { BindGrid(); };
            ErpCard searchWrap = UiTheme.CreateInputWrapper(txtSearch, 235, new Padding(0, 2, 8, 2));

            cboMethod = new ComboBox();
            cboMethod.Items.AddRange(new object[] {
                new UiTheme.UiOption("all", "Mọi phương thức"),
                new UiTheme.UiOption("bank_transfer", "Chuyển khoản"),
                new UiTheme.UiOption("cash", "Tiền mặt"),
                new UiTheme.UiOption("e_wallet", "Ví điện tử")
            });
            cboMethod.SelectedIndex = 0;
            cboMethod.SelectedIndexChanged += delegate { BindGrid(); };
            ErpCard methodWrap = UiTheme.CreateComboWrapper(cboMethod, 178, new Padding(0, 2, 8, 2));

            ErpButton btnAdd = new ErpButton { Text = "Ghi nhận thanh toán", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Plus, Width = 174, Margin = new Padding(0, 2, 8, 2) };
            btnAdd.Enabled = AuthService.HasRole("admin", "accountant");
            btnAdd.Click += delegate { OpenPayDialog(); };

            ErpButton btnPrintReceipt = new ErpButton { Text = "In biên lai (06-TT)", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Printer, Width = 166, Margin = new Padding(0, 2, 8, 2) };
            btnPrintReceipt.Click += OnPrintReceiptClick;

            ErpButton btnPrintCash = new ErpButton { Text = "In phiếu thu (01-TT)", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Invoice, Width = 166, Margin = new Padding(0, 2, 8, 2) };
            btnPrintCash.Click += OnPrintCashReceiptClick;

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Width = 106, Margin = new Padding(0, 2, 4, 2) };
            btnRefresh.Click += delegate { LoadData(); };

            flow.Controls.AddRange(new Control[] { searchWrap, methodWrap, btnAdd, btnPrintReceipt, btnPrintCash, btnRefresh });
            UiTheme.RegisterFlexToolbarControl(toolbar, flow, searchWrap, 235, 440);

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
                delegate { return AppRepositories.GetPayments(); },
                delegate(List<Payment> data)
                {
                    allPayments = data;
                    BindGrid();
                },
                delegate(Exception ex)
                {
                    UiTheme.ShowMessage("Lỗi tải danh sách thanh toán: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private void BindGrid()
        {
            string q = (txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            string m = UiTheme.GetOptionValue(cboMethod, "all");
            List<Payment> filtered = allPayments.Where(p =>
                (string.IsNullOrEmpty(q) || p.TransactionCode.ToLowerInvariant().Contains(q) ||
                p.InvoiceCode.ToLowerInvariant().Contains(q) || p.CustomerName.ToLowerInvariant().Contains(q)) &&
                (m == "all" || p.PaymentMethod == m)
            ).ToList();

            grid.Rows.Clear();
            grid.Columns.Clear();
            grid.Columns.Add("Id", "ID");
            grid.Columns["Id"].Visible = false;
            grid.Columns.Add("Tx", "Mã giao dịch");
            grid.Columns.Add("Inv", "Mã hóa đơn");
            grid.Columns.Add("Customer", "Khách hàng");
            grid.Columns.Add("Amount", "Số tiền thu (đ)");
            grid.Columns.Add("Method", "Phương thức");
            grid.Columns.Add("Time", "Thời gian");
            grid.Columns.Add("Collector", "Người thu");
            UiTheme.SetGridCol(grid, "Tx", 118f, 110);
            UiTheme.SetGridCol(grid, "Inv", 118f, 110);
            UiTheme.SetGridCol(grid, "Customer", 156f, 128);
            UiTheme.SetGridCol(grid, "Amount", 98f, 88);
            UiTheme.SetGridCol(grid, "Method", 104f, 92);
            UiTheme.SetGridCol(grid, "Time", 112f, 104);
            UiTheme.SetGridCol(grid, "Collector", 106f, 96);
            grid.Columns["Amount"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            foreach (Payment p in filtered)
            {
                grid.Rows.Add(p.Id, p.TransactionCode, p.InvoiceCode, p.CustomerName, string.Format("{0:N0}", p.Amount), UiTheme.TranslatePaymentMethod(p.PaymentMethod), p.PaidAt.ToString("dd/MM/yyyy HH:mm"), p.CollectorName);
            }
        }

        private void OnPrintReceiptClick(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0)
            {
                UiTheme.ShowMessage("Vui lòng chọn một giao dịch thanh toán để in biên lai (Mẫu 06-TT).", "AquaBill");
                return;
            }
            int paymentId = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            Payment target = allPayments.FirstOrDefault(p => p.Id == paymentId);
            if (target == null) return;
            try
            {
                CrystalReportService.PreviewPaymentReceipt(target);
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi mở biên lai thu tiền: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnPrintCashReceiptClick(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0)
            {
                UiTheme.ShowMessage("Vui lòng chọn một giao dịch thanh toán để in phiếu thu (Mẫu 01-TT).", "AquaBill");
                return;
            }
            int paymentId = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            Payment target = allPayments.FirstOrDefault(p => p.Id == paymentId);
            if (target == null) return;
            try
            {
                CrystalReportService.PreviewCashReceipt(target);
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi mở phiếu thu tiền mặt: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenPayDialog()
        {
            List<DebtRow> payable;
            try
            {
                payable = AppRepositories.GetDebtRows();
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi tải danh sách hóa đơn còn nợ: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (payable.Count == 0) { UiTheme.ShowMessage("Tất cả hóa đơn đã phát hành đều đã được thanh toán.", "AquaBill"); return; }

            using (Form dlg = new Form())
            {
                dlg.Text = "Ghi nhận thanh toán hóa đơn";
                dlg.Width = 510;
                dlg.Height = 300;
                UiTheme.StyleModalDialog(dlg);

                Label l1 = new Label { Text = "Hóa đơn còn nợ *", Location = new Point(20, 24), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboInv = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(185, 20), Width = 285 };
                foreach (DebtRow d in payable)
                {
                    cboInv.Items.Add(new InvOption { Id = d.InvoiceId, Remaining = d.RemainingAmount, Label = string.Format("{0} - {1} (Nợ {2:N0}đ)", d.InvoiceCode, d.CustomerName, d.RemainingAmount) });
                }
                cboInv.DisplayMember = "Label";
                cboInv.SelectedIndex = 0;

                Label l2 = new Label { Text = "Số tiền thu (đ) *", Location = new Point(20, 64), AutoSize = true, Font = UiTheme.FontBold };
                NumericUpDown numAmt = new NumericUpDown { Location = new Point(185, 60), Width = 285, Minimum = 1, Maximum = 999999999, ThousandsSeparator = true };

                Label l3 = new Label { Text = "Phương thức", Location = new Point(20, 104), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboMethodDlg = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(185, 100), Width = 285 };
                cboMethodDlg.Items.AddRange(new object[] {
                    new UiTheme.UiOption("bank_transfer", "Chuyển khoản ngân hàng"),
                    new UiTheme.UiOption("cash", "Tiền mặt"),
                    new UiTheme.UiOption("e_wallet", "Ví điện tử")
                });
                cboMethodDlg.SelectedIndex = 0;

                Label l4 = new Label { Text = "Ghi chú", Location = new Point(20, 144), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tNote = new TextBox { Location = new Point(185, 140), Width = 285, BorderStyle = BorderStyle.FixedSingle };

                cboInv.SelectedIndexChanged += delegate
                {
                    InvOption opt = cboInv.SelectedItem as InvOption;
                    if (opt != null) numAmt.Value = Math.Max(1m, opt.Remaining);
                };
                numAmt.Value = Math.Max(1m, ((InvOption)cboInv.SelectedItem).Remaining);

                ErpButton btnSave = new ErpButton { Text = "Xác nhận thu tiền", Kind = ErpButtonKind.Primary, Width = 160 };
                UiTheme.AlignBottomRight(dlg, btnSave, 200, 24);
                btnSave.Click += delegate
                {
                    InvOption opt = cboInv.SelectedItem as InvOption;
                    if (opt == null) return;
                    if (numAmt.Value <= 0m || numAmt.Value > opt.Remaining)
                    {
                        UiTheme.ShowMessage(string.Format("Số tiền thu phải lớn hơn 0 và không vượt quá dư nợ {0:N0} đ.", opt.Remaining), "Lỗi nhập liệu");
                        return;
                    }
                    btnSave.Enabled = false;
                    try
                    {
                        int? uid = AuthService.CurrentUser != null ? (int?)AuthService.CurrentUser.Id : null;
                        string txCode = AppRepositories.RecordPayment(opt.Id, numAmt.Value, UiTheme.GetOptionValue(cboMethodDlg, "bank_transfer"), uid, tNote.Text);
                        UiTheme.ShowMessage("Đã ghi nhận thanh toán thành công! Mã GD: " + txCode, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Lỗi thanh toán"); }
                    finally
                    {
                        if (!dlg.IsDisposed) btnSave.Enabled = true;
                    }
                };

                dlg.Controls.AddRange(new Control[] { l1, cboInv, l2, numAmt, l3, cboMethodDlg, l4, tNote, btnSave });
                if (dlg.ShowDialog() == DialogResult.OK) LoadData();
            }
        }

        private class InvOption
        {
            public int Id { get; set; }
            public decimal Remaining { get; set; }
            public string Label { get; set; }
        }
    }
}
