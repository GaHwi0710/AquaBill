using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class DashboardControl : UserControl
    {
        private ComboBox cboPeriod;
        private KpiCard kpiCustomers;
        private KpiCard kpiMeters;
        private KpiCard kpiRevenue;
        private KpiCard kpiDebt;
        private KpiCard kpiInvoices;
        private Chart chartRevenue;
        private Chart chartConsumption;
        private Chart chartCustomerGroup;
        private DataGridView recentInvoicesGrid;
        private DataGridView overdueGrid;
        private DataGridView recentPaymentsGrid;
        private ListBox activityList;
        private bool isInitializing = true;
        private bool isLoadingData = false;

        private class DashboardBundle
        {
            public DashboardSummary Summary { get; set; }
            public List<PeriodMetricRow> PeriodRows { get; set; }
            public List<CustomerGroupStat> Groups { get; set; }
            public List<Invoice> Invoices { get; set; }
            public List<DebtRow> Debts { get; set; }
            public List<Payment> Payments { get; set; }
            public List<ActivityLog> Activities { get; set; }
        }

        public DashboardControl()
        {
            BackColor = UiTheme.Background;
            DoubleBuffered = true;
            AutoScroll = true;
            BuildUi();
            LoadPeriodOptions();
            isInitializing = false;
            LoadDashboardData();
        }

        private void BuildUi()
        {

            Panel topWrap = new Panel
            {
                Dock = DockStyle.Top,
                Height = 82,
                BackColor = UiTheme.Background
            };

            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Tổng quan",
                "Tổng quan hệ thống",
                "Theo dõi hiệu suất thu tiền nước, sản lượng tiêu thụ và công nợ trực tiếp từ SQL Server 2022.");
            header.Dock = DockStyle.Left;
            header.Width = 650;

            FlowLayoutPanel rightActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 370,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 22, 0, 0),
                BackColor = UiTheme.Background
            };

            ErpButton btnRefresh = new ErpButton
            {
                Text = "Làm mới dữ liệu",
                Kind = ErpButtonKind.Secondary,
                Icon = ErpIcon.Refresh,
                Width = 148,
                Height = 36
            };
            btnRefresh.Click += delegate { LoadDashboardData(); };

            cboPeriod = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 155,
                Font = UiTheme.FontBody,
                Margin = new Padding(0, 6, 10, 0)
            };
            cboPeriod.SelectedIndexChanged += delegate
            {
                if (!isInitializing) LoadDashboardData();
            };

            Label lblPeriod = new Label
            {
                Text = "Kỳ:",
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.TextSecondary,
                AutoSize = true,
                Padding = new Padding(0, 9, 4, 0)
            };

            rightActions.Controls.Add(btnRefresh);
            rightActions.Controls.Add(cboPeriod);
            rightActions.Controls.Add(lblPeriod);
            topWrap.Controls.Add(rightActions);
            topWrap.Controls.Add(header);

            TableLayoutPanel kpiGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 118,
                ColumnCount = 5,
                RowCount = 1,
                BackColor = UiTheme.Background,
                Padding = new Padding(0, 0, 0, 8)
            };
            for (int i = 0; i < 5; i++)
            {
                kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            }

            kpiCustomers = new KpiCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), TitleText = "Khách hàng hoạt động", IconType = ErpIcon.Users, AccentColor = UiTheme.Primary };
            kpiMeters = new KpiCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), TitleText = "Đồng hồ đang sử dụng", IconType = ErpIcon.Gauge, AccentColor = UiTheme.Secondary };
            kpiRevenue = new KpiCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), TitleText = "Tổng doanh thu đã thu", IconType = ErpIcon.CreditCard, AccentColor = UiTheme.Success };
            kpiDebt = new KpiCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), TitleText = "Công nợ phải thu", IconType = ErpIcon.AlertClock, AccentColor = UiTheme.Danger };
            kpiInvoices = new KpiCard { Dock = DockStyle.Fill, Margin = new Padding(0), TitleText = "HĐ chưa thu / Quá hạn", IconType = ErpIcon.Invoice, AccentColor = UiTheme.Warning };

            kpiGrid.Controls.Add(kpiCustomers, 0, 0);
            kpiGrid.Controls.Add(kpiMeters, 1, 0);
            kpiGrid.Controls.Add(kpiRevenue, 2, 0);
            kpiGrid.Controls.Add(kpiDebt, 3, 0);
            kpiGrid.Controls.Add(kpiInvoices, 4, 0);

            TableLayoutPanel chartsRow = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 250,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = UiTheme.Background,
                Padding = new Padding(0, 4, 0, 10)
            };
            chartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36f));
            chartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34f));
            chartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));

            chartRevenue = CreateBaseChart("Doanh thu theo kỳ (Phải thu / Đã thu)");
            chartConsumption = CreateBaseChart("Sản lượng nước tiêu thụ theo kỳ (m³)");
            chartCustomerGroup = CreateBaseChart("Cơ cấu khách hàng theo nhóm");

            chartsRow.Controls.Add(WrapChartCard(chartRevenue, new Padding(0, 0, 10, 0)), 0, 0);
            chartsRow.Controls.Add(WrapChartCard(chartConsumption, new Padding(0, 0, 10, 0)), 1, 0);
            chartsRow.Controls.Add(WrapChartCard(chartCustomerGroup, new Padding(0)), 2, 0);

            TableLayoutPanel bottomRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                MinimumSize = new Size(800, 260),
                ColumnCount = 2,
                RowCount = 1,
                BackColor = UiTheme.Background
            };
            bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 67f));
            bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33f));

            ErpCard leftDataCard = new ErpCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(12, 10, 12, 10) };
            TabControl tabs = new TabControl { Dock = DockStyle.Fill, Font = UiTheme.FontBody };

            TabPage tabInv = new TabPage("Hóa đơn gần đây") { BackColor = UiTheme.Surface };
            recentInvoicesGrid = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleGrid(recentInvoicesGrid);
            tabInv.Controls.Add(recentInvoicesGrid);

            TabPage tabDebt = new TabPage("Hóa đơn quá hạn / Còn nợ") { BackColor = UiTheme.Surface };
            overdueGrid = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleGrid(overdueGrid);
            tabDebt.Controls.Add(overdueGrid);

            TabPage tabPay = new TabPage("Giao dịch thanh toán mới nhất") { BackColor = UiTheme.Surface };
            recentPaymentsGrid = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleGrid(recentPaymentsGrid);
            tabPay.Controls.Add(recentPaymentsGrid);

            tabs.TabPages.AddRange(new TabPage[] { tabInv, tabDebt, tabPay });
            leftDataCard.Controls.Add(tabs);

            ErpCard rightActCard = new ErpCard { Dock = DockStyle.Fill, Margin = new Padding(0), Padding = new Padding(14, 12, 14, 12) };
            Label lblAct = new Label
            {
                Text = "Nhật ký hoạt động hệ thống",
                Font = UiTheme.FontSection,
                ForeColor = UiTheme.TextPrimary,
                Dock = DockStyle.Top,
                Height = 28
            };
            activityList = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = UiTheme.Surface,
                ForeColor = UiTheme.TextPrimary,
                Font = new Font("Segoe UI", 8.8f),
                ItemHeight = 26,
                SelectionMode = SelectionMode.None
            };
            rightActCard.Controls.Add(activityList);
            rightActCard.Controls.Add(lblAct);

            bottomRow.Controls.Add(leftDataCard, 0, 0);
            bottomRow.Controls.Add(rightActCard, 1, 0);

            Controls.Add(bottomRow);
            Controls.Add(chartsRow);
            Controls.Add(kpiGrid);
            Controls.Add(topWrap);
        }

        private void LoadPeriodOptions()
        {
            cboPeriod.Items.Clear();
            cboPeriod.Items.Add("Tất cả kỳ");
            try
            {
                foreach (string p in AppRepositories.GetBillingPeriodCodes())
                {
                    cboPeriod.Items.Add(p);
                }
            }
            catch
            {

            }
            cboPeriod.SelectedIndex = 0;
        }

        private ErpCard WrapChartCard(Chart chart, Padding margin)
        {
            ErpCard card = new ErpCard { Dock = DockStyle.Fill, Margin = margin, Padding = new Padding(8, 8, 8, 6) };
            chart.Dock = DockStyle.Fill;
            card.Controls.Add(chart);
            return card;
        }

        private Chart CreateBaseChart(string title)
        {
            Chart c = new Chart { BackColor = UiTheme.Surface };
            ChartArea area = new ChartArea("Main");
            area.BackColor = UiTheme.Surface;
            area.AxisX.MajorGrid.LineColor = Color.FromArgb(241, 245, 249);
            area.AxisY.MajorGrid.LineColor = Color.FromArgb(241, 245, 249);
            area.AxisX.LineColor = UiTheme.Border;
            area.AxisY.LineColor = UiTheme.Border;
            area.AxisX.LabelStyle.Font = new Font("Segoe UI", 8f);
            area.AxisY.LabelStyle.Font = new Font("Segoe UI", 8f);
            area.AxisX.LabelStyle.ForeColor = UiTheme.TextSecondary;
            area.AxisY.LabelStyle.ForeColor = UiTheme.TextSecondary;
            c.ChartAreas.Add(area);

            Title t = new Title(title, Docking.Top, new Font("Segoe UI", 9.8f, FontStyle.Bold), UiTheme.TextPrimary);
            t.Alignment = ContentAlignment.MiddleLeft;
            c.Titles.Add(t);

            Legend lg = new Legend("Legend") { Docking = Docking.Bottom, Alignment = StringAlignment.Center, Font = new Font("Segoe UI", 7.8f) };
            c.Legends.Add(lg);
            return c;
        }

        private void LoadDashboardData()
        {
            if (isLoadingData) return;
            isLoadingData = true;
            string selectedPeriod = cboPeriod != null && cboPeriod.SelectedIndex > 0 ? Convert.ToString(cboPeriod.SelectedItem) : "all";

            UiTheme.RunAsync(
                this,
                delegate
                {
                    List<Invoice> invList = AppRepositories.GetInvoices();
                    List<DebtRow> debtList = AppRepositories.GetDebtRows();
                    if (selectedPeriod != "all")
                    {
                        invList = invList.Where(i => i.Period == selectedPeriod).ToList();
                        debtList = debtList.Where(d => d.Period == selectedPeriod).ToList();
                    }
                    return new DashboardBundle
                    {
                        Summary = AppRepositories.GetDashboardSummary(selectedPeriod),
                        PeriodRows = AppRepositories.GetPeriodMetricRows(),
                        Groups = AppRepositories.GetCustomerGroupStats(),
                        Invoices = invList,
                        Debts = debtList,
                        Payments = AppRepositories.GetPayments(),
                        Activities = AppRepositories.GetRecentActivities()
                    };
                },
                delegate(DashboardBundle b)
                {
                    isLoadingData = false;
                    ApplyDashboardBundle(b, selectedPeriod);
                },
                delegate(Exception ex)
                {
                    isLoadingData = false;
                    MessageBox.Show("Lỗi tải Dashboard: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private void ApplyDashboardBundle(DashboardBundle b, string selectedPeriod)
        {
            DashboardSummary sum = b.Summary;

            kpiCustomers.ValueText = sum.TotalCustomers.ToString("N0");
            kpiCustomers.SubtitleText = "Khách hàng đang sử dụng";
            kpiMeters.ValueText = sum.TotalMeters.ToString("N0");
            kpiMeters.SubtitleText = string.Format("Tổng tiêu thụ: {0:N0} m³", sum.TotalConsumption);
            kpiRevenue.ValueText = string.Format("{0:N0} đ", sum.TotalRevenue);
            kpiRevenue.SubtitleText = selectedPeriod == "all" ? "Lũy kế toàn thời gian" : "Kỳ " + selectedPeriod;
            kpiDebt.ValueText = string.Format("{0:N0} đ", sum.TotalDebt);
            kpiDebt.SubtitleText = "Số dư chưa thu hồi";
            kpiInvoices.ValueText = string.Format("{0} / {1}", sum.UnpaidInvoices, sum.OverdueInvoices);
            kpiInvoices.SubtitleText = "Chưa thu / Quá hạn";

            chartRevenue.Series.Clear();
            Series sBilled = new Series("Phải thu") { ChartType = SeriesChartType.Column, Color = UiTheme.Secondary };
            Series sCollected = new Series("Đã thu") { ChartType = SeriesChartType.Column, Color = UiTheme.Primary };
            foreach (PeriodMetricRow pr in b.PeriodRows)
            {
                sBilled.Points.AddXY(pr.Period, pr.Billed);
                sCollected.Points.AddXY(pr.Period, pr.Collected);
            }
            chartRevenue.Series.Add(sBilled);
            chartRevenue.Series.Add(sCollected);
            chartRevenue.ChartAreas[0].AxisY.LabelStyle.Format = "{0:N0}";

            chartConsumption.Series.Clear();
            Series sCons = new Series("Tiêu thụ (m³)") { ChartType = SeriesChartType.Column, Color = UiTheme.Accent };
            foreach (PeriodMetricRow pr in b.PeriodRows)
            {
                sCons.Points.AddXY(pr.Period, pr.Consumption);
            }
            chartConsumption.Series.Add(sCons);

            chartCustomerGroup.Series.Clear();
            Series sGroup = new Series("Nhóm KH") { ChartType = SeriesChartType.Doughnut };
            sGroup["PieLabelStyle"] = "Disabled";
            Color[] palette = new Color[] { UiTheme.Primary, UiTheme.Secondary, UiTheme.Accent, UiTheme.Warning };
            int idx = 0;
            foreach (CustomerGroupStat g in b.Groups)
            {
                int ptIdx = sGroup.Points.AddXY(g.TypeName, g.CustomerCount);
                sGroup.Points[ptIdx].Color = palette[idx % palette.Length];
                sGroup.Points[ptIdx].LegendText = string.Format("{0} ({1})", g.TypeName, g.CustomerCount);
                idx++;
            }
            chartCustomerGroup.Series.Add(sGroup);

            recentInvoicesGrid.Rows.Clear();
            recentInvoicesGrid.Columns.Clear();
            recentInvoicesGrid.Columns.Add("Code", "Mã HĐ");
            recentInvoicesGrid.Columns.Add("Cust", "Khách hàng");
            recentInvoicesGrid.Columns.Add("Period", "Kỳ");
            recentInvoicesGrid.Columns.Add("Total", "Tổng tiền (đ)");
            recentInvoicesGrid.Columns.Add("Status", "Trạng thái");
            recentInvoicesGrid.Columns["Total"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            foreach (Invoice i in b.Invoices.Take(8))
            {
                recentInvoicesGrid.Rows.Add(i.InvoiceCode, i.CustomerName, i.Period, string.Format("{0:N0}", i.TotalAmount), i.Status);
            }

            overdueGrid.Rows.Clear();
            overdueGrid.Columns.Clear();
            overdueGrid.Columns.Add("Code", "Mã HĐ");
            overdueGrid.Columns.Add("Cust", "Khách hàng");
            overdueGrid.Columns.Add("Period", "Kỳ");
            overdueGrid.Columns.Add("Remain", "Còn nợ (đ)");
            overdueGrid.Columns.Add("Overdue", "Quá hạn (ngày)");
            overdueGrid.Columns["Remain"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            overdueGrid.Columns["Overdue"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            foreach (DebtRow d in b.Debts.Take(8))
            {
                overdueGrid.Rows.Add(d.InvoiceCode, d.CustomerName, d.Period, string.Format("{0:N0}", d.RemainingAmount), d.OverdueDays);
            }

            recentPaymentsGrid.Rows.Clear();
            recentPaymentsGrid.Columns.Clear();
            recentPaymentsGrid.Columns.Add("Tx", "Mã GD");
            recentPaymentsGrid.Columns.Add("Inv", "Hóa đơn");
            recentPaymentsGrid.Columns.Add("Cust", "Khách hàng");
            recentPaymentsGrid.Columns.Add("Amt", "Số tiền (đ)");
            recentPaymentsGrid.Columns.Add("Method", "Phương thức");
            recentPaymentsGrid.Columns["Amt"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            foreach (Payment p in b.Payments.Take(8))
            {
                recentPaymentsGrid.Rows.Add(p.TransactionCode, p.InvoiceCode, p.CustomerName, string.Format("{0:N0}", p.Amount), p.PaymentMethod);
            }

            activityList.Items.Clear();
            foreach (ActivityLog log in b.Activities)
            {
                activityList.Items.Add(string.Format("[{0:dd/MM HH:mm}] {1}: {2}", log.CreatedAt, log.ActorName, log.Action));
            }
        }
    }
}
