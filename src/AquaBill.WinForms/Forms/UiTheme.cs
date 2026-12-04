using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using AquaBill.WinForms.Components;

namespace AquaBill.WinForms.Forms
{
    public static class UiTheme
    {

        public static readonly Color Primary = Color.FromArgb(15, 118, 110);
        public static readonly Color PrimaryDark = Color.FromArgb(22, 78, 99);
        public static readonly Color Secondary = Color.FromArgb(22, 78, 99);
        public static readonly Color Accent = Color.FromArgb(20, 184, 166);
        public static readonly Color Background = Color.FromArgb(248, 250, 252);
        public static readonly Color Surface = Color.White;
        public static readonly Color TextPrimary = Color.FromArgb(23, 43, 58);
        public static readonly Color TextSecondary = Color.FromArgb(100, 116, 139);
        public static readonly Color Border = Color.FromArgb(226, 232, 240);
        public static readonly Color Success = Color.FromArgb(22, 163, 74);
        public static readonly Color Warning = Color.FromArgb(217, 119, 6);
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);

        public static readonly Font FontTitle = new Font("Segoe UI", 15f, FontStyle.Bold);
        public static readonly Font FontSubtitle = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        public static readonly Font FontSection = new Font("Segoe UI", 11f, FontStyle.Bold);
        public static readonly Font FontBody = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        public static readonly Font FontBold = new Font("Segoe UI", 9.5f, FontStyle.Bold);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public static void SetPlaceholder(TextBox textBox, string placeholder)
        {
            if (textBox == null) return;
            if (textBox.IsHandleCreated)
            {
                SendMessage(textBox.Handle, 0x1501, (IntPtr)1, placeholder);
            }
            else
            {
                textBox.HandleCreated += delegate
                {
                    SendMessage(textBox.Handle, 0x1501, (IntPtr)1, placeholder);
                };
            }
        }

        public static void StylePrimaryButton(Button btn)
        {
            btn.BackColor = Primary;
            btn.ForeColor = Color.White;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Font = FontBold;
            btn.Cursor = Cursors.Hand;
            btn.Height = 36;
        }

        public static void StyleSecondaryButton(Button btn)
        {
            btn.BackColor = Color.White;
            btn.ForeColor = TextPrimary;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = Border;
            btn.FlatAppearance.BorderSize = 1;
            btn.Font = FontBody;
            btn.Cursor = Cursors.Hand;
            btn.Height = 36;
        }

        public static void StyleDangerButton(Button btn)
        {
            btn.BackColor = Danger;
            btn.ForeColor = Color.White;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Font = FontBold;
            btn.Cursor = Cursors.Hand;
            btn.Height = 36;
        }

