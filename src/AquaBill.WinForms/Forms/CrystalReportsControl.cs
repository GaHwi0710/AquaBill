using System;
using System.Collections.Generic;
using System.Configuration;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using AquaBill.WinForms.Components;
using AquaBill.WinForms.Models;
using AquaBill.WinForms.Reports;
using AquaBill.WinForms.Services;

namespace AquaBill.WinForms.Forms
{
    public class CrystalReportsControl : UserControl
    {
        private ComboBox cboInvoice;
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
                "AquaBill  /  Báo cáo  /  Trung tâm Crystal Reports 2022",
                "Trung tâm In ấn & Báo cáo Crystal Reports 2022",
                "Kết xuất hóa đơn và báo cáo chính thức từ SQL Server Views qua CrystalReportService (.rpt / PrintPreview).");

            Panel scrollHost = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = UiTheme.Background,
                Padding = new Padding(0, 6, 4, 12)
            };

            TableLayoutPanel stack = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                BackColor = UiTheme.Background,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            // 1. Engine Status Card
            ErpCard statusCard = BuildStatusCard();
            stack.Controls.Add(statusCard);

            // 2. Card 1: Invoice Report (rptHoaDonNuoc.rpt)
            FlowLayoutPanel invActions = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = UiTheme.Surface,
                Margin = new Padding(0, 8, 0, 0)
            };

            Label lblPickInv = new Label
            {
                Text = "Chọn hóa đơn cần in:",
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.TextPrimary,
                AutoSize = true,
                UseMnemonic = false,
                Margin = new Padding(0, 10, 10, 4)
            };
            cboInvoice = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 410,
                Font = UiTheme.FontBody,
                Margin = new Padding(0, 6, 12, 4)
            };
            ErpButton btnPrintInvoice = new ErpButton
            {
                Text = "Xem trước & In Hóa đơn",
                Kind = ErpButtonKind.Primary,
                Icon = ErpIcon.Printer,
                Margin = new Padding(0, 2, 10, 4)
            };
            btnPrintInvoice.Click += OnPrintInvoiceClick;

            ErpButton btnReloadInv = new ErpButton
            {
                Text = "Tải lại DS",
                Kind = ErpButtonKind.Secondary,
                Icon = ErpIcon.Refresh,
                Margin = new Padding(0, 2, 0, 4)
            };
            btnReloadInv.Click += delegate { LoadInvoices(); };

            invActions.Controls.AddRange(new Control[] { lblPickInv, cboInvoice, btnPrintInvoice, btnReloadInv });

            ErpCard cardInvoice = BuildReportCard(
                "1. Mẫu Hóa đơn Tiền nước chính thức (rptHoaDonNuoc.rpt)",
                "Nguồn dữ liệu: dbo.vw_InvoicePrint  |  Schema: AquaBillReportDataSet.xsd (InvoicePrint)",
                "In chi tiết các bậc thang tiêu thụ, tiền nước trước thuế, thuế VAT, phí BVMT và tổng tiền thanh toán cho từng hóa đơn.",
                GetRptFileStatus("rptHoaDonNuoc.rpt"),
                invActions);
            stack.Controls.Add(cardInvoice);

            // 3. Card 2: Monthly Revenue Report (rptDoanhThuThang.rpt)
            FlowLayoutPanel revActions = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = UiTheme.Surface,
                Margin = new Padding(0, 8, 0, 0)
            };
            ErpButton btnPrintRevenue = new ErpButton
            {
                Text = "Xem trước & In BC Doanh thu",
                Kind = ErpButtonKind.Primary,
                Icon = ErpIcon.Printer,
                Margin = new Padding(0, 2, 10, 4)
            };
            btnPrintRevenue.Click += delegate
            {
                try { CrystalReportService.PreviewRevenueReport(); }
                catch (Exception ex) { MessageBox.Show("Lỗi mở báo cáo doanh thu: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            revActions.Controls.Add(btnPrintRevenue);

            ErpCard cardRevenue = BuildReportCard(
                "2. Báo cáo Doanh thu & Sản lượng nước theo kỳ (rptDoanhThuThang.rpt)",
                "Nguồn dữ liệu: dbo.vw_MonthlyRevenue  |  Schema: AquaBillReportDataSet.xsd (MonthlyRevenue)",
                "Tổng hợp số lượng hóa đơn, sản lượng tiêu thụ (m³), tiền nước, thuế VAT, phí BVMT, tổng phải thu, đã thu và còn nợ theo từng kỳ và nhóm khách hàng.",
                GetRptFileStatus("rptDoanhThuThang.rpt"),
                revActions);
            stack.Controls.Add(cardRevenue);

            // 4. Card 3: Debt Aging Report (rptCongNo.rpt)
            FlowLayoutPanel debtActions = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = UiTheme.Surface,
                Margin = new Padding(0, 8, 0, 0)
            };
            ErpButton btnPrintDebt = new ErpButton
            {
                Text = "Xem trước & In BC Công nợ",
                Kind = ErpButtonKind.Primary,
                Icon = ErpIcon.Printer,
                Margin = new Padding(0, 2, 10, 4)
            };
            btnPrintDebt.Click += delegate
            {
                try { CrystalReportService.PreviewDebtReport(); }
                catch (Exception ex) { MessageBox.Show("Lỗi mở báo cáo công nợ: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            debtActions.Controls.Add(btnPrintDebt);

            ErpCard cardDebt = BuildReportCard(
                "3. Báo cáo Công nợ & Tuổi nợ quá hạn (rptCongNo.rpt)",
                "Nguồn dữ liệu: dbo.vw_DebtAging  |  Schema: AquaBillReportDataSet.xsd (DebtAging)",
                "Liệt kê danh sách hóa đơn còn dư nợ hoặc đã quá hạn thanh toán, kèm số tiền đã trả, số dư còn nợ và số ngày quá hạn để đôn đốc thu hồi.",
                GetRptFileStatus("rptCongNo.rpt"),
                debtActions);
            stack.Controls.Add(cardDebt);

            scrollHost.Controls.Add(stack);
            Controls.Add(scrollHost);
            Controls.Add(header);
        }

        private ErpCard BuildStatusCard()
        {
            ErpCard card = new ErpCard
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(18, 14, 18, 14),
                Margin = new Padding(0, 0, 0, 12)
            };

            TableLayoutPanel tbl = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                BackColor = UiTheme.Surface,
                Margin = new Padding(0)
            };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Label lblTitle = new Label
            {
                Text = "TRẠNG THÁI CẤU HÌNH CRYSTAL REPORTS 2022",
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.PrimaryDark,
                AutoSize = true,
                UseMnemonic = false,
                Margin = new Padding(0, 0, 12, 6)
            };

            string flag = ConfigurationManager.AppSettings["UseCrystalReports"] ?? "false";
            bool enabled = string.Equals(flag, "true", StringComparison.OrdinalIgnoreCase);

            Label lblModeBadge = new Label
            {
                Text = enabled ? "CrystalDecisions (.rpt)" : "PrintPreview Tích hợp",
                Font = UiTheme.FontBold,
                ForeColor = enabled ? UiTheme.Success : UiTheme.Primary,
                BackColor = enabled ? Color.FromArgb(236, 253, 245) : Color.FromArgb(239, 246, 255),
                AutoSize = true,
                UseMnemonic = false,
                Padding = new Padding(10, 4, 10, 4),
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0, 0, 0, 6)
            };

            string folder = ConfigurationManager.AppSettings["CrystalReportFolder"] ?? "Reports";
            string xsdPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Reports", "AquaBillReportDataSet.xsd");
            string statusDesc = string.Format(
                "• Chế độ hiện tại: {0}\n• Thư mục mẫu .rpt: {1}\\  |  DataSet XSD: {2}",
                enabled
                    ? "Đang bật SAP Crystal Reports Engine (UseCrystalReports = true)."
                    : "Đang dùng PrintPreviewDialog tích hợp (UseCrystalReports = false — tự động mở CrystalReportViewer khi đặt 3 tệp .rpt vào thư mục Reports\\ và bật true trong App.config).",
                folder,
                File.Exists(xsdPath) ? "Sẵn sàng (AquaBillReportDataSet.xsd)" : "Định nghĩa sẵn trong source Reports\\AquaBillReportDataSet.xsd");

            Label lblDesc = new Label
            {
                Text = statusDesc,
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextSecondary,
                AutoSize = true,
                UseMnemonic = false,
                Margin = new Padding(0)
            };

            tbl.Controls.Add(lblTitle, 0, 0);
            tbl.Controls.Add(lblModeBadge, 1, 0);
            tbl.Controls.Add(lblDesc, 0, 1);
            tbl.SetColumnSpan(lblDesc, 2);

            card.Controls.Add(tbl);
            return card;
        }

        private ErpCard BuildReportCard(string title, string sourceInfo, string desc, string rptStatus, Control actionsPanel)
        {
            ErpCard card = new ErpCard
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(18, 14, 18, 14),
                Margin = new Padding(0, 0, 0, 12)
            };

            TableLayoutPanel tbl = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                BackColor = UiTheme.Surface,
                Margin = new Padding(0)
            };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Label lblTitle = new Label
            {
                Text = title,
                Font = UiTheme.FontSection,
                ForeColor = UiTheme.TextPrimary,
                AutoSize = true,
                UseMnemonic = false,
                Margin = new Padding(0, 0, 12, 4)
            };

            bool hasRpt = rptStatus.StartsWith("Đã có");
            Label lblBadge = new Label
            {
                Text = rptStatus,
                Font = UiTheme.FontSubtitle,
                ForeColor = hasRpt ? UiTheme.Success : UiTheme.Warning,
                BackColor = hasRpt ? Color.FromArgb(236, 253, 245) : Color.FromArgb(255, 247, 237),
                AutoSize = true,
                UseMnemonic = false,
                Padding = new Padding(10, 3, 10, 3),
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0, 0, 0, 4)
            };

            Label lblSource = new Label
            {
                Text = sourceInfo,
                Font = UiTheme.FontSubtitle,
                ForeColor = UiTheme.Primary,
                AutoSize = true,
                UseMnemonic = false,
                Margin = new Padding(0, 0, 0, 4)
            };

            Label lblDesc = new Label
            {
                Text = desc,
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextSecondary,
                AutoSize = true,
                UseMnemonic = false,
                Margin = new Padding(0, 0, 0, 4)
            };

            tbl.Controls.Add(lblTitle, 0, 0);
            tbl.Controls.Add(lblBadge, 1, 0);
            tbl.Controls.Add(lblSource, 0, 1);
            tbl.SetColumnSpan(lblSource, 2);
            tbl.Controls.Add(lblDesc, 0, 2);
            tbl.SetColumnSpan(lblDesc, 2);
            tbl.Controls.Add(actionsPanel, 0, 3);
            tbl.SetColumnSpan(actionsPanel, 2);

            card.Controls.Add(tbl);
            return card;
        }

        private string GetRptFileStatus(string rptFileName)
        {
            string folder = ConfigurationManager.AppSettings["CrystalReportFolder"] ?? "Reports";
            string rptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, folder, rptFileName);
            return File.Exists(rptPath)
                ? "Đã có tệp .rpt (Crystal Viewer)"
                : "PrintPreview dự phòng";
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
                            Label = string.Format("{0}  –  {1}  (Kỳ {2} | {3:N0} đ | {4})",
                                inv.InvoiceCode, inv.CustomerName, inv.Period, inv.TotalAmount, inv.Status)
                        });
                    }
                    if (cboInvoice.Items.Count > 0)
                    {
                        cboInvoice.SelectedIndex = 0;
                    }
                },
                delegate(Exception ex)
                {
                    MessageBox.Show("Lỗi tải danh sách hóa đơn in: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
        }

        private void OnPrintInvoiceClick(object sender, EventArgs e)
        {
            InvoiceOption opt = cboInvoice.SelectedItem as InvoiceOption;
            if (opt == null)
            {
                MessageBox.Show("Vui lòng chọn một hóa đơn để xem trước / in.", "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                CrystalReportService.PreviewInvoice(opt.Id);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi mở bản in hóa đơn: " + ex.Message, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
