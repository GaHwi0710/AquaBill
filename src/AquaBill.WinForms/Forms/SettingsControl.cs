using System;
using System.Drawing;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class SettingsControl : UserControl
    {
        private TextBox txtCompany;
        private TextBox txtTaxCode;
        private TextBox txtHotline;
        private TextBox txtAddress;
        private NumericUpDown numVat;
        private NumericUpDown numEnvFee;
        private NumericUpDown numDueDays;
        private NumericUpDown numAnomaly;
        private Label lblConnSecurity;
        private ErpButton btnEncryptConn;

        public SettingsControl()
        {
            BackColor = UiTheme.Background;
            DoubleBuffered = true;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Hệ thống  /  Cài đặt hệ thống",
                "Cài đặt hệ thống",
                "Cấu hình thông tin đơn vị cấp nước, tỷ lệ VAT / BVMT mặc định, hạn thanh toán và bảo mật cấu hình kết nối.");

            ErpCard card = new ErpCard { Dock = DockStyle.Top, Height = 424, Padding = new Padding(24) };

            txtCompany = AddRow(card, "Tên đơn vị cấp nước:", 24, 440);
            txtTaxCode = AddRow(card, "Mã số thuế:", 70, 220);
            txtHotline = AddRow(card, "Hotline CSKH:", 116, 220);
            txtAddress = AddRow(card, "Địa chỉ trụ sở:", 162, 440);

            Label lVat = new Label { Text = "Thuế VAT mặc định (%):", Location = new Point(24, 214), AutoSize = true, Font = UiTheme.FontBold };
            numVat = new NumericUpDown { Location = new Point(220, 210), Width = 120, DecimalPlaces = 1, Maximum = 50, Font = UiTheme.FontBody };

            Label lEnv = new Label { Text = "Phí BVMT mặc định (%):", Location = new Point(24, 258), AutoSize = true, Font = UiTheme.FontBold };
            numEnvFee = new NumericUpDown { Location = new Point(220, 254), Width = 120, DecimalPlaces = 1, Maximum = 50, Font = UiTheme.FontBody };

            Label lDue = new Label { Text = "Số ngày hạn thanh toán:", Location = new Point(380, 214), AutoSize = true, Font = UiTheme.FontBold };
            numDueDays = new NumericUpDown { Location = new Point(560, 210), Width = 100, Minimum = 1, Maximum = 90, Font = UiTheme.FontBody };

            Label lAnom = new Label { Text = "Hệ số cảnh báo tiêu thụ:", Location = new Point(380, 258), AutoSize = true, Font = UiTheme.FontBold };
            numAnomaly = new NumericUpDown { Location = new Point(560, 254), Width = 100, DecimalPlaces = 1, Minimum = 1, Maximum = 20, Increment = 0.5m, Font = UiTheme.FontBody };

            ErpButton btnSave = new ErpButton { Text = "Lưu cấu hình hệ thống", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Settings, Location = new Point(220, 314), Width = 196 };
            btnSave.Click += OnSaveClick;

            btnEncryptConn = new ErpButton { Text = "Mã hóa ConnectionString (DPAPI)", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Shield, Location = new Point(428, 314), Width = 248 };
            btnEncryptConn.Click += OnToggleEncryptionClick;

            lblConnSecurity = new Label { Location = new Point(220, 366), AutoSize = true, Font = UiTheme.FontSubtitle, ForeColor = UiTheme.TextSecondary };

            card.Controls.AddRange(new Control[] { lVat, numVat, lEnv, numEnvFee, lDue, numDueDays, lAnom, numAnomaly, btnSave, btnEncryptConn, lblConnSecurity });

            Controls.Add(card);
            Controls.Add(header);
        }

        private TextBox AddRow(Panel p, string label, int y, int width)
        {
            Label l = new Label { Text = label, Location = new Point(24, y + 9), AutoSize = true, Font = UiTheme.FontBold, ForeColor = UiTheme.TextPrimary };
            TextBox t = new TextBox();
            ErpCard wrap = UiTheme.CreateInputWrapper(t, width, new Padding(0));
            wrap.Location = new Point(220, y);
            p.Controls.Add(l);
            p.Controls.Add(wrap);
            return t;
        }

        private void LoadData()
        {
            try
            {
                SystemSettingsModel s = AppRepositories.GetSettings();
                txtCompany.Text = s.CompanyName;
                txtTaxCode.Text = s.TaxCode;
                txtHotline.Text = s.Hotline;
                txtAddress.Text = s.Address;
                numVat.Value = s.DefaultVat;
                numEnvFee.Value = s.DefaultEnvFee;
                numDueDays.Value = s.DueDays;
                numAnomaly.Value = s.AnomalyThresholdMultiplier;
                RefreshEncryptionStatus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải cấu hình: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshEncryptionStatus()
        {
            bool isProtected = AppRepositories.IsConnectionStringEncrypted();
            btnEncryptConn.Text = isProtected ? "Giải mã ConnectionString" : "Mã hóa ConnectionString (DPAPI)";
            lblConnSecurity.Text = isProtected
                ? "Chuỗi kết nối SQL đang được bảo vệ bằng DPAPI trên máy này."
                : "Chuỗi kết nối SQL đang dùng Windows Authentication (không lưu mật khẩu).";
            lblConnSecurity.ForeColor = isProtected ? UiTheme.Success : UiTheme.TextSecondary;
        }

        private void OnToggleEncryptionClick(object sender, EventArgs e)
        {
            try
            {
                bool current = AppRepositories.IsConnectionStringEncrypted();
                bool next = AppRepositories.ToggleConnectionStringEncryption(!current);
                RefreshEncryptionStatus();
                MessageBox.Show(
                    next ? "Đã mã hóa section connectionStrings bằng DPAPI." : "Đã giải mã section connectionStrings.",
                    "AquaBill",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể thay đổi trạng thái mã hóa: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            try
            {
                SystemSettingsModel s = new SystemSettingsModel
                {
                    CompanyName = txtCompany.Text,
                    TaxCode = txtTaxCode.Text,
                    Hotline = txtHotline.Text,
                    Address = txtAddress.Text,
                    DefaultVat = numVat.Value,
                    DefaultEnvFee = numEnvFee.Value,
                    DueDays = (int)numDueDays.Value,
                    AnomalyThresholdMultiplier = numAnomaly.Value
                };
                int? uid = AuthService.CurrentUser != null ? (int?)AuthService.CurrentUser.Id : null;
                AppRepositories.SaveSettings(s, uid);
                MessageBox.Show("Đã lưu cấu hình hệ thống thành công!", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi lưu cấu hình"); }
        }
    }
}
