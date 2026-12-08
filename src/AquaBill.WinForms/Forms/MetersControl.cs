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
    public class MetersControl : UserControl
    {
        private DataGridView grid;
        private TextBox txtSearch;
        private ComboBox cboStatus;
        private List<WaterMeter> allMeters = new List<WaterMeter>();

        public MetersControl()
        {
            BackColor = UiTheme.Background;
            DoubleBuffered = true;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Quản lý  /  Đồng hồ nước",
                "Quản lý đồng hồ nước",
                "Quản lý thiết bị đo nước gắn cho khách hàng và thay thế đồng hồ định kỳ giữ nguyên lịch sử.");

            ErpCard toolbar = new ErpCard { Dock = DockStyle.Top };
            Panel spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };
            FlowLayoutPanel flow = UiTheme.CreateToolbarFlow(toolbar);

            txtSearch = new TextBox();
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã đồng hồ, khách hàng...");
            txtSearch.TextChanged += delegate { BindGrid(); };
            ErpCard searchWrap = UiTheme.CreateInputWrapper(txtSearch, 220, new Padding(0, 2, 8, 2));

            cboStatus = new ComboBox();
            cboStatus.Items.AddRange(new object[] {
                new UiTheme.UiOption("all", "Tất cả trạng thái"),
                new UiTheme.UiOption("active", "Đang hoạt động"),
                new UiTheme.UiOption("broken", "Hư hỏng"),
                new UiTheme.UiOption("replaced", "Đã thay thế")
            });
            cboStatus.SelectedIndex = 0;
            cboStatus.SelectedIndexChanged += delegate { BindGrid(); };
            ErpCard statusWrap = UiTheme.CreateComboWrapper(cboStatus, 165, new Padding(0, 2, 8, 2));

            ErpButton btnAdd = new ErpButton { Text = "Gắn mới", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Plus, Width = 114, Margin = new Padding(0, 2, 8, 2) };
            btnAdd.Enabled = AuthService.HasRole("admin", "staff");
            btnAdd.Click += delegate { OpenCreateDialog(); };

            ErpButton btnEdit = new ErpButton { Text = "Chỉnh sửa", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Edit, Width = 114, Margin = new Padding(0, 2, 8, 2) };
            btnEdit.Enabled = AuthService.HasRole("admin", "staff");
            btnEdit.Click += delegate { OpenEditDialog(); };

            ErpButton btnReplace = new ErpButton { Text = "Thay đồng hồ", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Gauge, Width = 134, Margin = new Padding(0, 2, 8, 2) };
            btnReplace.Enabled = AuthService.HasRole("admin", "staff");
            btnReplace.Click += delegate { OpenReplaceDialog(); };

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Width = 104, Margin = new Padding(0, 2, 4, 2) };
            btnRefresh.Click += delegate { LoadData(); };

            flow.Controls.AddRange(new Control[] { searchWrap, statusWrap, btnAdd, btnEdit, btnReplace, btnRefresh });
            UiTheme.RegisterFlexToolbarControl(toolbar, flow, searchWrap, 220, 440);

            grid = new DataGridView();
            UiTheme.StyleGrid(grid);
            ErpCard gridCard = UiTheme.WrapGridInCard(grid);

            Controls.Add(gridCard);
            Controls.Add(spacer);
            Controls.Add(toolbar);
            Controls.Add(header);
        }

        private void LoadData()
        {
            UiTheme.RunAsync(
                this,
                delegate { return AppRepositories.GetWaterMeters(); },
                delegate(List<WaterMeter> data)
                {
                    allMeters = data;
                    BindGrid();
                },
                delegate(Exception ex)
                {
                    UiTheme.ShowMessage("Lỗi tải danh sách đồng hồ: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private void BindGrid()
        {
            string q = (txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            string st = UiTheme.GetOptionValue(cboStatus, "all");
            List<WaterMeter> filtered = allMeters.Where(m =>
                (string.IsNullOrEmpty(q) || m.MeterCode.ToLowerInvariant().Contains(q) || m.CustomerName.ToLowerInvariant().Contains(q)) &&
                (st == "all" || m.Status == st)
            ).ToList();

            grid.Rows.Clear();
            grid.Columns.Clear();
            grid.Columns.Add("Id", "ID");
            grid.Columns["Id"].Visible = false;
            grid.Columns.Add("Code", "Mã ĐH");
            grid.Columns.Add("Serial", "Số sê-ri");
            grid.Columns.Add("Customer", "Khách hàng");
            grid.Columns.Add("Init", "Chỉ số đầu");
            grid.Columns.Add("Last", "Chỉ số mới nhất");
            grid.Columns.Add("Status", "Trạng thái");
            grid.Columns.Add("Note", "Ghi chú");
            UiTheme.SetGridCol(grid, "Code", 74f, 72);
            UiTheme.SetGridCol(grid, "Serial", 118f, 108);
            UiTheme.SetGridCol(grid, "Customer", 145f, 128);
            UiTheme.SetGridCol(grid, "Init", 78f, 74);
            UiTheme.SetGridCol(grid, "Last", 92f, 88);
            UiTheme.SetGridCol(grid, "Status", 114f, 108);
            UiTheme.SetGridCol(grid, "Note", 160f, 130);
            grid.Columns["Init"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["Last"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            foreach (WaterMeter m in filtered)
            {
                grid.Rows.Add(m.Id, m.MeterCode, m.SerialNumber, m.CustomerName, m.InitialReading, m.LastReading, UiTheme.TranslateMeterStatus(m.Status), m.Note);
            }
        }

        private void OpenCreateDialog()
        {
            List<Customer> customers;
            try
            {
                customers = AppRepositories.GetCustomers().Where(c => c.Status == "active").ToList();
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi tải danh sách khách hàng: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (customers.Count == 0)
            {
                UiTheme.ShowMessage("Chưa có khách hàng đang hoạt động để gắn đồng hồ.", "AquaBill");
                return;
            }

            using (Form dlg = new Form())
            {
                dlg.Text = "Gắn đồng hồ nước mới";
                dlg.Width = 480;
                dlg.Height = 325;
                UiTheme.StyleModalDialog(dlg);

                Label l1 = new Label { Text = "Mã đồng hồ *", Location = new Point(20, 24), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tCode = new TextBox { Location = new Point(175, 20), Width = 265, Text = "DH-" + new Random().Next(1100, 9999), BorderStyle = BorderStyle.FixedSingle };

                Label l2 = new Label { Text = "Số sê-ri *", Location = new Point(20, 64), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tSerial = new TextBox { Location = new Point(175, 60), Width = 265, Text = "SN-VN-" + new Random().Next(1000, 9999), BorderStyle = BorderStyle.FixedSingle };

                Label l3 = new Label { Text = "Khách hàng *", Location = new Point(20, 104), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboCust = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(175, 100), Width = 265, DataSource = customers, DisplayMember = "FullName", ValueMember = "Id" };

                Label l4 = new Label { Text = "Chỉ số ban đầu", Location = new Point(20, 144), AutoSize = true, Font = UiTheme.FontBold };
                NumericUpDown numInit = new NumericUpDown { Location = new Point(175, 140), Width = 265, Maximum = 999999, DecimalPlaces = 2 };

                Label l5 = new Label { Text = "Ghi chú", Location = new Point(20, 184), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tNote = new TextBox { Location = new Point(175, 180), Width = 265, BorderStyle = BorderStyle.FixedSingle };

                ErpButton btnSave = new ErpButton { Text = "Lưu đồng hồ", Kind = ErpButtonKind.Primary, Width = 140 };
                UiTheme.AlignBottomRight(dlg, btnSave, 224, 24);
                btnSave.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(tCode.Text) || string.IsNullOrWhiteSpace(tSerial.Text) || cboCust.SelectedValue == null)
                    {
                        UiTheme.ShowMessage("Vui lòng nhập đầy đủ mã đồng hồ, số sê-ri và khách hàng.", "Lỗi nhập liệu");
                        return;
                    }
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
                    catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Lỗi"); }
                };

                dlg.Controls.AddRange(new Control[] { l1, tCode, l2, tSerial, l3, cboCust, l4, numInit, l5, tNote, btnSave });
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    UiTheme.ShowMessage("Đã gắn đồng hồ mới thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
            }
        }

        private void OpenEditDialog()
        {
            if (grid.SelectedRows.Count == 0) { UiTheme.ShowMessage("Vui lòng chọn đồng hồ cần sửa.", "AquaBill"); return; }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            WaterMeter existing = allMeters.FirstOrDefault(m => m.Id == id);
            if (existing == null) return;

            List<Customer> customers;
            try
            {
                customers = AppRepositories.GetCustomers();
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi tải danh sách khách hàng: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (customers.Count == 0) { UiTheme.ShowMessage("Chưa có dữ liệu khách hàng.", "AquaBill"); return; }

            using (Form dlg = new Form())
            {
                dlg.Text = "Cập nhật đồng hồ " + existing.MeterCode;
                dlg.Width = 470;
                dlg.Height = 265;
                UiTheme.StyleModalDialog(dlg);

                Label l1 = new Label { Text = "Khách hàng", Location = new Point(20, 24), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboCust = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(160, 20), Width = 270, DataSource = customers, DisplayMember = "FullName", ValueMember = "Id" };
                cboCust.SelectedValue = existing.CustomerId;

                Label l2 = new Label { Text = "Trạng thái", Location = new Point(20, 64), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboStatusDlg = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(160, 60), Width = 270 };
                cboStatusDlg.Items.AddRange(new object[] {
                    new UiTheme.UiOption("active", "Đang hoạt động"),
                    new UiTheme.UiOption("broken", "Hư hỏng"),
                    new UiTheme.UiOption("replaced", "Đã thay thế")
                });
                UiTheme.SelectOptionByValue(cboStatusDlg, existing.Status);

                Label l3 = new Label { Text = "Ghi chú", Location = new Point(20, 104), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tNote = new TextBox { Location = new Point(160, 100), Width = 270, Text = existing.Note, BorderStyle = BorderStyle.FixedSingle };

                ErpButton btnSave = new ErpButton { Text = "Lưu thay đổi", Kind = ErpButtonKind.Primary, Width = 140 };
                UiTheme.AlignBottomRight(dlg, btnSave, 154, 24);
                btnSave.Click += delegate
                {
                    try
                    {
                        AppRepositories.SaveWaterMeter(new WaterMeter
                        {
                            Id = existing.Id,
                            CustomerId = Convert.ToInt32(cboCust.SelectedValue),
                            InstalledAt = existing.InstalledAt,
                            Status = UiTheme.GetOptionValue(cboStatusDlg, "active"),
                            Note = tNote.Text
                        }, false);
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Lỗi"); }
                };

                dlg.Controls.AddRange(new Control[] { l1, cboCust, l2, cboStatusDlg, l3, tNote, btnSave });
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    UiTheme.ShowMessage("Cập nhật đồng hồ thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
            }
        }

        private void OpenReplaceDialog()
        {
            if (grid.SelectedRows.Count == 0) { UiTheme.ShowMessage("Chọn đồng hồ cần thay thế trong danh sách."); return; }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            WaterMeter oldMeter = allMeters.FirstOrDefault(m => m.Id == id);
            if (oldMeter == null || oldMeter.Status == "replaced") { UiTheme.ShowMessage("Đồng hồ này đã được thay thế trước đó."); return; }

            using (Form dlg = new Form())
            {
                dlg.Text = "Thay thế đồng hồ " + oldMeter.MeterCode;
                dlg.Width = 490;
                dlg.Height = 315;
                UiTheme.StyleModalDialog(dlg);

                Label l1 = new Label { Text = "Mã ĐH mới *", Location = new Point(20, 24), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tCode = new TextBox { Location = new Point(190, 20), Width = 260, Text = oldMeter.MeterCode + "-R", BorderStyle = BorderStyle.FixedSingle };

                Label l2 = new Label { Text = "Số sê-ri mới *", Location = new Point(20, 64), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tSerial = new TextBox { Location = new Point(190, 60), Width = 260, Text = "SN-REP-" + new Random().Next(100, 999), BorderStyle = BorderStyle.FixedSingle };

                Label l3 = new Label { Text = "Chỉ số chốt ĐH cũ", Location = new Point(20, 104), AutoSize = true, Font = UiTheme.FontBold };
                NumericUpDown numOldFinal = new NumericUpDown { Location = new Point(190, 100), Width = 260, Maximum = 999999, DecimalPlaces = 2, Value = oldMeter.LastReading };

                Label l4 = new Label { Text = "Chỉ số đầu ĐH mới", Location = new Point(20, 144), AutoSize = true, Font = UiTheme.FontBold };
                NumericUpDown numNewInit = new NumericUpDown { Location = new Point(190, 140), Width = 260, Maximum = 999999, DecimalPlaces = 2, Value = 0 };

                Label l5 = new Label { Text = "Lý do thay", Location = new Point(20, 184), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tReason = new TextBox { Location = new Point(190, 180), Width = 260, Text = "Thay mới định kỳ / hỏng hóc", BorderStyle = BorderStyle.FixedSingle };

                ErpButton btnConfirm = new ErpButton { Text = "Xác nhận thay", Kind = ErpButtonKind.Primary, Width = 148 };
                UiTheme.AlignBottomRight(dlg, btnConfirm, 224, 24);
                btnConfirm.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(tCode.Text) || string.IsNullOrWhiteSpace(tSerial.Text))
                    {
                        UiTheme.ShowMessage("Vui lòng nhập mã đồng hồ mới và số sê-ri mới.", "Lỗi nhập liệu");
                        return;
                    }
                    btnConfirm.Enabled = false;
                    try
                    {
                        int? uid = AuthService.CurrentUser != null ? (int?)AuthService.CurrentUser.Id : null;
                        AppRepositories.ReplaceWaterMeter(oldMeter.Id, tCode.Text, tSerial.Text, numOldFinal.Value, numNewInit.Value, tReason.Text, uid);
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Lỗi"); }
                    finally
                    {
                        if (!dlg.IsDisposed) btnConfirm.Enabled = true;
                    }
                };

                dlg.Controls.AddRange(new Control[] { l1, tCode, l2, tSerial, l3, numOldFinal, l4, numNewInit, l5, tReason, btnConfirm });
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    UiTheme.ShowMessage("Đã thay thế đồng hồ thành công! Sản lượng chưa lập HĐ của đồng hồ cũ đã được ghi nhận để cộng dồn vào kỳ ghi kế tiếp.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
            }
        }
    }
}
