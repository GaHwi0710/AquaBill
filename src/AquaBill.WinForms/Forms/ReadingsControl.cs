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
    public class ReadingsControl : UserControl
    {
        private DataGridView grid;
        private TextBox txtSearch;
        private ComboBox cboInvoiceFilter;
        private List<MeterReading> allReadings = new List<MeterReading>();

        public ReadingsControl()
        {
            BackColor = UiTheme.Background;
            DoubleBuffered = true;
            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Nghiệp vụ  /  Ghi chỉ số nước",
                "Ghi nhận chỉ số nước",
                "Ghi chỉ số theo kỳ, hỗ trợ quay vòng / thay thế đồng hồ và kiểm tra chống ghi trùng kỳ.");

            ErpCard toolbar = new ErpCard { Dock = DockStyle.Top };
            Panel spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.Background };
            FlowLayoutPanel flow = UiTheme.CreateToolbarFlow(toolbar);

            txtSearch = new TextBox();
            UiTheme.SetPlaceholder(txtSearch, "Tìm mã đồng hồ, khách hàng...");
            txtSearch.TextChanged += delegate { BindGrid(); };
            ErpCard searchWrap = UiTheme.CreateInputWrapper(txtSearch, 210, new Padding(0, 2, 8, 2));

            cboInvoiceFilter = new ComboBox();
            cboInvoiceFilter.Items.AddRange(new object[] { "Mọi trạng thái", "Chờ lập HĐ", "Đã lập HĐ" });
            cboInvoiceFilter.SelectedIndex = 0;
            cboInvoiceFilter.SelectedIndexChanged += delegate { BindGrid(); };
            ErpCard filterWrap = UiTheme.CreateComboWrapper(cboInvoiceFilter, 152, new Padding(0, 2, 8, 2));

            ErpButton btnAdd = new ErpButton { Text = "Ghi chỉ số", Kind = ErpButtonKind.Primary, Icon = ErpIcon.Plus, Width = 116, Margin = new Padding(0, 2, 8, 2) };
            btnAdd.Enabled = AuthService.HasRole("admin", "reader");
            btnAdd.Click += delegate { OpenRecordDialog(); };

            ErpButton btnDelete = new ErpButton { Text = "Xóa", Kind = ErpButtonKind.Danger, Icon = ErpIcon.Trash, Width = 84, Margin = new Padding(0, 2, 8, 2) };
            btnDelete.Enabled = AuthService.HasRole("admin", "reader");
            btnDelete.Click += OnDeleteClick;

            ErpButton btnImport = new ErpButton { Text = "Nhập Excel", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Clipboard, Width = 112, Margin = new Padding(0, 2, 8, 2) };
            btnImport.Enabled = AuthService.HasRole("admin", "reader");
            btnImport.Click += OnImportExcelClick;

            ErpButton btnExport = new ErpButton { Text = "Xuất Excel", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.BarChart, Width = 112, Margin = new Padding(0, 2, 8, 2) };
            btnExport.Click += OnExportExcelClick;

            ErpButton btnPrintBook = new ErpButton { Text = "In sổ chỉ số", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Printer, Width = 122, Margin = new Padding(0, 2, 8, 2) };
            btnPrintBook.Click += OnPrintReadingBookClick;

            ErpButton btnRefresh = new ErpButton { Text = "Làm mới", Kind = ErpButtonKind.Secondary, Icon = ErpIcon.Refresh, Width = 102, Margin = new Padding(0, 2, 4, 2) };
            btnRefresh.Click += delegate { LoadData(); };

            flow.Controls.AddRange(new Control[] { searchWrap, filterWrap, btnAdd, btnDelete, btnImport, btnExport, btnPrintBook, btnRefresh });
            UiTheme.RegisterFlexToolbarControl(toolbar, flow, searchWrap, 210, 440);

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
                delegate { return AppRepositories.GetReadings(); },
                delegate(List<MeterReading> data)
                {
                    allReadings = data;
                    BindGrid();
                },
                delegate(Exception ex)
                {
                    UiTheme.ShowMessage("Lỗi tải danh sách chỉ số: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private List<MeterReading> GetFilteredReadings()
        {
            string q = (txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            int fIdx = cboInvoiceFilter.SelectedIndex;
            return allReadings.Where(r =>
                (string.IsNullOrEmpty(q) || r.MeterCode.ToLowerInvariant().Contains(q) || r.CustomerName.ToLowerInvariant().Contains(q)) &&
                (fIdx <= 0 || (fIdx == 1 && !r.Invoiced) || (fIdx == 2 && r.Invoiced))
            ).ToList();
        }

        private void OnPrintReadingBookClick(object sender, EventArgs e)
        {
            try
            {
                CrystalReportService.PreviewReadingBook(GetFilteredReadings());
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi in sổ ghi chỉ số: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BindGrid()
        {
            List<MeterReading> filtered = GetFilteredReadings();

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
            UiTheme.SetGridCol(grid, "Period", 68f, 64);
            UiTheme.SetGridCol(grid, "Meter", 78f, 72);
            UiTheme.SetGridCol(grid, "Customer", 150f, 128);
            UiTheme.SetGridCol(grid, "Prev", 74f, 68);
            UiTheme.SetGridCol(grid, "Curr", 74f, 68);
            UiTheme.SetGridCol(grid, "Cons", 92f, 84);
            UiTheme.SetGridCol(grid, "Type", 132f, 114);
            UiTheme.SetGridCol(grid, "Invoiced", 98f, 92);

            grid.Columns["Prev"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["Curr"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["Cons"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            foreach (MeterReading r in filtered)
            {
                grid.Rows.Add(r.Id, r.Period, r.MeterCode, r.CustomerName, r.PreviousReading, r.CurrentReading, r.Consumption, UiTheme.TranslateReadingType(r.ReadingType), r.Invoiced ? "Đã lập HĐ" : "Chờ lập HĐ");
            }
        }

        private void OnDeleteClick(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0) { UiTheme.ShowMessage("Vui lòng chọn bản ghi chỉ số cần xóa.", "AquaBill"); return; }
            int id = Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
            if (UiTheme.ShowMessage("Xác nhận xóa bản ghi chỉ số này?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                AppRepositories.DeleteReading(id);
                UiTheme.ShowMessage("Đã xóa bản ghi chỉ số thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Không thể xóa", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        private void OpenRecordDialog()
        {
            List<WaterMeter> meters;
            List<string> periods;
            try
            {
                meters = AppRepositories.GetWaterMeters().Where(m => m.Status == "active").ToList();
                periods = AppRepositories.GetBillingPeriodCodes();
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi tải dữ liệu ghi chỉ số: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (meters.Count == 0)
            {
                UiTheme.ShowMessage("Hiện chưa có đồng hồ nước nào đang hoạt động để ghi chỉ số.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (Form dlg = new Form())
            {
                dlg.Text = "Ghi nhận chỉ số nước theo kỳ";
                dlg.Width = 490;
                dlg.Height = 404;
                UiTheme.StyleModalDialog(dlg);

                Label l1 = new Label { Text = "Kỳ ghi (MM/yyyy)", Location = new Point(20, 24), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboPeriod = new ComboBox { Location = new Point(190, 20), Width = 260 };
                cboPeriod.Items.AddRange(periods.ToArray());
                cboPeriod.Text = periods[0];

                Label l2 = new Label { Text = "Đồng hồ nước *", Location = new Point(20, 64), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboMeter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(190, 60), Width = 260, DataSource = meters, DisplayMember = "MeterCode", ValueMember = "Id" };

                Label l3 = new Label { Text = "Chỉ số đầu kỳ", Location = new Point(20, 104), AutoSize = true, Font = UiTheme.FontBold };
                NumericUpDown numPrev = new NumericUpDown { Location = new Point(190, 100), Width = 260, Maximum = 999999, DecimalPlaces = 2 };

                Label l4 = new Label { Text = "Chỉ số cuối kỳ", Location = new Point(20, 144), AutoSize = true, Font = UiTheme.FontBold };
                NumericUpDown numCurr = new NumericUpDown { Location = new Point(190, 140), Width = 260, Maximum = 999999, DecimalPlaces = 2 };

                Label l5 = new Label { Text = "Loại ghi chỉ số", Location = new Point(20, 184), AutoSize = true, Font = UiTheme.FontBold };
                ComboBox cboType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(190, 180), Width = 260 };
                cboType.Items.AddRange(new object[] {
                    new UiTheme.UiOption("normal", "Ghi bình thường"),
                    new UiTheme.UiOption("rollover", "Quay vòng đồng hồ"),
                    new UiTheme.UiOption("replacement", "Thay thế đồng hồ"),
                    new UiTheme.UiOption("broken_estimate", "Ước tính khi hỏng")
                });
                cboType.SelectedIndex = 0;

                Label l6 = new Label { Text = "Ngưỡng quay vòng", Location = new Point(20, 224), AutoSize = true, Font = UiTheme.FontBold };
                NumericUpDown numMax = new NumericUpDown { Location = new Point(190, 220), Width = 260, Maximum = 999999, DecimalPlaces = 2, Value = 10000, Enabled = false };

                Label lblCalcPreview = new Label
                {
                    Location = new Point(20, 264),
                    AutoSize = true,
                    MaximumSize = new Size(430, 0),
                    Font = UiTheme.FontBold,
                    ForeColor = UiTheme.Primary
                };

                Action updateCalcPreview = delegate
                {
                    string rType = UiTheme.GetOptionValue(cboType, "normal");
                    numMax.Enabled = (rType == "rollover");
                    try
                    {
                        decimal? maxScale = rType == "rollover" ? (decimal?)numMax.Value : null;
                        decimal q = BillingCalculator.ComputeConsumption(numPrev.Value, numCurr.Value, rType, maxScale);
                        lblCalcPreview.ForeColor = UiTheme.Primary;
                        lblCalcPreview.Text = string.Format("Sản lượng tiêu thụ tạm tính: {0:0.##} m³", q);
                    }
                    catch (Exception ex)
                    {
                        lblCalcPreview.ForeColor = UiTheme.Danger;
                        lblCalcPreview.Text = ex.Message;
                    }
                };

                cboMeter.SelectedIndexChanged += delegate
                {
                    WaterMeter m = cboMeter.SelectedItem as WaterMeter;
                    if (m != null) { numPrev.Value = m.LastReading; numCurr.Value = m.LastReading; }
                    updateCalcPreview();
                };
                numPrev.ValueChanged += delegate { updateCalcPreview(); };
                numCurr.ValueChanged += delegate { updateCalcPreview(); };
                cboType.SelectedIndexChanged += delegate { updateCalcPreview(); };
                numMax.ValueChanged += delegate { updateCalcPreview(); };
                if (meters.Count > 0) { numPrev.Value = meters[0].LastReading; numCurr.Value = meters[0].LastReading; }
                updateCalcPreview();

                ErpButton btnSave = new ErpButton { Text = "Lưu chỉ số", Kind = ErpButtonKind.Primary, Width = 140 };
                UiTheme.AlignBottomRight(dlg, btnSave, 310, 24);
                btnSave.Click += delegate
                {
                    if (cboMeter.SelectedValue == null)
                    {
                        UiTheme.ShowMessage("Vui lòng chọn đồng hồ nước.", "Lỗi nhập liệu");
                        return;
                    }
                    try
                    {
                        string rType = UiTheme.GetOptionValue(cboType, "normal");
                        decimal? maxScale = rType == "rollover" ? (decimal?)numMax.Value : null;
                        int? uid = AuthService.CurrentUser != null ? (int?)AuthService.CurrentUser.Id : null;
                        AppRepositories.RecordReading(cboPeriod.Text, Convert.ToInt32(cboMeter.SelectedValue),
                            numPrev.Value, numCurr.Value, rType, maxScale, DateTime.Today, uid, "");
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex) { UiTheme.ShowMessage(ex.Message, "Lỗi nhập chỉ số"); }
                };

                dlg.Controls.AddRange(new Control[] { l1, cboPeriod, l2, cboMeter, l3, numPrev, l4, numCurr, l5, cboType, l6, numMax, lblCalcPreview, btnSave });
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    UiTheme.ShowMessage("Đã ghi nhận chỉ số thành công.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
            }
        }

        private void OnExportExcelClick(object sender, EventArgs e)
        {
            if (allReadings == null || allReadings.Count == 0)
            {
                UiTheme.ShowMessage("Không có dữ liệu chỉ số để xuất Excel.", "AquaBill");
                return;
            }
            string q = (txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            int fIdx = cboInvoiceFilter.SelectedIndex;
            List<MeterReading> snapshot = allReadings.Where(r =>
                (string.IsNullOrEmpty(q) || r.MeterCode.ToLowerInvariant().Contains(q) || r.CustomerName.ToLowerInvariant().Contains(q)) &&
                (fIdx <= 0 || (fIdx == 1 && !r.Invoiced) || (fIdx == 2 && r.Invoiced))
            ).ToList();
            if (snapshot.Count == 0) { UiTheme.ShowMessage("Không có dòng chỉ số phù hợp bộ lọc.", "AquaBill"); return; }

            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Excel Workbook (*.xlsx)|*.xlsx", FileName = "AquaBill_ChiSoNuoc.xlsx" })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;
                string path = sfd.FileName;
                List<ExcelColumnDef> cols = new List<ExcelColumnDef>
                {
                    new ExcelColumnDef("Kỳ ghi", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((MeterReading)x).Period),
                    new ExcelColumnDef("Mã ĐH", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((MeterReading)x).MeterCode),
                    new ExcelColumnDef("Khách hàng", ExcelCellFormat.Text, ExcelAlign.Left, false, x => ((MeterReading)x).CustomerName),
                    new ExcelColumnDef("Đầu kỳ", ExcelCellFormat.Quantity, ExcelAlign.Right, false, x => ((MeterReading)x).PreviousReading),
                    new ExcelColumnDef("Cuối kỳ", ExcelCellFormat.Quantity, ExcelAlign.Right, false, x => ((MeterReading)x).CurrentReading),
                    new ExcelColumnDef("Tiêu thụ (m³)", ExcelCellFormat.Quantity, ExcelAlign.Right, true, x => ((MeterReading)x).Consumption),
                    new ExcelColumnDef("Loại ghi", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((MeterReading)x).ReadingType),
                    new ExcelColumnDef("Ngày ghi", ExcelCellFormat.Date, ExcelAlign.Center, false, x => ((MeterReading)x).ReadingDate),
                    new ExcelColumnDef("Trạng thái HĐ", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((MeterReading)x).Invoiced ? "Đã lập HĐ" : "Chờ lập HĐ")
                };

                UiTheme.RunAsync(
                    this,
                    delegate
                    {
                        ExcelService.ExportWorkbook(path, "BẢNG KÊ CHỈ SỐ NƯỚC THEO KỲ",
                            string.Format("Ngày xuất: {0:dd/MM/yyyy HH:mm} | Tổng số bản ghi: {1}", DateTime.Now, snapshot.Count), cols, snapshot);
                        return true;
                    },
                    delegate
                    {
                        UiTheme.ShowMessage("Đã xuất file Excel chỉ số nước (.xlsx) thành công!\n" + path, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                Title = "Chọn file Excel (.xlsx, .xls, .csv) bảng chỉ số nước",
                Filter = "Excel & CSV (*.xlsx;*.xls;*.csv)|*.xlsx;*.xls;*.csv"
            })
            {
                if (ofd.ShowDialog() != DialogResult.OK) return;
                string filePath = ofd.FileName;
                UiTheme.RunAsync(
                    this,
                    delegate { return ExcelService.PreviewReadingsFromFile(filePath); },
                    delegate(List<ReadingImportPreviewRow> preview)
                    {
                        ShowReadingImportDialog(preview);
                    },
                    delegate(Exception ex)
                    {
                        UiTheme.ShowMessage(ex.Message, "Lỗi đọc file Excel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    });
            }
        }

        private void ShowReadingImportDialog(List<ReadingImportPreviewRow> preview)
        {
            int validCount = preview.Count(r => r.IsValid);
            int errorCount = preview.Count - validCount;

            using (Form dlg = new Form())
            {
                dlg.Text = "Xem trước dữ liệu nhập Chỉ số nước từ tệp Excel";
                dlg.Width = 900;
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

                DataGridView pvGrid = new DataGridView { Location = new Point(16, 44), Size = new Size(852, 370) };
                UiTheme.StyleGrid(pvGrid);
                pvGrid.Columns.Add("Row", "Dòng");
                pvGrid.Columns.Add("Period", "Kỳ ghi");
                pvGrid.Columns.Add("Meter", "Mã ĐH");
                pvGrid.Columns.Add("Prev", "Đầu kỳ");
                pvGrid.Columns.Add("Curr", "Cuối kỳ");
                pvGrid.Columns.Add("Cons", "Tiêu thụ (m³)");
                pvGrid.Columns.Add("Type", "Loại ghi");
                pvGrid.Columns.Add("Check", "Kết quả kiểm tra");
                pvGrid.Columns["Row"].FillWeight = 45f;
                pvGrid.Columns["Period"].FillWeight = 65f;
                pvGrid.Columns["Meter"].FillWeight = 75f;
                pvGrid.Columns["Prev"].FillWeight = 70f;
                pvGrid.Columns["Curr"].FillWeight = 70f;
                pvGrid.Columns["Cons"].FillWeight = 80f;
                pvGrid.Columns["Type"].FillWeight = 75f;
                pvGrid.Columns["Check"].FillWeight = 180f;

                foreach (ReadingImportPreviewRow row in preview)
                {
                    int idx = pvGrid.Rows.Add(row.ExcelRowNumber, row.PeriodCode, row.MeterCode, row.PreviousReading, row.CurrentReading,
                        row.IsValid ? row.Consumption.ToString("0.##") : "-", row.ReadingType, row.IsValid ? "Hợp lệ" : row.ErrorMessage);
                    pvGrid.Rows[idx].Cells["Check"].Style.ForeColor = row.IsValid ? UiTheme.Success : UiTheme.Danger;
                }

                ErpButton btnTemplate = new ErpButton { Text = "Tải file mẫu .xlsx", Kind = ErpButtonKind.Secondary, Location = new Point(16, 428), Width = 156, Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
                btnTemplate.Click += delegate
                {
                    using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = "Mau_Nhap_ChiSoNuoc.xlsx" })
                    {
                        if (sfd.ShowDialog() != DialogResult.OK) return;
                        List<ReadingImportPreviewRow> sample = new List<ReadingImportPreviewRow>
                        {
                            new ReadingImportPreviewRow { PeriodCode = DateTime.Today.ToString("MM/yyyy"), MeterCode = "DH-1006", PreviousReading = 3890m, CurrentReading = 3925m, ReadingType = "normal", ReadingDate = DateTime.Today, Note = "Ghi từ file Excel" }
                        };
                        List<ExcelColumnDef> cols = new List<ExcelColumnDef>
                        {
                            new ExcelColumnDef("Kỳ ghi", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((ReadingImportPreviewRow)x).PeriodCode),
                            new ExcelColumnDef("Mã ĐH", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((ReadingImportPreviewRow)x).MeterCode),
                            new ExcelColumnDef("Đầu kỳ", ExcelCellFormat.Quantity, ExcelAlign.Right, false, x => ((ReadingImportPreviewRow)x).PreviousReading),
                            new ExcelColumnDef("Cuối kỳ", ExcelCellFormat.Quantity, ExcelAlign.Right, false, x => ((ReadingImportPreviewRow)x).CurrentReading),
                            new ExcelColumnDef("Loại ghi", ExcelCellFormat.Text, ExcelAlign.Center, false, x => ((ReadingImportPreviewRow)x).ReadingType),
                            new ExcelColumnDef("Ngày ghi", ExcelCellFormat.Date, ExcelAlign.Center, false, x => ((ReadingImportPreviewRow)x).ReadingDate),
                            new ExcelColumnDef("Ghi chú", ExcelCellFormat.Text, ExcelAlign.Left, false, x => ((ReadingImportPreviewRow)x).Note)
                        };
                        try
                        {
                            ExcelService.ExportWorkbook(sfd.FileName, "MẪU NHẬP CHỈ SỐ NƯỚC", "Điền dữ liệu từ dòng 4 trở xuống", cols, sample);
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
                    int? uid = AuthService.CurrentUser != null ? (int?)AuthService.CurrentUser.Id : null;
                    UiTheme.RunAsync(
                        dlg,
                        delegate { return ExcelService.ImportReadingsTransactional(preview, uid); },
                        delegate(int count)
                        {
                            UiTheme.ShowMessage(string.Format("Đã nhập thành công {0} bản ghi chỉ số vào SQL Server!", count), "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
