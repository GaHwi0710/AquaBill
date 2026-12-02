using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class DashboardControl : UserControl
    {
        private FlowLayoutPanel kpiPanel;
        private DataGridView revenueGrid;
        private ListBox activityList;

        public DashboardControl()
        {
            BackColor = UiTheme.Background;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            Panel header = UiTheme.CreateHeaderBanner("Tổng quan hệ thống", "Số liệu trực tiếp từ SQL Server 2022 Express (Database AquaBill)");

            Button btnRefresh = new Button();
            btnRefresh.Text = "Làm mới số liệu";
            btnRefresh.Width = 140;
            btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnRefresh.Location = new Point(header.Width - 150, 12);
            UiTheme.StyleSecondaryButton(btnRefresh);
            btnRefresh.Click += delegate { LoadData(); };
            header.Controls.Add(btnRefresh);

            kpiPanel = new FlowLayoutPanel();
            kpiPanel.Dock = DockStyle.Top;
            kpiPanel.Height = 112;
            kpiPanel.WrapContents = true;
            kpiPanel.Padding = new Padding(0, 4, 0, 8);

            SplitContainer split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.SplitterDistance = 640;

            Panel leftBox = new Panel();
            leftBox.Dock = DockStyle.Fill;
            leftBox.BackColor = Color.White;
            leftBox.Padding = new Padding(12);
            leftBox.BorderStyle = BorderStyle.FixedSingle;

            Label lblRev = new Label();
            lblRev.Text = "Doanh thu & sản lượng theo kỳ / nhóm khách hàng";
            lblRev.Font = UiTheme.FontSection;
            lblRev.Dock = DockStyle.Top;
            lblRev.Height = 28;

            revenueGrid = new DataGridView();
            revenueGrid.Dock = DockStyle.Fill;
            UiTheme.StyleGrid(revenueGrid);

            leftBox.Controls.Add(revenueGrid);
            leftBox.Controls.Add(lblRev);
            split.Panel1.Controls.Add(leftBox);
            split.Panel1.Padding = new Padding(0, 0, 10, 0);

            Panel rightBox = new Panel();
            rightBox.Dock = DockStyle.Fill;
            rightBox.BackColor = Color.White;
            rightBox.Padding = new Padding(12);
            rightBox.BorderStyle = BorderStyle.FixedSingle;

            Label lblAct = new Label();
            lblAct.Text = "Nhật ký hoạt động gần đây";
            lblAct.Font = UiTheme.FontSection;
            lblAct.Dock = DockStyle.Top;
            lblAct.Height = 28;

            activityList = new ListBox();
            activityList.Dock = DockStyle.Fill;
            activityList.BorderStyle = BorderStyle.None;
            activityList.Font = UiTheme.FontBody;
            activityList.ItemHeight = 26;

            rightBox.Controls.Add(activityList);
            rightBox.Controls.Add(lblAct);
            split.Panel2.Controls.Add(rightBox);

            Controls.Add(split);
            Controls.Add(kpiPanel);
            Controls.Add(header);
        }

        private void LoadData()
        {
            try
            {
                DashboardSummary sum = AppRepositories.GetDashboardSummary();
                kpiPanel.Controls.Clear();
                AddKpiCard("Khách hàng hoạt động", sum.TotalCustomers.ToString("N0"), UiTheme.Primary);
                AddKpiCard("Đồng hồ đang dùng", sum.TotalMeters.ToString("N0"), UiTheme.PrimaryDark);
                AddKpiCard("Tổng đã thu", string.Format("{0:N0} đ", sum.TotalRevenue), UiTheme.Success);
                AddKpiCard("Công nợ phải thu", string.Format("{0:N0} đ", sum.TotalDebt), UiTheme.Danger);
                AddKpiCard("HĐ chưa thu / Quá hạn", string.Format("{0} / {1}", sum.UnpaidInvoices, sum.OverdueInvoices), UiTheme.Warning);

                List<RevenueRow> rows = AppRepositories.GetMonthlyRevenue();
                revenueGrid.DataSource = null;
                revenueGrid.Columns.Clear();
                revenueGrid.Columns.Add("Period", "Kỳ");
                revenueGrid.Columns.Add("CustomerType", "Nhóm khách hàng");
                revenueGrid.Columns.Add("Invoices", "Số HĐ");
                revenueGrid.Columns.Add("Consumption", "Sản lượng (m³)");
                revenueGrid.Columns.Add("Billed", "Phải thu (đ)");
                revenueGrid.Columns.Add("Collected", "Đã thu (đ)");
                foreach (RevenueRow r in rows)
                {
                    revenueGrid.Rows.Add(r.Period, r.CustomerTypeName, r.InvoiceCount,
                        string.Format("{0:N0}", r.TotalConsumption),
                        string.Format("{0:N0}", r.TotalBilled),
                        string.Format("{0:N0}", r.TotalCollected));
                }

                activityList.Items.Clear();
                foreach (ActivityLog log in AppRepositories.GetRecentActivities())
                {
                    activityList.Items.Add(string.Format("[{0:dd/MM HH:mm}] {1}: {2}", log.CreatedAt, log.ActorName, log.Action));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải Dashboard: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AddKpiCard(string title, string val, Color accent)
        {
            Panel card = new Panel();
            card.Width = 220;
            card.Height = 92;
            card.BackColor = Color.White;
            card.BorderStyle = BorderStyle.FixedSingle;
            card.Margin = new Padding(0, 0, 12, 8);
            card.Padding = new Padding(14, 12, 12, 10);

            Panel strip = new Panel();
            strip.Dock = DockStyle.Left;
            strip.Width = 4;
            strip.BackColor = accent;

            Label lblT = new Label();
            lblT.Text = title;
            lblT.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblT.ForeColor = UiTheme.TextSecondary;
            lblT.Location = new Point(16, 14);
            lblT.AutoSize = true;

            Label lblV = new Label();
            lblV.Text = val;
            lblV.Font = new Font("Segoe UI", 14.5f, FontStyle.Bold);
            lblV.ForeColor = UiTheme.TextPrimary;
            lblV.Location = new Point(16, 40);
            lblV.AutoSize = true;

            card.Controls.Add(lblV);
            card.Controls.Add(lblT);
            card.Controls.Add(strip);
            kpiPanel.Controls.Add(card);
        }
    }
}
