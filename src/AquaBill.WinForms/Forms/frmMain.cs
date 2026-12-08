using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Reports;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class frmMain : Form
    {
        private MenuStrip menuStripMain;
        private Panel topHeaderPanel;
        private Panel sidebarPanel;
        private FlowLayoutPanel menuStack;
        private Panel contentPanel;
        private bool sidebarCollapsed = false;
        private int sidebarBaseExpandedWidth = 284;
        private string currentKey = string.Empty;
        private readonly List<SidebarNavItem> navItems = new List<SidebarNavItem>();
        private readonly List<Label> groupHeaders = new List<Label>();
        private readonly ToolTip navTooltip = new ToolTip();

        public bool IsLoggingOut { get; private set; }

        public frmMain()
        {
            Name = "frmMain";
            AutoScaleMode = AutoScaleMode.None;
            Text = "AquaBill – Phần mềm Quản lý & Tính tiền Nước Sạch";
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1180, 720);
            BackColor = UiTheme.Background;
            DoubleBuffered = true;

            BuildUi();
            NavigateToDefaultScreen();
        }

        private void NavigateToDefaultScreen()
        {
            if (AuthService.HasRole("staff"))
            {
                NavigateTo("customers", delegate { return new CustomersControl(); });
            }
            else if (AuthService.HasRole("reader"))
            {
                NavigateTo("readings", delegate { return new ReadingsControl(); });
            }
            else if (AuthService.HasRole("accountant"))
            {
                NavigateTo("invoices", delegate { return new InvoicesControl(); });
            }
            else
            {
                NavigateTo("dashboard", delegate { return new DashboardControl(); });
            }
        }

        private void BuildUi()
        {

            menuStripMain = new MenuStrip();
            menuStripMain.Renderer = UiTheme.CreateMenuRenderer();
            menuStripMain.BackColor = UiTheme.Surface;
            menuStripMain.ForeColor = UiTheme.TextPrimary;
            menuStripMain.Font = new Font("Segoe UI", 9f);
            menuStripMain.Padding = new Padding(10, 2, 10, 2);

            ToolStripMenuItem mnuSystem = new ToolStripMenuItem("Hệ thống");
            if (AuthService.HasRole("admin"))
            {
                ToolStripMenuItem mnuUsers = new ToolStripMenuItem("Người dùng và phân quyền");
                mnuUsers.Click += delegate { NavigateTo("users", delegate { return new UsersControl(); }); };
                mnuSystem.DropDownItems.Add(mnuUsers);

                ToolStripMenuItem mnuSettings = new ToolStripMenuItem("Cài đặt hệ thống");
                mnuSettings.Click += delegate { NavigateTo("settings", delegate { return new SettingsControl(); }); };
                mnuSystem.DropDownItems.Add(mnuSettings);
                mnuSystem.DropDownItems.Add(new ToolStripSeparator());
            }

            ToolStripMenuItem mnuAccount = new ToolStripMenuItem("Thông tin tài khoản");
            mnuAccount.Click += OnAccountInfoClick;
            ToolStripMenuItem mnuChangePassword = new ToolStripMenuItem("Đổi mật khẩu...");
            mnuChangePassword.Click += OnChangePasswordClick;
            ToolStripMenuItem mnuLogout = new ToolStripMenuItem("Đăng xuất");
            mnuLogout.Click += delegate { PerformLogout(); };
            ToolStripMenuItem mnuExit = new ToolStripMenuItem("Thoát");
            mnuExit.Click += delegate { this.Close(); };

            mnuSystem.DropDownItems.Add(mnuAccount);
            mnuSystem.DropDownItems.Add(mnuChangePassword);
            mnuSystem.DropDownItems.Add(mnuLogout);
            mnuSystem.DropDownItems.Add(new ToolStripSeparator());
            mnuSystem.DropDownItems.Add(mnuExit);

            ToolStripMenuItem mnuManage = new ToolStripMenuItem("Quản lý");
            if (AuthService.HasRole("admin", "manager"))
            {
                ToolStripMenuItem mnuDash = new ToolStripMenuItem("Tổng quan hệ thống");
                mnuDash.Click += delegate { NavigateTo("dashboard", delegate { return new DashboardControl(); }); };
                mnuManage.DropDownItems.Add(mnuDash);
            }
            if (AuthService.HasRole("admin", "manager", "staff"))
            {
                ToolStripMenuItem mnuCust = new ToolStripMenuItem("Khách hàng");
                mnuCust.Click += delegate { NavigateTo("customers", delegate { return new CustomersControl(); }); };
                ToolStripMenuItem mnuMeters = new ToolStripMenuItem("Đồng hồ nước");
                mnuMeters.Click += delegate { NavigateTo("meters", delegate { return new MetersControl(); }); };
                ToolStripMenuItem mnuCustTypes = new ToolStripMenuItem("Nhóm khách hàng");
                mnuCustTypes.Click += delegate { NavigateTo("customer_types", delegate { return new CustomerTypesControl(); }); };
                mnuManage.DropDownItems.AddRange(new ToolStripItem[] { mnuCust, mnuMeters, mnuCustTypes });
            }

            ToolStripMenuItem mnuBiz = new ToolStripMenuItem("Nghiệp vụ");
            if (AuthService.HasRole("admin", "manager", "reader"))
            {
                ToolStripMenuItem mnuReadings = new ToolStripMenuItem("Ghi chỉ số nước");
                mnuReadings.Click += delegate { NavigateTo("readings", delegate { return new ReadingsControl(); }); };
                mnuBiz.DropDownItems.Add(mnuReadings);
            }
            if (AuthService.HasRole("admin", "manager", "accountant"))
            {
                ToolStripMenuItem mnuTariffs = new ToolStripMenuItem("Biểu giá bậc thang");
                mnuTariffs.Click += delegate { NavigateTo("tariffs", delegate { return new TariffsControl(); }); };
                ToolStripMenuItem mnuInvoices = new ToolStripMenuItem("Hóa đơn tiền nước");
                mnuInvoices.Click += delegate { NavigateTo("invoices", delegate { return new InvoicesControl(); }); };
                ToolStripMenuItem mnuPayments = new ToolStripMenuItem("Thanh toán");
                mnuPayments.Click += delegate { NavigateTo("payments", delegate { return new PaymentsControl(); }); };
                ToolStripMenuItem mnuDebts = new ToolStripMenuItem("Công nợ quá hạn");
                mnuDebts.Click += delegate { NavigateTo("debts", delegate { return new DebtsControl(); }); };
                mnuBiz.DropDownItems.AddRange(new ToolStripItem[] { mnuTariffs, mnuInvoices, mnuPayments, mnuDebts });
            }

            ToolStripMenuItem mnuReports = new ToolStripMenuItem("Thống kê - Báo cáo");
            if (AuthService.HasRole("admin", "manager", "accountant"))
            {
                ToolStripMenuItem mnuRepStats = new ToolStripMenuItem("Thống kê doanh thu");
                mnuRepStats.Click += delegate { NavigateTo("reports", delegate { return new ReportsControl(); }); };
                ToolStripMenuItem mnuCrystalCenter = new ToolStripMenuItem("Trung tâm Báo cáo & In ấn");
                mnuCrystalCenter.Click += delegate { NavigateTo("crystal", delegate { return new CrystalReportsControl(); }); };
                ToolStripMenuItem mnuCrystalRev = new ToolStripMenuItem("In nhanh báo cáo doanh thu");
                mnuCrystalRev.Click += delegate
                {
                    try { CrystalReportService.PreviewRevenueReport(); }
                    catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Lỗi báo cáo"); }
                };
                ToolStripMenuItem mnuCrystalDebt = new ToolStripMenuItem("In nhanh báo cáo công nợ");
                mnuCrystalDebt.Click += delegate
                {
                    try { CrystalReportService.PreviewDebtReport(); }
                    catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Lỗi báo cáo"); }
                };
                mnuReports.DropDownItems.AddRange(new ToolStripItem[] { mnuRepStats, mnuCrystalCenter, new ToolStripSeparator(), mnuCrystalRev, mnuCrystalDebt });
            }

            ToolStripMenuItem mnuHelp = new ToolStripMenuItem("Trợ giúp");
            ToolStripMenuItem mnuGuide = new ToolStripMenuItem("Hướng dẫn quy trình");
            mnuGuide.Click += OnHelpGuideClick;
            ToolStripMenuItem mnuAbout = new ToolStripMenuItem("Giới thiệu phần mềm AquaBill");
            mnuAbout.Click += OnAboutClick;
            mnuHelp.DropDownItems.AddRange(new ToolStripItem[] { mnuGuide, mnuAbout });

            menuStripMain.Items.Add(mnuSystem);
            if (mnuManage.DropDownItems.Count > 0) menuStripMain.Items.Add(mnuManage);
            if (mnuBiz.DropDownItems.Count > 0) menuStripMain.Items.Add(mnuBiz);
            if (mnuReports.DropDownItems.Count > 0) menuStripMain.Items.Add(mnuReports);
            menuStripMain.Items.Add(mnuHelp);
            MainMenuStrip = menuStripMain;

            topHeaderPanel = new Panel();
            topHeaderPanel.Dock = DockStyle.Top;
            topHeaderPanel.Height = 62;
            topHeaderPanel.BackColor = UiTheme.Surface;
            topHeaderPanel.Padding = new Padding(12, 0, 16, 0);

            Panel headerLine = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = UiTheme.Border };
            topHeaderPanel.Controls.Add(headerLine);

            ErpButton btnCollapse = new ErpButton
            {
                AutoFitWidth = false,
                Text = string.Empty,
                Kind = ErpButtonKind.Ghost,
                Icon = ErpIcon.Menu,
                Location = new Point(10, 14),
                Size = new Size(36, 36)
            };
            btnCollapse.Click += delegate { ToggleSidebar(); };

            Panel logoMark = new Panel { Location = new Point(54, 14), Size = new Size(36, 36), BackColor = UiTheme.Surface };
            logoMark.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF rect = new RectangleF(0, 0, 35, 35);
                using (GraphicsPath gp = VectorIcons.CreateRoundRect(rect, 8f))
                using (LinearGradientBrush br = new LinearGradientBrush(rect, UiTheme.Primary, UiTheme.Accent, 45f))
                {
                    g.FillPath(br, gp);
                }
                VectorIcons.Draw(g, ErpIcon.Drop, new RectangleF(8f, 8f, 19f, 19f), Color.White, 1.9f);
            };

            Label lblAppTitle = new Label
            {
                Text = "AquaBill",
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextPrimary,
                Location = new Point(98, 9),
                AutoSize = true
            };
            Label lblAppSub = new Label
            {
                Text = "Quản lý Nước sạch  •  Việt Nam",
                Font = new Font("Segoe UI", 8.2f),
                ForeColor = UiTheme.Primary,
                Location = new Point(99, lblAppTitle.Top + lblAppTitle.PreferredHeight + 1),
                AutoSize = true
            };

            FlowLayoutPanel rightHeader = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(6, 12, 0, 0),
                BackColor = UiTheme.Surface
            };

            ErpButton btnExit = new ErpButton
            {
                Text = "Thoát",
                Kind = ErpButtonKind.Danger,
                Icon = ErpIcon.Exit,
                Margin = new Padding(8, 0, 0, 0)
            };
            btnExit.Click += delegate { this.Close(); };

            ErpButton btnLogout = new ErpButton
            {
                Text = "Đăng xuất",
                Kind = ErpButtonKind.Secondary,
                Icon = ErpIcon.Logout,
                Margin = new Padding(8, 0, 0, 0)
            };
            btnLogout.Click += delegate { PerformLogout(); };

            UserInfo user = AuthService.CurrentUser;
            string chipLabelText = user != null ? string.Format("{0}  •  {1}", user.FullName, user.RoleLabel) : "Khách";
            int chipTextWidth;
            using (Font chipFont = new Font("Segoe UI", 8.8f, FontStyle.Bold))
            {
                chipTextWidth = TextRenderer.MeasureText(chipLabelText, chipFont).Width;
            }
            int chipH = Math.Max(36, btnLogout.Height);
            Panel userChip = new Panel
            {
                Height = chipH,
                Width = Math.Max(220, chipTextWidth + 56),
                BackColor = UiTheme.SurfaceTintSoft,
                Margin = new Padding(0, 0, 4, 0)
            };
            userChip.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                using (GraphicsPath gp = VectorIcons.CreateRoundRect(new RectangleF(0.5f, 0.5f, userChip.Width - 2, userChip.Height - 2), 8f))
                using (Pen pen = new Pen(UiTheme.Border, 1f))
                {
                    g.DrawPath(pen, gp);
                }
                float avTop = (userChip.Height - 24f) / 2f;
                using (SolidBrush av = new SolidBrush(UiTheme.Primary))
                {
                    g.FillEllipse(av, 8f, avTop, 24f, 24f);
                }
                string initial = user != null && !string.IsNullOrEmpty(user.FullName) ? user.FullName.Substring(0, 1).ToUpperInvariant() : "U";
                using (Font af = new Font("Segoe UI", 8.8f, FontStyle.Bold))
                {
                    TextRenderer.DrawText(g, initial, af, new Rectangle(8, (int)Math.Round(avTop), 24, 24), Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                using (Font uf = new Font("Segoe UI", 8.8f, FontStyle.Bold))
                {
                    TextRenderer.DrawText(g, chipLabelText, uf, new Rectangle(40, 0, userChip.Width - 48, userChip.Height), UiTheme.TextPrimary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            };

            topHeaderPanel.Height = Math.Max(64, Math.Max(lblAppSub.Top + lblAppSub.PreferredHeight + 10, chipH + 24));

            rightHeader.Controls.Add(btnExit);
            rightHeader.Controls.Add(btnLogout);
            rightHeader.Controls.Add(userChip);

            topHeaderPanel.Controls.Add(rightHeader);
            topHeaderPanel.Controls.Add(btnCollapse);
            topHeaderPanel.Controls.Add(logoMark);
            topHeaderPanel.Controls.Add(lblAppTitle);
            topHeaderPanel.Controls.Add(lblAppSub);

            sidebarPanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = 284,
                BackColor = UiTheme.Secondary
            };

            menuStack = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(8, 8, 8, 10),
                BackColor = UiTheme.Secondary
            };
            menuStack.SizeChanged += delegate { SyncSidebarItemWidths(); };

            if (AuthService.HasRole("admin", "manager"))
            {
                AddGroupHeader("TỔNG QUAN");
                AddSidebarItem("dashboard", "Tổng quan hệ thống", ErpIcon.Dashboard, delegate { return new DashboardControl(); });
            }

            if (AuthService.HasRole("admin", "manager", "staff"))
            {
                AddGroupHeader("QUẢN LÝ");
                AddSidebarItem("customers", "Khách hàng", ErpIcon.Users, delegate { return new CustomersControl(); });
                AddSidebarItem("meters", "Đồng hồ nước", ErpIcon.Gauge, delegate { return new MetersControl(); });
                AddSidebarItem("customer_types", "Nhóm khách hàng", ErpIcon.CustomerGroup, delegate { return new CustomerTypesControl(); });
            }

            if (AuthService.HasRole("admin", "manager", "reader", "accountant"))
            {
                AddGroupHeader("NGHIỆP VỤ");
                if (AuthService.HasRole("admin", "manager", "reader"))
                {
                    AddSidebarItem("readings", "Ghi chỉ số nước", ErpIcon.Clipboard, delegate { return new ReadingsControl(); });
                }
                if (AuthService.HasRole("admin", "manager", "accountant"))
                {
                    AddSidebarItem("tariffs", "Biểu giá bậc thang", ErpIcon.Layers, delegate { return new TariffsControl(); });
                    AddSidebarItem("invoices", "Hóa đơn tiền nước", ErpIcon.Invoice, delegate { return new InvoicesControl(); });
                    AddSidebarItem("payments", "Thanh toán", ErpIcon.CreditCard, delegate { return new PaymentsControl(); });
                    AddSidebarItem("debts", "Công nợ quá hạn", ErpIcon.AlertClock, delegate { return new DebtsControl(); });
                }
            }

            if (AuthService.HasRole("admin", "manager", "accountant"))
            {
                AddGroupHeader("BÁO CÁO");
                AddSidebarItem("reports", "Thống kê doanh thu", ErpIcon.BarChart, delegate { return new ReportsControl(); });
                AddSidebarItem("crystal", "Báo cáo & In ấn", ErpIcon.Printer, delegate { return new CrystalReportsControl(); });
            }

            if (AuthService.HasRole("admin"))
            {
                AddGroupHeader("HỆ THỐNG");
                AddSidebarItem("users", "Người dùng & Phân quyền", ErpIcon.Shield, delegate { return new UsersControl(); });
                AddSidebarItem("settings", "Cài đặt hệ thống", ErpIcon.Settings, delegate { return new SettingsControl(); });
            }

            sidebarPanel.Controls.Add(menuStack);

            int maxPref = 272;
            foreach (SidebarNavItem item in navItems)
            {
                int pw = item.MeasurePreferredWidth();
                if (pw > maxPref) maxPref = pw;
            }
            sidebarBaseExpandedWidth = Math.Max(304, maxPref + 36);

            contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(22, 16, 22, 18),
                BackColor = UiTheme.Background
            };

            Controls.Add(contentPanel);
            Controls.Add(sidebarPanel);
            Controls.Add(topHeaderPanel);
            Controls.Add(menuStripMain);

            this.SizeChanged += delegate { ApplySidebarWidth(); };
            ApplySidebarWidth();
        }

        private void AddGroupHeader(string text)
        {
            Label lbl = new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
                ForeColor = Color.FromArgb(147, 197, 253),
                Margin = new Padding(12, 8, 0, 3),
                Height = 16,
                Width = 240
            };
            groupHeaders.Add(lbl);
            menuStack.Controls.Add(lbl);
        }

        private void AddSidebarItem(string key, string label, ErpIcon icon, Func<Control> factory)
        {
            SidebarNavItem item = new SidebarNavItem
            {
                NavKey = key,
                LabelText = label,
                Icon = icon,
                Width = 260
            };
            navTooltip.SetToolTip(item, label);
            item.Click += delegate
            {
                if (key == "crystal")
                {
                    NavigateTo("crystal", factory);
                }
                else
                {
                    NavigateTo(key, factory);
                }
            };
            navItems.Add(item);
            menuStack.Controls.Add(item);
        }

        private void ApplySidebarWidth()
        {
            if (sidebarPanel == null) return;
            int targetW;
            if (sidebarCollapsed)
            {
                targetW = 72;
            }
            else
            {
                int extra = Math.Max(0, (ClientSize.Width - 1180) / 10);
                targetW = Math.Min(380, sidebarBaseExpandedWidth + extra);
            }
            if (sidebarPanel.Width != targetW)
            {
                sidebarPanel.Width = targetW;
            }
            SyncSidebarItemWidths();
        }

        private void SyncSidebarItemWidths()
        {
            if (menuStack == null) return;
            int scrollW = menuStack.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0;
            int itemW = sidebarCollapsed ? 52 : Math.Max(220, menuStack.ClientSize.Width - menuStack.Padding.Horizontal - scrollW);

            // Phân bố chiều cao tự động cho thanh menu kéo dài cân đối theo chiều cao màn hình
            int navCount = navItems.Count;
            int hdrCount = groupHeaders.Count;
            int availH = Math.Max(380, menuStack.ClientSize.Height - menuStack.Padding.Vertical);
            int baseItemH = Math.Max(34, TextRenderer.MeasureText("ĐÁgpy", UiTheme.FontBold).Height + 13);
            Font hdrFontRef = groupHeaders.Count > 0 ? groupHeaders[0].Font : UiTheme.FontBold;
            int hdrH = Math.Max(16, TextRenderer.MeasureText("ĐÁ", hdrFontRef).Height + 2);

            int itemH = baseItemH;
            int hdrTopMargin = 8;
            int itemBottomGap = 2;

            if (navCount > 0)
            {
                int compactNeed = hdrCount * (hdrH + 10) + navCount * (baseItemH + 2);
                int surplus = Math.Max(0, availH - compactNeed);
                if (surplus > 24)
                {
                    int extraGapPerHdr = Math.Min(12, surplus / Math.Max(1, hdrCount * 5));
                    hdrTopMargin = 8 + extraGapPerHdr;
                    itemBottomGap = surplus > 140 ? 4 : 3;

                    int reservedHdr = hdrCount > 0
                        ? (hdrH + 4 + 3) + Math.Max(0, hdrCount - 1) * (hdrH + hdrTopMargin + 3)
                        : 0;
                    int remainForItems = Math.Max(navCount * baseItemH, availH - reservedHdr - navCount * (1 + itemBottomGap) - 8);
                    itemH = Math.Min(54, Math.Max(baseItemH, remainForItems / navCount));
                }
            }

            menuStack.SuspendLayout();
            for (int i = 0; i < groupHeaders.Count; i++)
            {
                Label gh = groupHeaders[i];
                gh.Visible = !sidebarCollapsed;
                int topM = (i == 0) ? 4 : hdrTopMargin;
                Padding targetMargin = new Padding(12, topM, 0, 3);
                if (gh.Margin != targetMargin) gh.Margin = targetMargin;
                if (gh.Height != hdrH) gh.Height = hdrH;
                int ghW = Math.Max(140, itemW - 14);
                if (gh.Width != ghW) gh.Width = ghW;
            }
            foreach (SidebarNavItem item in navItems)
            {
                item.Collapsed = sidebarCollapsed;
                Padding itemMargin = new Padding(0, 1, 0, itemBottomGap);
                if (item.Margin != itemMargin) item.Margin = itemMargin;
                if (item.Width != itemW) item.Width = itemW;
                if (item.Height != itemH) item.Height = itemH;
                item.Invalidate();
            }
            menuStack.ResumeLayout(true);
        }

        private void ToggleSidebar()
        {
            sidebarCollapsed = !sidebarCollapsed;
            ApplySidebarWidth();
        }

        private void NavigateTo(string activeKey, Func<Control> factory)
        {
            if (currentKey == activeKey && contentPanel.Controls.Count > 0)
            {
                return;
            }

            currentKey = activeKey;
            foreach (SidebarNavItem item in navItems)
            {
                bool active = string.Equals(item.NavKey, activeKey, StringComparison.Ordinal);
                if (item.Active != active)
                {
                    item.Active = active;
                    item.Invalidate();
                }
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
            UiTheme.ShowMessage(
                string.Format("Tên đăng nhập: {0}\nHọ và tên: {1}\nThư điện tử: {2}\nVai trò: {3}",
                    u.Username, u.FullName, string.IsNullOrEmpty(u.Email) ? "(chưa cập nhật)" : u.Email, u.RoleLabel),
                "Thông tin tài khoản",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void OnChangePasswordClick(object sender, EventArgs e)
        {
            using (ChangePasswordDialog dlg = new ChangePasswordDialog(false))
            {
                dlg.ShowDialog(this);
            }
        }

        private void OnHelpGuideClick(object sender, EventArgs e)
        {
            UiTheme.ShowMessage(
                "QUY TRÌNH NGHIỆP VỤ AQUABILL:\n\n" +
                "1. Quản lý -> Khách hàng, Đồng hồ nước, Nhóm khách hàng.\n" +
                "2. Nghiệp vụ -> Ghi chỉ số nước theo kỳ (có kiểm tra ngưỡng bất thường & quản lý kỳ).\n" +
                "3. Nghiệp vụ -> Biểu giá bậc thang (hỗ trợ phê duyệt Maker-Checker) & Lập phiếu báo.\n" +
                "4. Nghiệp vụ -> Thanh toán & Theo dõi công nợ quá hạn.\n" +
                "5. Báo cáo -> Thống kê doanh thu & Trung tâm Báo cáo – In ấn nội bộ.",
                "Hướng dẫn sử dụng",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void OnAboutClick(object sender, EventArgs e)
        {
            UiTheme.ShowMessage(
                "AquaBill – Phần mềm Quản lý & Tính tiền Nước Sạch\n" +
                "Nền tảng: Ứng dụng máy tính Windows (.NET Framework 4.8)\n" +
                "Cơ sở dữ liệu: Microsoft SQL Server 2022 Express\n" +
                "Chứng từ & In ấn: Xem trước/In phiếu báo nội bộ (PrintPreview) & mở rộng Crystal Reports.\n" +
                "Lưu ý: Để phát hành hóa đơn điện tử GTGT hợp pháp, cần tích hợp nhà cung cấp HĐĐT và chữ ký số.",
                "Giới thiệu phần mềm AquaBill",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }
}
