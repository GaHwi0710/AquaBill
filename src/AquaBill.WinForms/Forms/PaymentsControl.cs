using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class PaymentsControl : UserControl
    {
        private DataGridView grid;
        private TextBox txtSearch;
        private List<Payment> allPayments = new List<Payment>();

        public PaymentsControl()
        {
            BackColor = UiTheme.Background;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            Panel header = UiTheme.CreateHeaderBanner("Quản lý thanh toán", "Ghi nhận thu đủ hoặc một phần qua Stored Procedure sp_RecordPayment, chống thu vượt nợ.");

            Panel toolbar = new Panel { Dock = DockStyle.Top, Height = 46 };
            txtSearch = new TextBox { Width = 260, Location = new Point(0, 8) };
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã giao dịch, mã HĐ, khách hàng...");
            txtSearch.TextChanged += delegate { BindGrid(); };

            Button btnAdd = new Button { Text = "+ Ghi nhận thanh toán", Width = 168, Location = new Point(272, 5) };
            UiTheme.StylePrimaryButton(btnAdd);
            btnAdd.Enabled = AuthService.HasRole("admin", "accountant");
            btnAdd.Click += delegate { OpenPayDialog(); };

            toolbar.Controls.AddRange(new Control[] { txtSearch, btnAdd });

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
                allPayments = AppRepositories.GetPayments();
                BindGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải danh sách thanh toán: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BindGrid()
        {
            string q = (txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            List<Payment> filtered = allPayments.Where(p =>
                string.IsNullOrEmpty(q) || p.TransactionCode.ToLowerInvariant().Contains(q) ||
                p.InvoiceCode.ToLowerInvariant().Contains(q) || p.CustomerName.ToLowerInvariant().Contains(q)
            ).ToList();

            grid.Rows.Clear();
            grid.Columns.Clear();
            grid.Columns.Add("Tx", "Mã giao dịch");
            grid.Columns.Add("Inv", "Mã hóa đơn");
            grid.Columns.Add("Customer", "Khách hàng");
            grid.Columns.Add("Amount", "Số tiền thu (đ)");
            grid.Columns.Add("Method", "Phương thức");
            grid.Columns.Add("Time", "Thời gian");
            grid.Columns.Add("Collector", "Người thu");

            foreach (Payment p in filtered)
            {
                grid.Rows.Add(p.TransactionCode, p.InvoiceCode, p.CustomerName, string.Format("{0:N0}", p.Amount), p.PaymentMethod, p.PaidAt.ToString("dd/MM/yyyy HH:mm"), p.CollectorName);
            }
        }

        private void OpenPayDialog()
        {
            List<DebtRow> payable = AppRepositories.GetDebtRows();
            if (payable.Count == 0)
            {
                MessageBox.Show("Tất cả hóa đơn đã phát hành đều đã được thanh toán.", "AquaBill");
                return;
            }

            using (Form dlg = new Form())
            {
                dlg.Text = "Ghi nhận thanh toán hóa đơn";
                dlg.Width = 480;
                dlg.Height = 310;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;

                Label l1 = new Label { Text = "Hóa đơn còn nợ *", Location = new Point(20, 24), AutoSize = true };
                ComboBox cboInv = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(160, 20), Width = 280 };
                foreach (DebtRow d in payable)
                {
                    cboInv.Items.Add(new InvOption { Id = d.InvoiceId, Remaining = d.RemainingAmount, Label = string.Format("{0} - {1} (Nợ {2:N0}đ)", d.InvoiceCode, d.CustomerName, d.RemainingAmount) });
                }
                cboInv.DisplayMember = "Label";
                cboInv.SelectedIndex = 0;

                Label l2 = new Label { Text = "Số tiền thu (đ) *", Location = new Point(20, 64), AutoSize = true };
                NumericUpDown numAmt = new NumericUpDown { Location = new Point(160, 60), Width = 280, Maximum = 999999999, ThousandsSeparator = true };

                Label l3 = new Label { Text = "Phương thức", Location = new Point(20, 104), AutoSize = true };
                ComboBox cboMethod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(160, 100), Width = 280 };
                cboMethod.Items.AddRange(new object[] { "bank_transfer", "cash", "e_wallet" });
                cboMethod.SelectedIndex = 0;

                Label l4 = new Label { Text = "Ghi chú", Location = new Point(20, 144), AutoSize = true };
                TextBox tNote = new TextBox { Location = new Point(160, 140), Width = 280 };

                cboInv.SelectedIndexChanged += delegate
                {
                    InvOption opt = cboInv.SelectedItem as InvOption;
                    if (opt != null) numAmt.Value = opt.Remaining;
                };
                numAmt.Value = ((InvOption)cboInv.SelectedItem).Remaining;

                Button btnSave = new Button { Text = "Xác nhận thu tiền", Location = new Point(290, 204), Width = 150 };
                UiTheme.StylePrimaryButton(btnSave);
                btnSave.Click += delegate
                {
                    InvOption opt = cboInv.SelectedItem as InvOption;
                    if (opt == null) return;
                    try
                    {
                        string txCode = AppRepositories.RecordPayment(opt.Id, numAmt.Value, Convert.ToString(cboMethod.SelectedItem), AuthService.CurrentUser.Id, tNote.Text);
                        MessageBox.Show("Đã ghi nhận thanh toán thành công! Mã GD: " + txCode, "AquaBill");
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi thanh toán"); }
                };

                dlg.Controls.AddRange(new Control[] { l1, cboInv, l2, numAmt, l3, cboMethod, l4, tNote, btnSave });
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
