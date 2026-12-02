using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class ReadingsControl : UserControl
    {
        private DataGridView grid;
        private TextBox txtSearch;
        private List<MeterReading> allReadings = new List<MeterReading>();

        public ReadingsControl()
        {
            BackColor = UiTheme.Background;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            Panel header = UiTheme.CreateHeaderBanner("Ghi nhận chỉ số nước", "Ghi chỉ số theo kỳ, hỗ trợ trường hợp bình thường / quay vòng / thay thế và chống ghi trùng.");

            Panel toolbar = new Panel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 46;

            txtSearch = new TextBox { Width = 260, Location = new Point(0, 8) };
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã đồng hồ, khách hàng...");
            txtSearch.TextChanged += delegate { BindGrid(); };

            Button btnAdd = new Button { Text = "+ Ghi chỉ số mới", Width = 150, Location = new Point(272, 5) };
            UiTheme.StylePrimaryButton(btnAdd);
            btnAdd.Enabled = AuthService.HasRole("admin", "staff", "reader");
            btnAdd.Click += delegate { OpenRecordDialog(); };

            Button btnDelete = new Button { Text = "Xóa bản ghi", Width = 115, Location = new Point(432, 5) };
            UiTheme.StyleDangerButton(btnDelete);
            btnDelete.Enabled = AuthService.HasRole("admin", "staff", "reader");
            btnDelete.Click += OnDeleteClick;

            toolbar.Controls.AddRange(new Control[] { txtSearch, btnAdd, btnDelete });

            grid = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleGrid(grid);

            Controls.Add(grid);
            Controls.Add(toolbar);
            Controls.Add(header);
        }

        private void LoadData()
        {
            try
            {
                allReadings = AppRepositories.GetReadings();
                BindGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải danh sách chỉ số: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BindGrid()
        {
            string q = (txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            List<MeterReading> filtered = allReadings.Where(r =>
                string.IsNullOrEmpty(q) || r.MeterCode.ToLowerInvariant().Contains(q) || r.CustomerName.ToLowerInvariant().Contains(q)
            ).ToList();

            grid.Rows.Clear();
            grid.Columns.Clear();
            grid.Columns.Add("Id", "ID");
            grid.Columns["Id"].Visible = false;
            grid.Columns.Add("Period", "Kỳ ghi");
            grid.Columns.Add("Meter", "Mã ĐH");
            grid.Columns.Add("Customer", "Khách hàng");
            grid.Columns.Add("Prev", "Đầu kỳ");
            grid.Columns.Add("Curr", "Cuối kỳ");
            grid.Columns.Add("Cons", "Tiêu thụ (m³)");
            grid.Columns.Add("Type", "Loại ghi");
            grid.Columns.Add("Invoiced", "Hóa đơn");

            foreach (MeterReading r in filtered)
            {
                grid.Rows.Add(r.Id, r.Period, r.MeterCode, r.CustomerName, r.PreviousReading, r.CurrentReading, r.Consumption, r.ReadingType, r.Invoiced ? "Đã lập HĐ" : "Chờ lập HĐ");
            }
        }

        private void OnDeleteClick(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn bản ghi chỉ số cần xóa.", "AquaBill");
                return;
            }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            if (MessageBox.Show("Xác nhận xóa bản ghi chỉ số này?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
            try
            {
                AppRepositories.DeleteReading(id);
                MessageBox.Show("Đã xóa bản ghi chỉ số thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Không thể xóa", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OpenRecordDialog()
        {
            List<WaterMeter> meters = AppRepositories.GetWaterMeters().Where(m => m.Status == "active").ToList();
            List<string> periods = AppRepositories.GetBillingPeriodCodes();

            using (Form dlg = new Form())
            {
                dlg.Text = "Ghi nhận chỉ số nước theo kỳ";
                dlg.Width = 460;
                dlg.Height = 380;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;

                Label l1 = new Label { Text = "Kỳ ghi (MM/yyyy)", Location = new Point(20, 24), AutoSize = true };
                ComboBox cboPeriod = new ComboBox { Location = new Point(170, 20), Width = 240 };
                cboPeriod.Items.AddRange(periods.ToArray());
                cboPeriod.Text = periods[0];

                Label l2 = new Label { Text = "Đồng hồ nước *", Location = new Point(20, 64), AutoSize = true };
                ComboBox cboMeter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(170, 60), Width = 240, DataSource = meters, DisplayMember = "MeterCode", ValueMember = "Id" };

                Label l3 = new Label { Text = "Chỉ số đầu kỳ", Location = new Point(20, 104), AutoSize = true };
                NumericUpDown numPrev = new NumericUpDown { Location = new Point(170, 100), Width = 240, Maximum = 999999 };

                Label l4 = new Label { Text = "Chỉ số cuối kỳ", Location = new Point(20, 144), AutoSize = true };
                NumericUpDown numCurr = new NumericUpDown { Location = new Point(170, 140), Width = 240, Maximum = 999999 };

                Label l5 = new Label { Text = "Loại ghi chỉ số", Location = new Point(20, 184), AutoSize = true };
                ComboBox cboType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(170, 180), Width = 240 };
                cboType.Items.AddRange(new object[] { "normal", "rollover", "replacement", "broken_estimate" });
                cboType.SelectedIndex = 0;

                Label l6 = new Label { Text = "Ngưỡng quay vòng", Location = new Point(20, 224), AutoSize = true };
                NumericUpDown numMax = new NumericUpDown { Location = new Point(170, 220), Width = 240, Maximum = 999999, Value = 10000 };

                cboMeter.SelectedIndexChanged += delegate
                {
                    WaterMeter m = cboMeter.SelectedItem as WaterMeter;
                    if (m != null)
                    {
                        numPrev.Value = m.LastReading;
                        numCurr.Value = m.LastReading;
                    }
                };
                if (meters.Count > 0)
                {
                    numPrev.Value = meters[0].LastReading;
                    numCurr.Value = meters[0].LastReading;
                }

                Button btnSave = new Button { Text = "Lưu chỉ số", Location = new Point(280, 280), Width = 130 };
                UiTheme.StylePrimaryButton(btnSave);
                btnSave.Click += delegate
                {
                    try
                    {
                        string rType = Convert.ToString(cboType.SelectedItem);
                        decimal? maxScale = rType == "rollover" ? (decimal?)numMax.Value : null;
                        AppRepositories.RecordReading(cboPeriod.Text, Convert.ToInt32(cboMeter.SelectedValue),
                            numPrev.Value, numCurr.Value, rType, maxScale, DateTime.Today, AuthService.CurrentUser.Id, "");
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi nhập chỉ số"); }
                };

                dlg.Controls.AddRange(new Control[] { l1, cboPeriod, l2, cboMeter, l3, numPrev, l4, numCurr, l5, cboType, l6, numMax, btnSave });
                if (dlg.ShowDialog() == DialogResult.OK) LoadData();
            }
        }
    }
}
