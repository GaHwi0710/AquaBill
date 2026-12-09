using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class TariffsControl : UserControl
    {
        private DataGridView grid;
        private List<WaterTariff> allTariffs = new List<WaterTariff>();
        private NumericUpDown numSimUsage;
        private ComboBox cboSimType;
        private Label lblSimResult;

        public TariffsControl()
        {
            BackColor = UiTheme.Background;
            DoubleBuffered = true;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Nghiệp vụ  /  Biểu giá bậc thang",
                "Quản lý biểu giá bậc thang (Maker–Checker)",
                "Cấu hình bậc giá lũy tiến linh hoạt (1–6 bậc), VAT, phí BVMT riêng theo nhóm và phê duyệt 2 lớp.");

            ErpCard simCard = new ErpCard { Dock = DockStyle.Top };
            Panel spacer1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };
            FlowLayoutPanel simFlow = UiTheme.CreateToolbarFlow(simCard);

            Label lSim = new Label { Text = "Mô phỏng tính tiền (m³):", AutoSize = true, Font = UiTheme.FontBold, ForeColor = UiTheme.TextPrimary, Margin = new Padding(2, 10, 8, 2) };
            cboSimType = new ComboBox();
            ErpCard simTypeWrap = UiTheme.CreateComboWrapper(cboSimType, 188, new Padding(0, 2, 8, 2));
            numSimUsage = new NumericUpDown { Maximum = 99999, DecimalPlaces = 2, Value = 25 };
            ErpCard simNumWrap = UiTheme.CreateNumericWrapper(numSimUsage, 96, new Padding(0, 2, 8, 2));
            ErpButton btnSim = new ErpButton { Text = "Tính thử", Kind = ErpButtonKind.Primary, Width = 96, Height = 36, Margin = new Padding(0, 2, 12, 2) };
            btnSim.Click += OnSimulateClick;
            lblSimResult = new Label { AutoSize = true, Font = UiTheme.FontBold, ForeColor = UiTheme.Primary, Margin = new Padding(0, 10, 4, 2) };
            lblSimResult.TextChanged += delegate { UiTheme.RefreshToolbarLayout(simCard, simFlow); };
            simFlow.Controls.AddRange(new Control[] { lSim, simTypeWrap, simNumWrap, btnSim, lblSimResult });
            UiTheme.RegisterFlexToolbarControl(simCard, simFlow, simTypeWrap, 188, 300);

            ErpCard toolbar = new ErpCard { Dock = DockStyle.Top };
            Panel spacer2 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };
            FlowLayoutPanel flow = UiTheme.CreateToolbarFlow(toolbar);

            ErpButton btnAdd = new ErpButton { Text = "Soạn biểu giá", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Plus, Width = 136, Margin = new Padding(0, 2, 8, 2) };
            btnAdd.Enabled = AuthService.HasRole("admin", "accountant");
            btnAdd.Click += delegate { OpenCreateDialog(); };

            ErpButton btnApprove = new ErpButton { Text = "Phê duyệt", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Shield, Width = 116, Margin = new Padding(0, 2, 8, 2) };
            btnApprove.Enabled = AuthService.HasRole("admin", "manager");
            btnApprove.Click += OnApproveClick;

            ErpButton btnReject = new ErpButton { Text = "Từ chối", Kind = ErpButtonKind.Danger, Icon = ErpIcon.Trash, Width = 100, Margin = new Padding(0, 2, 8, 2) };
            btnReject.Enabled = AuthService.HasRole("admin", "manager");
            btnReject.Click += OnRejectClick;

            ErpButton btnToggle = new ErpButton { Text = "Bật / Ngưng", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Settings, Width = 118, Margin = new Padding(0, 2, 8, 2) };
            btnToggle.Enabled = AuthService.HasRole("admin", "manager");
            btnToggle.Click += OnToggleClick;

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Width = 102, Margin = new Padding(0, 2, 4, 2) };
            btnRefresh.Click += delegate { LoadData(); };

            flow.Controls.AddRange(new Control[] { btnAdd, btnApprove, btnReject, btnToggle, btnRefresh });

            grid = new DataGridView();
            UiTheme.StyleGrid(grid);
            ErpCard gridCard = UiTheme.WrapGridInCard(grid);

            Controls.Add(gridCard);
            Controls.Add(spacer2);
            Controls.Add(toolbar);
            Controls.Add(spacer1);
            Controls.Add(simCard);
            Controls.Add(header);
        }

        private class TariffBundle
        {
            public List<CustomerType> Types { get; set; }
            public List<WaterTariff> Tariffs { get; set; }
        }

        private void LoadData()
        {
            UiTheme.RunAsync(
                this,
                delegate
                {
                    return new TariffBundle
                    {
                        Types = AppRepositories.GetCustomerTypes(),
                        Tariffs = AppRepositories.GetTariffs()
                    };
                },
                delegate(TariffBundle b)
                {
                    cboSimType.DataSource = b.Types;
                    cboSimType.DisplayMember = "Name";
                    cboSimType.ValueMember = "Id";

                    allTariffs = b.Tariffs;
                    grid.Rows.Clear();
                    grid.Columns.Clear();
                    grid.Columns.Add("Id", "ID");
                    grid.Columns["Id"].Visible = false;
                    grid.Columns.Add("Code", "Mã biểu giá");
                    grid.Columns.Add("Name", "Tên biểu giá");
                    grid.Columns.Add("Type", "Nhóm KH");
                    grid.Columns.Add("Effective", "Hiệu lực");
                    grid.Columns.Add("Tiers", "Chi tiết bậc giá");
                    grid.Columns.Add("Fees", "VAT / BVMT");
                    grid.Columns.Add("Approval", "Maker–Checker");
                    grid.Columns.Add("Status", "Áp dụng");

                    UiTheme.SetGridCol(grid, "Code", 92f, 84);
                    UiTheme.SetGridCol(grid, "Name", 142f, 120);
                    UiTheme.SetGridCol(grid, "Type", 118f, 102);
                    UiTheme.SetGridCol(grid, "Effective", 122f, 110);
                    UiTheme.SetGridCol(grid, "Tiers", 230f, 160);
                    UiTheme.SetGridCol(grid, "Fees", 84f, 76);
                    UiTheme.SetGridCol(grid, "Approval", 122f, 108);
                    UiTheme.SetGridCol(grid, "Status", 96f, 88);

                    foreach (WaterTariff t in allTariffs)
                    {
                        string tierDesc = string.Join(" | ", t.Tiers.Select(x =>
                            string.Format("B{0}: {1:0.##}-{2}m³={3:N0}đ", x.TierOrder, x.MinUsage, x.MaxUsage.HasValue ? x.MaxUsage.Value.ToString("0.##") : "∞", x.UnitPrice)));
                        string effText = t.EffectiveTo.HasValue
                            ? string.Format("{0:dd/MM/yy}–{1:dd/MM/yy}", t.EffectiveFrom, t.EffectiveTo.Value)
                            : string.Format("Từ {0:dd/MM/yyyy}", t.EffectiveFrom);
                        string appText = UiTheme.TranslateApprovalStatus(t.ApprovalStatus);
                        if (!string.IsNullOrWhiteSpace(t.CreatedByName) && string.Equals(t.ApprovalStatus, "pending", StringComparison.OrdinalIgnoreCase))
                        {
                            appText += " (" + t.CreatedByName + ")";
                        }
                        grid.Rows.Add(
                            t.Id,
                            t.TariffCode,
                            t.TariffName,
                            t.CustomerTypeName,
                            effText,
                            tierDesc,
                            string.Format("{0:0.##}% / {1:0.##}%", t.TaxRate * 100m, t.EnvFeeRate * 100m),
                            appText,
                            UiTheme.TranslateTariffStatus(t.Status));
                    }
                },
                delegate(Exception ex)
                {
                    UiTheme.ShowMessage("Lỗi tải biểu giá: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private WaterTariff GetSelected()
        {
            if (grid.SelectedRows.Count == 0) { UiTheme.ShowMessage("Vui lòng chọn một biểu giá.", "AquaBill"); return null; }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            return allTariffs.FirstOrDefault(x => x.Id == id);
        }

        private void OnSimulateClick(object sender, EventArgs e)
        {
            if (cboSimType.SelectedValue == null)
            {
                lblSimResult.Text = "Vui lòng chọn nhóm khách hàng.";
                return;
            }
            try
            {
                int typeId = Convert.ToInt32(cboSimType.SelectedValue);
                WaterTariff t = AppRepositories.GetActiveTariffForCustomerType(typeId, DateTime.Today);
                if (t == null) { lblSimResult.Text = "Chưa có biểu giá đã duyệt và đang hiệu lực hôm nay."; return; }
                BillingPreviewResult res = BillingCalculator.CalculateWaterBill(numSimUsage.Value, t);
                lblSimResult.Text = string.Format("{0}: Tổng {1:N0} đ (Nước {2:N0} + VAT {3:N0} + BVMT {4:N0})",
                    t.TariffCode, res.TotalAmount, res.WaterAmount, res.TaxAmount, res.EnvFeeAmount);
            }
            catch (Exception ex) { lblSimResult.Text = ex.Message; }
        }

        private void OnApproveClick(object sender, EventArgs e)
        {
            WaterTariff t = GetSelected();
            if (t == null) return;
            string note;
            if (!UiTheme.ShowInputPrompt(this, "Phê duyệt biểu giá " + t.TariffCode, "Ghi chú phê duyệt (tùy chọn):", out note, false))
                return;
            try
            {
                AppRepositories.ApproveTariff(t.Id, note);
                UiTheme.ShowMessage("Đã phê duyệt biểu giá " + t.TariffCode + ".", "Maker–Checker", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage(ex.Message, "Không thể phê duyệt", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnRejectClick(object sender, EventArgs e)
        {
            WaterTariff t = GetSelected();
            if (t == null) return;
            string reason;
            if (!UiTheme.ShowInputPrompt(this, "Từ chối biểu giá " + t.TariffCode, "Lý do từ chối *:", out reason, true))
                return;
            try
            {
                AppRepositories.RejectTariff(t.Id, reason);
                UiTheme.ShowMessage("Đã từ chối biểu giá " + t.TariffCode + ".", "Maker–Checker", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage(ex.Message, "Không thể từ chối", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnToggleClick(object sender, EventArgs e)
        {
            WaterTariff t = GetSelected();
            if (t == null) return;
            try
            {
                string next = t.Status == "active" ? "inactive" : "active";
                AppRepositories.ToggleTariffStatus(t.Id, next);
                UiTheme.ShowMessage("Đã chuyển biểu giá " + t.TariffCode + " sang trạng thái: " + UiTheme.TranslateTariffStatus(next) + ".", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex) { UiTheme.ShowMessage("Lỗi cập nhật biểu giá: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void OpenCreateDialog()
        {
            List<CustomerType> types;
            SystemSettingsModel cfg;
            try
            {
                types = AppRepositories.GetCustomerTypes();
                cfg = AppRepositories.GetSettings();
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi tải nhóm khách hàng: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (types.Count == 0)
            {
                UiTheme.ShowMessage("Chưa có nhóm khách hàng nào. Vui lòng tạo nhóm khách hàng trước.", "AquaBill");
                return;
            }

            using (Form dlg = new Form())
            {
                dlg.Text = "Soạn biểu giá lũy tiến mới";
                dlg.Width = 680;
                dlg.Height = 570;
                UiTheme.StyleModalDialog(dlg);

                Label l1 = new Label { Text = "Mã biểu giá *", Location = new Point(20, 20), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tCode = new TextBox { Location = new Point(155, 17), Width = 175, Text = "BG-NEW-" + new Random().Next(100, 999), BorderStyle = BorderStyle.FixedSingle };

                Label l3 = new Label { Text = "Nhóm KH *", Location = new Point(350, 20), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(445, 16), Width = 205, DataSource = types, DisplayMember = "Name", ValueMember = "Id" };

                Label l2 = new Label { Text = "Tên biểu giá *", Location = new Point(20, 56), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tName = new TextBox { Location = new Point(155, 53), Width = 495, Text = "Biểu giá mới " + DateTime.Today.Year, BorderStyle = BorderStyle.FixedSingle };

                Label lVat = new Label { Text = "Thuế GTGT (%)", Location = new Point(20, 94), AutoSize = true, Font = UiTheme.FontBold };
                NumericUpDown nVat = new NumericUpDown { Location = new Point(155, 90), Width = 100, DecimalPlaces = 2, Maximum = 50, Value = cfg.DefaultVat };

                Label lEnv = new Label { Text = "Phí BVMT (%)", Location = new Point(315, 94), AutoSize = true, Font = UiTheme.FontBold };
                NumericUpDown nEnv = new NumericUpDown { Location = new Point(445, 90), Width = 100, DecimalPlaces = 2, Maximum = 50, Value = cfg.DefaultEnvFee };

                Label lFrom = new Label { Text = "Hiệu lực từ *", Location = new Point(20, 130), AutoSize = true, Font = UiTheme.FontBold };
                DateTimePicker dtFrom = new DateTimePicker { Location = new Point(155, 126), Width = 145, Format = DateTimePickerFormat.Short, Value = DateTime.Today };

                CheckBox chkTo = new CheckBox { Text = "Đến ngày", Location = new Point(330, 130), AutoSize = true, Font = UiTheme.FontBold };
                DateTimePicker dtTo = new DateTimePicker { Location = new Point(445, 126), Width = 150, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddYears(1), Enabled = false };
                chkTo.CheckedChanged += delegate { dtTo.Enabled = chkTo.Checked; };

                Label lTiers = new Label { Text = "Bảng bậc tiêu thụ (mức trên bậc cuối để trống nếu không giới hạn):", Location = new Point(20, 168), AutoSize = true, Font = UiTheme.FontBold };

                DataGridView tierGrid = new DataGridView
                {
                    Location = new Point(20, 194),
                    Size = new Size(630, 215)
                };
                UiTheme.StyleGrid(tierGrid);
                tierGrid.ReadOnly = false;
                tierGrid.BorderStyle = BorderStyle.FixedSingle;
                tierGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
                tierGrid.Columns.Add("Order", "Bậc");
                tierGrid.Columns.Add("Min", "Từ (m³)");
                tierGrid.Columns.Add("Max", "Đến (m³ - trống = ∞)");
                tierGrid.Columns.Add("Price", "Đơn giá (VNĐ)");
                tierGrid.Columns["Order"].ReadOnly = true;
                tierGrid.Columns["Order"].FillWeight = 40;
                tierGrid.Columns["Min"].FillWeight = 75;
                tierGrid.Columns["Max"].FillWeight = 115;
                tierGrid.Columns["Price"].FillWeight = 95;

                tierGrid.Rows.Add(1, "0", "10", "5000");
                tierGrid.Rows.Add(2, "10", "20", "6000");
                tierGrid.Rows.Add(3, "20", "30", "7000");
                tierGrid.Rows.Add(4, "30", "", "8000");

                ErpButton btnAddTier = new ErpButton { Text = "+ Thêm bậc", Kind = ErpButtonKind.Secondary, Location = new Point(20, 414), Width = 114, Height = 32 };
                btnAddTier.Click += delegate
                {
                    if (tierGrid.Rows.Count >= 6) { UiTheme.ShowMessage("Tối đa 6 bậc giá."); return; }
                    int nextOrd = tierGrid.Rows.Count + 1;
                    string lastMin = "0";
                    if (tierGrid.Rows.Count > 0)
                    {
                        DataGridViewRow prevRow = tierGrid.Rows[tierGrid.Rows.Count - 1];
                        string prevMax = Convert.ToString(prevRow.Cells["Max"].Value);
                        if (string.IsNullOrWhiteSpace(prevMax))
                        {
                            decimal pm = 0m;
                            decimal.TryParse(Convert.ToString(prevRow.Cells["Min"].Value), NumberStyles.Any, CultureInfo.InvariantCulture, out pm);
                            prevRow.Cells["Max"].Value = (pm + 10m).ToString("0.##", CultureInfo.InvariantCulture);
                            lastMin = (pm + 10m).ToString("0.##", CultureInfo.InvariantCulture);
                        }
                        else
                        {
                            lastMin = prevMax;
                        }
                    }
                    tierGrid.Rows.Add(nextOrd, lastMin, "", "9000");
                };

                ErpButton btnRemTier = new ErpButton { Text = "- Bớt bậc cuối", Kind = ErpButtonKind.Secondary, Location = new Point(142, 414), Width = 128, Height = 32 };
                btnRemTier.Click += delegate
                {
                    if (tierGrid.Rows.Count <= 1) { UiTheme.ShowMessage("Biểu giá phải có ít nhất 1 bậc."); return; }
                    tierGrid.Rows.RemoveAt(tierGrid.Rows.Count - 1);
                    tierGrid.Rows[tierGrid.Rows.Count - 1].Cells["Max"].Value = "";
                };

                ErpButton btnSave = new ErpButton { Text = "Lưu biểu giá", Kind = ErpButtonKind.Primary, Width = 152 };
                UiTheme.AlignBottomRight(dlg, btnSave, 464, 24);
                btnSave.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(tCode.Text) || string.IsNullOrWhiteSpace(tName.Text) || cboType.SelectedValue == null)
                    {
                        UiTheme.ShowMessage("Vui lòng nhập đầy đủ mã biểu giá, tên biểu giá và nhóm khách hàng.", "Lỗi nhập liệu");
                        return;
                    }
                    btnSave.Enabled = false;
                    try
                    {
                        List<TariffTier> parsedTiers = new List<TariffTier>();
                        for (int i = 0; i < tierGrid.Rows.Count; i++)
                        {
                            DataGridViewRow row = tierGrid.Rows[i];
                            decimal minVal, priceVal;
                            if (!decimal.TryParse(Convert.ToString(row.Cells["Min"].Value), NumberStyles.Any, CultureInfo.InvariantCulture, out minVal))
                                throw new ArgumentException("Mức dưới ở bậc " + (i + 1) + " không hợp lệ.");
                            if (!decimal.TryParse(Convert.ToString(row.Cells["Price"].Value), NumberStyles.Any, CultureInfo.InvariantCulture, out priceVal))
                                throw new ArgumentException("Đơn giá ở bậc " + (i + 1) + " không hợp lệ.");

                            string rawMax = Convert.ToString(row.Cells["Max"].Value);
                            decimal? maxVal = null;
                            if (!string.IsNullOrWhiteSpace(rawMax))
                            {
                                decimal mv;
                                if (!decimal.TryParse(rawMax.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out mv))
                                    throw new ArgumentException("Mức trên ở bậc " + (i + 1) + " không hợp lệ.");
                                maxVal = mv;
                            }

                            parsedTiers.Add(new TariffTier
                            {
                                TierOrder = i + 1,
                                MinUsage = minVal,
                                MaxUsage = maxVal,
                                UnitPrice = priceVal
                            });
                        }

                        WaterTariff tariff = new WaterTariff
                        {
                            TariffCode = tCode.Text,
                            TariffName = tName.Text,
                            CustomerTypeId = Convert.ToInt32(cboType.SelectedValue),
                            TaxRate = nVat.Value / 100m,
                            EnvFeeRate = nEnv.Value / 100m,
                            EffectiveFrom = dtFrom.Value.Date,
                            EffectiveTo = chkTo.Checked ? (DateTime?)dtTo.Value.Date : null,
                            Tiers = parsedTiers
                        };
                        AppRepositories.CreateTariff(tariff);
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Lỗi lưu biểu giá", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                    finally
                    {
                        if (!dlg.IsDisposed) btnSave.Enabled = true;
                    }
                };

                dlg.Controls.AddRange(new Control[] {
                    l1, tCode, l3, cboType, l2, tName,
                    lVat, nVat, lEnv, nEnv,
                    lFrom, dtFrom, chkTo, dtTo,
                    lTiers, tierGrid, btnAddTier, btnRemTier, btnSave
                });
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    bool mc = cfg.EnableMakerChecker && AquaBill.WinForms.Data.DbSchemaCapabilities.Current().HasTariffApprovalColumns;
                    UiTheme.ShowMessage(
                        mc
                            ? "Đã tạo biểu giá mới ở trạng thái Chờ phê duyệt (Maker–Checker). Quản lý cần phê duyệt trước khi áp dụng tính tiền."
                            : "Đã tạo biểu giá mới thành công.",
                        "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
            }
        }
    }
}
