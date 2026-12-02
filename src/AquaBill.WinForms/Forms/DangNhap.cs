using System;
using System.Drawing;
using System.Windows.Forms;
using AquaBill.WinForms.Data;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class DangNhap : Form
    {
        private TextBox txtUsername;
        private TextBox txtPassword;
        private Button btnLogin;
        private Button btnExit;
        private Label lblError;
        private Label lblDbStatus;

        public DangNhap()
        {
            Name = "DangNhap";
            Text = "AquaBill - Đăng nhập hệ thống";
            Width = 480;
            Height = 470;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UiTheme.Background;

            BuildUi();
            CheckDbStatus();
        }

        private void BuildUi()
        {
            Panel topBar = new Panel();
            topBar.Dock = DockStyle.Top;
            topBar.Height = 90;
            topBar.BackColor = UiTheme.PrimaryDark;

            Label lblBrand = new Label();
            lblBrand.Text = "AQUABILL";
            lblBrand.Font = new Font("Segoe UI", 20f, FontStyle.Bold);
            lblBrand.ForeColor = Color.White;
            lblBrand.Location = new Point(28, 18);
            lblBrand.AutoSize = true;

            Label lblTag = new Label();
            lblTag.Text = "Hệ thống quản lý cấp nước & tính tiền bậc thang";
            lblTag.Font = UiTheme.FontSubtitle;
            lblTag.ForeColor = Color.FromArgb(186, 230, 253);
            lblTag.Location = new Point(30, 54);
            lblTag.AutoSize = true;

            topBar.Controls.Add(lblBrand);
            topBar.Controls.Add(lblTag);
            Controls.Add(topBar);

            Panel card = new Panel();
            card.BackColor = Color.White;
            card.BorderStyle = BorderStyle.FixedSingle;
            card.Location = new Point(28, 108);
            card.Size = new Size(406, 304);

            Label lblUser = new Label();
            lblUser.Text = "Tên đăng nhập";
            lblUser.Font = UiTheme.FontBold;
            lblUser.Location = new Point(24, 18);
            lblUser.AutoSize = true;

            txtUsername = new TextBox();
            txtUsername.Font = new Font("Segoe UI", 10.5f);
            txtUsername.Location = new Point(24, 42);
            txtUsername.Width = 356;
            txtUsername.Text = "ngogiahuy";

            Label lblPass = new Label();
            lblPass.Text = "Mật khẩu";
            lblPass.Font = UiTheme.FontBold;
            lblPass.Location = new Point(24, 80);
            lblPass.AutoSize = true;

            txtPassword = new TextBox();
            txtPassword.Font = new Font("Segoe UI", 10.5f);
            txtPassword.Location = new Point(24, 104);
            txtPassword.Width = 356;
            txtPassword.UseSystemPasswordChar = true;
            txtPassword.Text = "123456";

            lblError = new Label();
            lblError.ForeColor = UiTheme.Danger;
            lblError.Font = UiTheme.FontSubtitle;
            lblError.Location = new Point(24, 138);
            lblError.Size = new Size(356, 22);

            btnLogin = new Button();
            btnLogin.Text = "Đăng nhập";
            btnLogin.Location = new Point(24, 168);
            btnLogin.Width = 246;
            UiTheme.StylePrimaryButton(btnLogin);
            btnLogin.Height = 38;
            btnLogin.Click += OnLoginClick;

            btnExit = new Button();
            btnExit.Text = "Thoát";
            btnExit.Location = new Point(280, 168);
            btnExit.Width = 100;
            UiTheme.StyleSecondaryButton(btnExit);
            btnExit.Height = 38;
            btnExit.Click += delegate { this.Close(); };

            Label lblHint = new Label();
            lblHint.Text = "Tài khoản mẫu (MK: 123456): ngogiahuy (Admin) | kieugiahuy (Kế toán)\nnguyentrungduc (NV) | dinhtiendat (Ghi số) | nguyenduyan (Quản lý)";
            lblHint.Font = new Font("Segoe UI", 8f);
            lblHint.ForeColor = UiTheme.TextSecondary;
            lblHint.Location = new Point(24, 218);
            lblHint.Size = new Size(358, 36);

            lblDbStatus = new Label();
            lblDbStatus.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            lblDbStatus.Location = new Point(24, 264);
            lblDbStatus.Size = new Size(358, 22);

            card.Controls.Add(lblUser);
            card.Controls.Add(txtUsername);
            card.Controls.Add(lblPass);
            card.Controls.Add(txtPassword);
            card.Controls.Add(lblError);
            card.Controls.Add(btnLogin);
            card.Controls.Add(btnExit);
            card.Controls.Add(lblHint);
            card.Controls.Add(lblDbStatus);

            Controls.Add(card);
            AcceptButton = btnLogin;
        }

        private void CheckDbStatus()
        {
            string err;
            if (DbHelper.TestConnection(out err))
            {
                lblDbStatus.ForeColor = UiTheme.Success;
                lblDbStatus.Text = "SQL Server 2022 Express: Đã kết nối (AquaBill)";
            }
            else
            {
                lblDbStatus.ForeColor = UiTheme.Danger;
                lblDbStatus.Text = "Lỗi SQL Server: " + err;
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
