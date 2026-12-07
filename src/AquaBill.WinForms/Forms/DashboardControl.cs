using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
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
        private Panel topWrap;
        private TableLayoutPanel kpiGrid;
        private TableLayoutPanel chartsRow;
        private TableLayoutPanel bottomRow;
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
        private List<ActivityLog> currentActivities = new List<ActivityLog>();
        private readonly List<Panel> tabButtons = new List<Panel>();
        private int activeTabIdx = 0;
        private int lastActivityMeasureWidth = -1;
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
            topWrap = new Panel
            {
                Dock = DockStyle.Top,
                BackColor = UiTheme.Background
            };

            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Tổng quan",
                "Tổng quan hệ thống",
                "Theo dõi thu tiền, sản lượng & công nợ trực tiếp từ SQL Server.");
            header.Dock = DockStyle.Fill;
            topWrap.Height = Math.Max(82, header.Height);

            FlowLayoutPanel rightActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(12, 20, 0, 0),
                BackColor = UiTheme.Background
            };

            ErpButton btnRefresh = new ErpButton
            {
                Text = "Làm mới dữ liệu",
                Kind = ErpButtonKind.Secondary,
                Icon = ErpIcon.Refresh,
                Margin = new Padding(8, 0, 0, 0)
            };
            btnRefresh.Click += delegate { LoadDashboardData(); };

            cboPeriod = new ComboBox();
            cboPeriod.SelectedIndexChanged += delegate
            {
                if (!isInitializing) LoadDashboardData();
            };
            ErpCard periodWrap = UiTheme.CreateComboWrapper(cboPeriod, 160, new Padding(4, 0, 0, 0));

            Label lblPeriod = new Label
            {
                Text = "Kỳ:",
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.TextSecondary,
                AutoSize = true,
                Padding = new Padding(0, Math.Max(4, (btnRefresh.Height - UiTheme.FontBold.Height) / 2), 4, 0)
            };

            rightActions.Controls.Add(btnRefresh);
            rightActions.Controls.Add(periodWrap);
            rightActions.Controls.Add(lblPeriod);
            topWrap.Controls.Add(header);
            topWrap.Controls.Add(rightActions);

            kpiGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = Math.Max(120, TextRenderer.MeasureText("ĐÁgpy", UiTheme.FontTitle).Height * 2 + 64),
                ColumnCount = 5,
                RowCount = 1,
                BackColor = UiTheme.Background,
                Padding = new Padding(0, 2, 0, 8)
            };
            for (int i = 0; i < 5; i++)
            {
                kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            }

            kpiCustomers = new KpiCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), TitleText = "Khách hàng hoạt động", IconType = ErpIcon.Users, AccentColor = UiTheme.Primary };
            kpiMeters = new KpiCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), TitleText = "Đồng hồ đang sử dụng", IconType = ErpIcon.Gauge, AccentColor = UiTheme.Accent };
            kpiRevenue = new KpiCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), TitleText = "Tổng doanh thu đã thu", IconType = ErpIcon.CreditCard, AccentColor = UiTheme.Success };
            kpiDebt = new KpiCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), TitleText = "Công nợ phải thu", IconType = ErpIcon.AlertClock, AccentColor = UiTheme.Danger };
            kpiInvoices = new KpiCard { Dock = DockStyle.Fill, Margin = new Padding(0), TitleText = "HĐ chưa thu / Quá hạn", IconType = ErpIcon.Invoice, AccentColor = UiTheme.Warning };

            kpiGrid.Controls.Add(kpiCustomers, 0, 0);
            kpiGrid.Controls.Add(kpiMeters, 1, 0);
            kpiGrid.Controls.Add(kpiRevenue, 2, 0);
            kpiGrid.Controls.Add(kpiDebt, 3, 0);
            kpiGrid.Controls.Add(kpiInvoices, 4, 0);

            chartsRow = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 224,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = UiTheme.Background,
                Padding = new Padding(0, 4, 0, 8)
            };
            chartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34f));
            chartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));
            chartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34f));

            chartRevenue = CreateBaseChart("Doanh thu theo kỳ (Phải thu / Đã thu)");
            chartConsumption = CreateBaseChart("Sản lượng nước tiêu thụ theo kỳ (m³)");
            chartCustomerGroup = CreateBaseChart("Cơ cấu khách hàng theo nhóm");
            chartCustomerGroup.Legends[0].MaximumAutoSize = 46f;
            chartCustomerGroup.Legends[0].LegendStyle = LegendStyle.Table;
            chartCustomerGroup.Legends[0].TableStyle = LegendTableStyle.Wide;
            chartCustomerGroup.Legends[0].Font = new Font("Segoe UI", 7.8f);

            chartsRow.Controls.Add(WrapChartCard(chartRevenue, new Padding(0, 0, 10, 0)), 0, 0);
            chartsRow.Controls.Add(WrapChartCard(chartConsumption, new Padding(0, 0, 10, 0)), 1, 0);
            chartsRow.Controls.Add(WrapChartCard(chartCustomerGroup, new Padding(0)), 2, 0);

            bottomRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                MinimumSize = new Size(720, 210),
                ColumnCount = 2,
                RowCount = 1,
                BackColor = UiTheme.Background
            };
            bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));
            bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));

            ErpCard leftDataCard = new ErpCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(14, 8, 14, 10) };

            Panel tabBar = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = UiTheme.Surface };
            Panel tabLine = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = UiTheme.Border };
            tabBar.Controls.Add(tabLine);

            FlowLayoutPanel tabFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = UiTheme.Surface,
                Margin = new Padding(0)
            };
            tabBar.Controls.Add(tabFlow);

            Panel tabContent = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Surface, Padding = new Padding(0, 6, 0, 0) };

            recentInvoicesGrid = new DataGridView { Dock = DockStyle.Fill, Visible = true };
            UiTheme.StyleGrid(recentInvoicesGrid);
            recentInvoicesGrid.DefaultCellStyle.Padding = new Padding(4, 5, 4, 5);
            recentInvoicesGrid.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 5, 4, 5);
            overdueGrid = new DataGridView { Dock = DockStyle.Fill, Visible = false };
            UiTheme.StyleGrid(overdueGrid);
            recentPaymentsGrid = new DataGridView { Dock = DockStyle.Fill, Visible = false };
            UiTheme.StyleGrid(recentPaymentsGrid);

            tabContent.Controls.Add(recentPaymentsGrid);
            tabContent.Controls.Add(overdueGrid);
            tabContent.Controls.Add(recentInvoicesGrid);

            AddTabHeader(tabFlow, 0, "Hóa đơn gần đây");
            AddTabHeader(tabFlow, 1, "Hóa đơn quá hạn / Còn nợ");
            AddTabHeader(tabFlow, 2, "Thanh toán mới nhất");

            leftDataCard.Controls.Add(tabContent);
            leftDataCard.Controls.Add(tabBar);

            ErpCard rightActCard = new ErpCard { Dock = DockStyle.Fill, Margin = new Padding(0), Padding = new Padding(14, 12, 14, 10) };
            Panel actHead = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = UiTheme.Surface };
            Label lblAct = new Label
            {
                Text = "Nhật ký hoạt động hệ thống",
                Font = UiTheme.FontSection,
                ForeColor = UiTheme.TextPrimary,
                Location = new Point(0, 2),
                AutoSize = true
            };
            Panel actLine = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = UiTheme.Border };
            actHead.Controls.Add(lblAct);
            actHead.Controls.Add(actLine);

            activityList = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = UiTheme.Surface,
                ForeColor = UiTheme.TextPrimary,
                Font = new Font("Segoe UI", 8.8f),
                DrawMode = DrawMode.OwnerDrawVariable,
                IntegralHeight = false,
                SelectionMode = SelectionMode.None
            };
            activityList.MeasureItem += OnMeasureActivityItem;
            activityList.DrawItem += OnDrawActivityItem;
            activityList.SizeChanged += delegate
            {
                if (Math.Abs(activityList.ClientSize.Width - lastActivityMeasureWidth) >= 6 && currentActivities.Count > 0)
                {
                    ReflowActivityItems();
                }
            };

            rightActCard.Controls.Add(activityList);
            rightActCard.Controls.Add(actHead);

            bottomRow.Controls.Add(leftDataCard, 0, 0);
            bottomRow.Controls.Add(rightActCard, 1, 0);

            Controls.Add(bottomRow);
            Controls.Add(chartsRow);
            Controls.Add(kpiGrid);
            Controls.Add(topWrap);

            this.SizeChanged += delegate { UpdateResponsiveHeights(); };
            UpdateResponsiveHeights();
        }

        private void UpdateResponsiveHeights()
        {
            if (ClientSize.Height <= 0 || kpiGrid == null || chartsRow == null || topWrap == null) return;
            int minKpiH = Math.Max(114, TextRenderer.MeasureText("ĐÁgpy", UiTheme.FontTitle).Height * 2 + 56);
            int targetKpiH = ClientSize.Height >= 760 ? Math.Max(minKpiH, 126) : minKpiH;
            if (kpiGrid.Height != targetKpiH) kpiGrid.Height = targetKpiH;

            int availForChartsAndBottom = ClientSize.Height - topWrap.Height - targetKpiH - 8;
            int minBottom = 220;
            int desiredCharts = Math.Max(184, (int)(availForChartsAndBottom * 0.43));
            if (availForChartsAndBottom - desiredCharts < minBottom)
            {
                desiredCharts = Math.Max(176, availForChartsAndBottom - minBottom);
            }
            desiredCharts = Math.Min(310, desiredCharts);
            if (chartsRow.Height != desiredCharts) chartsRow.Height = desiredCharts;
        }

        private void ReflowActivityItems()
        {
            if (activityList == null) return;
            lastActivityMeasureWidth = activityList.ClientSize.Width;
            activityList.BeginUpdate();
            activityList.Items.Clear();
            foreach (ActivityLog log in currentActivities)
            {
                activityList.Items.Add(log.Action ?? string.Empty);
            }
            activityList.EndUpdate();
        }

        private void OnMeasureActivityItem(object sender, MeasureItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= currentActivities.Count)
            {
                e.ItemHeight = 56;
                return;
            }
            ActivityLog log = currentActivities[e.Index];
            int availW = Math.Max(120, activityList.ClientSize.Width - 28);
            lastActivityMeasureWidth = activityList.ClientSize.Width;

            using (Font fActor = new Font("Segoe UI", 8.6f, FontStyle.Bold))
            using (Font fAction = new Font("Segoe UI", 8.4f, FontStyle.Regular))
            {
                int actorH = Math.Max(20, TextRenderer.MeasureText(e.Graphics, "ĐÁgpy", fActor, new Size(int.MaxValue, int.MaxValue),
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Height + 2);
                Size actSz = TextRenderer.MeasureText(e.Graphics, log.Action ?? string.Empty, fAction, new Size(availW, 400),
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                int minOneLine = TextRenderer.MeasureText(e.Graphics, "ĐÁgpy", fAction, new Size(int.MaxValue, int.MaxValue),
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Height + 2;
                int actionH = Math.Max(minOneLine, actSz.Height + 4);
                e.ItemHeight = Math.Max(56, 7 + actorH + 3 + actionH + 8);
            }
        }

        private void AddTabHeader(FlowLayoutPanel flow, int idx, string title)
        {
            int textW = TextRenderer.MeasureText(title, UiTheme.FontBold).Width;
            Panel tab = new Panel
            {
                Width = textW + 24,
                Height = 40,
                BackColor = UiTheme.Surface,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 4, 0)
            };
            tab.Paint += delegate(object s, PaintEventArgs e)
            {
                bool active = activeTabIdx == idx;
                Graphics g = e.Graphics;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                Color fg = active ? UiTheme.Primary : UiTheme.TextSecondary;
                Font f = active ? UiTheme.FontBold : UiTheme.FontBody;
                TextRenderer.DrawText(g, title, f, new Rectangle(0, 0, tab.Width, tab.Height - 3), fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                if (active)
                {
                    using (SolidBrush br = new SolidBrush(UiTheme.Primary))
                    {
                        g.FillRectangle(br, 4, tab.Height - 3, tab.Width - 8, 3);
                    }
                }
            };
            tab.Click += delegate
            {
                activeTabIdx = idx;
                recentInvoicesGrid.Visible = idx == 0;
                overdueGrid.Visible = idx == 1;
                recentPaymentsGrid.Visible = idx == 2;
                foreach (Panel p in tabButtons) p.Invalidate();
            };
            tabButtons.Add(tab);
            flow.Controls.Add(tab);
        }

        private void OnDrawActivityItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= currentActivities.Count) return;
            ActivityLog log = currentActivities[e.Index];
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Rectangle b = e.Bounds;
            using (SolidBrush bg = new SolidBrush(UiTheme.Surface))
            {
                g.FillRectangle(bg, b);
            }

            Color dotColor = UiTheme.Primary;
            if (log.EntityType == "payment") dotColor = UiTheme.Success;
            else if (log.EntityType == "invoice") dotColor = UiTheme.PrimaryDark;
            else if (log.EntityType == "reading") dotColor = UiTheme.Warning;
            else if (log.EntityType == "user" || log.EntityType == "settings") dotColor = UiTheme.Danger;

            using (SolidBrush db = new SolidBrush(dotColor))
            {
                g.FillEllipse(db, b.Left + 2, b.Top + 11, 8, 8);
            }

            string timeText = log.CreatedAt.ToString("dd/MM HH:mm");
            using (Font fActor = new Font("Segoe UI", 8.6f, FontStyle.Bold))
            using (Font fAction = new Font("Segoe UI", 8.4f, FontStyle.Regular))
            using (Font fTime = new Font("Segoe UI", 7.8f, FontStyle.Regular))
            {
                int actorH = Math.Max(20, TextRenderer.MeasureText(g, "ĐÁgpy", fActor, new Size(int.MaxValue, int.MaxValue),
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Height + 2);
                Rectangle timeRect = new Rectangle(b.Right - 86, b.Top + 6, 82, actorH);
                TextRenderer.DrawText(g, timeText, fTime, timeRect, UiTheme.TextSecondary,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                Rectangle actorRect = new Rectangle(b.Left + 16, b.Top + 6, Math.Max(40, b.Width - 106), actorH);
                TextRenderer.DrawText(g, log.ActorName ?? "Hệ thống", fActor, actorRect, UiTheme.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                int actTop = b.Top + 6 + actorH + 2;
                int actH = Math.Max(20, b.Bottom - actTop - 5);
                Rectangle actRect = new Rectangle(b.Left + 16, actTop, Math.Max(40, b.Width - 22), actH);
                TextRenderer.DrawText(g, log.Action ?? string.Empty, fAction, actRect, UiTheme.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            }

            using (Pen sep = new Pen(Color.FromArgb(230, 240, 250), 1f))
            {
                g.DrawLine(sep, b.Left, b.Bottom - 1, b.Right, b.Bottom - 1);
            }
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
            ErpCard card = new ErpCard { Dock = DockStyle.Fill, Margin = margin, Padding = new Padding(10, 8, 10, 6) };
            chart.Dock = DockStyle.Fill;
            card.Controls.Add(chart);
            return card;
        }

        private Chart CreateBaseChart(string title)
        {
            Chart c = new Chart { BackColor = UiTheme.Surface };
            ChartArea area = new ChartArea("Main");
            area.BackColor = UiTheme.Surface;
            area.AxisX.MajorGrid.Enabled = false;
            area.AxisY.MajorGrid.LineColor = Color.FromArgb(230, 240, 250);
            area.AxisX.LineColor = UiTheme.Border;
            area.AxisY.LineColor = Color.Transparent;
            area.AxisY.MajorTickMark.LineColor = UiTheme.Border;
            area.AxisX.MajorTickMark.LineColor = UiTheme.Border;
            area.AxisX.LabelStyle.Font = new Font("Segoe UI", 8.5f);
            area.AxisY.LabelStyle.Font = new Font("Segoe UI", 8.2f);
            area.AxisX.LabelStyle.ForeColor = UiTheme.TextSecondary;
            area.AxisY.LabelStyle.ForeColor = UiTheme.TextSecondary;
            area.AxisY.IsStartedFromZero = true;
            c.ChartAreas.Add(area);

            Title t = new Title(title, Docking.Top, new Font("Segoe UI", 10f, FontStyle.Bold), UiTheme.TextPrimary);
            t.Alignment = ContentAlignment.MiddleLeft;
            c.Titles.Add(t);

            Legend lg = new Legend("Legend")
            {
                Docking = Docking.Bottom,
                Alignment = StringAlignment.Center,
                Font = new Font("Segoe UI", 8.2f),
                ForeColor = UiTheme.TextSecondary
            };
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
                    UiTheme.ShowMessage("Lỗi tải Dashboard: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private void ApplyDashboardBundle(DashboardBundle b, string selectedPeriod)
        {
            DashboardSummary sum = b.Summary;

            kpiCustomers.ValueText = sum.TotalCustomers.ToString("N0");
            kpiCustomers.SubtitleText = "Đang hoạt động";
            kpiMeters.ValueText = sum.TotalMeters.ToString("N0");
            kpiMeters.SubtitleText = string.Format("Tổng tiêu thụ: {0:N0} m³", sum.TotalConsumption);
            kpiRevenue.ValueText = string.Format("{0:N0} đ", sum.TotalRevenue);
            kpiRevenue.SubtitleText = selectedPeriod == "all" ? "Lũy kế toàn thời gian" : "Kỳ " + selectedPeriod;
            kpiDebt.ValueText = string.Format("{0:N0} đ", sum.TotalDebt);
            kpiDebt.SubtitleText = "Số dư chưa thu hồi";
            kpiInvoices.ValueText = string.Format("{0} / {1}", sum.UnpaidInvoices, sum.OverdueInvoices);
            kpiInvoices.SubtitleText = "Chưa thu / Quá hạn";

            chartRevenue.Series.Clear();
            Series sBilled = new Series("Phải thu") { ChartType = SeriesChartType.Column, Color = UiTheme.PrimaryDark, ToolTip = "#SERIESNAME (#VALX): #VALY{N0} đ" };
            Series sCollected = new Series("Đã thu") { ChartType = SeriesChartType.Column, Color = UiTheme.Primary, ToolTip = "#SERIESNAME (#VALX): #VALY{N0} đ" };
            sBilled["PointWidth"] = "0.52";
            sCollected["PointWidth"] = "0.52";
            foreach (PeriodMetricRow pr in b.PeriodRows)
            {
                sBilled.Points.AddXY(pr.Period, pr.Billed);
                sCollected.Points.AddXY(pr.Period, pr.Collected);
            }
            chartRevenue.Series.Add(sBilled);
            chartRevenue.Series.Add(sCollected);
            chartRevenue.ChartAreas[0].AxisY.LabelStyle.Format = "#,##0";

            chartConsumption.Series.Clear();
            Series sCons = new Series("Tiêu thụ (m³)") { ChartType = SeriesChartType.Column, Color = UiTheme.Accent, ToolTip = "Kỳ #VALX: #VALY{N0} m³" };
            sCons["PointWidth"] = "0.42";
            foreach (PeriodMetricRow pr in b.PeriodRows)
            {
                sCons.Points.AddXY(pr.Period, pr.Consumption);
            }
            chartConsumption.Series.Add(sCons);

            chartCustomerGroup.Series.Clear();
            Series sGroup = new Series("Nhóm KH") { ChartType = SeriesChartType.Doughnut, ToolTip = "#VALX: #VALY KH (#PERCENT{P0})" };
            sGroup["PieLabelStyle"] = "Disabled";
            sGroup["DoughnutRadius"] = "58";
            Color[] palette = new Color[] { UiTheme.Primary, UiTheme.PrimaryDark, UiTheme.Accent, Color.FromArgb(6, 182, 212) };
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
            UiTheme.SetGridCol(recentInvoicesGrid, "Code", 132f, 122);
            UiTheme.SetGridCol(recentInvoicesGrid, "Cust", 142f, 118);
            UiTheme.SetGridCol(recentInvoicesGrid, "Period", 68f, 64);
            UiTheme.SetGridCol(recentInvoicesGrid, "Total", 100f, 84);
            UiTheme.SetGridCol(recentInvoicesGrid, "Status", 116f, 102);
            recentInvoicesGrid.Columns["Total"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            foreach (Invoice i in b.Invoices.Take(8))
            {
                recentInvoicesGrid.Rows.Add(i.InvoiceCode, i.CustomerName, i.Period, string.Format("{0:N0}", i.TotalAmount), UiTheme.TranslateInvoiceStatus(i.Status));
            }

            overdueGrid.Rows.Clear();
            overdueGrid.Columns.Clear();
            overdueGrid.Columns.Add("Code", "Mã HĐ");
            overdueGrid.Columns.Add("Cust", "Khách hàng");
            overdueGrid.Columns.Add("Period", "Kỳ");
            overdueGrid.Columns.Add("Remain", "Còn nợ (đ)");
            overdueGrid.Columns.Add("Overdue", "Quá hạn (ngày)");
            UiTheme.SetGridCol(overdueGrid, "Code", 112f, 108);
            UiTheme.SetGridCol(overdueGrid, "Cust", 150f, 120);
            UiTheme.SetGridCol(overdueGrid, "Period", 64f, 62);
            UiTheme.SetGridCol(overdueGrid, "Remain", 96f, 84);
            UiTheme.SetGridCol(overdueGrid, "Overdue", 98f, 86);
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
            UiTheme.SetGridCol(recentPaymentsGrid, "Tx", 112f, 108);
            UiTheme.SetGridCol(recentPaymentsGrid, "Inv", 108f, 104);
            UiTheme.SetGridCol(recentPaymentsGrid, "Cust", 148f, 118);
            UiTheme.SetGridCol(recentPaymentsGrid, "Amt", 96f, 84);
            UiTheme.SetGridCol(recentPaymentsGrid, "Method", 94f, 86);
            recentPaymentsGrid.Columns["Amt"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            foreach (Payment p in b.Payments.Take(8))
            {
                recentPaymentsGrid.Rows.Add(p.TransactionCode, p.InvoiceCode, p.CustomerName, string.Format("{0:N0}", p.Amount), UiTheme.TranslatePaymentMethod(p.PaymentMethod));
            }

            currentActivities = b.Activities ?? new List<ActivityLog>();
            activityList.BeginUpdate();
            activityList.Items.Clear();
            foreach (ActivityLog log in currentActivities)
            {
                activityList.Items.Add(log.Action ?? string.Empty);
            }
            activityList.EndUpdate();
        }
    }
}
