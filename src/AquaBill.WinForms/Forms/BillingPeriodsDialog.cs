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
            Width = 760;
            Height = 520;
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
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(12, 10, 12, 10)
            };

            FlowLayoutPanel topFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                BackColor = UiTheme.Surface,
                Margin = new Padding(0)
            };

            Label lCode = new Label { Text = "Mã kỳ (MM/yyyy):", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 8, 6, 4) };
            txtCode = new TextBox { Width = 92, Text = DateTime.Today.ToString("MM/yyyy"), BorderStyle = BorderStyle.FixedSingle, Font = UiTheme.FontBody, Margin = new Padding(0, 5, 12, 4) };

            Label lName = new Label { Text = "Tên kỳ:", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 8, 6, 4) };
            txtName = new TextBox { Width = 200, Text = "Kỳ tháng " + DateTime.Today.ToString("MM/yyyy"), BorderStyle = BorderStyle.FixedSingle, Font = UiTheme.FontBody, Margin = new Padding(0, 5, 12, 4) };

            ErpButton btnOpen = new ErpButton { Text = "Mở kỳ mới", Kind = ErpButtonKind.Primary, Width = 112, Height = 34, Enabled = canManage, Margin = new Padding(0, 2, 0, 2) };
            btnOpen.Click += OnOpenPeriodClick;

            topFlow.Controls.AddRange(new Control[] { lCode, txtCode, lName, txtName, btnOpen });
            topBar.Controls.Add(topFlow);

            Panel bottomBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 54,
                BackColor = UiTheme.SurfaceAlt,
                Padding = new Padding(12, 9, 12, 9)
            };

            FlowLayoutPanel leftActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                WrapContents = false,
                BackColor = UiTheme.SurfaceAlt
            };

            ErpButton btnClosePeriod = new ErpButton { Text = "Khóa sổ kỳ đã chọn", Kind = ErpButtonKind.Secondary, Width = 148, Height = 34, Enabled = canManage, Margin = new Padding(0, 0, 8, 0) };
            btnClosePeriod.Click += OnClosePeriodClick;

            ErpButton btnOverdue = new ErpButton { Text = "Cập nhật hóa đơn quá hạn", Kind = ErpButtonKind.Secondary, Width = 182, Height = 34, Enabled = canManage, Margin = new Padding(0) };
            btnOverdue.Click += OnMarkOverdueClick;

            leftActions.Controls.AddRange(new Control[] { btnClosePeriod, btnOverdue });

            ErpButton btnCloseDlg = new ErpButton
            {
                Text = "Đóng",
                Kind = ErpButtonKind.Secondary,
                Dock = DockStyle.Right,
                Width = 92,
                Height = 34
            };
            btnCloseDlg.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            bottomBar.Controls.Add(leftActions);
            bottomBar.Controls.Add(btnCloseDlg);

            grid = new DataGridView();
            UiTheme.StyleGrid(grid);
            ErpCard gridCard = UiTheme.WrapGridInCard(grid);

            Controls.Add(gridCard);
            Controls.Add(new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background });
            Controls.Add(topBar);
            Controls.Add(bottomBar);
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
