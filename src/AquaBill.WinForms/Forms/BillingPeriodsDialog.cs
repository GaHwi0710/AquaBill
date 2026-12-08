using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class BillingPeriodsDialog : Form
    {
        private DataGridView grid;
        private TextBox txtCode;
        private TextBox txtName;

        public BillingPeriodsDialog()
        {
            Text = "Quản lý Kỳ cước & Rà soát quá hạn";
            AutoScaleMode = AutoScaleMode.None;
            Width = 680;
            Height = 470;
            UiTheme.StyleModalDialog(this);
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            bool canManage = AuthService.HasRole("admin", "accountant", "manager");

            ErpCard topBar = new ErpCard
            {
                Dock = DockStyle.Top,
                Height = 62,
                Padding = new Padding(12, 10, 12, 10)
            };

            FlowLayoutPanel flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = true,
                BackColor = UiTheme.Surface
            };

            Label lCode = new Label { Text = "Mã kỳ (MM/yyyy):", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 8, 6, 0) };
            txtCode = new TextBox { Width = 86, Text = DateTime.Today.ToString("MM/yyyy"), BorderStyle = BorderStyle.FixedSingle, Font = UiTheme.FontBody, Margin = new Padding(0, 5, 10, 0) };

            Label lName = new Label { Text = "Tên kỳ:", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 8, 6, 0) };
            txtName = new TextBox { Width = 148, Text = "Kỳ tháng " + DateTime.Today.ToString("MM/yyyy"), BorderStyle = BorderStyle.FixedSingle, Font = UiTheme.FontBody, Margin = new Padding(0, 5, 10, 0) };

            ErpButton btnOpen = new ErpButton { Text = "Mở kỳ mới", Kind = ErpButtonKind.Primary, Width = 104, Height = 32, Enabled = canManage, Margin = new Padding(0, 2, 8, 0) };
            btnOpen.Click += OnOpenPeriodClick;

            ErpButton btnClose = new ErpButton { Text = "Khóa sổ kỳ", Kind = ErpButtonKind.Secondary, Width = 106, Height = 32, Enabled = canManage, Margin = new Padding(0, 2, 8, 0) };
            btnClose.Click += OnClosePeriodClick;

            ErpButton btnOverdue = new ErpButton { Text = "Cập nhật quá hạn", Kind = ErpButtonKind.Secondary, Width = 132, Height = 32, Enabled = canManage, Margin = new Padding(0, 2, 0, 0) };
            btnOverdue.Click += OnMarkOverdueClick;

            flow.Controls.AddRange(new Control[] { lCode, txtCode, lName, txtName, btnOpen, btnClose, btnOverdue });
            topBar.Controls.Add(flow);

            grid = new DataGridView();
            UiTheme.StyleGrid(grid);
            ErpCard gridCard = UiTheme.WrapGridInCard(grid);

            Controls.Add(gridCard);
            Controls.Add(new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background });
            Controls.Add(topBar);
        }

        private void LoadData()
        {
            try
            {
                List<BillingPeriod> items = AppRepositories.GetBillingPeriods();
                grid.Rows.Clear();
                grid.Columns.Clear();
                grid.Columns.Add("Id", "ID");
                grid.Columns["Id"].Visible = false;
                grid.Columns.Add("Code", "Mã kỳ");
                grid.Columns.Add("Name", "Tên kỳ");
                grid.Columns.Add("Start", "Từ ngày");
                grid.Columns.Add("End", "Đến ngày");
                grid.Columns.Add("Status", "Trạng thái");

                UiTheme.SetGridCol(grid, "Code", 86f, 80);
                UiTheme.SetGridCol(grid, "Name", 180f, 150);
                UiTheme.SetGridCol(grid, "Start", 104f, 96);
                UiTheme.SetGridCol(grid, "End", 104f, 96);
                UiTheme.SetGridCol(grid, "Status", 120f, 110);

                foreach (BillingPeriod p in items)
                {
                    string st = string.Equals(p.Status, "open", StringComparison.OrdinalIgnoreCase) ? "Đang mở" : "Đã khóa sổ";
                    grid.Rows.Add(p.Id, p.PeriodCode, p.PeriodName, p.StartDate.ToString("dd/MM/yyyy"), p.EndDate.ToString("dd/MM/yyyy"), st);
                }
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi tải kỳ cước: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnOpenPeriodClick(object sender, EventArgs e)
        {
            try
            {
                AppRepositories.OpenBillingPeriod(txtCode.Text, txtName.Text);
                UiTheme.ShowMessage("Đã mở kỳ cước mới thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage(ex.Message, "Không thể mở kỳ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnClosePeriodClick(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0)
            {
                UiTheme.ShowMessage("Vui lòng chọn kỳ cần khóa sổ.", "AquaBill");
                return;
            }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            string code = Convert.ToString(grid.SelectedRows[0].Cells["Code"].Value);
            if (UiTheme.ShowMessage("Xác nhận khóa sổ kỳ " + code + "? Sau khi khóa sổ sẽ không thể ghi thêm chỉ số vào kỳ này.",
                "Xác nhận khóa sổ", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }
            try
            {
                AppRepositories.CloseBillingPeriod(id);
                UiTheme.ShowMessage("Đã khóa sổ kỳ " + code + " thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage(ex.Message, "Không thể khóa sổ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnMarkOverdueClick(object sender, EventArgs e)
        {
            try
            {
                int count = AppRepositories.MarkOverdueInvoices();
                UiTheme.ShowMessage(string.Format("Đã chuyển {0} chứng từ hết hạn sang trạng thái Quá hạn.", count),
                    "Rà soát quá hạn", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi cập nhật quá hạn: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
