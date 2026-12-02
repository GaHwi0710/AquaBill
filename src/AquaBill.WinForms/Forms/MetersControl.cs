using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class MetersControl : UserControl
    {
        private DataGridView grid;
        private TextBox txtSearch;
        private List<WaterMeter> allMeters = new List<WaterMeter>();

        public MetersControl()
        {
            BackColor = UiTheme.Background;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            Panel header = UiTheme.CreateHeaderBanner("Quản lý đồng hồ nước", "Quản lý thiết bị đo nước gắn cho khách hàng và hỗ trợ thay đồng hồ định kỳ giữ nguyên lịch sử.");

            Panel toolbar = new Panel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 46;

            txtSearch = new TextBox();
            txtSearch.Width = 260;
            txtSearch.Location = new Point(0, 8);
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã đồng hồ, khách hàng...");
            txtSearch.TextChanged += delegate { BindGrid(); };

            Button btnAdd = new Button();
            btnAdd.Text = "+ Gắn đồng hồ mới";
            btnAdd.Width = 150;
            btnAdd.Location = new Point(272, 5);
            UiTheme.StylePrimaryButton(btnAdd);
            btnAdd.Enabled = AuthService.HasRole("admin", "staff");
            btnAdd.Click += delegate { OpenCreateDialog(); };

            Button btnEdit = new Button();
            btnEdit.Text = "Sửa";
            btnEdit.Width = 76;
            btnEdit.Location = new Point(432, 5);
            UiTheme.StyleSecondaryButton(btnEdit);
            btnEdit.Enabled = AuthService.HasRole("admin", "staff");
            btnEdit.Click += delegate { OpenEditDialog(); };

            Button btnReplace = new Button();
            btnReplace.Text = "Thay thế đồng hồ";
            btnReplace.Width = 150;
            btnReplace.Location = new Point(518, 5);
            UiTheme.StyleSecondaryButton(btnReplace);
            btnReplace.Enabled = AuthService.HasRole("admin", "staff");
            btnReplace.Click += delegate { OpenReplaceDialog(); };

            toolbar.Controls.AddRange(new Control[] { txtSearch, btnAdd, btnEdit, btnReplace });

            grid = new DataGridView();
            grid.Dock = DockStyle.Fill;
            UiTheme.StyleGrid(grid);

            Controls.Add(grid);
            Controls.Add(toolbar);
            Controls.Add(header);
        }

        private void LoadData()
        {
            try
            {
                allMeters = AppRepositories.GetWaterMeters();
                BindGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải danh sách đồng hồ: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BindGrid()
        {
            string q = (txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            List<WaterMeter> filtered = allMeters.Where(m =>
                string.IsNullOrEmpty(q) || m.MeterCode.ToLowerInvariant().Contains(q) || m.CustomerName.ToLowerInvariant().Contains(q)
            ).ToList();

            grid.Rows.Clear();
            grid.Columns.Clear();
            grid.Columns.Add("Id", "ID");
            grid.Columns["Id"].Visible = false;
            grid.Columns.Add("Code", "Mã ĐH");
            grid.Columns.Add("Serial", "Số Serial");
            grid.Columns.Add("Customer", "Khách hàng");
            grid.Columns.Add("Init", "Chỉ số đầu");
            grid.Columns.Add("Last", "Chỉ số mới nhất");
            grid.Columns.Add("Status", "Trạng thái");
            grid.Columns.Add("Note", "Ghi chú");

            foreach (WaterMeter m in filtered)
            {
                grid.Rows.Add(m.Id, m.MeterCode, m.SerialNumber, m.CustomerName, m.InitialReading, m.LastReading, m.Status, m.Note);
            }
        }

        private void OpenCreateDialog()
        {
            List<Customer> customers = AppRepositories.GetCustomers().Where(c => c.Status == "active").ToList();
            using (Form dlg = new Form())
            {
                dlg.Text = "Gắn đồng hồ nước mới";
                dlg.Width = 440;
                dlg.Height = 320;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;

                Label l1 = new Label { Text = "Mã đồng hồ *", Location = new Point(20, 24), AutoSize = true };
                TextBox tCode = new TextBox { Location = new Point(150, 20), Width = 240, Text = "DH-" + new Random().Next(1100, 9999) };

                Label l2 = new Label { Text = "Số Serial *", Location = new Point(20, 64), AutoSize = true };
                TextBox tSerial = new TextBox { Location = new Point(150, 60), Width = 240, Text = "SN-VN-" + new Random().Next(1000, 9999) };

                Label l3 = new Label { Text = "Khách hàng *", Location = new Point(20, 104), AutoSize = true };
                ComboBox cboCust = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(150, 100), Width = 240, DataSource = customers, DisplayMember = "FullName", ValueMember = "Id" };

                Label l4 = new Label { Text = "Chỉ số ban đầu", Location = new Point(20, 144), AutoSize = true };
                NumericUpDown numInit = new NumericUpDown { Location = new Point(150, 140), Width = 240, Maximum = 999999, DecimalPlaces = 0 };

                Label l5 = new Label { Text = "Ghi chú", Location = new Point(20, 184), AutoSize = true };
                TextBox tNote = new TextBox { Location = new Point(150, 180), Width = 240 };

                Button btnSave = new Button { Text = "Lưu đồng hồ", Location = new Point(270, 224), Width = 120 };
                UiTheme.StylePrimaryButton(btnSave);
                btnSave.Click += delegate
                {
                    try
                    {
                        AppRepositories.SaveWaterMeter(new WaterMeter
                        {
                            MeterCode = tCode.Text,
                            SerialNumber = tSerial.Text,
                            CustomerId = Convert.ToInt32(cboCust.SelectedValue),
                            InstalledAt = DateTime.Today,
                            InitialReading = numInit.Value,
                            Status = "active",
                            Note = tNote.Text
                        }, true);
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi"); }
                };

                dlg.Controls.AddRange(new Control[] { l1, tCode, l2, tSerial, l3, cboCust, l4, numInit, l5, tNote, btnSave });
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    MessageBox.Show("Đã gắn đồng hồ mới thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
            }
        }

        private void OpenEditDialog()
        {
            if (grid.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn đồng hồ cần sửa.", "AquaBill");
                return;
            }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            WaterMeter existing = allMeters.FirstOrDefault(m => m.Id == id);
            if (existing == null) return;

            List<Customer> customers = AppRepositories.GetCustomers();
            using (Form dlg = new Form())
            {
                dlg.Text = "Cập nhật đồng hồ " + existing.MeterCode;
                dlg.Width = 440;
                dlg.Height = 290;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;

                Label l1 = new Label { Text = "Khách hàng", Location = new Point(20, 24), AutoSize = true };
                ComboBox cboCust = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(150, 20), Width = 240, DataSource = customers, DisplayMember = "FullName", ValueMember = "Id" };
                cboCust.SelectedValue = existing.CustomerId;

                Label l2 = new Label { Text = "Trạng thái", Location = new Point(20, 64), AutoSize = true };
                ComboBox cboStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(150, 60), Width = 240 };
                cboStatus.Items.AddRange(new object[] { "active", "broken", "replaced" });
                cboStatus.SelectedItem = existing.Status;

                Label l3 = new Label { Text = "Ghi chú", Location = new Point(20, 104), AutoSize = true };
                TextBox tNote = new TextBox { Location = new Point(150, 100), Width = 240, Text = existing.Note };

                Button btnSave = new Button { Text = "Lưu thay đổi", Location = new Point(270, 160), Width = 120 };
                UiTheme.StylePrimaryButton(btnSave);
                btnSave.Click += delegate
                {
                    try
                    {
                        AppRepositories.SaveWaterMeter(new WaterMeter
                        {
                            Id = existing.Id,
                            CustomerId = Convert.ToInt32(cboCust.SelectedValue),
                            InstalledAt = existing.InstalledAt,
                            Status = Convert.ToString(cboStatus.SelectedItem),
                            Note = tNote.Text
                        }, false);
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi"); }
                };

                dlg.Controls.AddRange(new Control[] { l1, cboCust, l2, cboStatus, l3, tNote, btnSave });
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    MessageBox.Show("Cập nhật đồng hồ thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
            }
        }

        private void OpenReplaceDialog()
        {
            if (grid.SelectedRows.Count == 0)
            {
                MessageBox.Show("Chọn đồng hồ cần thay thế trong danh sách.");
                return;
            }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            WaterMeter oldMeter = allMeters.FirstOrDefault(m => m.Id == id);
            if (oldMeter == null || oldMeter.Status == "replaced")
            {
                MessageBox.Show("Đồng hồ này đã được thay thế trước đó.");
                return;
            }

            using (Form dlg = new Form())
            {
                dlg.Text = "Thay thế đồng hồ " + oldMeter.MeterCode;
                dlg.Width = 450;
                dlg.Height = 320;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;

                Label l1 = new Label { Text = "Mã ĐH mới *", Location = new Point(20, 24), AutoSize = true };
                TextBox tCode = new TextBox { Location = new Point(170, 20), Width = 230, Text = oldMeter.MeterCode + "-R" };

                Label l2 = new Label { Text = "Serial mới *", Location = new Point(20, 64), AutoSize = true };
                TextBox tSerial = new TextBox { Location = new Point(170, 60), Width = 230, Text = "SN-REP-" + new Random().Next(100, 999) };

                Label l3 = new Label { Text = "Chỉ số chốt ĐH cũ", Location = new Point(20, 104), AutoSize = true };
                NumericUpDown numOldFinal = new NumericUpDown { Location = new Point(170, 100), Width = 230, Maximum = 999999, Value = oldMeter.LastReading };

                Label l4 = new Label { Text = "Chỉ số đầu ĐH mới", Location = new Point(20, 144), AutoSize = true };
                NumericUpDown numNewInit = new NumericUpDown { Location = new Point(170, 140), Width = 230, Maximum = 999999, Value = 0 };

                Label l5 = new Label { Text = "Lý do thay", Location = new Point(20, 184), AutoSize = true };
                TextBox tReason = new TextBox { Location = new Point(170, 180), Width = 230, Text = "Thay mới định kỳ / hỏng hóc" };

                Button btnConfirm = new Button { Text = "Xác nhận thay", Location = new Point(270, 224), Width = 130 };
                UiTheme.StylePrimaryButton(btnConfirm);
                btnConfirm.Click += delegate
                {
                    try
                    {
                        AppRepositories.ReplaceWaterMeter(oldMeter.Id, tCode.Text, tSerial.Text, numOldFinal.Value, numNewInit.Value, tReason.Text, AuthService.CurrentUser.Id);
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi"); }
                };

                dlg.Controls.AddRange(new Control[] { l1, tCode, l2, tSerial, l3, numOldFinal, l4, numNewInit, l5, tReason, btnConfirm });
                if (dlg.ShowDialog() == DialogResult.OK) LoadData();
            }
        }
    }
}
