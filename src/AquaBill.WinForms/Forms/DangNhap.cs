using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Data;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class DangNhap : Form
    {
        private TextBox txtUsername;
        private TextBox txtPassword;
        private CheckBox chkShowPass;
        private ErpButton btnLogin;
        private ErpButton btnExit;
        private Label lblError;
        private Label lblDbStatus;

        public DangNhap()
        {
            Name = "DangNhap";
            Text = "AquaBill ERP - Đăng nhập hệ thống";
            Width = 860;
            Height = 540;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UiTheme.Background;

            BuildUi();
            CheckDbStatus();
        }

        private void BuildUi()
        {

            Panel leftPanel = new Panel();
            leftPanel.Dock = DockStyle.Left;
            leftPanel.Width = 340;
            leftPanel.BackColor = UiTheme.Secondary;
            leftPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF badge = new RectangleF(32f, 38f, 44f, 44f);
                using (GraphicsPath gp = VectorIcons.CreateRoundRect(badge, 10f))
                using (SolidBrush bb = new SolidBrush(UiTheme.Primary))
                {
                    g.FillPath(bb, gp);
                }
                VectorIcons.Draw(g, ErpIcon.Drop, new RectangleF(42f, 48f, 24f, 24f), Color.White, 2f);
            };

            Label lblBrand = new Label
            {
                Text = "AQUABILL",
                Font = new Font("Segoe UI", 21f, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(88, 38),
                AutoSize = true
            };
            Label lblSubBrand = new Label
            {
                Text = "Water Billing & ERP Suite",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.FromArgb(153, 246, 228),
                Location = new Point(90, 72),
                AutoSize = true
            };

            Label lblPitch = new Label
            {
                Text = "Giải pháp quản lý cấp nước sạch, chỉ số tiêu thụ, biểu giá lũy tiến và thu hồi công nợ tập trung.",
                Font = new Font("Segoe UI", 10.5f),
                ForeColor = Color.FromArgb(226, 232, 240),
                Location = new Point(32, 130),
                Size = new Size(276, 80)
            };

            Label lblBullets = new Label
            {
                Text = "•  Kiến trúc .NET Framework 4.8 WinForms\n" +
                       "•  CSDL SQL Server 2022 Express (12 bảng)\n" +
                       "•  Tích hợp Crystal Reports 2022 Adapter\n" +
                       "•  Phân quyền 5 vai trò & Transaction an toàn",
                Font = new Font("Segoe UI", 9.2f),
                ForeColor = Color.FromArgb(203, 213, 225),
                Location = new Point(32, 226),
                Size = new Size(284, 110)
            };

            lblDbStatus = new Label
            {
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(32, 444),
                Size = new Size(284, 34)
            };

            leftPanel.Controls.AddRange(new Control[] { lblBrand, lblSubBrand, lblPitch, lblBullets, lblDbStatus });

            Panel rightArea = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.Background
            };

            ErpCard card = new ErpCard
            {
                Location = new Point(44, 46),
                Size = new Size(416, 412),
                CornerRadius = 12
            };

            Label lblWelcome = new Label
            {
                Text = "Đăng nhập hệ thống",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                ForeColor = UiTheme.TextPrimary,
                Location = new Point(28, 28),
                AutoSize = true
            };
            Label lblDesc = new Label
            {
                Text = "Sử dụng tài khoản nhân sự AquaBill được cấp để tiếp tục.",
                Font = UiTheme.FontSubtitle,
                ForeColor = UiTheme.TextSecondary,
                Location = new Point(28, 60),
                AutoSize = true
            };

            Label lblUser = new Label
            {
                Text = "Tên đăng nhập",
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.TextPrimary,
                Location = new Point(28, 102),
                AutoSize = true
            };
            txtUsername = new TextBox
            {
                Font = new Font("Segoe UI", 10.5f),
                Location = new Point(28, 126),
                Width = 360,
                Text = "kieugiahuy",
                BorderStyle = BorderStyle.FixedSingle
            };
            UiTheme.SetPlaceholder(txtUsername, "Nhập tên đăng nhập...");

            Label lblPass = new Label
            {
                Text = "Mật khẩu",
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.TextPrimary,
                Location = new Point(28, 168),
                AutoSize = true
            };
            txtPassword = new TextBox
            {
                Font = new Font("Segoe UI", 10.5f),
                Location = new Point(28, 192),
                Width = 360,
                UseSystemPasswordChar = true,
                Text = "123456",
                BorderStyle = BorderStyle.FixedSingle
            };
            UiTheme.SetPlaceholder(txtPassword, "Nhập mật khẩu...");

            chkShowPass = new CheckBox
            {
                Text = "Hiển thị mật khẩu",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UiTheme.TextSecondary,
                Location = new Point(28, 224),
                AutoSize = true
            };
            chkShowPass.CheckedChanged += delegate
            {
                txtPassword.UseSystemPasswordChar = !chkShowPass.Checked;
            };

            lblError = new Label
            {
                ForeColor = UiTheme.Danger,
                Font = UiTheme.FontSubtitle,
                Location = new Point(28, 250),
                Size = new Size(360, 22)
            };

            btnLogin = new ErpButton
            {
                Text = "Đăng nhập",
                Kind = ErpButtonKind.Primary,
                Icon = ErpIcon.Shield,
                Location = new Point(28, 282),
                Width = 248,
                Height = 40
            };
            btnLogin.Click += OnLoginClick;

            btnExit = new ErpButton
            {
                Text = "Thoát",
                Kind = ErpButtonKind.Secondary,
                Icon = ErpIcon.Exit,
                Location = new Point(286, 282),
                Width = 102,
                Height = 40
            };
            btnExit.Click += delegate { this.Close(); };

            Panel hintBox = new Panel
            {
                Location = new Point(28, 336),
                Size = new Size(360, 54),
                BackColor = UiTheme.Background
            };
            Label lblHint = new Label
            {
                Text = "Tài khoản mẫu (MK: 123456): kieugiahuy (Admin) | ngogiahuy (Kế toán)\nnguyentrungduc (NV) | dinhtiendat (Ghi số) | nguyenduyan (Quản lý)",
                Font = new Font("Segoe UI", 7.8f),
                ForeColor = UiTheme.TextSecondary,
                Location = new Point(8, 8),
                Size = new Size(344, 38)
            };
            hintBox.Controls.Add(lblHint);

            card.Controls.AddRange(new Control[]
            {
                lblWelcome, lblDesc, lblUser, txtUsername, lblPass, txtPassword,
                chkShowPass, lblError, btnLogin, btnExit, hintBox
            });

            rightArea.Controls.Add(card);
            Controls.Add(rightArea);
            Controls.Add(leftPanel);

            KeyPreview = true;
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    OnLoginClick(btnLogin, EventArgs.Empty);
                }
            };
        }

        private void CheckDbStatus()
        {
            string err;
            if (DbHelper.TestConnection(out err))
            {
                lblDbStatus.ForeColor = Color.FromArgb(134, 239, 172);
                lblDbStatus.Text = "SQL Server 2022 Express: Sẵn sàng (AquaBill)";
            }
            else
            {
                lblDbStatus.ForeColor = Color.FromArgb(252, 165, 165);
                lblDbStatus.Text = "SQL Server lỗi: " + err;
            }
        }

        private void OnLoginClick(object sender, EventArgs e)
        {
            lblError.Text = string.Empty;
            try
            {
                UserInfo user;
                string err;
                if (AuthService.Login(txtUsername.Text, txtPassword.Text, out user, out err))
                {
                    frmMain main = new frmMain();
                    main.FormClosed += delegate
                    {
                        if (main.IsLoggingOut)
                        {
                            txtPassword.Text = string.Empty;
                            lblError.Text = string.Empty;
                            this.Show();
                            this.Activate();
                            txtPassword.Focus();
                        }
                        else
                        {
                            this.Close();
                        }
                    };

                    this.Hide();
                    main.Show();
                }
                else
                {
                    lblError.Text = err;
                }
            }
            catch (Exception ex)
            {
                lblError.Text = "Không thể kết nối SQL Server: " + ex.Message;
            }
        }
    }
}
