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
        private SoftwarePrintPreviewControl previewControl;
        private CrystalReportService.AquaPrintSource currentSource;
        private TableLayoutPanel mainSplit;
        private ErpButton btnPrint;
        private ErpButton btnExportPng;
        private ErpButton btnFullPreview;
        private ErpButton btnRefresh;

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

            mainSplit = new TableLayoutPanel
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

            const int cardWidth = 282;
            AddOptionCard(leftStack, cardWidth, 0, "1. Phiếu báo Tiền nước & Bảng kê (Nội bộ)", "Bảng kê chi tiết bậc giá, VAT, BVMT (không thay thế HĐĐT GTGT).");
            AddOptionCard(leftStack, cardWidth, 1, "2. Báo cáo Doanh thu & Sản lượng", "Tổng hợp doanh thu, sản lượng, đã thu, còn nợ (TT 99/2025/TT-BTC).");
            AddOptionCard(leftStack, cardWidth, 2, "3. Báo cáo Công nợ (Mẫu S31-DN)", "Tổng hợp công nợ phải thu TK 131 theo tuổi nợ (TT 99/2025/TT-BTC).");
            AddOptionCard(leftStack, cardWidth, 3, "4. Bảng kê chứng từ nước (Nội bộ)", "Tổng hợp chứng từ phát sinh để đối chiếu nội bộ.");
            AddOptionCard(leftStack, cardWidth, 4, "5. Sổ ghi chỉ số Đồng hồ nước", "Danh sách ghi chỉ số theo kỳ, tổng sản lượng và xác nhận kiểm soát.");
            AddOptionCard(leftStack, cardWidth, 5, "6. Phiếu đăng ký sử dụng nước", "Tiếp nhận đăng ký, khảo sát và xác nhận lắp đặt đồng hồ nước.");
            AddOptionCard(leftStack, cardWidth, 6, "7. Hợp đồng dịch vụ cấp nước", "Theo NĐ 117/2007, TT 01/2008/TT-BXD và Luật 19/2023/QH15.");
            AddOptionCard(leftStack, cardWidth, 7, "8. Biên lai Thu tiền (Mẫu 06-TT)", "Biên lai thu tiền nước theo Thông tư 99/2025/TT-BTC.");
            AddOptionCard(leftStack, cardWidth, 8, "9. Giấy báo nợ tiền nước quá hạn", "Thông báo nợ cước quá hạn và yêu cầu thanh toán theo hợp đồng.");
            AddOptionCard(leftStack, cardWidth, 9, "10. Phiếu thu (Mẫu số 01-TT)", "Phiếu thu hạch toán sổ quỹ theo Thông tư 99/2025/TT-BTC.");

            invoicePickSection = CreatePickerSection("Chọn hóa đơn cần xem / in:", cardWidth, out cboInvoice,
                delegate { if (!isBindingData && selectedReportIndex == 0) RefreshLivePreview(); });
            leftStack.Controls.Add(invoicePickSection);

            customerPickSection = CreatePickerSection("Chọn khách hàng cần in phiếu / HĐ:", cardWidth, out cboCustomer,
                delegate { if (!isBindingData && (selectedReportIndex == 5 || selectedReportIndex == 6)) RefreshLivePreview(); });
            leftStack.Controls.Add(customerPickSection);

            paymentPickSection = CreatePickerSection("Chọn giao dịch (Mẫu 06-TT / 01-TT):", cardWidth, out cboPayment,
                delegate { if (!isBindingData && (selectedReportIndex == 7 || selectedReportIndex == 9)) RefreshLivePreview(); });
            leftStack.Controls.Add(paymentPickSection);

            debtPickSection = CreatePickerSection("Chọn hóa đơn còn nợ (Giấy báo nợ):", cardWidth, out cboDebt,
                delegate { if (!isBindingData && selectedReportIndex == 8) RefreshLivePreview(); });
            leftStack.Controls.Add(debtPickSection);

            btnPrint = new ErpButton
            {
                Text = "In ra máy in",
                Kind = ErpButtonKind.Primary,
                Icon = ErpIcon.Printer,
                AutoFitWidth = false,
                Width = cardWidth,
                Height = 38,
                Margin = new Padding(0, 8, 0, 8)
            };
            btnPrint.Click += OnPrintDirectClick;

            btnExportPng = new ErpButton
            {
                Text = "Lưu bản in ra ảnh (.png)",
                Kind = ErpButtonKind.Secondary,
                Icon = ErpIcon.Invoice,
                AutoFitWidth = false,
                Width = cardWidth,
                Height = 36,
                Margin = new Padding(0, 0, 0, 8)
            };
            btnExportPng.Click += OnExportPngClick;

            btnFullPreview = new ErpButton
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

            btnRefresh = new ErpButton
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

            leftStack.Controls.AddRange(new Control[] { btnPrint, btnExportPng, btnFullPreview, btnRefresh });
            leftCard.Controls.Add(leftStack);

            mainSplit.SizeChanged += delegate
            {
                int leftColW = Math.Min(450, Math.Max(352, (int)(mainSplit.ClientSize.Width * 0.34)));
                if ((int)mainSplit.ColumnStyles[0].Width != leftColW)
                {
                    mainSplit.ColumnStyles[0].Width = leftColW;
                }
            };

            leftStack.SizeChanged += delegate
            {
                RelayoutLeftStack();
            };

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
                Height = 52,
                BackColor = UiTheme.Surface,
                Padding = new Padding(0, 0, 0, 8)
            };
            Panel topLine = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = UiTheme.Border };

            lblPreviewTitle = new Label
            {
                Text = "Xem trước: Hóa đơn GTGT Tiền nước sạch",
                Font = UiTheme.FontBold,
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
                Margin = new Padding(0),
                Padding = new Padding(0, 2, 0, 0)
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
                new UiTheme.UiOption("1.25", "125%"),
                new UiTheme.UiOption("1.5", "150%")
            });
            cboZoom.SelectedIndex = 0;
            cboZoom.SelectedIndexChanged += delegate { ApplyZoom(); };
            int zoomW = Math.Max(214, TextRenderer.MeasureText("Tự động vừa trang", UiTheme.FontBody).Width + 72);
            ErpCard zoomWrap = UiTheme.CreateComboWrapper(cboZoom, zoomW, new Padding(0));

            zoomBar.Controls.Add(lZoom);
            zoomBar.Controls.Add(zoomWrap);
            previewTopBar.Controls.Add(lblPreviewTitle);
            previewTopBar.Controls.Add(zoomBar);
            previewTopBar.Controls.Add(topLine);

            ErpCard previewFrame = new ErpCard
            {
                Dock = DockStyle.Fill,
                FillColor = Color.FromArgb(221, 235, 247),
                BorderColor = UiTheme.Border,
                CornerRadius = 10,
                Padding = new Padding(2),
                Margin = new Padding(0, 8, 0, 0)
            };

            previewControl = new SoftwarePrintPreviewControl
            {
                Dock = DockStyle.Fill,
                AutoZoom = true
            };
            previewFrame.Controls.Add(previewControl);

            rightCard.Controls.Add(previewFrame);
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
            wrap.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            section.Controls.Add(lbl);
            section.Controls.Add(wrap);
            return section;
        }

        private void AddOptionCard(FlowLayoutPanel stack, int width, int index, string title, string desc)
        {
            Panel p = new Panel
            {
                Width = width,
                Height = 84,
                Margin = new Padding(0, 0, 0, 8),
                Cursor = Cursors.Hand,
                Tag = index,
                BackColor = Color.Transparent
            };
            bool hovered = false;
            typeof(Panel).InvokeMember("DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, p, new object[] { true });

            p.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                bool active = (selectedReportIndex == index);
                Color bg = active ? UiTheme.SurfaceTint : (hovered ? UiTheme.SurfaceTintSoft : Color.White);
                Color bd = active ? UiTheme.Primary : (hovered ? UiTheme.AccentLight : UiTheme.Border);
                Rectangle rect = new Rectangle(0, 0, Math.Max(10, p.Width - 1), Math.Max(10, p.Height - 1));
                using (System.Drawing.Drawing2D.GraphicsPath path = VectorIcons.CreateRoundRect(rect, 9))
                using (SolidBrush br = new SolidBrush(bg))
                using (Pen pen = new Pen(bd, active ? 1.5f : 1f))
                {
                    e.Graphics.FillPath(br, path);
                    e.Graphics.DrawPath(pen, path);
                    if (active)
                    {
                        using (SolidBrush bar = new SolidBrush(UiTheme.Primary))
                        {
                            e.Graphics.SetClip(path);
                            e.Graphics.FillRectangle(bar, 0, 0, 5, p.Height);
                            e.Graphics.ResetClip();
                        }
                    }
                }
            };

            Label lTitle = new Label
            {
                Text = title,
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.TextPrimary,
                Location = new Point(14, 9),
                Size = new Size(width - 28, 22),
                AutoSize = false,
                BackColor = Color.Transparent,
                UseMnemonic = false,
                Cursor = Cursors.Hand
            };
            Label lDesc = new Label
            {
                Text = desc,
                Font = new Font("Segoe UI", 8.4f),
                ForeColor = UiTheme.TextSecondary,
                Location = new Point(14, 33),
                Size = new Size(width - 28, 40),
                AutoSize = false,
                BackColor = Color.Transparent,
                UseMnemonic = false,
                Cursor = Cursors.Hand
            };

            EventHandler enter = delegate { hovered = true; p.Invalidate(); };
            EventHandler leave = delegate
            {
                Point pt = p.PointToClient(Cursor.Position);
                if (!p.ClientRectangle.Contains(pt))
                {
                    hovered = false;
                    p.Invalidate();
                }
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
            p.MouseEnter += enter;
            lTitle.MouseEnter += enter;
            lDesc.MouseEnter += enter;
            p.MouseLeave += leave;
            lTitle.MouseLeave += leave;
            lDesc.MouseLeave += leave;

            p.Controls.Add(lTitle);
            p.Controls.Add(lDesc);
            optionCards.Add(p);
            stack.Controls.Add(p);
        }

        private void RelayoutLeftStack()
        {
            if (leftStack == null || leftStack.ClientSize.Width <= 40) return;
            int scrollbarPad = SystemInformation.VerticalScrollBarWidth + 8;
            int targetW = Math.Max(260, leftStack.ClientSize.Width - scrollbarPad);
            int textW = Math.Max(180, targetW - 28);

            leftStack.SuspendLayout();
            foreach (Panel card in optionCards)
            {
                if (card.Controls.Count >= 2)
                {
                    Label lTitle = card.Controls[0] as Label;
                    Label lDesc = card.Controls[1] as Label;
                    if (lTitle != null && lDesc != null)
                    {
                        int titleH = TextRenderer.MeasureText(
                            lTitle.Text, lTitle.Font, new Size(textW, 200),
                            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl).Height;
                        int descH = TextRenderer.MeasureText(
                            lDesc.Text, lDesc.Font, new Size(textW, 300),
                            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl).Height;
                        titleH = Math.Max(20, titleH + 2);
                        descH = Math.Max(20, descH + 2);

                        lTitle.Bounds = new Rectangle(14, 9, textW, titleH);
                        lDesc.Bounds = new Rectangle(14, 9 + titleH + 4, textW, descH);
                        int needH = 9 + titleH + 4 + descH + 10;
                        card.Size = new Size(targetW, needH);
                    }
                }
            }

            Panel[] pickers = new Panel[] { invoicePickSection, customerPickSection, paymentPickSection, debtPickSection };
            foreach (Panel sec in pickers)
            {
                if (sec == null) continue;
                int lblH = 22;
                int comboTop = 26;
                foreach (Control sub in sec.Controls)
                {
                    if (sub is Label)
                    {
                        lblH = Math.Max(20, TextRenderer.MeasureText(sub.Text, sub.Font, new Size(targetW, 100), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + 4);
                        sub.Bounds = new Rectangle(0, 2, targetW, lblH);
                        comboTop = 2 + lblH + 4;
                    }
                    else if (sub is ErpCard)
                    {
                        sub.Location = new Point(0, comboTop);
                        sub.Width = targetW;
                    }
                }
                sec.Size = new Size(targetW, comboTop + 42);
            }

            ErpButton[] btns = new ErpButton[] { btnPrint, btnExportPng, btnFullPreview, btnRefresh };
            foreach (ErpButton b in btns)
            {
                if (b != null && b.Width != targetW) b.Width = targetW;
            }
            leftStack.ResumeLayout(true);
        }

        private void UpdateOptionCardStyles()
        {
            foreach (Panel p in optionCards)
            {
                p.Invalidate();
            }
            if (invoicePickSection != null) invoicePickSection.Visible = (selectedReportIndex == 0);
            if (customerPickSection != null) customerPickSection.Visible = (selectedReportIndex == 5 || selectedReportIndex == 6);
            if (paymentPickSection != null) paymentPickSection.Visible = (selectedReportIndex == 7 || selectedReportIndex == 9);
            if (debtPickSection != null) debtPickSection.Visible = (selectedReportIndex == 8);
            RelayoutLeftStack();

            if (lblPreviewTitle != null)
            {
                if (selectedReportIndex == 0) lblPreviewTitle.Text = "Xem trước: Phiếu báo Tiền nước & Bảng kê (Nội bộ)";
                else if (selectedReportIndex == 1) lblPreviewTitle.Text = "Xem trước: Doanh thu & Sản lượng";
                else if (selectedReportIndex == 2) lblPreviewTitle.Text = "Xem trước: Công nợ (Mẫu S31-DN)";
                else if (selectedReportIndex == 3) lblPreviewTitle.Text = "Xem trước: Bảng kê Bán ra (01-1/GTGT)";
                else if (selectedReportIndex == 4) lblPreviewTitle.Text = "Xem trước: Sổ ghi chỉ số Đồng hồ";
                else if (selectedReportIndex == 5) lblPreviewTitle.Text = "Xem trước: Phiếu đăng ký cấp nước";
                else if (selectedReportIndex == 6) lblPreviewTitle.Text = "Xem trước: Hợp đồng dịch vụ cấp nước";
                else if (selectedReportIndex == 7) lblPreviewTitle.Text = "Xem trước: Biên lai Thu tiền 06-TT";
                else if (selectedReportIndex == 8) lblPreviewTitle.Text = "Xem trước: Giấy báo nợ tiền nước";
                else lblPreviewTitle.Text = "Xem trước: Phiếu thu (Mẫu số 01-TT)";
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
                        Invoices = AppRepositories.GetInvoicesPaged(null, "all", "all", 1, 200).Items,
                        Customers = AppRepositories.GetCustomersPaged(null, null, "all", 1, 200).Items,
                        Payments = AppRepositories.GetPaymentsPaged(null, 1, 200).Items,
                        Debts = AppRepositories.GetDebtRowsPaged(null, 1, 200).Items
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

        private CrystalReportService.AquaPrintSource BuildActiveSource()
        {
            if (selectedReportIndex == 0)
            {
                ReportOption<Invoice> opt = cboInvoice.SelectedItem as ReportOption<Invoice>;
                if (opt == null || opt.Item == null) return null;
                return CrystalReportService.CreateInvoicePrintSource(opt.Item.Id);
            }
            if (selectedReportIndex == 1)
            {
                return CrystalReportService.CreateRevenuePrintSource();
            }
            if (selectedReportIndex == 2)
            {
                return CrystalReportService.CreateDebtPrintSource();
            }
            if (selectedReportIndex == 3)
            {
                return CrystalReportService.CreateVatSalesLedgerSource();
            }
            if (selectedReportIndex == 4)
            {
                return CrystalReportService.CreateReadingBookSource(AppRepositories.GetReadingsPaged(null, "all", false, 1, 300).Items);
            }
            if (selectedReportIndex == 5 || selectedReportIndex == 6)
            {
                ReportOption<Customer> cOpt = cboCustomer.SelectedItem as ReportOption<Customer>;
                if (cOpt == null || cOpt.Item == null) return null;
                return selectedReportIndex == 5
                    ? CrystalReportService.CreateRegistrationFormSource(cOpt.Item)
                    : CrystalReportService.CreateWaterContractSource(cOpt.Item);
            }
            if (selectedReportIndex == 7 || selectedReportIndex == 9)
            {
                ReportOption<Payment> pOpt = cboPayment.SelectedItem as ReportOption<Payment>;
                if (pOpt == null || pOpt.Item == null) return null;
                Invoice inv = AppRepositories.GetInvoiceById(pOpt.Item.InvoiceId);
                return selectedReportIndex == 7
                    ? CrystalReportService.CreatePaymentReceiptSource(pOpt.Item, inv)
                    : CrystalReportService.CreateCashReceiptSource(pOpt.Item, inv);
            }
            ReportOption<DebtRow> dOpt = cboDebt.SelectedItem as ReportOption<DebtRow>;
            if (dOpt == null || dOpt.Item == null) return null;
            Invoice debtInv = AppRepositories.GetInvoiceById(dOpt.Item.InvoiceId);
            return CrystalReportService.CreateDebtNoticeSource(dOpt.Item, debtInv);
        }

        private void RefreshLivePreview()
        {
            try
            {
                currentSource = BuildActiveSource();
                if (currentSource == null)
                {
                    previewControl.ClearPages();
                    return;
                }
                List<Bitmap> pages = currentSource.RenderPages(1.6f);
                previewControl.SetPages(pages);
                ApplyZoom();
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
                CrystalReportService.AquaPrintSource src = BuildActiveSource();
                if (src == null)
                {
                    UiTheme.ShowMessage("Chưa có dữ liệu chứng từ để in.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                CrystalReportService.PrintSourceWithFallback(src, src.DocumentName);
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi khi in: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnExportPngClick(object sender, EventArgs e)
        {
            try
            {
                CrystalReportService.AquaPrintSource src = BuildActiveSource();
                if (src == null)
                {
                    UiTheme.ShowMessage("Chưa có dữ liệu chứng từ để xuất ảnh.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                CrystalReportService.SaveSourcePagesAsPng(src, src.DocumentName);
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi xuất ảnh: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                    CrystalReportService.PreviewReadingBook(AppRepositories.GetReadingsPaged(null, "all", false, 1, 300).Items);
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
                else if (selectedReportIndex == 7 || selectedReportIndex == 9)
                {
                    ReportOption<Payment> pOpt = cboPayment.SelectedItem as ReportOption<Payment>;
                    if (pOpt == null || pOpt.Item == null)
                    {
                        UiTheme.ShowMessage("Không có giao dịch thanh toán nào để in chứng từ thu tiền.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    if (selectedReportIndex == 7) CrystalReportService.PreviewPaymentReceipt(pOpt.Item);
                    else CrystalReportService.PreviewCashReceipt(pOpt.Item);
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
                    previewControl.ClearPages();
                }
                currentSource = null;
            }
            base.Dispose(disposing);
        }
    }
}
