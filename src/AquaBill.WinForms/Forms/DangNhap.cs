using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Data;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class DangNhap : Form
    {
        [DllImport("kernel32.dll")]
        private static extern ulong GetTickCount64();

        private TextBox txtUsername;
        private TextBox txtPassword;
        private CheckBox chkShowPass;
        private CheckBox chkRemember;
        private ErpButton btnLogin;
        private ErpButton btnExit;
        private Label lblError;
        private Label lblDbStatus;

        public DangNhap()
        {
            Name = "DangNhap";
            AutoScaleMode = AutoScaleMode.None;
            Text = "AquaBill - Đăng nhập hệ thống";
            Width = 920;
            Height = 520;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UiTheme.Background;

            BuildUi();
            ApplyRememberPolicy();
            LoadRememberedCredentials();
            CheckDbStatus();
        }

        private void BuildUi()
        {
            Panel leftPanel = new Panel();
            leftPanel.Dock = DockStyle.Left;
            leftPanel.Width = 360;
            leftPanel.BackColor = UiTheme.Secondary;
            leftPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle panelRect = new Rectangle(0, 0, leftPanel.Width, leftPanel.Height);
                using (LinearGradientBrush grad = new LinearGradientBrush(
                    panelRect,
                    UiTheme.Secondary,
                    Color.FromArgb(14, 102, 152),
                    135f))
                {
                    g.FillRectangle(grad, panelRect);
                }
                using (SolidBrush wave1 = new SolidBrush(Color.FromArgb(22, 56, 189, 248)))
                using (SolidBrush wave2 = new SolidBrush(Color.FromArgb(16, 255, 255, 255)))
                {
                    g.FillEllipse(wave1, -60, leftPanel.Height - 190, 320, 320);
                    g.FillEllipse(wave2, 140, leftPanel.Height - 140, 280, 280);
                }
                RectangleF badge = new RectangleF(32f, 40f, 48f, 48f);
                using (GraphicsPath gp = VectorIcons.CreateRoundRect(badge, 12f))
                using (LinearGradientBrush bb = new LinearGradientBrush(badge, UiTheme.Primary, UiTheme.Accent, 45f))
                using (Pen borderPen = new Pen(Color.FromArgb(130, 186, 230, 253), 1f))
                {
                    g.FillPath(bb, gp);
                    g.DrawPath(borderPen, gp);
                }
                VectorIcons.Draw(g, ErpIcon.Drop, new RectangleF(43f, 51f, 26f, 26f), Color.White, 2f);
            };

            Label lblBrand = new Label
            {
                Text = "AQUABILL",
                Font = new Font("Segoe UI", 21f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Location = new Point(92, 42),
                AutoSize = true
            };

            int subBrandY = Math.Max(98, lblBrand.Top + lblBrand.PreferredHeight + 12);
            Label lblSubBrand = new Label
            {
                Text = "Hệ thống Quản lý & Tính tiền Nước Sạch",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(186, 230, 253),
                BackColor = Color.Transparent,
                UseMnemonic = false,
                Location = new Point(32, subBrandY),
                AutoSize = true,
                MaximumSize = new Size(leftPanel.Width - 64, 0)
            };

            int pitchY = subBrandY + lblSubBrand.GetPreferredSize(new Size(leftPanel.Width - 64, 0)).Height + 24;
            Label lblPitch = new Label
            {
                Text = "Giải pháp quản lý cấp nước sạch, chỉ số tiêu thụ, biểu giá lũy tiến và thu hồi công nợ tập trung.",
                Font = new Font("Segoe UI", 10.5f),
                ForeColor = Color.FromArgb(224, 242, 254),
                BackColor = Color.Transparent,
                Location = new Point(32, pitchY),
                AutoSize = true,
                MaximumSize = new Size(leftPanel.Width - 64, 0)
            };

            lblDbStatus = new Label
            {
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Location = new Point(32, 424),
                Size = new Size(leftPanel.Width - 64, 38),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };

            leftPanel.Controls.AddRange(new Control[] { lblBrand, lblSubBrand, lblPitch, lblDbStatus });

            Panel rightArea = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.Background
            };

            ErpCard card = new ErpCard
            {
                Width = 444,
                CornerRadius = 14
            };

            Label lblWelcome = new Label
            {
                Text = "Đăng nhập hệ thống",
                Font = new Font("Segoe UI", 16.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextPrimary,
                Location = new Point(32, 30),
                AutoSize = true
            };
            int descY = lblWelcome.Top + lblWelcome.PreferredHeight + 6;
            Label lblDesc = new Label
            {
                Text = "Sử dụng tài khoản nhân sự AquaBill được cấp để tiếp tục.",
                Font = UiTheme.FontSubtitle,
                ForeColor = UiTheme.TextSecondary,
                Location = new Point(32, descY),
                AutoSize = true,
                MaximumSize = new Size(card.Width - 64, 0)
            };

            int fieldWidth = card.Width - 64;
            int yPos = descY + lblDesc.GetPreferredSize(new Size(fieldWidth, 0)).Height + 22;

            Label lblUser = new Label
            {
                Text = "Tên đăng nhập",
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.TextPrimary,
                Location = new Point(32, yPos),
                AutoSize = true
            };
            txtUsername = new TextBox
            {
                Text = string.Empty
            };
            UiTheme.SetPlaceholder(txtUsername, "Nhập tên đăng nhập...");
            ErpCard userWrap = UiTheme.CreateInputWrapper(txtUsername, fieldWidth, new Padding(0));
            userWrap.Location = new Point(32, yPos + 24);
            userWrap.Height = 36;

            yPos = userWrap.Bottom + 16;
            Label lblPass = new Label
            {
                Text = "Mật khẩu",
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.TextPrimary,
                Location = new Point(32, yPos),
                AutoSize = true
            };
            txtPassword = new TextBox
            {
                UseSystemPasswordChar = true,
                Text = string.Empty
            };
            UiTheme.SetPlaceholder(txtPassword, "Nhập mật khẩu...");
            ErpCard passWrap = UiTheme.CreateInputWrapper(txtPassword, fieldWidth, new Padding(0));
            passWrap.Location = new Point(32, yPos + 24);
            passWrap.Height = 36;

            chkShowPass = new CheckBox
            {
                Text = "Hiển thị mật khẩu",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UiTheme.TextSecondary,
                Location = new Point(32, passWrap.Bottom + 12),
                AutoSize = true
            };
            chkShowPass.CheckedChanged += delegate
            {
                txtPassword.UseSystemPasswordChar = !chkShowPass.Checked;
            };

            chkRemember = new CheckBox
            {
                Text = "Lưu mật khẩu",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UiTheme.TextSecondary,
                AutoSize = true
            };
            int remW = chkRemember.PreferredSize.Width;
            chkRemember.Location = new Point(Math.Max(32 + chkShowPass.PreferredSize.Width + 16, 32 + fieldWidth - remW), passWrap.Bottom + 12);
            chkRemember.CheckedChanged += delegate
            {
                if (!chkRemember.Checked)
                {
                    ClearRememberedCredentials();
                }
            };

            lblError = new Label
            {
                ForeColor = UiTheme.Danger,
                Font = UiTheme.FontSubtitle,
                Location = new Point(32, chkShowPass.Bottom + 8),
                Size = new Size(fieldWidth, 28),
                AutoEllipsis = true
            };

            int btnY = lblError.Bottom + 10;
            btnLogin = new ErpButton
            {
                Text = "Đăng nhập",
                Kind = ErpButtonKind.Primary,
                Icon = ErpIcon.Shield,
                Location = new Point(32, btnY),
                Width = fieldWidth - 118,
                Height = 42
            };
            btnLogin.Click += OnLoginClick;

            btnExit = new ErpButton
            {
                Text = "Thoát",
                Kind = ErpButtonKind.Secondary,
                Icon = ErpIcon.Exit,
                Location = new Point(btnLogin.Right + 10, btnY),
                Width = 108,
                Height = 42
            };
            btnExit.Click += delegate { this.Close(); };

            card.Height = btnLogin.Bottom + 32;
            card.Controls.AddRange(new Control[]
            {
                lblWelcome, lblDesc, lblUser, userWrap, lblPass, passWrap,
                chkShowPass, chkRemember, lblError, btnLogin, btnExit
            });

            rightArea.Controls.Add(card);
            Action centerCard = delegate
            {
                card.Location = new Point(
                    Math.Max(24, (rightArea.ClientSize.Width - card.Width) / 2),
                    Math.Max(24, (rightArea.ClientSize.Height - card.Height) / 2));
            };
            rightArea.Resize += delegate { centerCard(); };
            centerCard();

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
                lblDbStatus.Text = "Cơ sở dữ liệu AquaBill: Sẵn sàng kết nối";
            }
            else
            {
                lblDbStatus.ForeColor = Color.FromArgb(252, 165, 165);
                lblDbStatus.Text = "Lỗi kết nối cơ sở dữ liệu: " + err;
            }
        }

        private static string GetRememberFilePath()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AquaBill");
            return Path.Combine(dir, "remember_login.dat");
        }

        private static long GetWindowsBootTimeUtcTicks()
        {
            return DateTime.UtcNow.Ticks - (long)(GetTickCount64() * TimeSpan.TicksPerMillisecond);
        }

        private static bool IsRememberPasswordAllowed()
        {
            string raw = System.Configuration.ConfigurationManager.AppSettings["AllowRememberPassword"];
            return string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
        }

        private void ApplyRememberPolicy()
        {
            bool allowed = IsRememberPasswordAllowed();
            chkRemember.Visible = allowed;
            chkRemember.Enabled = allowed;
            if (!allowed)
            {
                chkRemember.Checked = false;
                ClearRememberedCredentials();
            }
        }

        private void ClearRememberedCredentials()
        {
            try
            {
                string path = GetRememberFilePath();
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("DangNhap.ClearRememberedCredentials", "Không thể xóa tệp lưu đăng nhập.", ex);
            }
        }

        private void SaveRememberedCredentials(string username, string password)
        {
            if (!IsRememberPasswordAllowed())
            {
                ClearRememberedCredentials();
                return;
            }
            try
            {
                string path = GetRememberFilePath();
                string dir = Path.GetDirectoryName(path);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                long bootTicks = GetWindowsBootTimeUtcTicks();
                string payload = bootTicks.ToString() + "\n" + (username ?? string.Empty) + "\n" + (password ?? string.Empty);
                byte[] plainBytes = Encoding.UTF8.GetBytes(payload);
                byte[] cipherBytes = ProtectedData.Protect(plainBytes, null, DataProtectionScope.CurrentUser);
                File.WriteAllBytes(path, cipherBytes);
            }
            catch (Exception ex)
            {
                AppLogger.Warn("DangNhap.SaveRememberedCredentials", "Không thể lưu thông tin đăng nhập.", ex);
            }
        }

        private void LoadRememberedCredentials()
        {
            chkShowPass.Checked = false;
            txtPassword.UseSystemPasswordChar = true;
            txtUsername.Text = string.Empty;
            txtPassword.Text = string.Empty;
            chkRemember.Checked = false;

            if (!IsRememberPasswordAllowed())
            {
                ClearRememberedCredentials();
                return;
            }

            try
            {
                string path = GetRememberFilePath();
                if (!File.Exists(path)) return;

                byte[] cipherBytes = File.ReadAllBytes(path);
                byte[] plainBytes = ProtectedData.Unprotect(cipherBytes, null, DataProtectionScope.CurrentUser);
                string payload = Encoding.UTF8.GetString(plainBytes);
                string[] parts = payload.Split(new char[] { '\n' }, 3);
                long savedBootTicks;
                if (parts.Length == 3 && long.TryParse(parts[0], out savedBootTicks))
                {
                    long currentBootTicks = GetWindowsBootTimeUtcTicks();
                    if (Math.Abs(currentBootTicks - savedBootTicks) <= TimeSpan.FromSeconds(30).Ticks)
                    {
                        txtUsername.Text = parts[1];
                        txtPassword.Text = parts[2];
                        chkRemember.Checked = true;
                        return;
                    }
                }
                ClearRememberedCredentials();
            }
            catch (Exception ex)
            {
                AppLogger.Warn("DangNhap.LoadRememberedCredentials", "Không thể đọc thông tin đăng nhập đã lưu.", ex);
                ClearRememberedCredentials();
            }
        }

        private void OnLoginClick(object sender, EventArgs e)
        {
            lblError.Text = string.Empty;
            btnLogin.Enabled = false;
            try
            {
                UserInfo user;
                string err;
                if (AuthService.Login(txtUsername.Text, txtPassword.Text, out user, out err))
                {
                    if (user.MustChangePassword)
                    {
                        using (ChangePasswordDialog pwdDlg = new ChangePasswordDialog(true))
                        {
                            if (pwdDlg.ShowDialog(this) != DialogResult.OK)
                            {
                                AuthService.Logout();
                                ClearRememberedCredentials();
                                lblError.Text = "Bạn phải đổi mật khẩu trước khi tiếp tục sử dụng hệ thống.";
                                return;
                            }
                        }
                    }

                    if (IsRememberPasswordAllowed() && chkRemember.Checked && !user.MustChangePassword)
                    {
                        SaveRememberedCredentials(txtUsername.Text.Trim(), txtPassword.Text);
                    }
                    else
                    {
                        ClearRememberedCredentials();
                    }

                    frmMain main = new frmMain();
                    main.FormClosed += delegate
                    {
                        if (main.IsLoggingOut)
                        {
                            chkShowPass.Checked = false;
                            txtPassword.UseSystemPasswordChar = true;
                            lblError.Text = string.Empty;
                            ApplyRememberPolicy();
                            if (IsRememberPasswordAllowed() && chkRemember.Checked)
                            {
                                LoadRememberedCredentials();
                            }
                            else
                            {
                                ClearRememberedCredentials();
                                txtUsername.Text = string.Empty;
                                txtPassword.Text = string.Empty;
                            }
                            this.Show();
                            this.Activate();
                            if (string.IsNullOrEmpty(txtUsername.Text))
                            {
                                txtUsername.Focus();
                            }
                            else
                            {
                                txtPassword.Focus();
                            }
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
                AppLogger.Error("DangNhap.OnLoginClick", "Không thể kết nối SQL Server khi đăng nhập.", ex);
                lblError.Text = "Không thể kết nối SQL Server: " + ex.Message;
            }
            finally
            {
                if (!IsDisposed)
                {
                    btnLogin.Enabled = true;
                }
            }
        }
    }
}
