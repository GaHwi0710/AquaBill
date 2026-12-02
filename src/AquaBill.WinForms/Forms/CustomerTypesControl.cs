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
    public class CustomerTypesControl : UserControl
    {
        private DataGridView grid;
        private TextBox txtSearch;
        private List<CustomerType> allTypes = new List<CustomerType>();

        public CustomerTypesControl()
        {
            BackColor = UiTheme.Background;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Quản lý  /  Nhóm khách hàng",
                "Quản lý nhóm khách hàng",
                "Phân loại đối tượng sử dụng nước (Hộ sinh hoạt, Kinh doanh, Sản xuất, Hành chính) để áp biểu giá tương ứng.");

            ErpCard toolbarCard = new ErpCard { Dock = DockStyle.Top, Height = 56, Padding = new Padding(12, 10, 12, 10) };
            Panel toolbarSpacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };

            txtSearch = new TextBox { Width = 240, Location = new Point(12, 15), Font = UiTheme.FontBody, BorderStyle = BorderStyle.FixedSingle };
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã nhóm, tên nhóm khách hàng...");
            txtSearch.TextChanged += delegate { BindGrid(); };

            ErpButton btnAdd = new ErpButton { Text = "Thêm nhóm mới", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Plus, Location = new Point(264, 10), Width = 148 };
            btnAdd.Enabled = AuthService.HasRole("admin", "staff");
            btnAdd.Click += delegate { OpenDialog(null); };

            ErpButton btnEdit = new ErpButton { Text = "Chỉnh sửa", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Edit, Location = new Point(422, 10), Width = 116 };
            btnEdit.Enabled = AuthService.HasRole("admin", "staff");
            btnEdit.Click += delegate
            {
                CustomerType sel = GetSelected();
                if (sel != null) OpenDialog(sel);
            };

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Location = new Point(548, 10), Width = 108 };
            btnRefresh.Click += delegate { LoadData(); };

            toolbarCard.Controls.AddRange(new Control[] { txtSearch, btnAdd, btnEdit, btnRefresh });

            grid = new DataGridView();
            UiTheme.StyleGrid(grid);
            ErpCard gridCard = UiTheme.WrapGridInCard(grid);

            Controls.Add(gridCard);
            Controls.Add(toolbarSpacer);
            Controls.Add(toolbarCard);
            Controls.Add(header);
        }

        private void LoadData()
        {
            try
            {
                allTypes = AppRepositories.GetCustomerTypes();
                BindGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải nhóm khách hàng: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BindGrid()
        {
            string q = (txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            List<CustomerType> filtered = allTypes.Where(t =>
                string.IsNullOrEmpty(q) || t.Code.ToLowerInvariant().Contains(q) || t.Name.ToLowerInvariant().Contains(q)
            ).ToList();

            grid.Rows.Clear();
            grid.Columns.Clear();
            grid.Columns.Add("Id", "ID");
            grid.Columns["Id"].Visible = false;
            grid.Columns.Add("Code", "Mã nhóm");
            grid.Columns.Add("Name", "Tên nhóm khách hàng");
            grid.Columns.Add("Desc", "Mô tả áp dụng");

            foreach (CustomerType t in filtered)
            {
                grid.Rows.Add(t.Id, t.Code, t.Name, t.Description);
            }
        }

        private CustomerType GetSelected()
        {
            if (grid.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một nhóm khách hàng.", "AquaBill");
                return null;
            }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            return allTypes.FirstOrDefault(x => x.Id == id);
        }

        private void OpenDialog(CustomerType existing)
        {
            bool isNew = existing == null;
            using (Form dlg = new Form())
            {
                dlg.Text = isNew ? "Thêm nhóm khách hàng mới" : "Chỉnh sửa nhóm " + existing.Code;
                dlg.Width = 440;
                dlg.Height = 250;
                UiTheme.StyleModalDialog(dlg);

                Label l1 = new Label { Text = "Mã nhóm *", Location = new Point(20, 24), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tCode = new TextBox { Location = new Point(140, 20), Width = 264, Text = isNew ? "" : existing.Code, ReadOnly = !isNew, BorderStyle = BorderStyle.FixedSingle };

                Label l2 = new Label { Text = "Tên nhóm *", Location = new Point(20, 64), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tName = new TextBox { Location = new Point(140, 60), Width = 264, Text = isNew ? "" : existing.Name, BorderStyle = BorderStyle.FixedSingle };

                Label l3 = new Label { Text = "Mô tả", Location = new Point(20, 104), AutoSize = true, Font = UiTheme.FontBold };
                TextBox tDesc = new TextBox { Location = new Point(140, 100), Width = 264, Text = isNew ? "" : existing.Description, BorderStyle = BorderStyle.FixedSingle };

                ErpButton btnSave = new ErpButton { Text = "Lưu thông tin", Kind = ErpButtonKind.Primary, Location = new Point(274, 152), Width = 130 };
                btnSave.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(tCode.Text) || string.IsNullOrWhiteSpace(tName.Text))
                    {
                        MessageBox.Show("Mã nhóm và Tên nhóm là bắt buộc.", "Lỗi nhập liệu");
                        return;
                    }
                    try
                    {
                        AppRepositories.SaveCustomerType(new CustomerType
                        {
                            Id = isNew ? 0 : existing.Id,
                            Code = tCode.Text,
                            Name = tName.Text,
                            Description = tDesc.Text
                        }, isNew);
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi"); }
                };

                dlg.Controls.AddRange(new Control[] { l1, tCode, l2, tName, l3, tDesc, btnSave });
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    MessageBox.Show("Đã lưu nhóm khách hàng thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
            }
        }
    }
}
