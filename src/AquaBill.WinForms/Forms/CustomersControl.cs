using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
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
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            Panel header = UiTheme.CreateHeaderBanner("Quản lý khách hàng", "Quản lý hồ sơ hộ dân, đơn vị kinh doanh, sản xuất và cơ quan hành chính.");

            Panel toolbar = new Panel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 46;

            txtSearch = new TextBox();
            txtSearch.Width = 260;
            txtSearch.Location = new Point(0, 8);
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã KH, tên hoặc SĐT...");
            txtSearch.TextChanged += delegate { BindGrid(); };

            cboStatus = new ComboBox();
            cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            cboStatus.Location = new Point(272, 8);
            cboStatus.Width = 150;
            cboStatus.Items.AddRange(new object[] { "Tất cả trạng thái", "active", "inactive" });
            cboStatus.SelectedIndex = 0;
            cboStatus.SelectedIndexChanged += delegate { BindGrid(); };

            Button btnAdd = new Button();
            btnAdd.Text = "+ Thêm khách hàng";
            btnAdd.Width = 148;
            btnAdd.Location = new Point(436, 5);
            UiTheme.StylePrimaryButton(btnAdd);
            btnAdd.Enabled = AuthService.HasRole("admin", "staff");
            btnAdd.Click += delegate { OpenDialog(null); };

            Button btnEdit = new Button();
            btnEdit.Text = "Sửa";
            btnEdit.Width = 76;
            btnEdit.Location = new Point(592, 5);
            UiTheme.StyleSecondaryButton(btnEdit);
            btnEdit.Enabled = AuthService.HasRole("admin", "staff");
            btnEdit.Click += delegate
            {
                Customer sel = GetSelected();
                if (sel != null) OpenDialog(sel);
            };

            Button btnToggle = new Button();
            btnToggle.Text = "Khóa / Mở khóa";
            btnToggle.Width = 122;
            btnToggle.Location = new Point(676, 5);
            UiTheme.StyleSecondaryButton(btnToggle);
            btnToggle.Enabled = AuthService.HasRole("admin", "staff");
            btnToggle.Click += OnToggleClick;

            toolbar.Controls.AddRange(new Control[] { txtSearch, cboStatus, btnAdd, btnEdit, btnToggle });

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
                allItems = AppRepositories.GetCustomers();
                BindGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải danh sách khách hàng: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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
            List<CustomerType> types = AppRepositories.GetCustomerTypes();

            using (Form dlg = new Form())
            {
                dlg.Text = isNew ? "Thêm khách hàng mới" : "Cập nhật khách hàng " + existing.CustomerCode;
                dlg.Width = 460;
                dlg.Height = 400;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;

                TextBox tCode = AddField(dlg, "Mã khách hàng *", 20, isNew ? "KH-" + new Random().Next(100, 999) : existing.CustomerCode);
                tCode.ReadOnly = !isNew;
                TextBox tName = AddField(dlg, "Tên khách hàng *", 74, isNew ? "" : existing.FullName);
                TextBox tPhone = AddField(dlg, "Số điện thoại *", 128, isNew ? "" : existing.Phone);
                TextBox tEmail = AddField(dlg, "Email", 182, isNew ? "" : existing.Email);
                TextBox tAddr = AddField(dlg, "Địa chỉ *", 236, isNew ? "" : existing.Address);

                Label lblType = new Label();
                lblType.Text = "Nhóm khách hàng";
                lblType.Location = new Point(20, 290);
                lblType.AutoSize = true;
                ComboBox cboType = new ComboBox();
                cboType.DropDownStyle = ComboBoxStyle.DropDownList;
                cboType.Location = new Point(150, 286);
                cboType.Width = 270;
                cboType.DataSource = types;
                cboType.DisplayMember = "Name";
                cboType.ValueMember = "Id";
                if (!isNew) cboType.SelectedValue = existing.CustomerTypeId;

                Button btnSave = new Button();
                btnSave.Text = "Lưu thông tin";
                btnSave.Location = new Point(300, 324);
                btnSave.Width = 120;
                UiTheme.StylePrimaryButton(btnSave);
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
                        AppRepositories.LogActivity(AuthService.CurrentUser.FullName, (isNew ? "Thêm KH " : "Cập nhật KH ") + model.CustomerCode, "customer", null);
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };

                dlg.Controls.AddRange(new Control[] { lblType, cboType, btnSave });
                if (dlg.ShowDialog() == DialogResult.OK) LoadData();
            }
        }

        private TextBox AddField(Form dlg, string label, int y, string val)
        {
            Label lbl = new Label();
            lbl.Text = label;
            lbl.Location = new Point(20, y + 4);
            lbl.AutoSize = true;

            TextBox txt = new TextBox();
            txt.Location = new Point(150, y);
            txt.Width = 270;
            txt.Text = val ?? string.Empty;

            dlg.Controls.Add(lbl);
            dlg.Controls.Add(txt);
            return txt;
        }
    }
}
