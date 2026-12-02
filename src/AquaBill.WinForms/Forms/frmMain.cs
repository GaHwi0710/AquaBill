using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Reports;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class frmMain : Form
    {
        private MenuStrip menuStripMain;
        private Panel sidebarPanel;
        private Panel contentPanel;
        private Label lblUserBadge;
        private string currentKey = string.Empty;
        private readonly List<Button> navButtons = new List<Button>();

        public bool IsLoggingOut { get; private set; }

        public frmMain()
        {
            Name = "frmMain";
            Text = "AquaBill - Quản lý & Tính tiền nước (.NET Framework 4.8 + SQL Server 2022)";
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1160, 720);
            BackColor = UiTheme.Background;

            BuildUi();
            NavigateTo("dashboard", delegate { return new DashboardControl(); });
        }

        private void BuildUi()
        {
            // 1. MenuStrip theo nghiệp vụ thực tế
            menuStripMain = new MenuStrip();
            menuStripMain.BackColor = Color.White;
            menuStripMain.Font = UiTheme.FontBody;
            menuStripMain.Padding = new Padding(8, 3, 8, 3);

            ToolStripMenuItem mnuSystem = new ToolStripMenuItem("Hệ thống");
            if (AuthService.HasRole("admin"))
            {
                ToolStripMenuItem mnuUsers = new ToolStripMenuItem("Quản lý người dùng");
                mnuUsers.Click += delegate { NavigateTo("users", delegate { return new UsersControl(); }); };
                mnuSystem.DropDownItems.Add(mnuUsers);

                ToolStripMenuItem mnuSettings = new ToolStripMenuItem("Cài đặt hệ thống");
                mnuSettings.Click += delegate { NavigateTo("settings", delegate { return new SettingsControl(); }); };
                mnuSystem.DropDownItems.Add(mnuSettings);

                mnuSystem.DropDownItems.Add(new ToolStripSeparator());
            }

            ToolStripMenuItem mnuAccountInfo = new ToolStripMenuItem("Thông tin tài khoản đang đăng nhập");
            mnuAccountInfo.Click += OnAccountInfoClick;
            mnuSystem.DropDownItems.Add(mnuAccountInfo);

            ToolStripMenuItem mnuLogout = new ToolStripMenuItem("Đăng xuất");
            mnuLogout.Click += delegate { PerformLogout(); };
            mnuSystem.DropDownItems.Add(mnuLogout);

            mnuSystem.DropDownItems.Add(new ToolStripSeparator());

            ToolStripMenuItem mnuExit = new ToolStripMenuItem("Thoát");
            mnuExit.Click += delegate { this.Close(); };
            mnuSystem.DropDownItems.Add(mnuExit);

            ToolStripMenuItem mnuManage = new ToolStripMenuItem("Quản lý");
            ToolStripMenuItem mnuDash = new ToolStripMenuItem("Tổng quan (Dashboard)");
            mnuDash.Click += delegate { NavigateTo("dashboard", delegate { return new DashboardControl(); }); };
            ToolStripMenuItem mnuCust = new ToolStripMenuItem("Quản lý khách hàng");
            mnuCust.Click += delegate { NavigateTo("customers", delegate { return new CustomersControl(); }); };
            ToolStripMenuItem mnuMeters = new ToolStripMenuItem("Quản lý đồng hồ nước");
            mnuMeters.Click += delegate { NavigateTo("meters", delegate { return new MetersControl(); }); };
            ToolStripMenuItem mnuTariffs = new ToolStripMenuItem("Quản lý biểu giá bậc thang");
            mnuTariffs.Click += delegate { NavigateTo("tariffs", delegate { return new TariffsControl(); }); };
            mnuManage.DropDownItems.AddRange(new ToolStripItem[] { mnuDash, mnuCust, mnuMeters, mnuTariffs });

            ToolStripMenuItem mnuBiz = new ToolStripMenuItem("Nghiệp vụ");
            ToolStripMenuItem mnuReadings = new ToolStripMenuItem("Ghi chỉ số nước theo kỳ");
            mnuReadings.Click += delegate { NavigateTo("readings", delegate { return new ReadingsControl(); }); };
            ToolStripMenuItem mnuInvoices = new ToolStripMenuItem("Lập & Quản lý hóa đơn");
            mnuInvoices.Click += delegate { NavigateTo("invoices", delegate { return new InvoicesControl(); }); };
            ToolStripMenuItem mnuPayments = new ToolStripMenuItem("Ghi nhận thanh toán");
            mnuPayments.Click += delegate { NavigateTo("payments", delegate { return new PaymentsControl(); }); };
            ToolStripMenuItem mnuDebts = new ToolStripMenuItem("Theo dõi & Thu hồi công nợ");
            mnuDebts.Click += delegate { NavigateTo("debts", delegate { return new DebtsControl(); }); };
            mnuBiz.DropDownItems.AddRange(new ToolStripItem[] { mnuReadings, mnuInvoices, mnuPayments, mnuDebts });

            ToolStripMenuItem mnuReports = new ToolStripMenuItem("Thống kê - Báo cáo");
            ToolStripMenuItem mnuReportView = new ToolStripMenuItem("Báo cáo doanh thu & sản lượng");
            mnuReportView.Click += delegate { NavigateTo("reports", delegate { return new ReportsControl(); }); };
            ToolStripMenuItem mnuPrintRev = new ToolStripMenuItem("In báo cáo doanh thu (Crystal Report)");
            mnuPrintRev.Click += delegate
            {
                try { CrystalReportService.PreviewRevenueReport(); }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi báo cáo"); }
            };
            ToolStripMenuItem mnuPrintDebt = new ToolStripMenuItem("In báo cáo công nợ (Crystal Report)");
            mnuPrintDebt.Click += delegate
            {
                try { CrystalReportService.PreviewDebtReport(); }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi báo cáo"); }
            };
            mnuReports.DropDownItems.AddRange(new ToolStripItem[] { mnuReportView, new ToolStripSeparator(), mnuPrintRev, mnuPrintDebt });

            ToolStripMenuItem mnuHelp = new ToolStripMenuItem("Trợ giúp");
            ToolStripMenuItem mnuGuide = new ToolStripMenuItem("Hướng dẫn quy trình sử dụng");
            mnuGuide.Click += OnHelpGuideClick;
            ToolStripMenuItem mnuAbout = new ToolStripMenuItem("Giới thiệu phần mềm AquaBill");
            mnuAbout.Click += OnAboutClick;
            mnuHelp.DropDownItems.AddRange(new ToolStripItem[] { mnuGuide, mnuAbout });

            menuStripMain.Items.AddRange(new ToolStripItem[] { mnuSystem, mnuManage, mnuBiz, mnuReports, mnuHelp });
            MainMenuStrip = menuStripMain;

            // 2. Top status & action bar (gồm Đăng xuất + nút Thoát trực tiếp)
            Panel topBar = new Panel();
            topBar.Dock = DockStyle.Top;
            topBar.Height = 52;
            topBar.BackColor = Color.White;
            topBar.Padding = new Padding(16, 0, 16, 0);

            Panel topBorder = new Panel();
            topBorder.Dock = DockStyle.Bottom;
            topBorder.Height = 1;
            topBorder.BackColor = UiTheme.Border;
            topBar.Controls.Add(topBorder);

            Label lblTopInfo = new Label();
            lblTopInfo.Text = "SQL Server 2022 Express  •  Crystal Reports 2022 Ready  •  .NET Framework 4.8";
            lblTopInfo.Font = UiTheme.FontSubtitle;
            lblTopInfo.ForeColor = UiTheme.TextSecondary;
            lblTopInfo.Dock = DockStyle.Left;
            lblTopInfo.TextAlign = ContentAlignment.MiddleLeft;
            lblTopInfo.AutoSize = true;

            FlowLayoutPanel rightTop = new FlowLayoutPanel();
            rightTop.Dock = DockStyle.Right;
            rightTop.Width = 520;
            rightTop.FlowDirection = FlowDirection.RightToLeft;
            rightTop.Padding = new Padding(0, 8, 0, 0);

            Button btnExit = new Button();
            btnExit.Text = "Thoát";
            btnExit.Width = 84;
            UiTheme.StyleDangerButton(btnExit);
            btnExit.Click += delegate { this.Close(); };

            Button btnLogout = new Button();
            btnLogout.Text = "Đăng xuất";
            btnLogout.Width = 96;
            UiTheme.StyleSecondaryButton(btnLogout);
            btnLogout.Click += delegate { PerformLogout(); };

            UserInfo user = AuthService.CurrentUser;
            lblUserBadge = new Label();
            lblUserBadge.Text = user != null ? string.Format("{0} ({1})", user.FullName, user.RoleLabel) : "Guest";
            lblUserBadge.Font = UiTheme.FontBold;
            lblUserBadge.ForeColor = UiTheme.PrimaryDark;
            lblUserBadge.AutoSize = true;
            lblUserBadge.Padding = new Padding(0, 8, 12, 0);

            rightTop.Controls.Add(btnExit);
            rightTop.Controls.Add(btnLogout);
            rightTop.Controls.Add(lblUserBadge);
            topBar.Controls.Add(rightTop);
            topBar.Controls.Add(lblTopInfo);

            // 3. Sidebar điều hướng đồng bộ với MenuStrip
            sidebarPanel = new Panel();
            sidebarPanel.Dock = DockStyle.Left;
            sidebarPanel.Width = 236;
            sidebarPanel.BackColor = UiTheme.PrimaryDark;

            Panel brandBox = new Panel();
            brandBox.Dock = DockStyle.Top;
            brandBox.Height = 66;
            brandBox.Padding = new Padding(16, 12, 16, 8);
            Label lblBrand = new Label();
            lblBrand.Text = "AQUABILL";
            lblBrand.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
            lblBrand.ForeColor = Color.White;
            lblBrand.Dock = DockStyle.Top;
            lblBrand.Height = 28;
            Label lblVer = new Label();
            lblVer.Text = "Quản lý & Tính tiền nước";
            lblVer.Font = new Font("Segoe UI", 8.5f);
            lblVer.ForeColor = Color.FromArgb(186, 230, 253);
            lblVer.Dock = DockStyle.Top;
            brandBox.Controls.Add(lblVer);
            brandBox.Controls.Add(lblBrand);

            FlowLayoutPanel menuStack = new FlowLayoutPanel();
            menuStack.Dock = DockStyle.Fill;
            menuStack.FlowDirection = FlowDirection.TopDown;
            menuStack.WrapContents = false;
            menuStack.AutoScroll = true;
            menuStack.Padding = new Padding(10, 6, 10, 12);

            AddMenuButton(menuStack, "dashboard", "Tổng quan (Dashboard)", delegate { return new DashboardControl(); });
            AddMenuButton(menuStack, "customers", "Khách hàng", delegate { return new CustomersControl(); });
            AddMenuButton(menuStack, "meters", "Đồng hồ nước", delegate { return new MetersControl(); });
            AddMenuButton(menuStack, "readings", "Ghi chỉ số nước", delegate { return new ReadingsControl(); });
            AddMenuButton(menuStack, "tariffs", "Biểu giá bậc thang", delegate { return new TariffsControl(); });
            AddMenuButton(menuStack, "invoices", "Hóa đơn tiền nước", delegate { return new InvoicesControl(); });
            AddMenuButton(menuStack, "payments", "Thanh toán", delegate { return new PaymentsControl(); });
            AddMenuButton(menuStack, "debts", "Công nợ quá hạn", delegate { return new DebtsControl(); });
            AddMenuButton(menuStack, "reports", "Báo cáo & Crystal Report", delegate { return new ReportsControl(); });

            if (AuthService.HasRole("admin"))
            {
                AddMenuButton(menuStack, "users", "Người dùng & Phân quyền", delegate { return new UsersControl(); });
                AddMenuButton(menuStack, "settings", "Cài đặt hệ thống", delegate { return new SettingsControl(); });
            }

            sidebarPanel.Controls.Add(menuStack);
            sidebarPanel.Controls.Add(brandBox);

            // 4. Content Container (luôn thay thế 1 màn hình trong contentPanel, tránh mở trùng cửa sổ)
            contentPanel = new Panel();
            contentPanel.Dock = DockStyle.Fill;
            contentPanel.Padding = new Padding(20);
            contentPanel.BackColor = UiTheme.Background;

            Controls.Add(contentPanel);
            Controls.Add(sidebarPanel);
            Controls.Add(topBar);
            Controls.Add(menuStripMain);
        }

        private void AddMenuButton(FlowLayoutPanel stack, string key, string label, Func<Control> factory)
        {
            Button btn = new Button();
            btn.Tag = key;
            btn.Text = "  " + label;
            btn.Width = 212;
            btn.Height = 36;
            btn.TextAlign = ContentAlignment.MiddleLeft;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            btn.ForeColor = Color.FromArgb(224, 242, 254);
            btn.BackColor = UiTheme.PrimaryDark;
            btn.Margin = new Padding(0, 2, 0, 2);
            btn.Cursor = Cursors.Hand;
            btn.Click += delegate { NavigateTo(key, factory); };

            navButtons.Add(btn);
            stack.Controls.Add(btn);
        }

        private void NavigateTo(string activeKey, Func<Control> factory)
        {
            if (currentKey == activeKey && contentPanel.Controls.Count > 0)
            {
                return;
            }

            currentKey = activeKey;
            foreach (Button btn in navButtons)
            {
                bool active = string.Equals(Convert.ToString(btn.Tag), activeKey, StringComparison.Ordinal);
                btn.BackColor = active ? UiTheme.Primary : UiTheme.PrimaryDark;
                btn.ForeColor = Color.White;
                btn.Font = active ? UiTheme.FontBold : new Font("Segoe UI", 9.5f, FontStyle.Regular);
            }

            foreach (Control old in contentPanel.Controls)
            {
                old.Dispose();
            }
            contentPanel.Controls.Clear();

            Control view = factory();
            view.Dock = DockStyle.Fill;
            contentPanel.Controls.Add(view);
        }

        private void PerformLogout()
        {
            AuthService.Logout();
            IsLoggingOut = true;
            this.Close();
        }

        private void OnAccountInfoClick(object sender, EventArgs e)
        {
            UserInfo u = AuthService.CurrentUser;
            if (u == null) return;
            MessageBox.Show(
                string.Format("Tên đăng nhập: {0}\nHọ và tên: {1}\nEmail: {2}\nVai trò: {3}",
                    u.Username, u.FullName, string.IsNullOrEmpty(u.Email) ? "(chưa cập nhật)" : u.Email, u.RoleLabel),
                "Thông tin tài khoản",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void OnHelpGuideClick(object sender, EventArgs e)
        {
            MessageBox.Show(
                "QUY TRÌNH NGHIỆP VỤ CHUẨN TRÊN AQUABILL:\n\n" +
                "1. Quản lý -> Khách hàng & Đồng hồ nước: tạo hồ sơ và gắn đồng hồ.\n" +
                "2. Nghiệp vụ -> Ghi chỉ số nước: chốt chỉ số đầu/cuối kỳ.\n" +
                "3. Nghiệp vụ -> Lập & Quản lý hóa đơn: tính tiền bậc thang (VAT 5% + BVMT 10%) và phát hành.\n" +
                "4. Nghiệp vụ -> Thanh toán / Công nợ: thu đủ hoặc một phần qua Stored Procedure.\n" +
                "5. Thống kê - Báo cáo: xem tổng hợp doanh thu và in qua Crystal Report / PrintPreview.",
                "Hướng dẫn sử dụng AquaBill",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void OnAboutClick(object sender, EventArgs e)
        {
            MessageBox.Show(
                "AquaBill - Hệ thống Quản lý & Tính tiền Nước Sạch\n" +
                "Nền tảng: C# Windows Forms (.NET Framework 4.8)\n" +
                "CSDL: Microsoft SQL Server 2022 Express (SSMS 2022)\n" +
                "Báo cáo: SAP Crystal Reports 2022 Adapter",
                "Giới thiệu phần mềm",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }
}
