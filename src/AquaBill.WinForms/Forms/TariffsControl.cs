using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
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
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            Panel header = UiTheme.CreateHeaderBanner("Quản lý biểu giá bậc thang", "Cấu hình đơn giá lũy tiến theo nhóm khách hàng, thuế VAT và phí bảo vệ môi trường.");

            Panel simPanel = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(12) };
            Label lSim = new Label { Text = "Mô phỏng tính tiền (m³):", Location = new Point(12, 20), AutoSize = true, Font = UiTheme.FontBold };
            cboSimType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(178, 17), Width = 170 };
            numSimUsage = new NumericUpDown { Location = new Point(358, 17), Width = 90, Maximum = 9999, Value = 25 };
            Button btnSim = new Button { Text = "Tính thử", Location = new Point(458, 14), Width = 90 };
            UiTheme.StyleSecondaryButton(btnSim);
            btnSim.Click += OnSimulateClick;
            lblSimResult = new Label { Location = new Point(560, 20), AutoSize = true, Font = UiTheme.FontBold, ForeColor = UiTheme.Primary };
            simPanel.Controls.AddRange(new Control[] { lSim, cboSimType, numSimUsage, btnSim, lblSimResult });

            Panel toolbar = new Panel { Dock = DockStyle.Top, Height = 46 };
            Button btnAdd = new Button { Text = "+ Tạo biểu giá mới", Width = 155, Location = new Point(0, 6) };
            UiTheme.StylePrimaryButton(btnAdd);
            btnAdd.Enabled = AuthService.HasRole("admin", "accountant");
            btnAdd.Click += delegate { OpenCreateDialog(); };

            Button btnToggle = new Button { Text = "Bật / Ngưng áp dụng", Width = 155, Location = new Point(165, 6) };
            UiTheme.StyleSecondaryButton(btnToggle);
            btnToggle.Enabled = AuthService.HasRole("admin", "accountant");
            btnToggle.Click += OnToggleClick;
            toolbar.Controls.AddRange(new Control[] { btnAdd, btnToggle });

            grid = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleGrid(grid);

            Controls.Add(grid);
            Controls.Add(toolbar);
            Controls.Add(simPanel);
            Controls.Add(header);
        }

        private void LoadData()
        {
            try
            {
                List<CustomerType> types = AppRepositories.GetCustomerTypes();
                cboSimType.DataSource = types;
                cboSimType.DisplayMember = "Name";
                cboSimType.ValueMember = "Id";

                allTariffs = AppRepositories.GetTariffs();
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

                foreach (WaterTariff t in allTariffs)
                {
                    string tierDesc = string.Join(" | ", t.Tiers.Select(x =>
                        string.Format("B{0}: {1}-{2}m³={3:N0}đ", x.TierOrder, x.MinUsage, x.MaxUsage.HasValue ? x.MaxUsage.Value.ToString() : "∞", x.UnitPrice)));
                    grid.Rows.Add(t.Id, t.TariffCode, t.TariffName, t.CustomerTypeName, tierDesc,
                        string.Format("{0:0.##}% / {1:0.##}%", t.TaxRate * 100m, t.EnvFeeRate * 100m), t.Status);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải biểu giá: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnSimulateClick(object sender, EventArgs e)
        {
            try
            {
                int typeId = Convert.ToInt32(cboSimType.SelectedValue);
                WaterTariff t = AppRepositories.GetActiveTariffForCustomerType(typeId, DateTime.Today);
                if (t == null) { lblSimResult.Text = "Chưa có biểu giá hiệu lực."; return; }
                BillingPreviewResult res = BillingCalculator.CalculateWaterBill(numSimUsage.Value, t);
                lblSimResult.Text = string.Format("Tổng: {0:N0} đ (Nước {1:N0} + VAT {2:N0} + BVMT {3:N0})",
                    res.TotalAmount, res.WaterAmount, res.TaxAmount, res.EnvFeeAmount);
            }
            catch (Exception ex)
            {
                lblSimResult.Text = ex.Message;
            }
        }

        private void OnToggleClick(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn biểu giá cần thay đổi trạng thái.", "AquaBill");
                return;
            }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            WaterTariff t = allTariffs.FirstOrDefault(x => x.Id == id);
            if (t == null) return;
            try
            {
                string next = t.Status == "active" ? "inactive" : "active";
                AppRepositories.ToggleTariffStatus(id, next);
                MessageBox.Show("Đã chuyển biểu giá " + t.TariffCode + " sang trạng thái " + next + ".", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi cập nhật biểu giá: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenCreateDialog()
        {
            List<CustomerType> types = AppRepositories.GetCustomerTypes();
            using (Form dlg = new Form())
            {
                dlg.Text = "Tạo biểu giá 3 bậc chuẩn";
                dlg.Width = 480;
                dlg.Height = 360;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;

                Label l1 = new Label { Text = "Mã biểu giá *", Location = new Point(20, 24), AutoSize = true };
                TextBox tCode = new TextBox { Location = new Point(160, 20), Width = 280, Text = "BG-NEW-" + new Random().Next(100, 999) };

                Label l2 = new Label { Text = "Tên biểu giá *", Location = new Point(20, 64), AutoSize = true };
                TextBox tName = new TextBox { Location = new Point(160, 60), Width = 280, Text = "Biểu giá mới 2027" };

                Label l3 = new Label { Text = "Nhóm KH *", Location = new Point(20, 104), AutoSize = true };
                ComboBox cboType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(160, 100), Width = 280, DataSource = types, DisplayMember = "Name", ValueMember = "Id" };

                Label l4 = new Label { Text = "Đơn giá B1 (0-10m³)", Location = new Point(20, 144), AutoSize = true };
                NumericUpDown nP1 = new NumericUpDown { Location = new Point(160, 140), Width = 280, Maximum = 100000, Value = 5500, Increment = 500 };

                Label l5 = new Label { Text = "Đơn giá B2 (10-20m³)", Location = new Point(20, 184), AutoSize = true };
                NumericUpDown nP2 = new NumericUpDown { Location = new Point(160, 180), Width = 280, Maximum = 100000, Value = 6800, Increment = 500 };

                Label l6 = new Label { Text = "Đơn giá B3 (>20m³)", Location = new Point(20, 224), AutoSize = true };
                NumericUpDown nP3 = new NumericUpDown { Location = new Point(160, 220), Width = 280, Maximum = 100000, Value = 8200, Increment = 500 };

                Button btnSave = new Button { Text = "Lưu biểu giá", Location = new Point(310, 272), Width = 130 };
                UiTheme.StylePrimaryButton(btnSave);
                btnSave.Click += delegate
                {
                    try
                    {
                        WaterTariff tariff = new WaterTariff
                        {
                            TariffCode = tCode.Text,
                            TariffName = tName.Text,
                            CustomerTypeId = Convert.ToInt32(cboType.SelectedValue),
                            TaxRate = 0.05m,
                            EnvFeeRate = 0.10m,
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
                    catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi"); }
                };

                dlg.Controls.AddRange(new Control[] { l1, tCode, l2, tName, l3, cboType, l4, nP1, l5, nP2, l6, nP3, btnSave });
                if (dlg.ShowDialog() == DialogResult.OK) LoadData();
            }
        }
    }
}
