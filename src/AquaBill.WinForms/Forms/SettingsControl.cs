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
        private CheckBox chkEnableAnomaly;
        private CheckBox chkEnableMakerChecker;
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
            AutoScroll = true;
            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Hệ thống  /  Cài đặt hệ thống",
                "Cài đặt hệ thống",
                "Cấu hình thông tin đơn vị cấp nước, tỷ lệ VAT / BVMT mặc định, hạn thanh toán và bảo mật cấu hình kết nối.");

            ErpCard card = new ErpCard
            {
                Dock = DockStyle.Top,
                Padding = new Padding(26, 22, 26, 24),
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };

            TableLayoutPanel tbl = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                BackColor = UiTheme.Surface
            };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            txtCompany = AddRow(tbl, 0, "Tên đơn vị cấp nước:", 460);
            txtTaxCode = AddRow(tbl, 1, "Mã số thuế:", 240);
            txtHotline = AddRow(tbl, 2, "Tổng đài CSKH:", 240);
            txtAddress = AddRow(tbl, 3, "Địa chỉ trụ sở:", 460);

            TableLayoutPanel numGrid = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 4,
                RowCount = 2,
                BackColor = UiTheme.Surface,
                Margin = new Padding(0, 6, 0, 6)
            };
            numGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            numGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            numGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            numGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Label lVat = new Label { Text = "Thuế VAT mặc định (%):", AutoSize = true, Font = UiTheme.FontBold, Anchor = AnchorStyles.Left, Margin = new Padding(0, 8, 12, 10) };
            numVat = new NumericUpDown { Width = 120, DecimalPlaces = 1, Maximum = 50, Font = UiTheme.FontBody, Margin = new Padding(0, 4, 32, 10) };

            Label lDue = new Label { Text = "Số ngày hạn thanh toán:", AutoSize = true, Font = UiTheme.FontBold, Anchor = AnchorStyles.Left, Margin = new Padding(0, 8, 12, 10) };
            numDueDays = new NumericUpDown { Width = 110, Minimum = 1, Maximum = 90, Font = UiTheme.FontBody, Margin = new Padding(0, 4, 0, 10) };

            Label lEnv = new Label { Text = "Phí BVMT mặc định (%):", AutoSize = true, Font = UiTheme.FontBold, Anchor = AnchorStyles.Left, Margin = new Padding(0, 8, 12, 10) };
            numEnvFee = new NumericUpDown { Width = 120, DecimalPlaces = 1, Maximum = 50, Font = UiTheme.FontBody, Margin = new Padding(0, 4, 32, 10) };

            Label lAnom = new Label { Text = "Hệ số cảnh báo tiêu thụ:", AutoSize = true, Font = UiTheme.FontBold, Anchor = AnchorStyles.Left, Margin = new Padding(0, 8, 12, 10) };
            numAnomaly = new NumericUpDown { Width = 110, DecimalPlaces = 1, Minimum = 1, Maximum = 20, Increment = 0.5m, Font = UiTheme.FontBody, Margin = new Padding(0, 4, 0, 10) };

            numGrid.Controls.Add(lVat, 0, 0);
            numGrid.Controls.Add(UiTheme.CreateNumericWrapper(numVat, 120, new Padding(0, 4, 32, 10)), 1, 0);
            numGrid.Controls.Add(lDue, 2, 0);
            numGrid.Controls.Add(UiTheme.CreateNumericWrapper(numDueDays, 110, new Padding(0, 4, 0, 10)), 3, 0);
            numGrid.Controls.Add(lEnv, 0, 1);
            numGrid.Controls.Add(UiTheme.CreateNumericWrapper(numEnvFee, 120, new Padding(0, 4, 32, 10)), 1, 1);
            numGrid.Controls.Add(lAnom, 2, 1);
            numGrid.Controls.Add(UiTheme.CreateNumericWrapper(numAnomaly, 110, new Padding(0, 4, 0, 10)), 3, 1);

            tbl.SetColumnSpan(numGrid, 2);
            tbl.Controls.Add(numGrid, 0, 4);

            FlowLayoutPanel flagFlow = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                BackColor = UiTheme.Surface,
                Margin = new Padding(0, 4, 0, 6)
            };
            chkEnableAnomaly = new CheckBox
            {
                Text = "Bật cảnh báo tiêu thụ bất thường khi ghi chỉ số (theo hệ số so với các kỳ trước)",
                AutoSize = true,
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextPrimary,
                Margin = new Padding(0, 2, 0, 6)
            };
            chkEnableMakerChecker = new CheckBox
            {
                Text = "Bật kiểm soát 2 lớp Maker–Checker (người lập biểu giá / đề nghị hủy không tự phê duyệt)",
                AutoSize = true,
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextPrimary,
                Margin = new Padding(0, 2, 0, 4)
            };
            flagFlow.Controls.AddRange(new Control[] { chkEnableAnomaly, chkEnableMakerChecker });
            tbl.SetColumnSpan(flagFlow, 2);
            tbl.Controls.Add(flagFlow, 0, 5);

            FlowLayoutPanel btnFlow = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                BackColor = UiTheme.Surface,
                Margin = new Padding(0, 10, 0, 8)
            };

            ErpButton btnSave = new ErpButton { Text = "Lưu cấu hình hệ thống", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Settings, Margin = new Padding(0, 0, 12, 6) };
            btnSave.Click += OnSaveClick;

            btnEncryptConn = new ErpButton { Text = "Mã hóa chuỗi kết nối (DPAPI)", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Shield, Margin = new Padding(0, 0, 0, 6) };
            btnEncryptConn.Click += OnToggleEncryptionClick;

            btnFlow.Controls.AddRange(new Control[] { btnSave, btnEncryptConn });
            tbl.Controls.Add(btnFlow, 1, 6);

            lblConnSecurity = new Label { AutoSize = true, Font = UiTheme.FontSubtitle, ForeColor = UiTheme.TextSecondary, Margin = new Padding(0, 2, 0, 4) };
            tbl.Controls.Add(lblConnSecurity, 1, 7);

            card.Controls.Add(tbl);
            Controls.Add(card);
            Controls.Add(header);

            Action syncFieldWidths = delegate
            {
                int rightAvail = Math.Max(260, card.ClientSize.Width - card.Padding.Horizontal - 210);
                int longW = Math.Min(680, Math.Max(380, rightAvail));
                int shortW = Math.Min(360, Math.Max(240, rightAvail / 2));
                if (txtCompany != null && txtCompany.Parent != null) txtCompany.Parent.Width = longW;
                if (txtAddress != null && txtAddress.Parent != null) txtAddress.Parent.Width = longW;
                if (txtTaxCode != null && txtTaxCode.Parent != null) txtTaxCode.Parent.Width = shortW;
                if (txtHotline != null && txtHotline.Parent != null) txtHotline.Parent.Width = shortW;
            };
            card.SizeChanged += delegate { syncFieldWidths(); };
            card.HandleCreated += delegate { syncFieldWidths(); };
        }

        private TextBox AddRow(TableLayoutPanel tbl, int row, string label, int width)
        {
            Label l = new Label
            {
                Text = label,
                AutoSize = true,
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.TextPrimary,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 6, 20, 12)
            };
            TextBox t = new TextBox();
            ErpCard wrap = UiTheme.CreateInputWrapper(t, width, new Padding(0, 0, 0, 10));
            tbl.Controls.Add(l, 0, row);
            tbl.Controls.Add(wrap, 1, row);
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
                chkEnableAnomaly.Checked = s.EnableAnomalyWarning;
                chkEnableMakerChecker.Checked = s.EnableMakerChecker;
                RefreshEncryptionStatus();
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi tải cấu hình: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshEncryptionStatus()
        {
            bool isProtected = AppRepositories.IsConnectionStringEncrypted();
            btnEncryptConn.Text = isProtected ? "Giải mã chuỗi kết nối" : "Mã hóa chuỗi kết nối (DPAPI)";
            lblConnSecurity.Text = isProtected
                ? "Chuỗi kết nối cơ sở dữ liệu đang được bảo vệ bằng DPAPI trên máy này."
                : "Chuỗi kết nối cơ sở dữ liệu đang dùng Xác thực Windows (không lưu mật khẩu).";
            lblConnSecurity.ForeColor = isProtected ? UiTheme.Success : UiTheme.TextSecondary;
        }

        private void OnToggleEncryptionClick(object sender, EventArgs e)
        {
            try
            {
                bool current = AppRepositories.IsConnectionStringEncrypted();
                bool next = AppRepositories.ToggleConnectionStringEncryption(!current);
                RefreshEncryptionStatus();
                UiTheme.ShowMessage(
                    next ? "Đã mã hóa cấu hình chuỗi kết nối bằng DPAPI." : "Đã giải mã cấu hình chuỗi kết nối.",
                    "AquaBill",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Không thể thay đổi trạng thái mã hóa: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                    AnomalyThresholdMultiplier = numAnomaly.Value,
                    EnableAnomalyWarning = chkEnableAnomaly.Checked,
                    EnableMakerChecker = chkEnableMakerChecker.Checked
                };
                int? uid = AuthService.CurrentUser != null ? (int?)AuthService.CurrentUser.Id : null;
                AppRepositories.SaveSettings(s, uid);
                UiTheme.ShowMessage("Đã lưu cấu hình hệ thống thành công!", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Lỗi lưu cấu hình"); }
        }
    }
}
