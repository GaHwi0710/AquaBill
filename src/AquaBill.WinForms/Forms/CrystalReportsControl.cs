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
        private readonly List<Panel> optionCards = new List<Panel>();
        private Panel invoicePickSection;
        private ComboBox cboInvoice;
        private ComboBox cboZoom;
        private Label lblPreviewTitle;
        private PrintPreviewControl previewControl;
        private PrintDocument currentDoc;
        private List<Invoice> invoices = new List<Invoice>();

        public CrystalReportsControl()
        {
            BackColor = UiTheme.Background;
            DoubleBuffered = true;
            BuildUi();
            LoadInvoices();
        }

        private void BuildUi()
        {
            ScreenHeader header = new ScreenHeader(
                "AquaBill  /  Báo cáo  /  Trung tâm Báo cáo & In ấn",
                "Trung tâm Báo cáo & In ấn Chứng từ",
                "Chọn mẫu hóa đơn hoặc báo cáo ở cột trái để xem trước bản in trực tiếp và xuất in chuyên nghiệp.");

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
                Padding = new Padding(16)
            };

            FlowLayoutPanel leftStack = new FlowLayoutPanel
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

            AddOptionCard(leftStack, 0, "1. Hóa đơn Tiền nước sạch", "In chi tiết bậc thang tiêu thụ, VAT và phí BVMT theo từng hóa đơn.");
            AddOptionCard(leftStack, 1, "2. Báo cáo Doanh thu & Sản lượng", "Tổng hợp doanh thu phải thu, đã thu, còn nợ theo kỳ và nhóm KH.");
            AddOptionCard(leftStack, 2, "3. Báo cáo Công nợ quá hạn", "Danh sách hóa đơn dư nợ, số tiền đã trả và số ngày quá hạn.");

            // Invoice selector section (visible only when report 0 selected)
            invoicePickSection = new Panel
            {
                Width = 332,
                Height = 76,
                BackColor = UiTheme.Surface,
                Margin = new Padding(0, 6, 0, 8)
            };
            Label lblPickInv = new Label
            {
                Text = "Chọn hóa đơn cần xem / in:",
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.TextPrimary,
                AutoSize = true,
                Location = new Point(0, 2),
                UseMnemonic = false
            };
            cboInvoice = new ComboBox();
            cboInvoice.SelectedIndexChanged += delegate
            {
                if (selectedReportIndex == 0) RefreshLivePreview();
            };
            ErpCard invComboWrap = UiTheme.CreateComboWrapper(cboInvoice, 330, new Padding(0));
            invComboWrap.Location = new Point(0, 28);
            invoicePickSection.Controls.Add(lblPickInv);
            invoicePickSection.Controls.Add(invComboWrap);
            leftStack.Controls.Add(invoicePickSection);

            // Action Buttons
            ErpButton btnPrint = new ErpButton
            {
                Text = "In ra máy in",
                Kind = ErpButtonKind.Primary,
                Icon = ErpIcon.Printer,
                AutoFitWidth = false,
                Width = 330,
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
                Width = 330,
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
                Width = 330,
                Height = 36,
                Margin = new Padding(0)
            };
            btnRefresh.Click += delegate { LoadInvoices(); };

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
            previewTopBar.Controls.Add(topLine);

            lblPreviewTitle = new Label
            {
                Text = "Xem trước trực tiếp: Hóa đơn Tiền nước sạch",
                Font = UiTheme.FontSection,
                ForeColor = UiTheme.TextPrimary,
                AutoSize = true,
                Location = new Point(2, 8),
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

            Panel previewSurface = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(241, 245, 249),
                Padding = new Padding(8)
            };

            previewControl = new PrintPreviewControl
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(241, 245, 249),
                UseAntiAlias = true,
                AutoZoom = true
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

        private void AddOptionCard(FlowLayoutPanel stack, int index, string title, string desc)
        {
            Panel p = new Panel
            {
                Width = 330,
                Height = 76,
                Margin = new Padding(0, 0, 0, 8),
                Cursor = Cursors.Hand,
                BackColor = UiTheme.Background
            };

            p.Paint += delegate(object s, PaintEventArgs e)
            {
                bool active = (selectedReportIndex == index);
                Color bg = active ? Color.FromArgb(240, 253, 250) : Color.FromArgb(248, 250, 252);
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
                Location = new Point(14, 10),
                Size = new Size(306, 22),
                UseMnemonic = false,
                Cursor = Cursors.Hand
            };
            Label lDesc = new Label
            {
                Text = desc,
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UiTheme.TextSecondary,
                Location = new Point(14, 34),
                Size = new Size(306, 36),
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
            if (invoicePickSection != null)
            {
                invoicePickSection.Visible = (selectedReportIndex == 0);
            }
            if (lblPreviewTitle != null)
            {
                if (selectedReportIndex == 0) lblPreviewTitle.Text = "Xem trước trực tiếp: Hóa đơn Tiền nước sạch";
                else if (selectedReportIndex == 1) lblPreviewTitle.Text = "Xem trước trực tiếp: Báo cáo Doanh thu & Sản lượng";
                else lblPreviewTitle.Text = "Xem trước trực tiếp: Báo cáo Công nợ quá hạn";
            }
        }

        private class InvoiceOption
        {
            public int Id { get; set; }
            public string Label { get; set; }
            public override string ToString() { return Label; }
        }

        private void LoadInvoices()
        {
            UiTheme.RunAsync(
                this,
                delegate { return AppRepositories.GetInvoices(); },
                delegate(List<Invoice> data)
                {
                    invoices = data;
                    cboInvoice.Items.Clear();
                    foreach (Invoice inv in invoices)
                    {
                        cboInvoice.Items.Add(new InvoiceOption
                        {
                            Id = inv.Id,
                            Label = string.Format("{0} – {1} ({2} | {3:N0}đ)",
                                inv.InvoiceCode, inv.CustomerName, inv.Period, inv.TotalAmount)
                        });
                    }
                    if (cboInvoice.Items.Count > 0)
                    {
                        cboInvoice.SelectedIndex = 0;
                    }
                    RefreshLivePreview();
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
                InvoiceOption opt = cboInvoice.SelectedItem as InvoiceOption;
                if (opt == null) return null;
                return CrystalReportService.CreateInvoicePrintDocument(opt.Id);
            }
            if (selectedReportIndex == 1)
            {
                return CrystalReportService.CreateRevenuePrintDocument();
            }
            return CrystalReportService.CreateDebtPrintDocument();
        }

        private void RefreshLivePreview()
        {
            try
            {
                PrintDocument nextDoc = BuildActiveDocument();
                if (currentDoc != null)
                {
                    currentDoc.Dispose();
                    currentDoc = null;
                }
                currentDoc = nextDoc;
                previewControl.Document = currentDoc;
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
                    InvoiceOption opt = cboInvoice.SelectedItem as InvoiceOption;
                    if (opt == null)
                    {
                        UiTheme.ShowMessage("Vui lòng chọn một hóa đơn để xem trước.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    CrystalReportService.PreviewInvoice(opt.Id);
                }
                else if (selectedReportIndex == 1)
                {
                    CrystalReportService.PreviewRevenueReport();
                }
                else
                {
                    CrystalReportService.PreviewDebtReport();
                }
            }
            catch (Exception ex)
            {
                UiTheme.ShowMessage("Lỗi mở bản in: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && currentDoc != null)
            {
                currentDoc.Dispose();
                currentDoc = null;
            }
            base.Dispose(disposing);
        }
    }
}
