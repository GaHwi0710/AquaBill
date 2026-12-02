using System;
using System.Drawing;
using System.Windows.Forms;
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

        public SettingsControl()
        {
            BackColor = UiTheme.Background;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            Panel header = UiTheme.CreateHeaderBanner("Cài đặt hệ thống", "Cấu hình thông tin đơn vị cấp nước, tỷ lệ VAT/BVMT và quy tắc hạn thanh toán trong SQL Server.");

            Panel card = new Panel { Dock = DockStyle.Top, Height = 360, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(20) };

            txtCompany = AddRow(card, "Tên đơn vị cấp nước:", 20, 420);
            txtTaxCode = AddRow(card, "Mã số thuế:", 60, 220);
            txtHotline = AddRow(card, "Hotline CSKH:", 100, 220);
            txtAddress = AddRow(card, "Địa chỉ trụ sở:", 140, 420);

            Label lVat = new Label { Text = "Thuế VAT mặc định (%):", Location = new Point(20, 184), AutoSize = true };
            numVat = new NumericUpDown { Location = new Point(220, 180), Width = 120, DecimalPlaces = 1, Maximum = 50 };

            Label lEnv = new Label { Text = "Phí BVMT mặc định (%):", Location = new Point(20, 224), AutoSize = true };
            numEnvFee = new NumericUpDown { Location = new Point(220, 220), Width = 120, DecimalPlaces = 1, Maximum = 50 };

            Label lDue = new Label { Text = "Số ngày hạn thanh toán:", Location = new Point(20, 264), AutoSize = true };
            numDueDays = new NumericUpDown { Location = new Point(220, 260), Width = 120, Minimum = 1, Maximum = 90 };

            Label lAnom = new Label { Text = "Hệ số cảnh báo tiêu thụ:", Location = new Point(380, 184), AutoSize = true };
            numAnomaly = new NumericUpDown { Location = new Point(560, 180), Width = 100, DecimalPlaces = 1, Minimum = 1, Maximum = 20, Increment = 0.5m };

            Button btnSave = new Button { Text = "Lưu cấu hình hệ thống", Location = new Point(220, 308), Width = 180 };
            UiTheme.StylePrimaryButton(btnSave);
            btnSave.Click += OnSaveClick;

            card.Controls.AddRange(new Control[] { lVat, numVat, lEnv, numEnvFee, lDue, numDueDays, lAnom, numAnomaly, btnSave });

            Controls.Add(card);
            Controls.Add(header);
        }

        private TextBox AddRow(Panel p, string label, int y, int width)
        {
            Label l = new Label { Text = label, Location = new Point(20, y + 4), AutoSize = true };
            TextBox t = new TextBox { Location = new Point(220, y), Width = width };
            p.Controls.Add(l);
            p.Controls.Add(t);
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
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải cấu hình: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                MessageBox.Show("Đã lưu cấu hình vào SQL Server!", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi lưu cấu hình"); }
        }
    }
}
