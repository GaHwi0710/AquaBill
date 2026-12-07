using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Reports;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class CrystalReportsControl : UserControl
    {
        private int selectedReportIndex = 0;
        private bool isBindingData = false;
        private readonly List<Panel> optionCards = new List<Panel>();
        private FlowLayoutPanel leftStack;

        private Panel invoicePickSection;
        private ComboBox cboInvoice;
        private Panel customerPickSection;
        private ComboBox cboCustomer;
        private Panel paymentPickSection;
        private ComboBox cboPayment;
        private Panel debtPickSection;
        private ComboBox cboDebt;

        private ComboBox cboZoom;
        private Label lblPreviewTitle;
        private PrintPreviewControl previewControl;
        private PrintDocument currentDoc;

        private List<Invoice> invoices = new List<Invoice>();
        private List<Customer> customers = new List<Customer>();
        private List<Payment> payments = new List<Payment>();
        private List<DebtRow> debts = new List<DebtRow>();

        public CrystalReportsControl()
        {
            BackColor = UiTheme.Background;
            DoubleBuffered = true;
            BuildUi();
            LoadAllReportData();
        }

        private void BuildUi()
        {
            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Báo cáo  /  Trung tâm Báo cáo & In ấn",
                "Trung tâm Báo cáo & In ấn Chứng từ",
                "Chọn mẫu hóa đơn, chứng từ hoặc báo cáo ở cột trái để xem trước bản in trực tiếp và xuất in.");

            TableLayoutPanel mainSplit = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = UiTheme.Background,
                Padding = new Padding(0, 4, 0, 0)
            };
            mainSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 368f));
            mainSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            mainSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // LEFT PANE: Report Selector & Actions
            ErpCard leftCard = new ErpCard
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 12, 0),
                Padding = new Padding(14)
            };

            leftStack = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = UiTheme.Surface,
                Margin = new Padding(0)
            };

            Label lblLeftHdr = new Label
            {
                Text = "CHỌN MẪU CHỨNG TỪ & BÁO CÁO",
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.PrimaryDark,
                AutoSize = true,
                UseMnemonic = false,
                Margin = new Padding(0, 0, 0, 10)
            };
            leftStack.Controls.Add(lblLeftHdr);

            const int cardWidth = 304;
            AddOptionCard(leftStack, cardWidth, 0, "1. Hóa đơn Tiền nước sạch", "In chi tiết bậc thang tiêu thụ, VAT và phí BVMT theo từng hóa đơn.");
            AddOptionCard(leftStack, cardWidth, 1, "2. Báo cáo Doanh thu & Sản lượng", "Tổng hợp doanh thu phải thu, đã thu, còn nợ theo kỳ và nhóm KH.");
            AddOptionCard(leftStack, cardWidth, 2, "3. Báo cáo Công nợ theo tuổi nợ", "Danh sách hóa đơn dư nợ, số ngày quá hạn và phân nhóm tuổi nợ.");
            AddOptionCard(leftStack, cardWidth, 3, "4. Bảng kê Hóa đơn Bán ra (GTGT 5%)", "Liệt kê hóa đơn phát hành, doanh số chưa thuế, VAT 5% và phí BVMT.");
            AddOptionCard(leftStack, cardWidth, 4, "5. Sổ ghi chỉ số Đồng hồ nước", "Danh sách ghi chỉ số kỳ trước, kỳ này, sản lượng tiêu thụ theo kỳ.");
            AddOptionCard(leftStack, cardWidth, 5, "6. Phiếu đăng ký sử dụng nước sạch", "In phiếu tiếp nhận thông tin đăng ký và gắn đồng hồ cho khách hàng.");
            AddOptionCard(leftStack, cardWidth, 6, "7. Hợp đồng dịch vụ cấp nước", "In hợp đồng cung cấp nước sạch giữa đơn vị cấp nước và khách hàng.");
            AddOptionCard(leftStack, cardWidth, 7, "8. Biên lai Thu tiền (Mẫu số 06-TT)", "In biên lai thu tiền nước sạch theo từng giao dịch thanh toán.");
            AddOptionCard(leftStack, cardWidth, 8, "9. Giấy báo nợ tiền nước quá hạn", "In thông báo nhắc nợ, số tiền còn nợ và nhóm tuổi nợ gửi khách hàng.");

            invoicePickSection = CreatePickerSection("Chọn hóa đơn cần xem / in:", cardWidth, out cboInvoice,
                delegate { if (!isBindingData && selectedReportIndex == 0) RefreshLivePreview(); });
            leftStack.Controls.Add(invoicePickSection);

            customerPickSection = CreatePickerSection("Chọn khách hàng cần in phiếu / HĐ:", cardWidth, out cboCustomer,
                delegate { if (!isBindingData && (selectedReportIndex == 5 || selectedReportIndex == 6)) RefreshLivePreview(); });
            leftStack.Controls.Add(customerPickSection);

            paymentPickSection = CreatePickerSection("Chọn giao dịch thanh toán (06-TT):", cardWidth, out cboPayment,
                delegate { if (!isBindingData && selectedReportIndex == 7) RefreshLivePreview(); });
            leftStack.Controls.Add(paymentPickSection);

            debtPickSection = CreatePickerSection("Chọn hóa đơn còn nợ (Giấy báo nợ):", cardWidth, out cboDebt,
                delegate { if (!isBindingData && selectedReportIndex == 8) RefreshLivePreview(); });
            leftStack.Controls.Add(debtPickSection);

            ErpButton btnPrint = new ErpButton
            {
                Text = "In ra máy in",
                Kind = ErpButtonKind.Primary,
                Icon = ErpIcon.Printer,
                AutoFitWidth = false,
                Width = cardWidth,
                Height = 38,
                Margin = new Padding(0, 6, 0, 8)
            };
            btnPrint.Click += OnPrintDirectClick;

            ErpButton btnFullPreview = new ErpButton
            {
                Text = "Mở xem toàn màn hình",
                Kind = ErpButtonKind.Secondary,
                Icon = ErpIcon.Invoice,
                AutoFitWidth = false,
                Width = cardWidth,
                Height = 36,
                Margin = new Padding(0, 0, 0, 8)
            };
            btnFullPreview.Click += OnOpenFullPreviewClick;

            ErpButton btnRefresh = new ErpButton
            {
                Text = "Làm mới dữ liệu",
                Kind = ErpButtonKind.Secondary,
                Icon = ErpIcon.Refresh,
                AutoFitWidth = false,
                Width = cardWidth,
                Height = 36,
                Margin = new Padding(0, 0, 0, 8)
            };
            btnRefresh.Click += delegate { LoadAllReportData(); };

            leftStack.Controls.AddRange(new Control[] { btnPrint, btnFullPreview, btnRefresh });
            leftCard.Controls.Add(leftStack);

            // RIGHT PANE: Live Embedded PrintPreview
            ErpCard rightCard = new ErpCard
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                Padding = new Padding(14)
            };

            Panel previewTopBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = UiTheme.Surface,
                Padding = new Padding(0, 0, 0, 8)
            };
            Panel topLine = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = UiTheme.Border };

            lblPreviewTitle = new Label
            {
                Text = "Xem trước: Hóa đơn Tiền nước sạch",
                Font = UiTheme.FontSection,
                ForeColor = UiTheme.TextPrimary,
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Padding = new Padding(2, 0, 12, 0),
                UseMnemonic = false
            };

            FlowLayoutPanel zoomBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = UiTheme.Surface,
                Margin = new Padding(0)
            };
            Label lZoom = new Label
            {
                Text = "Thu phóng:",
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.TextSecondary,
                AutoSize = true,
                Margin = new Padding(0, 9, 8, 0)
            };
            cboZoom = new ComboBox();
            cboZoom.Items.AddRange(new object[] {
                new UiTheme.UiOption("auto", "Tự động vừa trang"),
                new UiTheme.UiOption("0.75", "75%"),
                new UiTheme.UiOption("1.0", "100%"),
                new UiTheme.UiOption("1.25", "125%")
            });
            cboZoom.SelectedIndex = 0;
            cboZoom.SelectedIndexChanged += delegate { ApplyZoom(); };
            ErpCard zoomWrap = UiTheme.CreateComboWrapper(cboZoom, 165, new Padding(0));

            zoomBar.Controls.Add(lZoom);
            zoomBar.Controls.Add(zoomWrap);
            previewTopBar.Controls.Add(lblPreviewTitle);
            previewTopBar.Controls.Add(zoomBar);
            previewTopBar.Controls.Add(topLine);

            Panel previewSurface = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(224, 236, 248),
                Padding = new Padding(8)
            };

            previewControl = new PrintPreviewControl
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(224, 236, 248),
                UseAntiAlias = true,
                AutoZoom = true
            };
            previewControl.HandleCreated += delegate
            {
                if (previewControl.Document != null)
                {
                    previewControl.InvalidatePreview();
                }
            };
            previewSurface.Controls.Add(previewControl);

            rightCard.Controls.Add(previewSurface);
            rightCard.Controls.Add(previewTopBar);

            mainSplit.Controls.Add(leftCard, 0, 0);
            mainSplit.Controls.Add(rightCard, 1, 0);

            Controls.Add(mainSplit);
            Controls.Add(header);

            UpdateOptionCardStyles();
        }

        private static Panel CreatePickerSection(string labelText, int width, out ComboBox combo, EventHandler onChanged)
        {
            Panel section = new Panel
            {
                Width = width,
                Height = 72,
                BackColor = UiTheme.Surface,
                Margin = new Padding(0, 6, 0, 6),
                Visible = false
            };
            Label lbl = new Label
            {
                Text = labelText,
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.TextPrimary,
                AutoSize = true,
                Location = new Point(0, 2),
                UseMnemonic = false
            };
            combo = new ComboBox();
            combo.SelectedIndexChanged += onChanged;
            ErpCard wrap = UiTheme.CreateComboWrapper(combo, width, new Padding(0));
            wrap.Location = new Point(0, 26);
            section.Controls.Add(lbl);
            section.Controls.Add(wrap);
            return section;
        }

        private void AddOptionCard(FlowLayoutPanel stack, int width, int index, string title, string desc)
        {
            Panel p = new Panel
            {
                Width = width,
                Height = 72,
                Margin = new Padding(0, 0, 0, 8),
                Cursor = Cursors.Hand,
                BackColor = UiTheme.Background
            };

            p.Paint += delegate(object s, PaintEventArgs e)
            {
                bool active = (selectedReportIndex == index);
                Color bg = active ? UiTheme.SurfaceTint : UiTheme.SurfaceTintSoft;
                Color bd = active ? UiTheme.Primary : UiTheme.Border;
                using (SolidBrush br = new SolidBrush(bg))
                {
                    e.Graphics.FillRectangle(br, p.ClientRectangle);
                }
                using (Pen pen = new Pen(bd, active ? 1.5f : 1f))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                }
                if (active)
                {
                    using (SolidBrush bar = new SolidBrush(UiTheme.Primary))
                    {
                        e.Graphics.FillRectangle(bar, 0, 0, 5, p.Height);
                    }
                }
            };

            Label lTitle = new Label
            {
                Text = title,
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.TextPrimary,
                Location = new Point(12, 8),
                Size = new Size(width - 20, 22),
                UseMnemonic = false,
                Cursor = Cursors.Hand
            };
            Label lDesc = new Label
            {
                Text = desc,
                Font = new Font("Segoe UI", 8.3f),
                ForeColor = UiTheme.TextSecondary,
                Location = new Point(12, 32),
                Size = new Size(width - 20, 34),
                UseMnemonic = false,
                Cursor = Cursors.Hand
            };

            EventHandler pick = delegate
            {
                selectedReportIndex = index;
                UpdateOptionCardStyles();
                RefreshLivePreview();
            };
            p.Click += pick;
            lTitle.Click += pick;
            lDesc.Click += pick;

            p.Controls.Add(lTitle);
            p.Controls.Add(lDesc);
            optionCards.Add(p);
            stack.Controls.Add(p);
        }

        private void UpdateOptionCardStyles()
        {
            foreach (Panel p in optionCards)
            {
                p.Invalidate();
            }
            if (invoicePickSection != null) invoicePickSection.Visible = (selectedReportIndex == 0);
            if (customerPickSection != null) customerPickSection.Visible = (selectedReportIndex == 5 || selectedReportIndex == 6);
            if (paymentPickSection != null) paymentPickSection.Visible = (selectedReportIndex == 7);
            if (debtPickSection != null) debtPickSection.Visible = (selectedReportIndex == 8);

            if (lblPreviewTitle != null)
            {
                if (selectedReportIndex == 0) lblPreviewTitle.Text = "Xem trước: Hóa đơn Tiền nước sạch";
                else if (selectedReportIndex == 1) lblPreviewTitle.Text = "Xem trước: Báo cáo Doanh thu & Sản lượng";
                else if (selectedReportIndex == 2) lblPreviewTitle.Text = "Xem trước: Báo cáo Công nợ theo tuổi nợ";
                else if (selectedReportIndex == 3) lblPreviewTitle.Text = "Xem trước: Bảng kê Hóa đơn Bán ra (GTGT 5%)";
                else if (selectedReportIndex == 4) lblPreviewTitle.Text = "Xem trước: Sổ ghi chỉ số Đồng hồ nước";
                else if (selectedReportIndex == 5) lblPreviewTitle.Text = "Xem trước: Phiếu đăng ký sử dụng nước sạch";
                else if (selectedReportIndex == 6) lblPreviewTitle.Text = "Xem trước: Hợp đồng dịch vụ cấp nước";
                else if (selectedReportIndex == 7) lblPreviewTitle.Text = "Xem trước: Biên lai Thu tiền (Mẫu số 06-TT)";
                else lblPreviewTitle.Text = "Xem trước: Giấy báo nợ tiền nước quá hạn";
            }
        }

        private class ReportOption<T>
        {
            public T Item { get; set; }
            public string Label { get; set; }
            public override string ToString() { return Label; }
        }

        private class ReportDataBundle
        {
            public List<Invoice> Invoices { get; set; }
            public List<Customer> Customers { get; set; }
            public List<Payment> Payments { get; set; }
            public List<DebtRow> Debts { get; set; }
        }

        private void LoadAllReportData()
        {
            UiTheme.RunAsync(
                this,
                delegate
                {
                    return new ReportDataBundle
                    {
                        Invoices = AppRepositories.GetInvoices(),
                        Customers = AppRepositories.GetCustomers(),
                        Payments = AppRepositories.GetPayments(),
                        Debts = AppRepositories.GetDebtRows()
                    };
                },
                delegate(ReportDataBundle data)
                {
                    isBindingData = true;
                    try
                    {
                        invoices = data.Invoices ?? new List<Invoice>();
                        customers = data.Customers ?? new List<Customer>();
                        payments = data.Payments ?? new List<Payment>();
                        debts = data.Debts ?? new List<DebtRow>();

                        cboInvoice.Items.Clear();
                        foreach (Invoice inv in invoices)
                        {
                            cboInvoice.Items.Add(new ReportOption<Invoice>
                            {
                                Item = inv,
                                Label = string.Format("{0} – {1} ({2} | {3:N0}đ)",
                                    inv.InvoiceCode, inv.CustomerName, inv.Period, inv.TotalAmount)
                            });
                        }
                        if (cboInvoice.Items.Count > 0) cboInvoice.SelectedIndex = 0;

                        cboCustomer.Items.Clear();
                        foreach (Customer cust in customers)
                        {
                            cboCustomer.Items.Add(new ReportOption<Customer>
                            {
                                Item = cust,
                                Label = string.Format("{0} – {1} ({2})",
                                    cust.CustomerCode, cust.FullName, cust.CustomerTypeName)
                            });
                        }
                        if (cboCustomer.Items.Count > 0) cboCustomer.SelectedIndex = 0;

                        cboPayment.Items.Clear();
                        foreach (Payment p in payments)
                        {
                            cboPayment.Items.Add(new ReportOption<Payment>
                            {
                                Item = p,
                                Label = string.Format("{0} – {1} ({2:N0}đ)",
                                    p.TransactionCode, p.CustomerName, p.Amount)
                            });
                        }
                        if (cboPayment.Items.Count > 0) cboPayment.SelectedIndex = 0;

                        cboDebt.Items.Clear();
                        foreach (DebtRow d in debts)
                        {
                            cboDebt.Items.Add(new ReportOption<DebtRow>
                            {
                                Item = d,
                                Label = string.Format("{0} – {1} (Nợ {2:N0}đ)",
                                    d.InvoiceCode, d.CustomerName, d.RemainingAmount)
                            });
                        }
                        if (cboDebt.Items.Count > 0) cboDebt.SelectedIndex = 0;
                    }
                    finally
                    {
                        isBindingData = false;
                    }
                    RefreshLivePreview();
                    if (leftStack != null) leftStack.AutoScrollPosition = new Point(0, 0);
                },
                delegate(Exception ex)
                {
                    UiTheme.ShowMessage("Lỗi tải dữ liệu in ấn: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private PrintDocument BuildActiveDocument()
        {
            if (selectedReportIndex == 0)
            {
                ReportOption<Invoice> opt = cboInvoice.SelectedItem as ReportOption<Invoice>;
                if (opt == null || opt.Item == null) return null;
                return CrystalReportService.CreateInvoicePrintDocument(opt.Item.Id);
            }
            if (selectedReportIndex == 1)
            {
                return CrystalReportService.CreateRevenuePrintDocument();
            }
            if (selectedReportIndex == 2)
            {
                return CrystalReportService.CreateDebtPrintDocument();
            }
            if (selectedReportIndex == 3)
            {
                return CrystalReportService.CreateVatSalesLedgerDocument();
            }
            if (selectedReportIndex == 4)
            {
                return CrystalReportService.CreateReadingBookDocument(AppRepositories.GetReadings());
            }
            if (selectedReportIndex == 5 || selectedReportIndex == 6)
            {
                ReportOption<Customer> cOpt = cboCustomer.SelectedItem as ReportOption<Customer>;
                if (cOpt == null || cOpt.Item == null) return null;
                return selectedReportIndex == 5
                    ? CrystalReportService.CreateRegistrationFormDocument(cOpt.Item)
                    : CrystalReportService.CreateWaterContractDocument(cOpt.Item);
            }
            if (selectedReportIndex == 7)
            {
                ReportOption<Payment> pOpt = cboPayment.SelectedItem as ReportOption<Payment>;
                if (pOpt == null || pOpt.Item == null) return null;
                Invoice inv = AppRepositories.GetInvoiceById(pOpt.Item.InvoiceId);
                return CrystalReportService.CreatePaymentReceiptDocument(pOpt.Item, inv);
            }
            ReportOption<DebtRow> dOpt = cboDebt.SelectedItem as ReportOption<DebtRow>;
            if (dOpt == null || dOpt.Item == null) return null;
            Invoice debtInv = AppRepositories.GetInvoiceById(dOpt.Item.InvoiceId);
            return CrystalReportService.CreateDebtNoticeDocument(dOpt.Item, debtInv);
        }

        private void RefreshLivePreview()
        {
            try
            {
                PrintDocument nextDoc = BuildActiveDocument();
                PrintDocument oldDoc = currentDoc;
                currentDoc = nextDoc;
                previewControl.Document = currentDoc;
                ApplyZoom();
                if (previewControl.IsHandleCreated && currentDoc != null)
                {
                    previewControl.InvalidatePreview();
                }
                if (oldDoc != null)
                {
                    oldDoc.Dispose();
                }
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Không thể tạo bản xem trước: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyZoom()
        {
            if (previewControl == null || cboZoom == null) return;
            string z = UiTheme.GetOptionValue(cboZoom, "auto");
            if (z == "auto")
            {
                previewControl.AutoZoom = true;
            }
            else
            {
                double val;
                if (double.TryParse(z, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out val))
                {
                    previewControl.AutoZoom = false;
                    previewControl.Zoom = val;
                }
            }
        }

        private void OnPrintDirectClick(object sender, EventArgs e)
        {
            try
            {
                using (PrintDocument doc = BuildActiveDocument())
                {
                    if (doc == null)
                    {
                        UiTheme.ShowMessage("Chưa có dữ liệu chứng từ để in.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    using (PrintDialog pd = new PrintDialog { Document = doc, UseEXDialog = true })
                    {
                        if (pd.ShowDialog() == DialogResult.OK)
                        {
                            doc.Print();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi khi in: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnOpenFullPreviewClick(object sender, EventArgs e)
        {
            try
            {
                if (selectedReportIndex == 0)
                {
                    ReportOption<Invoice> opt = cboInvoice.SelectedItem as ReportOption<Invoice>;
                    if (opt == null || opt.Item == null)
                    {
                        UiTheme.ShowMessage("Vui lòng chọn một hóa đơn để xem trước.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    CrystalReportService.PreviewInvoice(opt.Item.Id);
                }
                else if (selectedReportIndex == 1)
                {
                    CrystalReportService.PreviewRevenueReport();
                }
                else if (selectedReportIndex == 2)
                {
                    CrystalReportService.PreviewDebtReport();
                }
                else if (selectedReportIndex == 3)
                {
                    CrystalReportService.PreviewVatSalesLedger();
                }
                else if (selectedReportIndex == 4)
                {
                    CrystalReportService.PreviewReadingBook(AppRepositories.GetReadings());
                }
                else if (selectedReportIndex == 5 || selectedReportIndex == 6)
                {
                    ReportOption<Customer> cOpt = cboCustomer.SelectedItem as ReportOption<Customer>;
                    if (cOpt == null || cOpt.Item == null)
                    {
                        UiTheme.ShowMessage("Vui lòng chọn một khách hàng để xem trước.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    if (selectedReportIndex == 5) CrystalReportService.PreviewRegistrationForm(cOpt.Item);
                    else CrystalReportService.PreviewWaterContract(cOpt.Item);
                }
                else if (selectedReportIndex == 7)
                {
                    ReportOption<Payment> pOpt = cboPayment.SelectedItem as ReportOption<Payment>;
                    if (pOpt == null || pOpt.Item == null)
                    {
                        UiTheme.ShowMessage("Không có giao dịch thanh toán nào để in biên lai.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    CrystalReportService.PreviewPaymentReceipt(pOpt.Item);
                }
                else
                {
                    ReportOption<DebtRow> dOpt = cboDebt.SelectedItem as ReportOption<DebtRow>;
                    if (dOpt == null || dOpt.Item == null)
                    {
                        UiTheme.ShowMessage("Không có hóa đơn nợ quá hạn nào để in giấy báo nợ.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    CrystalReportService.PreviewDebtNotice(dOpt.Item);
                }
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi mở bản in: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (previewControl != null)
                {
                    previewControl.Document = null;
                }
                if (currentDoc != null)
                {
                    currentDoc.Dispose();
                    currentDoc = null;
                }
            }
            base.Dispose(disposing);
        }
    }
}
