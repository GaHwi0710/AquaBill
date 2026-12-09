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

            ErpCard toolbar = new ErpCard { Dock = DockStyle.Top };
            Panel spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };
            FlowLayoutPanel flow = UiTheme.CreateToolbarFlow(toolbar);

            txtSearch = new TextBox();
            UiTheme.SetPlaceholder(txtSearch, "Tìm tên đăng nhập, họ tên...");
            txtSearch.TextChanged += delegate { BindGrid(); };
            ErpCard searchWrap = UiTheme.CreateInputWrapper(txtSearch, 225, new Padding(0, 2, 8, 2));

            ErpButton btnAdd = new ErpButton { Text = "Tạo tài khoản", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Plus, Width = 138, Margin = new Padding(0, 2, 8, 2) };
            btnAdd.Click += delegate { OpenCreateDialog(); };

            ErpButton btnToggle = new ErpButton { Text = "Khóa / Mở khóa", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Shield, Width = 142, Margin = new Padding(0, 2, 8, 2) };
            btnToggle.Click += OnToggleStatusClick;

            ErpButton btnReset = new ErpButton { Text = "Đặt lại mật khẩu", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Edit, Width = 148, Margin = new Padding(0, 2, 8, 2) };
            btnReset.Click += OnResetPasswordClick;

            ErpButton btnUnlock = new ErpButton { Text = "Mở khóa ĐN", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Shield, Width = 114, Margin = new Padding(0, 2, 8, 2) };
            btnUnlock.Click += OnUnlockClick;

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Width = 106, Margin = new Padding(0, 2, 4, 2) };
            btnRefresh.Click += delegate { LoadData(); };

            flow.Controls.AddRange(new Control[] { searchWrap, btnAdd, btnToggle, btnReset, btnUnlock, btnRefresh });
            UiTheme.RegisterFlexToolbarControl(toolbar, flow, searchWrap, 225, 440);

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
                    UiTheme.ShowMessage("Lỗi tải danh sách người dùng: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            grid.Columns.Add("Email", "Thư điện tử");
            grid.Columns.Add("Role", "Vai trò");
            grid.Columns.Add("Status", "Trạng thái");
            grid.Columns.Add("LastLogin", "Đăng nhập gần nhất");
            UiTheme.SetGridCol(grid, "Username", 104f, 94);
            UiTheme.SetGridCol(grid, "FullName", 128f, 112);
            UiTheme.SetGridCol(grid, "Email", 216f, 198);
            UiTheme.SetGridCol(grid, "Role", 126f, 112);
            UiTheme.SetGridCol(grid, "Status", 116f, 106);
            UiTheme.SetGridCol(grid, "LastLogin", 118f, 108);

            foreach (UserInfo u in filtered)
            {
                grid.Rows.Add(u.Id, u.Username, u.FullName, u.Email, u.RoleLabel, UiTheme.TranslateUserStatus(u.Status), u.LastLogin.HasValue ? u.LastLogin.Value.ToString("dd/MM/yyyy HH:mm") : "-");
            }
        }

        private UserInfo GetSelected()
        {
            if (grid.SelectedRows.Count == 0) { UiTheme.ShowMessage("Vui lòng chọn một tài khoản.", "AquaBill"); return null; }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            return users.FirstOrDefault(u => u.Id == id);
        }

        private void OnToggleStatusClick(object sender, EventArgs e)
        {
            UserInfo u = GetSelected();
            if (u == null) return;
            if (AuthService.CurrentUser != null && u.Id == AuthService.CurrentUser.Id)
            {
                UiTheme.ShowMessage("Không thể tự khóa tài khoản đang đăng nhập.", "AquaBill");
                return;
            }
            try
            {
                string next = u.Status == "active" ? "inactive" : "active";
                AppRepositories.UpdateUser(u.Id, u.FullName, u.Email, u.RoleId, next);
                UiTheme.ShowMessage("Đã cập nhật trạng thái tài khoản " + u.Username + " -> " + UiTheme.TranslateUserStatus(next) + ".", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex) { UiTheme.ShowMessage("Lỗi cập nhật tài khoản: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void OnUnlockClick(object sender, EventArgs e)
        {
            UserInfo u = GetSelected();
            if (u == null) return;
            try
            {
                AppRepositories.UnlockUserAccount(u.Id);
                UiTheme.ShowMessage("Đã xóa bộ đếm khóa tạm cho tài khoản " + u.Username + ".", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi mở khóa: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnResetPasswordClick(object sender, EventArgs e)
        {
            UserInfo u = GetSelected();
            if (u == null) return;
            using (Form dlg = new Form { Text = "Đặt lại mật khẩu - " + u.Username, Width = 440, Height = 205 })
            {
                UiTheme.StyleModalDialog(dlg);
                Label l = new Label { Text = "Mật khẩu mới (>= 8 ký tự, gồm hoa, thường, số):", Location = new Point(20, 22), AutoSize = true, Font = UiTheme.FontBold };
                TextBox txt = new TextBox { Location = new Point(20, 48), Width = 384, UseSystemPasswordChar = true, BorderStyle = BorderStyle.FixedSingle };
                ErpButton btn = new ErpButton { Text = "Cập nhật", Kind = ErpButtonKind.Primary, Width = 120 };
                UiTheme.AlignBottomRight(dlg, btn, 108, 20);
                btn.Click += delegate
                {
                    string err;
                    if (!AquaBill.WinForms.Data.PasswordHasher.ValidatePasswordStrength(txt.Text, u.Username, out err))
                    {
                        UiTheme.ShowMessage(err, "Chính sách mật khẩu");
                        return;
                    }
                    try
                    {
                        AppRepositories.ResetUserPassword(u.Id, txt.Text);
                        UiTheme.ShowMessage("Đặt lại mật khẩu thành công (tài khoản sẽ phải đổi mật khẩu khi đăng nhập).", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        dlg.Close();
                    }
                    catch (Exception ex) { UiTheme.ShowMessage("Lỗi đặt lại mật khẩu: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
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
                UiTheme.ShowMessage("Lỗi tải danh sách vai trò: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (rolesDt.Rows.Count == 0)
            {
                UiTheme.ShowMessage("Chưa có dữ liệu vai trò.", "AquaBill");
                return;
            }
            using (Form dlg = new Form { Text = "Tạo tài khoản nhân viên mới", Width = 530, Height = 335 })
            {
                UiTheme.StyleModalDialog(dlg);
                Label l1 = new Label { Text = "Tên đăng nhập *", Location = new Point(20, 24), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tUser = new TextBox { Location = new Point(245, 20), Width = 250, BorderStyle = BorderStyle.FixedSingle };

                Label l2 = new Label { Text = "Mật khẩu * (hoa+thường+số)", Location = new Point(20, 64), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tPass = new TextBox { Location = new Point(245, 60), Width = 250, UseSystemPasswordChar = true, Text = "", BorderStyle = BorderStyle.FixedSingle };

                Label l3 = new Label { Text = "Họ và tên *", Location = new Point(20, 104), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tName = new TextBox { Location = new Point(245, 100), Width = 250, BorderStyle = BorderStyle.FixedSingle };

                Label l4 = new Label { Text = "Email", Location = new Point(20, 144), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tEmail = new TextBox { Location = new Point(245, 140), Width = 250, BorderStyle = BorderStyle.FixedSingle };

                Label l5 = new Label { Text = "Vai trò", Location = new Point(20, 184), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboRole = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(245, 180), Width = 250, DataSource = rolesDt, DisplayMember = "role_name", ValueMember = "id" };

                ErpButton btnSave = new ErpButton { Text = "Tạo tài khoản", Kind = ErpButtonKind.Primary, Width = 148 };
                UiTheme.AlignBottomRight(dlg, btnSave, 236, 24);
                btnSave.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(tUser.Text) || string.IsNullOrWhiteSpace(tName.Text))
                    {
                        UiTheme.ShowMessage("Vui lòng nhập tên đăng nhập và họ tên.");
                        return;
                    }
                    string pwdErr;
                    if (!AquaBill.WinForms.Data.PasswordHasher.ValidatePasswordStrength(tPass.Text, tUser.Text, out pwdErr))
                    {
                        UiTheme.ShowMessage(pwdErr, "Chính sách mật khẩu");
                        return;
                    }
                    try
                    {
                        AppRepositories.CreateUser(tUser.Text, tPass.Text, tName.Text, tEmail.Text, Convert.ToInt32(cboRole.SelectedValue));
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Lỗi"); }
                };

                dlg.Controls.AddRange(new Control[] { l1, tUser, l2, tPass, l3, tName, l4, tEmail, l5, cboRole, btnSave });
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    UiTheme.ShowMessage("Đã tạo tài khoản thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
            }
        }
    }
}
