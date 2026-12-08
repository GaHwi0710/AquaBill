using System;
using System.Drawing;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class ChangePasswordDialog : Form
    {
        private readonly bool forceRequired;
        private TextBox txtCurrent;
        private TextBox txtNew;
        private TextBox txtConfirm;
        private Label lblError;
        private ErpButton btnSave;
        private ErpButton btnCancel;

        public ChangePasswordDialog(bool forceRequired = false)
        {
            this.forceRequired = forceRequired;
            Text = forceRequired ? "Bắt buộc đổi mật khẩu" : "Đổi mật khẩu tài khoản";
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(460, forceRequired ? 370 : 340);
            BackColor = UiTheme.Surface;

            BuildUi();
        }

        private void BuildUi()
        {
            int y = 20;
            if (forceRequired)
            {
                Label lblNotice = new Label
                {
                    Text = "Tài khoản của bạn đang được yêu cầu đổi mật khẩu trước khi tiếp tục sử dụng hệ thống.",
                    ForeColor = Color.FromArgb(180, 83, 9),
                    BackColor = Color.FromArgb(254, 243, 199),
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                    Location = new Point(22, y),
                    Size = new Size(416, 42),
                    Padding = new Padding(8, 6, 8, 6)
                };
                Controls.Add(lblNotice);
                y = lblNotice.Bottom + 12;
            }

            txtCurrent = AddPasswordRow("Mật khẩu hiện tại", ref y);
            txtNew = AddPasswordRow("Mật khẩu mới (>= 8 ký tự, gồm hoa/thường/số)", ref y);
            txtConfirm = AddPasswordRow("Xác nhận mật khẩu mới", ref y);

            lblError = new Label
            {
                ForeColor = UiTheme.Danger,
                Font = new Font("Segoe UI", 9f),
                Location = new Point(22, y),
                Size = new Size(416, 36),
                Text = string.Empty
            };
            Controls.Add(lblError);
            y = lblError.Bottom + 10;

            btnSave = new ErpButton
            {
                Text = "Cập nhật mật khẩu",
                Kind = ErpButtonKind.Primary,
                Location = new Point(22, y),
                Size = new Size(170, 38)
            };
            btnSave.Click += OnSaveClick;

            btnCancel = new ErpButton
            {
                Text = forceRequired ? "Đăng xuất" : "Hủy",
                Kind = ErpButtonKind.Secondary,
                Location = new Point(204, y),
                Size = new Size(120, 38)
            };
            btnCancel.Click += delegate
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            Controls.AddRange(new Control[] { btnSave, btnCancel });
            KeyPreview = true;
            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; OnSaveClick(btnSave, EventArgs.Empty); }
                else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; DialogResult = DialogResult.Cancel; Close(); }
            };
        }

        private TextBox AddPasswordRow(string caption, ref int y)
        {
            Label lbl = new Label
            {
                Text = caption,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UiTheme.TextPrimary,
                Location = new Point(22, y),
                AutoSize = true
            };
            Controls.Add(lbl);
            y = lbl.Bottom + 4;

            TextBox tb = new TextBox
            {
                UseSystemPasswordChar = true,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10f),
                Location = new Point(22, y),
                Width = 416
            };
            Controls.Add(tb);
            y = tb.Bottom + 10;
            return tb;
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            lblError.Text = string.Empty;
            if (!string.Equals(txtNew.Text, txtConfirm.Text, StringComparison.Ordinal))
            {
                lblError.Text = "Mật khẩu xác nhận không khớp với mật khẩu mới.";
                return;
            }

            btnSave.Enabled = false;
            try
            {
                string err;
                if (AuthService.ChangePassword(txtCurrent.Text, txtNew.Text, out err))
                {
                    UiTheme.ShowMessage("Đổi mật khẩu thành công.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else
                {
                    lblError.Text = err;
                }
            }
            catch (Exception ex)
            {
                AppLogger.Error("ChangePasswordDialog.OnSaveClick", "Lỗi khi đổi mật khẩu.", ex);
                lblError.Text = "Không thể cập nhật mật khẩu: " + ex.Message;
            }
            finally
            {
                btnSave.Enabled = true;
            }
        }
    }
}
