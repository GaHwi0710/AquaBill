using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class UsersControl : UserControl
    {
        private DataGridView grid;
        private TextBox txtSearch;
        private List<UserInfo> users = new List<UserInfo>();

        public UsersControl()
        {
            BackColor = UiTheme.Background;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            Panel header = UiTheme.CreateHeaderBanner("Quản lý người dùng & Phân quyền", "Tạo tài khoản, phân công 5 vai trò nghiệp vụ, khóa/mở khóa và đặt lại mật khẩu (PBKDF2).");

            Panel toolbar = new Panel { Dock = DockStyle.Top, Height = 46 };
            txtSearch = new TextBox { Width = 220, Location = new Point(0, 8) };
            UiTheme.SetPlaceholder(txtSearch, "Tìm tên đăng nhập, họ tên...");
            txtSearch.TextChanged += delegate { BindGrid(); };

            Button btnAdd = new Button { Text = "+ Tạo tài khoản", Width = 140, Location = new Point(232, 5) };
            UiTheme.StylePrimaryButton(btnAdd);
            btnAdd.Click += delegate { OpenCreateDialog(); };

            Button btnToggle = new Button { Text = "Khóa / Mở khóa", Width = 130, Location = new Point(382, 5) };
            UiTheme.StyleSecondaryButton(btnToggle);
            btnToggle.Click += OnToggleStatusClick;

            Button btnReset = new Button { Text = "Đặt lại mật khẩu", Width = 140, Location = new Point(522, 5) };
            UiTheme.StyleSecondaryButton(btnReset);
            btnReset.Click += OnResetPasswordClick;

            toolbar.Controls.AddRange(new Control[] { txtSearch, btnAdd, btnToggle, btnReset });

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
                users = AppRepositories.GetUsers();
                BindGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải danh sách người dùng: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BindGrid()
        {
            string q = (txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            List<UserInfo> filtered = users.Where(u =>
                string.IsNullOrEmpty(q) || u.Username.ToLowerInvariant().Contains(q) || u.FullName.ToLowerInvariant().Contains(q)
            ).ToList();

            grid.Rows.Clear();
            grid.Columns.Clear();
            grid.Columns.Add("Id", "ID");
            grid.Columns["Id"].Visible = false;
            grid.Columns.Add("Username", "Tên đăng nhập");
            grid.Columns.Add("FullName", "Họ và tên");
            grid.Columns.Add("Email", "Email");
            grid.Columns.Add("Role", "Vai trò");
            grid.Columns.Add("Status", "Trạng thái");
            grid.Columns.Add("LastLogin", "Đăng nhập gần nhất");

            foreach (UserInfo u in filtered)
            {
                grid.Rows.Add(u.Id, u.Username, u.FullName, u.Email, u.RoleLabel, u.Status, u.LastLogin.HasValue ? u.LastLogin.Value.ToString("dd/MM/yyyy HH:mm") : "-");
            }
        }

        private UserInfo GetSelected()
        {
            if (grid.SelectedRows.Count == 0) return null;
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            return users.FirstOrDefault(u => u.Id == id);
        }

        private void OnToggleStatusClick(object sender, EventArgs e)
        {
            UserInfo u = GetSelected();
            if (u == null) return;
            if (AuthService.CurrentUser != null && u.Id == AuthService.CurrentUser.Id)
            {
                MessageBox.Show("Không thể tự khóa tài khoản đang đăng nhập.", "AquaBill");
                return;
            }
            try
            {
                string next = u.Status == "active" ? "inactive" : "active";
                AppRepositories.UpdateUser(u.Id, u.FullName, u.Email, u.RoleId, next);
                MessageBox.Show("Đã cập nhật trạng thái tài khoản " + u.Username + " -> " + next + ".", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi cập nhật tài khoản: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnResetPasswordClick(object sender, EventArgs e)
        {
            UserInfo u = GetSelected();
            if (u == null) return;
            using (Form dlg = new Form { Text = "Đặt lại mật khẩu - " + u.Username, Width = 380, Height = 180, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog })
            {
                Label l = new Label { Text = "Mật khẩu mới (>= 6 ký tự):", Location = new Point(20, 22), AutoSize = true };
                TextBox txt = new TextBox { Location = new Point(20, 48), Width = 320, UseSystemPasswordChar = true };
                Button btn = new Button { Text = "Cập nhật", Location = new Point(230, 88), Width = 110 };
                UiTheme.StylePrimaryButton(btn);
                btn.Click += delegate
                {
                    if ((txt.Text ?? "").Length < 6) { MessageBox.Show("Mật khẩu tối thiểu 6 ký tự."); return; }
                    try
                    {
                        AppRepositories.ResetUserPassword(u.Id, txt.Text);
                        MessageBox.Show("Đặt lại mật khẩu thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        dlg.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Lỗi đặt lại mật khẩu: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                dlg.Controls.AddRange(new Control[] { l, txt, btn });
                dlg.ShowDialog();
            }
        }

        private void OpenCreateDialog()
        {
            DataTable rolesDt = AppRepositories.GetRolesTable();
            using (Form dlg = new Form { Text = "Tạo tài khoản nhân viên mới", Width = 440, Height = 330, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog })
            {
                Label l1 = new Label { Text = "Tên đăng nhập *", Location = new Point(20, 24), AutoSize = true };
                TextBox tUser = new TextBox { Location = new Point(150, 20), Width = 240 };

                Label l2 = new Label { Text = "Mật khẩu *", Location = new Point(20, 64), AutoSize = true };
                TextBox tPass = new TextBox { Location = new Point(150, 60), Width = 240, UseSystemPasswordChar = true, Text = "123456" };

                Label l3 = new Label { Text = "Họ và tên *", Location = new Point(20, 104), AutoSize = true };
                TextBox tName = new TextBox { Location = new Point(150, 100), Width = 240 };

                Label l4 = new Label { Text = "Email", Location = new Point(20, 144), AutoSize = true };
                TextBox tEmail = new TextBox { Location = new Point(150, 140), Width = 240 };

                Label l5 = new Label { Text = "Vai trò", Location = new Point(20, 184), AutoSize = true };
                ComboBox cboRole = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(150, 180), Width = 240, DataSource = rolesDt, DisplayMember = "role_name", ValueMember = "id" };

                Button btnSave = new Button { Text = "Tạo tài khoản", Location = new Point(260, 232), Width = 130 };
                UiTheme.StylePrimaryButton(btnSave);
                btnSave.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(tUser.Text) || string.IsNullOrWhiteSpace(tName.Text) || (tPass.Text ?? "").Length < 6)
                    {
                        MessageBox.Show("Nhập đủ tên đăng nhập, họ tên và mật khẩu >= 6 ký tự.");
                        return;
                    }
                    try
                    {
                        AppRepositories.CreateUser(tUser.Text, tPass.Text, tName.Text, tEmail.Text, Convert.ToInt32(cboRole.SelectedValue));
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi"); }
                };

                dlg.Controls.AddRange(new Control[] { l1, tUser, l2, tPass, l3, tName, l4, tEmail, l5, cboRole, btnSave });
                if (dlg.ShowDialog() == DialogResult.OK) LoadData();
            }
        }
    }
}
