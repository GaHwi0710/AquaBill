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
                "Tổng hợp hóa đơn còn dư nợ từ SQL View vw_DebtAging, thu nợ nhanh và in báo cáo công nợ.");

            ErpCard toolbar = new ErpCard { Dock = DockStyle.Top, Height = 82, Padding = new Padding(12, 10, 12, 10) };
            Panel spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };

            txtSearch = new TextBox { Width = 240, Location = new Point(12, 14), Font = UiTheme.FontBody, BorderStyle = BorderStyle.FixedSingle };
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã hóa đơn, khách hàng...");
            txtSearch.TextChanged += delegate { BindGrid(); };

            ErpButton btnCollect = new ErpButton { Text = "Thu nợ hóa đơn chọn", Kind = ErpButtonKind.Primary, Icon = ErpIcon.CreditCard, Location = new Point(264, 10), Width = 172 };
            btnCollect.Enabled = AuthService.HasRole("admin", "accountant");
            btnCollect.Click += OnCollectClick;

            ErpButton btnPrint = new ErpButton { Text = "In báo cáo công nợ (Crystal)", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Printer, Location = new Point(444, 10), Width = 212 };
            btnPrint.Click += delegate
            {
                try { CrystalReportService.PreviewDebtReport(); }
                catch (Exception ex) { MessageBox.Show("Lỗi mở báo cáo: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Location = new Point(664, 10), Width = 106 };
            btnRefresh.Click += delegate { LoadData(); };

            lblSummary = new Label { Location = new Point(12, 52), AutoSize = true, Font = UiTheme.FontBold, ForeColor = UiTheme.Danger };

            toolbar.Controls.AddRange(new Control[] { txtSearch, btnCollect, btnPrint, btnRefresh, lblSummary });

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
            try
            {
                rows = AppRepositories.GetDebtRows();
                decimal totalDebt = rows.Sum(r => r.RemainingAmount);
                int overdue = rows.Count(r => r.OverdueDays > 0 || r.Status == "overdue");
                lblSummary.Text = string.Format("Tổng dư nợ hiện tại: {0:N0} đ   •   {1} hóa đơn đang nợ ({2} hóa đơn quá hạn)", totalDebt, rows.Count, overdue);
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
            grid.Columns.Add("Status", "Trạng thái");
            grid.Columns.Add("Overdue", "Quá hạn (ngày)");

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
                    r.Status,
                    r.OverdueDays);
            }
        }

        private void OnCollectClick(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0) { MessageBox.Show("Vui lòng chọn hóa đơn cần thu nợ.", "AquaBill"); return; }
            int invId = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            DebtRow target = rows.FirstOrDefault(r => r.InvoiceId == invId);
            if (target == null) return;

            if (MessageBox.Show(string.Format("Xác nhận thu đủ số tiền còn nợ {0:N0} đ cho hóa đơn {1}?", target.RemainingAmount, target.InvoiceCode),
                "Thu nợ nhanh", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    int? uid = AuthService.CurrentUser != null ? (int?)AuthService.CurrentUser.Id : null;
                    string tx = AppRepositories.RecordPayment(target.InvoiceId, target.RemainingAmount, "cash", uid, "Thu nợ nhanh từ màn hình Công nợ");
                    MessageBox.Show("Thu nợ thành công! Mã GD: " + tx, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi"); }
            }
        }
    }
}