        public static void StyleGrid(DataGridView grid)
        {
            grid.BackgroundColor = Surface;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Color.FromArgb(241, 245, 249);
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = TextSecondary;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(241, 245, 249);
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = TextPrimary;
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            grid.ColumnHeadersHeight = Math.Max(40, grid.ColumnHeadersDefaultCellStyle.Font.Height + 22);
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.RowHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(204, 251, 241);
            grid.RowHeadersDefaultCellStyle.SelectionForeColor = TextPrimary;
            grid.DefaultCellStyle.Font = FontBody;
            grid.DefaultCellStyle.ForeColor = TextPrimary;
            grid.DefaultCellStyle.Padding = new Padding(6, 2, 6, 2);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(204, 251, 241);
            grid.DefaultCellStyle.SelectionForeColor = TextPrimary;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 252, 254);
            grid.RowTemplate.Height = Math.Max(38, FontBody.Height + 18);
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.MultiSelect = false;
            grid.ReadOnly = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            grid.CellFormatting += delegate(object s, DataGridViewCellFormattingEventArgs e)
            {
                if (e.Value == null || e.RowIndex < 0) return;
                string colName = grid.Columns[e.ColumnIndex].Name;
                string raw = Convert.ToString(e.Value).Trim().ToLowerInvariant();
                if (colName == "Status" || colName == "Invoiced")
                {
                    if (raw == "paid" || raw == "active" || raw == "đã lập hđ" ||
                        raw == "đang hoạt động" || raw == "đang áp dụng" || raw == "đã thanh toán")
                    {
                        e.CellStyle.ForeColor = Success;
                        e.CellStyle.SelectionForeColor = Success;
                        e.CellStyle.Font = FontBold;
                    }
                    else if (raw == "overdue" || raw == "broken" || raw == "inactive" || raw == "cancelled" ||
                             raw == "quá hạn" || raw == "hư hỏng" || raw == "ngừng hoạt động" ||
                             raw == "ngừng áp dụng" || raw == "đã khóa" || raw == "đã hủy")
                    {
                        e.CellStyle.ForeColor = Danger;
                        e.CellStyle.SelectionForeColor = Danger;
                        e.CellStyle.Font = FontBold;
                    }
                    else if (raw == "partial" || raw == "issued" || raw == "unpaid" || raw == "chờ lập hđ" ||
                             raw == "replaced" || raw == "draft" || raw == "trả một phần" ||
                             raw == "đã phát hành" || raw == "chưa thanh toán" || raw == "đã thay thế" || raw == "bản nháp")
                    {
                        e.CellStyle.ForeColor = Warning;
                        e.CellStyle.SelectionForeColor = Warning;
                        e.CellStyle.Font = FontBold;
                    }
                }
            };
        }

        public class UiOption
        {
            public string Value { get; set; }
            public string Label { get; set; }
            public UiOption() { }
            public UiOption(string value, string label) { Value = value; Label = label; }
            public override string ToString() { return Label ?? string.Empty; }
        }

        public static string GetOptionValue(ComboBox cbo, string defaultValue = "all")
        {
            if (cbo == null) return defaultValue;
            UiOption opt = cbo.SelectedItem as UiOption;
            if (opt != null) return opt.Value;
            return cbo.SelectedIndex <= 0 ? defaultValue : Convert.ToString(cbo.SelectedItem);
        }

        public static void SelectOptionByValue(ComboBox cbo, string value)
        {
            if (cbo == null) return;
            for (int i = 0; i < cbo.Items.Count; i++)
            {
                UiOption opt = cbo.Items[i] as UiOption;
                if (opt != null && string.Equals(opt.Value, value, StringComparison.OrdinalIgnoreCase))
                {
                    cbo.SelectedIndex = i;
                    return;
                }
            }
            if (cbo.Items.Count > 0) cbo.SelectedIndex = 0;
        }

        public static string TranslateActiveStatus(string code)
        {
            string c = (code ?? string.Empty).Trim().ToLowerInvariant();
            if (c == "active") return "Đang hoạt động";
            if (c == "inactive") return "Ngừng hoạt động";
            return code ?? string.Empty;
        }

        public static string TranslateUserStatus(string code)
        {
            string c = (code ?? string.Empty).Trim().ToLowerInvariant();
            if (c == "active") return "Đang hoạt động";
            if (c == "inactive") return "Đã khóa";
            return code ?? string.Empty;
        }

        public static string TranslateTariffStatus(string code)
        {
            string c = (code ?? string.Empty).Trim().ToLowerInvariant();
            if (c == "active") return "Đang áp dụng";
            if (c == "inactive") return "Ngừng áp dụng";
            return code ?? string.Empty;
        }

        public static string TranslateMeterStatus(string code)
        {
            string c = (code ?? string.Empty).Trim().ToLowerInvariant();
            if (c == "active") return "Đang hoạt động";
            if (c == "broken") return "Hư hỏng";
            if (c == "replaced") return "Đã thay thế";
            return code ?? string.Empty;
        }

        public static string TranslateReadingType(string code)
        {
            string c = (code ?? string.Empty).Trim().ToLowerInvariant();
            if (c == "normal") return "Ghi bình thường";
            if (c == "rollover") return "Quay vòng đồng hồ";
            if (c == "replacement") return "Thay thế đồng hồ";
            if (c == "broken_estimate") return "Ước tính khi hỏng";
            return code ?? string.Empty;
        }

        public static string TranslateInvoiceStatus(string code)
        {
            string c = (code ?? string.Empty).Trim().ToLowerInvariant();
            if (c == "draft") return "Bản nháp";
            if (c == "issued") return "Đã phát hành";
            if (c == "unpaid") return "Chưa thanh toán";
            if (c == "partial") return "Trả một phần";
            if (c == "paid") return "Đã thanh toán";
            if (c == "overdue") return "Quá hạn";
            if (c == "cancelled") return "Đã hủy";
            return code ?? string.Empty;
        }

        public static string TranslatePaymentMethod(string code)
        {
            string c = (code ?? string.Empty).Trim().ToLowerInvariant();
            if (c == "bank_transfer") return "Chuyển khoản";
            if (c == "cash") return "Tiền mặt";
            if (c == "e_wallet") return "Ví điện tử";
            return code ?? string.Empty;
        }

        public static void StyleModalDialog(Form dlg)
        {
            dlg.AutoScaleMode = AutoScaleMode.None;
            dlg.BackColor = Background;
            dlg.Font = FontBody;
            dlg.ForeColor = TextPrimary;
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
            dlg.MaximizeBox = false;
            dlg.MinimizeBox = false;
            dlg.StartPosition = FormStartPosition.CenterParent;
            dlg.KeyPreview = true;
            dlg.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape)
                {
                    dlg.Close();
                }
            };
            dlg.Load += delegate
            {
                StyleDialogInputsRecursive(dlg);
            };
        }

        private static void StyleDialogInputsRecursive(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                ComboBox cbo = c as ComboBox;
                if (cbo != null && cbo.DropDownStyle == ComboBoxStyle.DropDownList && cbo.DrawMode == DrawMode.Normal)
                {
                    StyleComboBox(cbo);
                }
                else
                {
                    NumericUpDown num = c as NumericUpDown;
                    if (num != null)
                    {
                        num.Font = FontBody;
                        num.ForeColor = TextPrimary;
                    }
                }
                if (c.HasChildren)
                {
                    StyleDialogInputsRecursive(c);
                }
            }
        }

        public static void AlignBottomRight(Control parent, ErpButton btn, int y, int rightMargin = 20)
        {
            btn.FitToText();
            btn.Location = new Point(Math.Max(16, parent.ClientSize.Width - btn.Width - rightMargin), y);
            btn.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        }

        public static ErpCard WrapGridInCard(DataGridView grid)
        {
            ErpCard card = new ErpCard();
            card.Dock = DockStyle.Fill;
            card.Padding = new Padding(10, 8, 10, 10);
            grid.Dock = DockStyle.Fill;
            card.Controls.Add(grid);
            return card;
        }

        public static ErpCard CreateInputWrapper(TextBox txt, int width, Padding margin, bool readOnlyStyle = false)
        {
            txt.BorderStyle = BorderStyle.None;
            txt.Font = FontBody;
            txt.ForeColor = TextPrimary;
            txt.BackColor = readOnlyStyle ? Background : Surface;
            int boxH = Math.Max(36, txt.PreferredHeight + 16);
            ErpCard box = new ErpCard
            {
                CornerRadius = 7,
                BorderColor = Border,
                FillColor = readOnlyStyle ? Background : Surface,
                BackColor = Surface,
                Size = new Size(width, boxH),
                Margin = margin
            };
            txt.Location = new Point(10, Math.Max(5, (boxH - txt.PreferredHeight) / 2));
            txt.Width = Math.Max(40, width - 20);
            txt.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            txt.Enter += delegate { box.BorderColor = Primary; box.Invalidate(); };
            txt.Leave += delegate { box.BorderColor = Border; box.Invalidate(); };
            box.Click += delegate { txt.Focus(); };
            box.Controls.Add(txt);
            return box;
        }

        public static void StyleComboBox(ComboBox cbo)
        {
            if (cbo == null) return;
            cbo.DropDownStyle = ComboBoxStyle.DropDownList;
            cbo.FlatStyle = FlatStyle.Flat;
            cbo.Font = FontBody;
            cbo.BackColor = Surface;
            cbo.ForeColor = TextPrimary;
            cbo.DrawMode = DrawMode.OwnerDrawFixed;
            cbo.ItemHeight = Math.Max(26, FontBody.Height + 10);
            cbo.MaxDropDownItems = 10;

            cbo.DrawItem += delegate(object s, DrawItemEventArgs e)
            {
                if (e.Index < 0 || e.Index >= cbo.Items.Count)
                {
                    e.DrawBackground();
                    return;
                }
                bool isComboEdit = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;
                bool selected = !isComboEdit && (e.State & DrawItemState.Selected) == DrawItemState.Selected;
                Color bg = selected ? Color.FromArgb(240, 253, 250) : Surface;
                Color fg = selected ? PrimaryDark : TextPrimary;

                using (SolidBrush br = new SolidBrush(bg))
                {
                    e.Graphics.FillRectangle(br, e.Bounds);
                }

                string text = cbo.GetItemText(cbo.Items[e.Index]);
                Rectangle textRect = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, Math.Max(10, e.Bounds.Width - 12), e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, text, selected ? FontBold : FontBody, textRect, fg,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
        }

        public static ErpCard CreateComboWrapper(ComboBox cbo, int width, Padding margin)
        {
            StyleComboBox(cbo);
            int boxH = 36;
            ErpCard box = new ErpCard
            {
                CornerRadius = 7,
                BorderColor = Border,
                FillColor = Surface,
                BackColor = Surface,
                Size = new Size(width, boxH),
                Margin = margin
            };

            Panel clip = new Panel
            {
                Location = new Point(3, 3),
                Size = new Size(Math.Max(40, width - 6), boxH - 6),
                BackColor = Surface,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            cbo.Location = new Point(-2, -1);
            cbo.Width = clip.Width + 4;
            cbo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            clip.SizeChanged += delegate
            {
                cbo.Width = clip.Width + 4;
            };

            cbo.Enter += delegate { box.BorderColor = Primary; box.Invalidate(); };
            cbo.Leave += delegate { box.BorderColor = Border; box.Invalidate(); };
            cbo.DropDown += delegate { box.BorderColor = Primary; box.Invalidate(); };
            cbo.DropDownClosed += delegate { box.BorderColor = Border; box.Invalidate(); };

            clip.Controls.Add(cbo);
            box.Controls.Add(clip);
            return box;
        }

        public static ErpCard CreateNumericWrapper(NumericUpDown num, int width, Padding margin)
        {
            num.BorderStyle = BorderStyle.None;
            num.Font = FontBody;
            num.ForeColor = TextPrimary;
            num.BackColor = Surface;
            int boxH = 36;
            ErpCard box = new ErpCard
            {
                CornerRadius = 7,
                BorderColor = Border,
                FillColor = Surface,
                BackColor = Surface,
                Size = new Size(width, boxH),
                Margin = margin
            };
            num.Location = new Point(10, Math.Max(5, (boxH - num.PreferredHeight) / 2));
            num.Width = Math.Max(40, width - 16);
            num.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            num.Enter += delegate { box.BorderColor = Primary; box.Invalidate(); };
            num.Leave += delegate { box.BorderColor = Border; box.Invalidate(); };
            box.Controls.Add(num);
            return box;
        }

        public static FlowLayoutPanel CreateToolbarFlow(ErpCard toolbarCard)
        {
            toolbarCard.Padding = new Padding(10, 8, 10, 8);
            toolbarCard.AutoSize = false;
            toolbarCard.Height = 56;
            FlowLayoutPanel flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = Surface,
                Margin = new Padding(0)
            };
            Action syncHeight = delegate
            {
                int avail = Math.Max(260, toolbarCard.ClientSize.Width - toolbarCard.Padding.Horizontal);
                if (flow.MaximumSize.Width != avail)
                {
                    flow.MaximumSize = new Size(avail, 0);
                }
                int extraH = 0;
                foreach (Control child in toolbarCard.Controls)
                {
                    if (child != flow && child.Dock == DockStyle.Top && child.Visible)
                    {
                        extraH += child.Height;
                    }
                }
                int flowH = flow.GetPreferredSize(new Size(avail, 0)).Height;
                int targetH = Math.Max(56, flowH + extraH + toolbarCard.Padding.Vertical + 2);
                if (toolbarCard.Height != targetH)
                {
                    toolbarCard.Height = targetH;
                }
            };
            toolbarCard.SizeChanged += delegate { syncHeight(); };
            flow.ControlAdded += delegate { syncHeight(); };
            toolbarCard.Controls.Add(flow);
            return flow;
        }

        public static string CsvEscape(string value)
        {
            string s = value ?? string.Empty;
            if (s.Length > 0)
            {
                char first = s[0];
                if (first == '=' || first == '+' || first == '-' || first == '@' || first == '\t' || first == '\r')
                {
                    s = "'" + s;
                }
            }
            if (s.Contains(",") || s.Contains("\"") || s.Contains("\n") || s.Contains("\r"))
            {
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            }
            return s;
        }

        public static async void RunAsync<T>(Control host, Func<T> work, Action<T> onSuccess, Action<Exception> onError)
        {
            if (host == null || host.IsDisposed || host.Disposing) return;

            if (SynchronizationContext.Current == null || !host.IsHandleCreated)
            {
                try
                {
                    T res = work();
                    if (!host.IsDisposed && !host.Disposing) onSuccess(res);
                }
                catch (Exception ex)
                {
                    if (!host.IsDisposed && !host.Disposing && onError != null) onError(ex);
                }
                return;
            }

            host.UseWaitCursor = true;
            try
            {
                T res = await Task.Run(work);
                if (!host.IsDisposed && !host.Disposing) onSuccess(res);
            }
            catch (Exception ex)
            {
                if (!host.IsDisposed && !host.Disposing && onError != null) onError(ex);
            }
            finally
            {
                if (!host.IsDisposed && !host.Disposing) host.UseWaitCursor = false;
            }
        }
        public static ToolStripRenderer CreateMenuRenderer()
        {
            return new ToolStripProfessionalRenderer(new TealMenuColorTable());
        }

        private sealed class TealMenuColorTable : ProfessionalColorTable
        {
            public override Color MenuStripGradientBegin { get { return Surface; } }
            public override Color MenuStripGradientEnd { get { return Surface; } }
            public override Color MenuBorder { get { return Border; } }
            public override Color MenuItemBorder { get { return Accent; } }
            public override Color MenuItemSelected { get { return Color.FromArgb(240, 253, 250); } }
            public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(240, 253, 250); } }
            public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(240, 253, 250); } }
            public override Color MenuItemPressedGradientBegin { get { return Color.FromArgb(204, 251, 241); } }
            public override Color MenuItemPressedGradientEnd { get { return Color.FromArgb(204, 251, 241); } }
            public override Color ToolStripDropDownBackground { get { return Surface; } }
            public override Color ImageMarginGradientBegin { get { return Color.FromArgb(248, 250, 252); } }
            public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(248, 250, 252); } }
            public override Color ImageMarginGradientEnd { get { return Color.FromArgb(248, 250, 252); } }
            public override Color SeparatorDark { get { return Border; } }
        }
    }
}
