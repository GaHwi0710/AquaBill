using System;
using System.Collections.Generic;
using System.Drawing;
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
                "Quản lý biểu giá bậc thang",
                "Cấu hình đơn giá lũy tiến theo nhóm khách hàng, thuế VAT (5%) và phí bảo vệ môi trường (10%).");

            ErpCard simCard = new ErpCard { Dock = DockStyle.Top };
            Panel spacer1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };
            FlowLayoutPanel simFlow = UiTheme.CreateToolbarFlow(simCard);

            Label lSim = new Label { Text = "Mô phỏng tính tiền (m³):", AutoSize = true, Font = UiTheme.FontBold, ForeColor = UiTheme.TextPrimary, Margin = new Padding(2, 10, 8, 2) };
            cboSimType = new ComboBox();
            ErpCard simTypeWrap = UiTheme.CreateComboWrapper(cboSimType, 188, new Padding(0, 2, 8, 2));
            numSimUsage = new NumericUpDown { Maximum = 9999, Value = 25 };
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

            ErpButton btnAdd = new ErpButton { Text = "Tạo biểu giá mới", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Plus, Width = 154, Margin = new Padding(0, 2, 8, 2) };
            btnAdd.Enabled = AuthService.HasRole("admin", "accountant");
            btnAdd.Click += delegate { OpenCreateDialog(); };

            ErpButton btnToggle = new ErpButton { Text = "Duyệt / Ngưng áp dụng", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Shield, Width = 182, Margin = new Padding(0, 2, 8, 2) };
            btnToggle.Enabled = AuthService.HasRole("admin", "manager");
            btnToggle.Click += OnToggleClick;

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Width = 106, Margin = new Padding(0, 2, 4, 2) };
            btnRefresh.Click += delegate { LoadData(); };

            flow.Controls.AddRange(new Control[] { btnAdd, btnToggle, btnRefresh });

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
                    grid.Columns.Add("Tiers", "Chi tiết bậc giá");
                    grid.Columns.Add("Fees", "VAT / BVMT");
                    grid.Columns.Add("Status", "Trạng thái");
                    UiTheme.SetGridCol(grid, "Code", 90f, 88);
                    UiTheme.SetGridCol(grid, "Name", 158f, 138);
                    UiTheme.SetGridCol(grid, "Type", 128f, 116);
                    UiTheme.SetGridCol(grid, "Tiers", 285f, 185);
                    UiTheme.SetGridCol(grid, "Fees", 84f, 78);
                    UiTheme.SetGridCol(grid, "Status", 112f, 108);

                    foreach (WaterTariff t in allTariffs)
                    {
                        string tierDesc = string.Join(" | ", t.Tiers.Select(x =>
                            string.Format("B{0}: {1}-{2}m³={3:N0}đ", x.TierOrder, x.MinUsage, x.MaxUsage.HasValue ? x.MaxUsage.Value.ToString() : "∞", x.UnitPrice)));
                        grid.Rows.Add(t.Id, t.TariffCode, t.TariffName, t.CustomerTypeName, tierDesc,
                            string.Format("{0:0.##}% / {1:0.##}%", t.TaxRate * 100m, t.EnvFeeRate * 100m), UiTheme.TranslateTariffStatus(t.Status));
                    }
                },
                delegate(Exception ex)
                {
                    UiTheme.ShowMessage("Lỗi tải biểu giá: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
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
                if (t == null) { lblSimResult.Text = "Chưa có biểu giá hiệu lực."; return; }
                BillingPreviewResult res = BillingCalculator.CalculateWaterBill(numSimUsage.Value, t);
                lblSimResult.Text = string.Format("Tổng: {0:N0} đ (Nước {1:N0} + VAT {2:N0} + BVMT {3:N0})",
                    res.TotalAmount, res.WaterAmount, res.TaxAmount, res.EnvFeeAmount);
            }
            catch (Exception ex) { lblSimResult.Text = ex.Message; }
        }

        private void OnToggleClick(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0) { UiTheme.ShowMessage("Vui lòng chọn biểu giá cần thay đổi trạng thái.", "AquaBill"); return; }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            WaterTariff t = allTariffs.FirstOrDefault(x => x.Id == id);
            if (t == null) return;
            try
            {
                string next = t.Status == "active" ? "inactive" : "active";
                AppRepositories.ToggleTariffStatus(id, next);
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
                dlg.Text = "Tạo biểu giá 3 bậc chuẩn";
                dlg.Width = 510;
                dlg.Height = 364;
                UiTheme.StyleModalDialog(dlg);

                Label l1 = new Label { Text = "Mã biểu giá *", Location = new Point(20, 24), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tCode = new TextBox { Location = new Point(195, 20), Width = 275, Text = "BG-NEW-" + new Random().Next(100, 999), BorderStyle = BorderStyle.FixedSingle };

                Label l2 = new Label { Text = "Tên biểu giá *", Location = new Point(20, 64), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tName = new TextBox { Location = new Point(195, 60), Width = 275, Text = "Biểu giá mới " + DateTime.Today.Year, BorderStyle = BorderStyle.FixedSingle };

                Label l3 = new Label { Text = "Nhóm KH *", Location = new Point(20, 104), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(195, 100), Width = 275, DataSource = types, DisplayMember = "Name", ValueMember = "Id" };

                Label l4 = new Label { Text = "Đơn giá B1 (0-10m³)", Location = new Point(20, 144), AutoSize = true, Font = UiTheme.FontBold };
                NumericUpDown nP1 = new NumericUpDown { Location = new Point(195, 140), Width = 275, Maximum = 100000, Value = 5500, Increment = 500 };

                Label l5 = new Label { Text = "Đơn giá B2 (10-20m³)", Location = new Point(20, 184), AutoSize = true, Font = UiTheme.FontBold };
                NumericUpDown nP2 = new NumericUpDown { Location = new Point(195, 180), Width = 275, Maximum = 100000, Value = 6800, Increment = 500 };

                Label l6 = new Label { Text = "Đơn giá B3 (>20m³)", Location = new Point(20, 224), AutoSize = true, Font = UiTheme.FontBold };
                NumericUpDown nP3 = new NumericUpDown { Location = new Point(195, 220), Width = 275, Maximum = 100000, Value = 8200, Increment = 500 };

                ErpButton btnSave = new ErpButton { Text = "Lưu biểu giá", Kind = ErpButtonKind.Primary, Width = 140 };
                UiTheme.AlignBottomRight(dlg, btnSave, 268, 24);
                btnSave.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(tCode.Text) || string.IsNullOrWhiteSpace(tName.Text) || cboType.SelectedValue == null)
                    {
                        UiTheme.ShowMessage("Vui lòng nhập đầy đủ mã biểu giá, tên biểu giá và nhóm khách hàng.", "Lỗi nhập liệu");
                        return;
                    }
                    try
                    {
                        WaterTariff tariff = new WaterTariff
                        {
                            TariffCode = tCode.Text,
                            TariffName = tName.Text,
                            CustomerTypeId = Convert.ToInt32(cboType.SelectedValue),
                            TaxRate = cfg.DefaultVat / 100m,
                            EnvFeeRate = cfg.DefaultEnvFee / 100m,
                            EffectiveFrom = DateTime.Today,
                            Tiers = new List<TariffTier>
                            {
                                new TariffTier { TierOrder = 1, MinUsage = 0, MaxUsage = 10, UnitPrice = nP1.Value },
                                new TariffTier { TierOrder = 2, MinUsage = 10, MaxUsage = 20, UnitPrice = nP2.Value },
                                new TariffTier { TierOrder = 3, MinUsage = 20, MaxUsage = null, UnitPrice = nP3.Value }
                            }
                        };
                        AppRepositories.CreateTariff(tariff);
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Lỗi"); }
                };

                dlg.Controls.AddRange(new Control[] { l1, tCode, l2, tName, l3, cboType, l4, nP1, l5, nP2, l6, nP3, btnSave });
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    UiTheme.ShowMessage("Đã tạo biểu giá mới thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
            }
        }
    }
}
