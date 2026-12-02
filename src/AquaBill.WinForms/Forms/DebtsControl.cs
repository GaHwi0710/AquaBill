using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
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
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            Panel header = UiTheme.CreateHeaderBanner("Quản lý công nợ", "Theo dõi công nợ từ SQL View vw_DebtAging, thu nợ nhanh và in danh sách công nợ.");

            Panel toolbar = new Panel { Dock = DockStyle.Top, Height = 76 };
            txtSearch = new TextBox { Width = 250, Location = new Point(0, 6) };
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã hóa đơn, khách hàng...");
            txtSearch.TextChanged += delegate { BindGrid(); };

            Button btnCollect = new Button { Text = "Thu nợ hóa đơn chọn", Width = 165, Location = new Point(262, 3) };
            UiTheme.StylePrimaryButton(btnCollect);
            btnCollect.Enabled = AuthService.HasRole("admin", "accountant");
            btnCollect.Click += OnCollectClick;

            Button btnPrint = new Button { Text = "In báo cáo công nợ (Crystal)", Width = 200, Location = new Point(438, 3) };
            UiTheme.StyleSecondaryButton(btnPrint);
            btnPrint.Click += delegate
            {
                try { CrystalReportService.PreviewDebtReport(); }
                catch (Exception ex) { MessageBox.Show("Lỗi mở báo cáo: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };

            lblSummary = new Label { Location = new Point(0, 44), AutoSize = true, Font = UiTheme.FontBold, ForeColor = UiTheme.Danger };

            toolbar.Controls.AddRange(new Control[] { txtSearch, btnCollect, btnPrint, lblSummary });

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
                rows = AppRepositories.GetDebtRows();
                decimal totalDebt = rows.Sum(r => r.RemainingAmount);
                int overdue = rows.Count(r => r.OverdueDays > 0 || r.Status == "overdue");
                lblSummary.Text = string.Format("Tổng dư nợ: {0:N0} đ   |   {1} hóa đơn đang nợ ({2} quá hạn)", totalDebt, rows.Count, overdue);
                BindGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải công nợ: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            grid.Columns.Add("Overdue", "Quá hạn (ngày)");

            foreach (DebtRow r in filtered)
            {
                grid.Rows.Add(r.InvoiceId, r.InvoiceCode, r.CustomerName, r.Period,
                    string.Format("{0:N0}", r.TotalAmount),
                    string.Format("{0:N0}", r.PaidAmount),
                    string.Format("{0:N0}", r.RemainingAmount),
                    r.DueDate.HasValue ? r.DueDate.Value.ToString("dd/MM/yyyy") : "",
                    r.OverdueDays);
            }
        }

        private void OnCollectClick(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0) return;
            int invId = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            DebtRow target = rows.FirstOrDefault(r => r.InvoiceId == invId);
            if (target == null) return;

            if (MessageBox.Show(string.Format("Xác nhận thu đủ số tiền còn nợ {0:N0} đ cho hóa đơn {1}?", target.RemainingAmount, target.InvoiceCode),
                "Thu nợ nhanh", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    string tx = AppRepositories.RecordPayment(target.InvoiceId, target.RemainingAmount, "cash", AuthService.CurrentUser.Id, "Thu nợ nhanh từ màn hình Công nợ");
                    MessageBox.Show("Thu nợ thành công! Mã GD: " + tx, "AquaBill");
                    LoadData();
                }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi"); }
            }
        }
    }
}
