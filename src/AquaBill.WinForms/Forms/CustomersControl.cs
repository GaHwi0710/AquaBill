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
    public class CustomersControl : UserControl
    {
        private DataGridView grid;
        private TextBox txtSearch;
        private ComboBox cboStatus;
        private List<Customer> allItems = new List<Customer>();

        public CustomersControl()
        {
            BackColor = UiTheme.Background;
            DoubleBuffered = true;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Quản lý  /  Khách hàng",
                "Quản lý khách hàng",
                "Quản lý hồ sơ hộ dân, đơn vị kinh doanh, sản xuất và cơ quan hành chính.");

            ErpCard toolbar = new ErpCard { Dock = DockStyle.Top, Height = 56, Padding = new Padding(12, 10, 12, 10) };
            Panel spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };

            txtSearch = new TextBox { Width = 230, Location = new Point(12, 15), Font = UiTheme.FontBody, BorderStyle = BorderStyle.FixedSingle };
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã KH, tên hoặc SĐT...");
            txtSearch.TextChanged += delegate { BindGrid(); };

            cboStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(252, 14), Width = 140, Font = UiTheme.FontBody };
            cboStatus.Items.AddRange(new object[] { "Tất cả trạng thái", "active", "inactive" });
            cboStatus.SelectedIndex = 0;
            cboStatus.SelectedIndexChanged += delegate { BindGrid(); };

            ErpButton btnAdd = new ErpButton { Text = "Thêm mới", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Plus, Location = new Point(404, 10), Width = 118 };
            btnAdd.Enabled = AuthService.HasRole("admin", "staff");
            btnAdd.Click += delegate { OpenDialog(null); };

            ErpButton btnEdit = new ErpButton { Text = "Chỉnh sửa", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Edit, Location = new Point(530, 10), Width = 116 };
            btnEdit.Enabled = AuthService.HasRole("admin", "staff");
            btnEdit.Click += delegate
            {
                Customer sel = GetSelected();
                if (sel != null) OpenDialog(sel);
            };

            ErpButton btnToggle = new ErpButton { Text = "Khóa / Mở", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Shield, Location = new Point(654, 10), Width = 114 };
            btnToggle.Enabled = AuthService.HasRole("admin", "staff");
            btnToggle.Click += OnToggleClick;

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Location = new Point(776, 10), Width = 106 };
            btnRefresh.Click += delegate { LoadData(); };

            toolbar.Controls.AddRange(new Control[] { txtSearch, cboStatus, btnAdd, btnEdit, btnToggle, btnRefresh });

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
                delegate { return AppRepositories.GetCustomers(); },
                delegate(List<Customer> data)
                {
                    allItems = data;
                    BindGrid();
                },
                delegate(Exception ex)
                {
                    MessageBox.Show("Lỗi tải danh sách khách hàng: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private void BindGrid()
        {
            string q = (txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            string st = cboStatus.SelectedIndex <= 0 ? "all" : Convert.ToString(cboStatus.SelectedItem);

            List<Customer> filtered = allItems.Where(c =>
                (string.IsNullOrEmpty(q) || c.CustomerCode.ToLowerInvariant().Contains(q) || c.FullName.ToLowerInvariant().Contains(q) || c.Phone.Contains(q)) &&
                (st == "all" || c.Status == st)
            ).ToList();

            grid.Rows.Clear();
            grid.Columns.Clear();
            grid.Columns.Add("Id", "ID");
            grid.Columns["Id"].Visible = false;
            grid.Columns.Add("Code", "Mã KH");
            grid.Columns.Add("Name", "Họ tên / Đơn vị");
            grid.Columns.Add("Phone", "Điện thoại");
            grid.Columns.Add("Type", "Nhóm khách hàng");
            grid.Columns.Add("Address", "Địa chỉ");
            grid.Columns.Add("Status", "Trạng thái");

            grid.Columns["Code"].FillWeight = 68f;
            grid.Columns["Name"].FillWeight = 135f;
            grid.Columns["Phone"].FillWeight = 88f;
            grid.Columns["Type"].FillWeight = 115f;
            grid.Columns["Address"].FillWeight = 170f;
            grid.Columns["Status"].FillWeight = 68f;

            foreach (Customer c in filtered)
            {
                grid.Rows.Add(c.Id, c.CustomerCode, c.FullName, c.Phone, c.CustomerTypeName, c.Address, c.Status);
            }
        }

        private Customer GetSelected()
        {
            if (grid.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một khách hàng trong bảng.", "AquaBill");
                return null;
            }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            return allItems.FirstOrDefault(x => x.Id == id);
        }

        private void OnToggleClick(object sender, EventArgs e)
        {
            Customer sel = GetSelected();
            if (sel == null) return;
            try
            {
                string next = sel.Status == "active" ? "inactive" : "active";
                AppRepositories.ToggleCustomerStatus(sel.Id, next);
                string actor = AuthService.CurrentUser != null ? AuthService.CurrentUser.FullName : "Hệ thống";
                AppRepositories.LogActivity(actor, "Đổi trạng thái KH " + sel.CustomerCode + " -> " + next, "customer", sel.Id);
                MessageBox.Show("Đã cập nhật trạng thái khách hàng " + sel.CustomerCode + ".", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể cập nhật trạng thái: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenDialog(Customer existing)
        {
            bool isNew = existing == null;
            List<CustomerType> types;
            try
            {
                types = AppRepositories.GetCustomerTypes();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải nhóm khách hàng: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (types.Count == 0)
            {
                MessageBox.Show("Chưa có nhóm khách hàng nào.", "AquaBill");
                return;
            }

            using (Form dlg = new Form())
            {
                dlg.Text = isNew ? "Thêm khách hàng mới" : "Cập nhật khách hàng " + existing.CustomerCode;
                dlg.Width = 460;
                dlg.Height = 395;
                UiTheme.StyleModalDialog(dlg);

                TextBox tCode = AddField(dlg, "Mã khách hàng *", 20, isNew ? "KH-" + new Random().Next(100, 999) : existing.CustomerCode);
                tCode.ReadOnly = !isNew;
                TextBox tName = AddField(dlg, "Tên khách hàng *", 70, isNew ? "" : existing.FullName);
                TextBox tPhone = AddField(dlg, "Số điện thoại *", 120, isNew ? "" : existing.Phone);
                TextBox tEmail = AddField(dlg, "Email", 170, isNew ? "" : existing.Email);
                TextBox tAddr = AddField(dlg, "Địa chỉ *", 220, isNew ? "" : existing.Address);

                Label lblType = new Label { Text = "Nhóm khách hàng", Location = new Point(20, 274), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(150, 270), Width = 274, DataSource = types, DisplayMember = "Name", ValueMember = "Id" };
                if (!isNew) cboType.SelectedValue = existing.CustomerTypeId;

                ErpButton btnSave = new ErpButton { Text = "Lưu thông tin", Kind = ErpButtonKind.Primary, Location = new Point(294, 314), Width = 130 };
                btnSave.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(tCode.Text) || string.IsNullOrWhiteSpace(tName.Text) || string.IsNullOrWhiteSpace(tPhone.Text) || string.IsNullOrWhiteSpace(tAddr.Text))
                    {
                        MessageBox.Show("Vui lòng điền đầy đủ các trường bắt buộc (*).", "Lỗi nhập liệu");
                        return;
                    }
                    try
                    {
                        Customer model = new Customer
                        {
                            Id = isNew ? 0 : existing.Id,
                            CustomerCode = tCode.Text,
                            FullName = tName.Text,
                            Phone = tPhone.Text,
                            Email = tEmail.Text,
                            Address = tAddr.Text,
                            CustomerTypeId = Convert.ToInt32(cboType.SelectedValue),
                            RegisteredAt = isNew ? DateTime.Today : existing.RegisteredAt,
                            Status = isNew ? "active" : existing.Status
                        };
                        AppRepositories.SaveCustomer(model, isNew);
                        string actor = AuthService.CurrentUser != null ? AuthService.CurrentUser.FullName : "Hệ thống";
                        AppRepositories.LogActivity(actor, (isNew ? "Thêm KH " : "Cập nhật KH ") + model.CustomerCode, "customer", null);
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { MessageBox.Show(ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };

                dlg.Controls.AddRange(new Control[] { lblType, cboType, btnSave });
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    MessageBox.Show("Đã lưu khách hàng thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
            }
        }

        private TextBox AddField(Form dlg, string label, int y, string val)
        {
            Label lbl = new Label { Text = label, Location = new Point(20, y + 4), AutoSize = true, Font = UiTheme.FontBold };
            TextBox txt = new TextBox { Location = new Point(150, y), Width = 274, Text = val ?? string.Empty, BorderStyle = BorderStyle.FixedSingle };
            dlg.Controls.Add(lbl);
            dlg.Controls.Add(txt);
            return txt;
        }
    }
}
