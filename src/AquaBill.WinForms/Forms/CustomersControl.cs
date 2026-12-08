using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Reports;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class CustomersControl : UserControl
    {
        private DataGridView grid;
        private TextBox txtSearch;
        private ComboBox cboStatus;
        private UiPagerBar pager;
        private int currentPage = 1;
        private const int PageSize = 50;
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

            ErpCard toolbar = new ErpCard { Dock = DockStyle.Top };
            Panel spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };
            FlowLayoutPanel flow = UiTheme.CreateToolbarFlow(toolbar);

            txtSearch = new TextBox();
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã KH, tên, SĐT hoặc MST...");
            txtSearch.TextChanged += delegate { currentPage = 1; LoadData(); };
            ErpCard searchWrap = UiTheme.CreateInputWrapper(txtSearch, 210, new Padding(0, 2, 8, 2));

            cboStatus = new ComboBox();
            cboStatus.Items.AddRange(new object[] {
                new UiTheme.UiOption("all", "Tất cả trạng thái"),
                new UiTheme.UiOption("active", "Đang hoạt động"),
                new UiTheme.UiOption("inactive", "Ngừng hoạt động")
            });
            cboStatus.SelectedIndex = 0;
            cboStatus.SelectedIndexChanged += delegate { currentPage = 1; LoadData(); };
            ErpCard statusWrap = UiTheme.CreateComboWrapper(cboStatus, 162, new Padding(0, 2, 8, 2));

            ErpButton btnAdd = new ErpButton { Text = "Thêm mới", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Plus, Width = 108, Margin = new Padding(0, 2, 8, 2) };
            btnAdd.Enabled = AuthService.HasRole("admin", "staff");
            btnAdd.Click += delegate { OpenDialog(null); };

            ErpButton btnEdit = new ErpButton { Text = "Sửa", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Edit, Width = 84, Margin = new Padding(0, 2, 8, 2) };
            btnEdit.Enabled = AuthService.HasRole("admin", "staff");
            btnEdit.Click += delegate
            {
                Customer sel = GetSelected();
                if (sel != null) OpenDialog(sel);
            };

            ErpButton btnToggle = new ErpButton { Text = "Khóa / Mở", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Shield, Width = 108, Margin = new Padding(0, 2, 8, 2) };
            btnToggle.Enabled = AuthService.HasRole("admin", "staff");
            btnToggle.Click += OnToggleClick;

            ErpButton btnImport = new ErpButton { Text = "Nhập Excel", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Clipboard, Width = 112, Margin = new Padding(0, 2, 8, 2) };
            btnImport.Enabled = AuthService.HasRole("admin", "staff");
            btnImport.Click += OnImportExcelClick;

            ErpButton btnExport = new ErpButton { Text = "Xuất Excel", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.BarChart, Width = 112, Margin = new Padding(0, 2, 8, 2) };
            btnExport.Click += OnExportExcelClick;

            ErpButton btnPrintReg = new ErpButton { Text = "In phiếu ĐK", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Clipboard, Width = 118, Margin = new Padding(0, 2, 8, 2) };
            btnPrintReg.Click += delegate
            {
                Customer sel = GetSelected();
                if (sel != null) CrystalReportService.PreviewRegistrationForm(sel);
            };

            ErpButton btnPrintContract = new ErpButton { Text = "In hợp đồng", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Printer, Width = 122, Margin = new Padding(0, 2, 8, 2) };
            btnPrintContract.Click += delegate
            {
                Customer sel = GetSelected();
                if (sel != null) CrystalReportService.PreviewWaterContract(sel);
            };

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Width = 100, Margin = new Padding(0, 2, 4, 2) };
            btnRefresh.Click += delegate { LoadData(); };

            flow.Controls.AddRange(new Control[] { searchWrap, statusWrap, btnAdd, btnEdit, btnToggle, btnImport, btnExport, btnPrintReg, btnPrintContract, btnRefresh });
            UiTheme.RegisterFlexToolbarControl(toolbar, flow, searchWrap, 210, 440);

            grid = new DataGridView();
            UiTheme.StyleGrid(grid);
            ErpCard gridCard = UiTheme.WrapGridInCard(grid);
            pager = new UiPagerBar();
            pager.PageChanged += delegate(int nextPage) { currentPage = nextPage; LoadData(); };
            gridCard.Controls.Add(pager);

            Controls.Add(gridCard);
            Controls.Add(spacer);
            Controls.Add(toolbar);
            Controls.Add(header);
        }

        private void LoadData()
        {
            string kw = txtSearch != null ? txtSearch.Text : string.Empty;
            string st = cboStatus != null ? UiTheme.GetOptionValue(cboStatus, "all") : "all";
            int page = currentPage;
            UiTheme.RunAsync(
                this,
                delegate { return AppRepositories.GetCustomersPaged(kw, null, st, page, PageSize); },
                delegate(PagedResult<Customer> data)
                {
                    allItems = data.Items ?? new List<Customer>();
                    pager.SetState(data.PageIndex, data.PageSize, data.TotalCount);
                    BindGrid();
                },
                delegate(Exception ex)
                {
                    UiTheme.ShowMessage("Lỗi tải danh sách khách hàng: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private void BindGrid()
        {
            grid.Rows.Clear();
            grid.Columns.Clear();
            grid.Columns.Add("Id", "ID");
            grid.Columns["Id"].Visible = false;
            grid.Columns.Add("Code", "Mã KH");
            grid.Columns.Add("Name", "Họ tên / Đơn vị");
            grid.Columns.Add("Phone", "Điện thoại");
            grid.Columns.Add("TaxOrCid", "MST / CCCD");
            grid.Columns.Add("Type", "Nhóm khách hàng");
            grid.Columns.Add("Address", "Địa chỉ");
            grid.Columns.Add("Status", "Trạng thái");

            UiTheme.SetGridCol(grid, "Code", 70f, 68);
            UiTheme.SetGridCol(grid, "Name", 142f, 122);
            UiTheme.SetGridCol(grid, "Phone", 92f, 84);
            UiTheme.SetGridCol(grid, "TaxOrCid", 104f, 92);
            UiTheme.SetGridCol(grid, "Type", 122f, 110);
            UiTheme.SetGridCol(grid, "Address", 180f, 140);
            UiTheme.SetGridCol(grid, "Status", 110f, 102);

            foreach (Customer c in allItems)
            {
                string idDoc = !string.IsNullOrWhiteSpace(c.TaxCode) ? c.TaxCode : (!string.IsNullOrWhiteSpace(c.CitizenId) ? c.CitizenId : "-");
                grid.Rows.Add(c.Id, c.CustomerCode, c.FullName, c.Phone, idDoc, c.CustomerTypeName, c.Address, UiTheme.TranslateActiveStatus(c.Status));
            }
        }

        private Customer GetSelected()
        {
            if (grid.SelectedRows.Count == 0)
            {
                UiTheme.ShowMessage("Vui lòng chọn một khách hàng trong bảng.", "AquaBill");
                return null;
            }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            return allItems.FirstOrDefault(x => x.Id == id);
        }

        private void OnToggleClick(object sender, EventArgs e)
        {
            Customer sel = GetSelected();
            if (sel == null) return;
            string next = sel.Status == "active" ? "inactive" : "active";
            if (UiTheme.ShowMessage(
                string.Format("Xác nhận chuyển khách hàng {0} ({1}) sang trạng thái {2}?", sel.CustomerCode, sel.FullName, UiTheme.TranslateActiveStatus(next)),
                "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }
            try
            {
                AppRepositories.ToggleCustomerStatus(sel.Id, next);
                UiTheme.ShowMessage("Đã cập nhật trạng thái khách hàng " + sel.CustomerCode + ".", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Không thể cập nhật trạng thái: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                UiTheme.ShowMessage("Lỗi tải nhóm khách hàng: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (types.Count == 0)
            {
                UiTheme.ShowMessage("Chưa có nhóm khách hàng nào.", "AquaBill");
                return;
            }

            using (Form dlg = new Form())
            {
                dlg.Text = isNew ? "Thêm khách hàng mới" : "Cập nhật khách hàng " + existing.CustomerCode;
                dlg.Width = 510;
                dlg.Height = 495;
                UiTheme.StyleModalDialog(dlg);

                TextBox tCode = AddField(dlg, "Mã khách hàng *", 20, isNew ? "KH-" + new Random().Next(100, 999) : existing.CustomerCode);
                tCode.ReadOnly = !isNew;
                TextBox tName = AddField(dlg, "Tên khách hàng *", 68, isNew ? "" : existing.FullName);
                TextBox tPhone = AddField(dlg, "Số điện thoại *", 116, isNew ? "" : existing.Phone);
                TextBox tEmail = AddField(dlg, "Email", 164, isNew ? "" : existing.Email);
                TextBox tAddr = AddField(dlg, "Địa chỉ *", 212, isNew ? "" : existing.Address);
                TextBox tTax = AddField(dlg, "Mã số thuế", 260, isNew ? "" : existing.TaxCode);
                TextBox tCid = AddField(dlg, "Số CCCD / ĐD", 308, isNew ? "" : existing.CitizenId);

                Label lblType = new Label { Text = "Nhóm khách hàng", Location = new Point(20, 362), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(180, 358), Width = 290, DataSource = types, DisplayMember = "Name", ValueMember = "Id" };
                if (!isNew) cboType.SelectedValue = existing.CustomerTypeId;

                ErpButton btnSave = new ErpButton { Text = "Lưu thông tin", Kind = ErpButtonKind.Primary, Width = 140 };
                UiTheme.AlignBottomRight(dlg, btnSave, 408, 24);
                btnSave.Click += delegate
                {
                    if (string.IsNullOrWhiteSpace(tCode.Text) || string.IsNullOrWhiteSpace(tName.Text) || string.IsNullOrWhiteSpace(tPhone.Text) || string.IsNullOrWhiteSpace(tAddr.Text))
                    {
                        UiTheme.ShowMessage("Vui lòng điền đầy đủ các trường bắt buộc (*).", "Lỗi nhập liệu");
                        return;
                    }
                    btnSave.Enabled = false;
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
                            TaxCode = tTax.Text,
                            CitizenId = tCid.Text,
                            CustomerTypeId = Convert.ToInt32(cboType.SelectedValue),
                            RegisteredAt = isNew ? DateTime.Today : existing.RegisteredAt,
                            Status = isNew ? "active" : existing.Status
                        };
                        AppRepositories.SaveCustomer(model, isNew);
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                    finally
                    {
                        if (!dlg.IsDisposed) btnSave.Enabled = true;
                    }
                };

                dlg.Controls.AddRange(new Control[] { lblType, cboType, btnSave });
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    UiTheme.ShowMessage("Đã lưu khách hàng thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
            }
        }

        private TextBox AddField(Form dlg, string label, int y, string val)
        {
            Label lbl = new Label { Text = label, Location = new Point(20, y + 8), AutoSize = true, Font = UiTheme.FontBold };
            TextBox txt = new TextBox { Text = val ?? string.Empty };
            ErpCard wrap = UiTheme.CreateInputWrapper(txt, 290, new Padding(0));
            wrap.Location = new Point(180, y);
            dlg.Controls.Add(lbl);
            dlg.Controls.Add(wrap);
            return txt;
        }

        private void OnExportExcelClick(object sender, EventArgs e)
        {
            string kw = (txtSearch.Text ?? string.Empty).Trim();
            string st = UiTheme.GetOptionValue(cboStatus, "all");

            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Excel Workbook (*.xlsx)|*.xlsx", FileName = "AquaBill_KhachHang.xlsx" })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;
                string path = sfd.FileName;
                List<ExcelColumnDef> cols = new List<ExcelColumnDef>
                {
                    new ExcelColumnDef("Mã KH", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((Customer)x).CustomerCode),
                    new ExcelColumnDef("Họ tên / Đơn vị", ExcelCellFormat.Text, ExcelAlign.Left, false, x => ((Customer)x).FullName),
                    new ExcelColumnDef("Điện thoại", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((Customer)x).Phone),
                    new ExcelColumnDef("Mã số thuế", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((Customer)x).TaxCode),
                    new ExcelColumnDef("CCCD", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((Customer)x).CitizenId),
                    new ExcelColumnDef("Email", ExcelCellFormat.Text, ExcelAlign.Left, false, x => ((Customer)x).Email),
                    new ExcelColumnDef("Địa chỉ", ExcelCellFormat.Text, ExcelAlign.Left, false, x => ((Customer)x).Address),
                    new ExcelColumnDef("Nhóm KH", ExcelCellFormat.Text, ExcelAlign.Left, false, x => ((Customer)x).CustomerTypeName),
                    new ExcelColumnDef("Ngày đăng ký", ExcelCellFormat.Date, ExcelAlign.Center, false, x => ((Customer)x).RegisteredAt),
                    new ExcelColumnDef("Trạng thái", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((Customer)x).Status)
                };

                UiTheme.RunAsync(
                    this,
                    delegate
                    {
                        List<Customer> snapshot = AppRepositories.GetCustomersPaged(kw, null, st, 1, 5000).Items;
                        if (snapshot.Count == 0)
                            throw new InvalidOperationException("Không có khách hàng phù hợp bộ lọc để xuất Excel.");
                        ExcelService.ExportWorkbook(path, "DANH SÁCH KHÁCH HÀNG AQUABILL",
                            string.Format("Ngày xuất: {0:dd/MM/yyyy HH:mm} | Tổng số khách hàng: {1}", DateTime.Now, snapshot.Count), cols, snapshot);
                        return true;
                    },
                    delegate
                    {
                        UiTheme.ShowMessage("Đã xuất file Excel khách hàng (.xlsx) thành công!\n" + path, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    },
                    delegate(Exception ex)
                    {
                        UiTheme.ShowMessage(ex.Message, "Lỗi xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    });
            }
        }

        private void OnImportExcelClick(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog
            {
                Title = "Chọn file Excel (.xlsx, .xls, .csv) danh sách khách hàng",
                Filter = "Excel & CSV (*.xlsx;*.xls;*.csv)|*.xlsx;*.xls;*.csv"
            })
            {
                if (ofd.ShowDialog() != DialogResult.OK) return;
                string filePath = ofd.FileName;

                UiTheme.RunAsync(
                    this,
                    delegate { return ExcelService.PreviewCustomersFromFile(filePath); },
                    delegate(List<CustomerImportPreviewRow> preview)
                    {
                        ShowCustomerImportDialog(preview);
                    },
                    delegate(Exception ex)
                    {
                        UiTheme.ShowMessage(ex.Message, "Lỗi đọc file Excel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    });
            }
        }

        private void ShowCustomerImportDialog(List<CustomerImportPreviewRow> preview)
        {
            int validCount = preview.Count(r => r.IsValid);
            int errorCount = preview.Count - validCount;

            using (Form dlg = new Form())
            {
                dlg.Text = "Xem trước dữ liệu nhập Khách hàng từ tệp Excel";
                dlg.Width = 860;
                dlg.Height = 520;
                UiTheme.StyleModalDialog(dlg);

                Label lblInfo = new Label
                {
                    Location = new Point(16, 14),
                    AutoSize = true,
                    Font = UiTheme.FontBold,
                    ForeColor = errorCount > 0 ? UiTheme.Warning : UiTheme.Primary,
                    Text = string.Format("Tổng: {0} dòng   |   Hợp lệ: {1}   |   Lỗi/Trùng (sẽ bỏ qua): {2}", preview.Count, validCount, errorCount)
                };

                DataGridView pvGrid = new DataGridView { Location = new Point(16, 44), Size = new Size(812, 370) };
                UiTheme.StyleGrid(pvGrid);
                pvGrid.Columns.Add("Row", "Dòng");
                pvGrid.Columns.Add("Code", "Mã KH");
                pvGrid.Columns.Add("Name", "Họ tên / Đơn vị");
                pvGrid.Columns.Add("Phone", "Điện thoại");
                pvGrid.Columns.Add("Type", "Nhóm KH");
                pvGrid.Columns.Add("Addr", "Địa chỉ");
                pvGrid.Columns.Add("Check", "Kết quả kiểm tra");
                pvGrid.Columns["Row"].FillWeight = 45f;
                pvGrid.Columns["Code"].FillWeight = 75f;
                pvGrid.Columns["Name"].FillWeight = 135f;
                pvGrid.Columns["Phone"].FillWeight = 85f;
                pvGrid.Columns["Type"].FillWeight = 105f;
                pvGrid.Columns["Addr"].FillWeight = 130f;
                pvGrid.Columns["Check"].FillWeight = 170f;

                foreach (CustomerImportPreviewRow row in preview)
                {
                    int idx = pvGrid.Rows.Add(row.ExcelRowNumber, row.CustomerCode, row.FullName, row.Phone, row.CustomerTypeText, row.Address,
                        row.IsValid ? "Hợp lệ" : row.ErrorMessage);
                    pvGrid.Rows[idx].Cells["Check"].Style.ForeColor = row.IsValid ? UiTheme.Success : UiTheme.Danger;
                }

                ErpButton btnTemplate = new ErpButton { Text = "Tải file mẫu .xlsx", Kind = ErpButtonKind.Secondary, Location = new Point(16, 428), Width = 156, Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
                btnTemplate.Click += delegate
                {
                    using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = "Mau_Nhap_KhachHang.xlsx" })
                    {
                        if (sfd.ShowDialog() != DialogResult.OK) return;
                        List<CustomerImportPreviewRow> sample = new List<CustomerImportPreviewRow>
                        {
                            new CustomerImportPreviewRow { CustomerCode = "KH-901", FullName = "Nguyễn Văn Mẫu", Phone = "0912000111", Email = "mau@gmail.com", Address = "Số 1 Cầu Giấy, Hà Nội", CustomerTypeText = "Hộ sinh hoạt" }
                        };
                        List<ExcelColumnDef> cols = new List<ExcelColumnDef>
                        {
                            new ExcelColumnDef("Mã KH", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((CustomerImportPreviewRow)x).CustomerCode),
                            new ExcelColumnDef("Họ tên / Đơn vị", ExcelCellFormat.Text, ExcelAlign.Left, false, x => ((CustomerImportPreviewRow)x).FullName),
                            new ExcelColumnDef("Điện thoại", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((CustomerImportPreviewRow)x).Phone),
                            new ExcelColumnDef("Email", ExcelCellFormat.Text, ExcelAlign.Left, false, x => ((CustomerImportPreviewRow)x).Email),
                            new ExcelColumnDef("Địa chỉ", ExcelCellFormat.Text, ExcelAlign.Left, false, x => ((CustomerImportPreviewRow)x).Address),
                            new ExcelColumnDef("Nhóm khách hàng", ExcelCellFormat.Text, ExcelAlign.Left, false, x => ((CustomerImportPreviewRow)x).CustomerTypeText)
                        };
                        try
                        {
                            ExcelService.ExportWorkbook(sfd.FileName, "MẪU NHẬP KHÁCH HÀNG", "Điền dữ liệu từ dòng 4 trở xuống", cols, sample);
                            UiTheme.ShowMessage("Đã lưu file mẫu thành công!", "AquaBill");
                        }
                        catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Lỗi"); }
                    }
                };

                ErpButton btnConfirm = new ErpButton { Text = string.Format("Nhập {0} dòng hợp lệ", validCount), Kind = ErpButtonKind.Primary, Width = 190 };
                UiTheme.AlignBottomRight(dlg, btnConfirm, 428, 16);
                btnConfirm.Enabled = validCount > 0;
                btnConfirm.Click += delegate
                {
                    btnConfirm.Enabled = false;
                    UiTheme.RunAsync(
                        dlg,
                        delegate { return ExcelService.ImportCustomersTransactional(preview); },
                        delegate(int count)
                        {
                            UiTheme.ShowMessage(string.Format("Đã nhập thành công {0} khách hàng vào SQL Server!", count), "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            dlg.DialogResult = DialogResult.OK;
                            dlg.Close();
                        },
                        delegate(Exception ex)
                        {
                            btnConfirm.Enabled = true;
                            UiTheme.ShowMessage("Nhập dữ liệu thất bại (đã hoàn tác): " + ex.Message, "Lỗi nhập dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        });
                };

                dlg.Controls.AddRange(new Control[] { lblInfo, pvGrid, btnTemplate, btnConfirm });
                if (dlg.ShowDialog() == DialogResult.OK) LoadData();
            }
        }
    }
}
