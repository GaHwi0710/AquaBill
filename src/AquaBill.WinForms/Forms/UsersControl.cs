using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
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
            DoubleBuffered = true;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Hệ thống  /  Người dùng và phân quyền",
                "Quản lý người dùng & Phân quyền",
                "Tạo tài khoản nhân sự, phân công 5 vai trò nghiệp vụ, khóa/mở khóa và đặt lại mật khẩu (PBKDF2).");

            ErpCard toolbar = new ErpCard { Dock = DockStyle.Top, Height = 56, Padding = new Padding(12, 10, 12, 10) };
            Panel spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };

            txtSearch = new TextBox { Width = 220, Location = new Point(12, 15), Font = UiTheme.FontBody, BorderStyle = BorderStyle.FixedSingle };
            UiTheme.SetPlaceholder(txtSearch, "Tìm tên đăng nhập, họ tên...");
            txtSearch.TextChanged += delegate { BindGrid(); };

            ErpButton btnAdd = new ErpButton { Text = "Tạo tài khoản", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Plus, Location = new Point(242, 10), Width = 138 };
            btnAdd.Click += delegate { OpenCreateDialog(); };

            ErpButton btnToggle = new ErpButton { Text = "Khóa / Mở khóa", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Shield, Location = new Point(388, 10), Width = 142 };
            btnToggle.Click += OnToggleStatusClick;

            ErpButton btnReset = new ErpButton { Text = "Đặt lại mật khẩu", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Edit, Location = new Point(538, 10), Width = 148 };
            btnReset.Click += OnResetPasswordClick;

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Location = new Point(694, 10), Width = 106 };
            btnRefresh.Click += delegate { LoadData(); };

            toolbar.Controls.AddRange(new Control[] { txtSearch, btnAdd, btnToggle, btnReset, btnRefresh });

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
                delegate { return AppRepositories.GetUsers(); },
                delegate(List<UserInfo> data)
                {
                    users = data;
                    BindGrid();
                },
                delegate(Exception ex)
                {
                    MessageBox.Show("Lỗi tải danh sách người dùng: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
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
            grid.Columns["Username"].FillWeight = 95f;
            grid.Columns["FullName"].FillWeight = 125f;
            grid.Columns["Email"].FillWeight = 140f;
            grid.Columns["Role"].FillWeight = 115f;
            grid.Columns["Status"].FillWeight = 70f;
            grid.Columns["LastLogin"].FillWeight = 105f;

            foreach (UserInfo u in filtered)
            {
                grid.Rows.Add(u.Id, u.Username, u.FullName, u.Email, u.RoleLabel, u.Status, u.LastLogin.HasValue ? u.LastLogin.Value.ToString("dd/MM/yyyy HH:mm") : "-");
            }
        }

        private UserInfo GetSelected()
        {
            if (grid.SelectedRows.Count == 0) { MessageBox.Show("Vui lòng chọn một tài khoản.", "AquaBill"); return null; }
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
            catch (Exception ex) { MessageBox.Show("Lỗi cập nhật tài khoản: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void OnResetPasswordClick(object sender, EventArgs e)
        {
            UserInfo u = GetSelected();
            if (u == null) return;
            using (Form dlg = new Form { Text = "Đặt lại mật khẩu - " + u.Username, Width = 390, Height = 190 })
            {
                UiTheme.StyleModalDialog(dlg);
                Label l = new Label { Text = "Mật khẩu mới (>= 6 ký tự):", Location = new Point(20, 22), AutoSize = true, Font = UiTheme.FontBold };
                TextBox txt = new TextBox { Location = new Point(20, 48), Width = 334, UseSystemPasswordChar = true, BorderStyle = BorderStyle.FixedSingle };
                ErpButton btn = new ErpButton { Text = "Cập nhật", Kind = ErpButtonKind.Primary, Location = new Point(240, 96), Width = 114 };
                btn.Click += delegate
                {
                    if ((txt.Text ?? "").Length < 6) { MessageBox.Show("Mật khẩu tối thiểu 6 ký tự."); return; }
                    try
                    {
                        AppRepositories.ResetUserPassword(u.Id, txt.Text);
                        MessageBox.Show("Đặt lại mật khẩu thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        dlg.Close();
                    }
                    catch (Exception ex) { MessageBox.Show("Lỗi đặt lại mật khẩu: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                };
                dlg.Controls.AddRange(new Control[] { l, txt, btn });
                dlg.ShowDialog();
            }
        }

        private void OpenCreateDialog()
        {
            DataTable rolesDt;
            try
            {
                rolesDt = AppRepositories.GetRolesTable();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải danh sách vai trò: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (rolesDt.Rows.Count == 0)
            {
                MessageBox.Show("Chưa có dữ liệu vai trò.", "AquaBill");
                return;
            }
            using (Form dlg = new Form { Text = "Tạo tài khoản nhân viên mới", Width = 440, Height = 335 })
            {
                UiTheme.StyleModalDialog(dlg);
                Label l1 = new Label { Text = "Tên đăng nhập *", Location = new Point(20, 24), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tUser = new TextBox { Location = new Point(150, 20), Width = 250, BorderStyle = BorderStyle.FixedSingle };

                Label l2 = new Label { Text = "Mật khẩu *", Location = new Point(20, 64), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tPass = new TextBox { Location = new Point(150, 60), Width = 250, UseSystemPasswordChar = true, Text = "123456", BorderStyle = BorderStyle.FixedSingle };

                Label l3 = new Label { Text = "Họ và tên *", Location = new Point(20, 104), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tName = new TextBox { Location = new Point(150, 100), Width = 250, BorderStyle = BorderStyle.FixedSingle };

                Label l4 = new Label { Text = "Email", Location = new Point(20, 144), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tEmail = new TextBox { Location = new Point(150, 140), Width = 250, BorderStyle = BorderStyle.FixedSingle };

                Label l5 = new Label { Text = "Vai trò", Location = new Point(20, 184), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboRole = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(150, 180), Width = 250, DataSource = rolesDt, DisplayMember = "role_name", ValueMember = "id" };

                ErpButton btnSave = new ErpButton { Text = "Tạo tài khoản", Kind = ErpButtonKind.Primary, Location = new Point(260, 236), Width = 140 };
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
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    MessageBox.Show("Đã tạo tài khoản thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
            }
        }
    }
}
