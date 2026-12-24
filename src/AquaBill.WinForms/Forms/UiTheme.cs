using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using AquaBill.WinForms.Components;

namespace AquaBill.WinForms.Forms
{
    public static class UiTheme
    {

        public static readonly Color Primary = Color.FromArgb(20, 158, 153);
        public static readonly Color PrimaryHover = Color.FromArgb(15, 133, 132);
        public static readonly Color PrimaryDark = Color.FromArgb(20, 57, 86);
        public static readonly Color Secondary = Color.FromArgb(18, 48, 74);
        public static readonly Color Accent = Color.FromArgb(31, 184, 173);
        public static readonly Color AccentLight = Color.FromArgb(103, 218, 207);
        public static readonly Color Background = Color.FromArgb(240, 247, 255);
        public static readonly Color Surface = Color.White;
        public static readonly Color SurfaceTint = Color.FromArgb(224, 242, 254);
        public static readonly Color SurfaceTintSoft = Color.FromArgb(240, 249, 255);
        public static readonly Color SurfaceAlt = Color.FromArgb(248, 251, 255);
        public static readonly Color TextPrimary = Color.FromArgb(15, 39, 64);
        public static readonly Color TextSecondary = Color.FromArgb(71, 98, 125);
        public static readonly Color Border = Color.FromArgb(207, 226, 243);
        public static readonly Color BorderStrong = Color.FromArgb(125, 179, 216);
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
            btn.FlatAppearance.MouseOverBackColor = PrimaryHover;
            btn.FlatAppearance.MouseDownBackColor = PrimaryDark;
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
            btn.FlatAppearance.MouseOverBackColor = SurfaceTintSoft;
            btn.FlatAppearance.MouseDownBackColor = SurfaceTint;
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
            grid.GridColor = Color.FromArgb(230, 240, 250);
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersDefaultCellStyle.BackColor = SurfaceTintSoft;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = PrimaryDark;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = SurfaceTint;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = PrimaryDark;
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 5, 6, 5);
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            grid.RowHeadersDefaultCellStyle.SelectionBackColor = SurfaceTint;
            grid.RowHeadersDefaultCellStyle.SelectionForeColor = TextPrimary;
            grid.DefaultCellStyle.Font = FontBody;
            grid.DefaultCellStyle.ForeColor = TextPrimary;
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.DefaultCellStyle.Padding = new Padding(6, 5, 6, 5);
            grid.DefaultCellStyle.SelectionBackColor = SurfaceTint;
            grid.DefaultCellStyle.SelectionForeColor = TextPrimary;
            grid.AlternatingRowsDefaultCellStyle.BackColor = SurfaceAlt;
            grid.RowTemplate.MinimumHeight = Math.Max(38, FontBody.Height + 18);
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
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
                else if (colName == "Aging")
                {
                    if (raw == "chưa đến hạn")
                    {
                        e.CellStyle.ForeColor = Success;
                        e.CellStyle.SelectionForeColor = Success;
                        e.CellStyle.Font = FontBold;
                    }
                    else if (raw == "1–30 ngày")
                    {
                        e.CellStyle.ForeColor = Warning;
                        e.CellStyle.SelectionForeColor = Warning;
                        e.CellStyle.Font = FontBold;
                    }
                    else
                    {
                        e.CellStyle.ForeColor = Danger;
                        e.CellStyle.SelectionForeColor = Danger;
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

        public static string TranslateApprovalStatus(string code)
        {
            string c = (code ?? string.Empty).Trim().ToLowerInvariant();
            if (c == "pending") return "Chờ phê duyệt";
            if (c == "approved") return "Đã phê duyệt";
            if (c == "rejected") return "Đã từ chối";
            if (c == "cancel_pending") return "Chờ duyệt hủy";
            if (c == "cancel_approved") return "Đã duyệt hủy";
            if (c == "cancel_rejected") return "Từ chối hủy";
            return code ?? string.Empty;
        }

        public static bool ShowInputPrompt(IWin32Window owner, string title, string promptLabel, out string value, bool required = true)
        {
            value = string.Empty;
            using (Form dlg = new Form { Text = title, Width = 460, Height = 220 })
            {
                StyleModalDialog(dlg);
                Label lbl = new Label { Text = promptLabel, Location = new Point(20, 20), AutoSize = true, MaximumSize = new Size(408, 0), Font = FontBold };
                Size lblSize = lbl.GetPreferredSize(new Size(408, 0));
                int txtY = 20 + Math.Max(24, lblSize.Height) + 12;

                TextBox txt = new TextBox { Location = new Point(20, txtY), Width = 406, BorderStyle = BorderStyle.FixedSingle, Font = FontBody };
                ErpButton btnOk = new ErpButton { Text = "Xác nhận", Kind = ErpButtonKind.Primary, Width = 120 };
                ErpButton btnCancel = new ErpButton { Text = "Hủy", Kind = ErpButtonKind.Secondary, Width = 96 };

                int btnY = txtY + Math.Max(34, txt.Height) + 18;
                btnOk.Location = new Point(dlg.ClientSize.Width - 20 - btnOk.Width - 10 - btnCancel.Width, btnY);
                btnCancel.Location = new Point(dlg.ClientSize.Width - 20 - btnCancel.Width, btnY);
                dlg.ClientSize = new Size(dlg.ClientSize.Width, btnY + btnOk.Height + 22);

                string captured = string.Empty;
                Action submitPrompt = delegate
                {
                    if (required && string.IsNullOrWhiteSpace(txt.Text))
                    {
                        ShowMessage("Vui lòng nhập nội dung bắt buộc.", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    captured = (txt.Text ?? string.Empty).Trim();
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };
                btnOk.Click += delegate { submitPrompt(); };
                btnCancel.Click += delegate
                {
                    dlg.DialogResult = DialogResult.Cancel;
                    dlg.Close();
                };

                dlg.Controls.AddRange(new Control[] { lbl, txt, btnOk, btnCancel });
                dlg.KeyPreview = true;
                dlg.KeyDown += delegate(object s, KeyEventArgs e)
                {
                    if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; submitPrompt(); }
                    else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; dlg.DialogResult = DialogResult.Cancel; dlg.Close(); }
                };
                if (dlg.ShowDialog(owner) == DialogResult.OK)
                {
                    value = captured;
                    return true;
                }
                return false;
            }
        }

        public static string TranslatePaymentMethod(string code)
        {
            string c = (code ?? string.Empty).Trim().ToLowerInvariant();
            if (c == "bank_transfer") return "Chuyển khoản";
            if (c == "cash") return "Tiền mặt";
            if (c == "e_wallet") return "Ví điện tử";
            return code ?? string.Empty;
        }

        public static string GetDebtAgingBucket(int overdueDays)
        {
            if (overdueDays <= 0) return "Chưa đến hạn";
            if (overdueDays <= 30) return "1–30 ngày";
            if (overdueDays <= 60) return "31–60 ngày";
            if (overdueDays <= 90) return "61–90 ngày";
            return "Trên 90 ngày";
        }

        public static string FormatMoneyInWords(decimal amount)
        {
            long val = (long)Math.Round(Math.Max(0m, amount), 0, MidpointRounding.AwayFromZero);
            if (val == 0) return "Không đồng.";

            string[] digits = { "không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín" };
            string[] units = { "", " nghìn", " triệu", " tỷ", " nghìn tỷ" };

            List<int> groups = new List<int>();
            long temp = val;
            while (temp > 0)
            {
                groups.Add((int)(temp % 1000));
                temp /= 1000;
            }

            List<string> parts = new List<string>();
            for (int i = groups.Count - 1; i >= 0; i--)
            {
                int g = groups[i];
                if (g == 0) continue;

                bool needZeroHundred = (i < groups.Count - 1) && (g < 100);
                int h = g / 100;
                int t = (g % 100) / 10;
                int u = g % 10;

                List<string> gp = new List<string>();
                if (h > 0 || needZeroHundred)
                {
                    gp.Add(digits[h] + " trăm");
                }

                if (t > 1)
                {
                    gp.Add(digits[t] + " mươi");
                    if (u == 1) gp.Add("mốt");
                    else if (u == 4) gp.Add("tư");
                    else if (u == 5) gp.Add("lăm");
                    else if (u > 0) gp.Add(digits[u]);
                }
                else if (t == 1)
                {
                    gp.Add("mười");
                    if (u == 5) gp.Add("lăm");
                    else if (u > 0) gp.Add(digits[u]);
                }
                else if (u > 0)
                {
                    if (h > 0 || needZeroHundred) gp.Add("lẻ");
                    gp.Add(digits[u]);
                }

                string unitSuffix = i < units.Length ? units[i] : string.Empty;
                parts.Add(string.Join(" ", gp.ToArray()) + unitSuffix);
            }

            string text = string.Join(" ", parts.ToArray()).Trim();
            if (text.Length > 0)
            {
                text = char.ToUpper(text[0]) + text.Substring(1);
            }
            return text + " đồng.";
        }

        public static void StyleModalDialog(Form dlg)
        {
            dlg.AutoScaleMode = AutoScaleMode.None;
            dlg.BackColor = Surface;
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
            bool chromed = false;
            dlg.Load += delegate
            {
                if (chromed) return;
                chromed = true;
                StyleDialogInputsRecursive(dlg);
                ApplyModernModalChrome(dlg);
            };
        }

        private static void ApplyModernModalChrome(Form dlg)
        {
            if (dlg.FormBorderStyle == FormBorderStyle.None) return;
            Size oldClient = dlg.ClientSize;
            const int hdrH = 48;

            bool hasDockedChildren = false;
            Dictionary<Control, AnchorStyles> savedAnchors = new Dictionary<Control, AnchorStyles>();
            foreach (Control c in dlg.Controls)
            {
                if (c.Dock != DockStyle.None)
                {
                    hasDockedChildren = true;
                }
                else
                {
                    savedAnchors[c] = c.Anchor;
                    c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                }
            }

            dlg.SuspendLayout();
            dlg.FormBorderStyle = FormBorderStyle.None;
            dlg.BackColor = Surface;
            dlg.Padding = hasDockedChildren ? new Padding(1, 1, 1, 1) : new Padding(1);

            int maxRight = 0;
            int maxBottom = 0;
            foreach (Control c in dlg.Controls)
            {
                ErpButton btn = c as ErpButton;
                if (btn != null)
                {
                    btn.FitToText();
                }
                if (c.Dock == DockStyle.None)
                {
                    c.Top += hdrH;
                    if (c.Right > maxRight) maxRight = c.Right;
                    if (c.Bottom > maxBottom) maxBottom = c.Bottom;
                }
            }

            int finalW = Math.Max(oldClient.Width + 2, maxRight + 22);
            int finalH = Math.Max(oldClient.Height + hdrH + 4, maxBottom + 22);
            dlg.ClientSize = new Size(finalW, finalH);

            foreach (KeyValuePair<Control, AnchorStyles> kv in savedAnchors)
            {
                kv.Key.Anchor = kv.Value;
            }

            Panel headerBar = new Panel
            {
                Location = new Point(1, 1),
                Size = new Size(dlg.Width - 2, hdrH),
                BackColor = PrimaryDark
            };
            if (hasDockedChildren)
            {
                headerBar.Dock = DockStyle.Top;
                headerBar.Height = hdrH;
            }
            else
            {
                headerBar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            }

            Label lblTitle = new Label
            {
                Text = string.IsNullOrWhiteSpace(dlg.Text) ? "AquaBill" : dlg.Text,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                MaximumSize = new Size(Math.Max(120, headerBar.Width - 68), 0),
                AutoEllipsis = true,
                UseMnemonic = false,
                Location = new Point(16, (hdrH - 20) / 2)
            };

            Button btnClose = new Button
            {
                Text = "✕",
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(186, 230, 253),
                BackColor = PrimaryDark,
                Size = new Size(40, hdrH - 2),
                Location = new Point(headerBar.Width - 42, 1),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.FlatAppearance.MouseOverBackColor = Danger;
            btnClose.MouseEnter += delegate { btnClose.ForeColor = Color.White; };
            btnClose.MouseLeave += delegate { btnClose.ForeColor = Color.FromArgb(186, 230, 253); };
            btnClose.Click += delegate { dlg.Close(); };

            Panel headerAccent = new Panel
            {
                Location = new Point(0, hdrH - 2),
                Size = new Size(headerBar.Width, 2),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Accent
            };

            EnableWindowDrag(headerBar, dlg);
            EnableWindowDrag(lblTitle, dlg);

            headerBar.Controls.Add(headerAccent);
            headerBar.Controls.Add(lblTitle);
            headerBar.Controls.Add(btnClose);
            dlg.Controls.Add(headerBar);
            if (hasDockedChildren)
            {
                // DockStyle.Top đặt ở cuối danh sách Z-order (SendToBack) để đứng trên cùng không bị Dock.Fill che
                headerBar.SendToBack();
            }
            else
            {
                headerBar.BringToFront();
            }
            dlg.ResumeLayout(true);

            dlg.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(BorderStrong, 1.5f))
                {
                    e.Graphics.DrawRectangle(p, 0, 0, dlg.Width - 1, dlg.Height - 1);
                }
            };
            dlg.CenterToParentPublic();
        }

        private static void CenterToParentPublic(this Form dlg)
        {
            Form owner = dlg.Owner ?? Form.ActiveForm;
            Rectangle wa = (owner != null && owner.Visible)
                ? Screen.FromControl(owner).WorkingArea
                : Screen.PrimaryScreen.WorkingArea;
            int x;
            int y;
            if (owner != null && owner.Visible)
            {
                x = owner.Left + (owner.Width - dlg.Width) / 2;
                y = owner.Top + (owner.Height - dlg.Height) / 2;
            }
            else
            {
                x = wa.Left + (wa.Width - dlg.Width) / 2;
                y = wa.Top + (wa.Height - dlg.Height) / 2;
            }
            x = Math.Max(wa.Left, Math.Min(x, wa.Right - dlg.Width));
            y = Math.Max(wa.Top, Math.Min(y, wa.Bottom - dlg.Height));
            dlg.Location = new Point(x, y);
        }

        private static void EnableWindowDrag(Control handle, Form target)
        {
            Point dragStart = Point.Empty;
            bool dragging = false;
            handle.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    dragging = true;
                    dragStart = e.Location;
                }
            };
            handle.MouseMove += delegate(object s, MouseEventArgs e)
            {
                if (dragging)
                {
                    target.Location = new Point(target.Left + e.X - dragStart.X, target.Top + e.Y - dragStart.Y);
                }
            };
            handle.MouseUp += delegate { dragging = false; };
        }

        private static void StyleDialogInputsRecursive(Control parent)
        {
            if (parent is ErpCard) return;

            List<Control> snapshot = new List<Control>();
            foreach (Control c in parent.Controls)
            {
                snapshot.Add(c);
            }

            foreach (Control c in snapshot)
            {
                TextBox txt = c as TextBox;
                if (txt != null && !txt.Multiline)
                {
                    WrapSingleLineTextBoxInPlace(parent, txt);
                    continue;
                }

                ComboBox cbo = c as ComboBox;
                if (cbo != null && cbo.DrawMode == DrawMode.Normal)
                {
                    if (cbo.DropDownStyle == ComboBoxStyle.DropDownList)
                    {
                        WrapComboBoxInPlace(parent, cbo);
                        continue;
                    }
                    cbo.Font = FontBody;
                    cbo.ForeColor = TextPrimary;
                    cbo.BackColor = Surface;
                    continue;
                }

                DateTimePicker dtp = c as DateTimePicker;
                if (dtp != null)
                {
                    dtp.Font = FontBody;
                    continue;
                }

                NumericUpDown num = c as NumericUpDown;
                if (num != null)
                {
                    WrapNumericInPlace(parent, num);
                    continue;
                }

                if (c.HasChildren && !(c is DataGridView) && !(c is DateTimePicker))
                {
                    StyleDialogInputsRecursive(c);
                }
            }
        }

        private static void WrapSingleLineTextBoxInPlace(Control parent, TextBox txt)
        {
            int idx = parent.Controls.IndexOf(txt);
            int origLeft = txt.Left;
            int origTop = txt.Top;
            int origWidth = Math.Max(60, txt.Width);
            AnchorStyles origAnchor = txt.Anchor;
            int origTab = txt.TabIndex;

            parent.Controls.Remove(txt);
            ErpCard box = CreateInputWrapper(txt, origWidth, new Padding(0), txt.ReadOnly);
            box.Location = new Point(origLeft, Math.Max(4, origTop - 5));
            box.Anchor = origAnchor;
            box.TabIndex = origTab;
            parent.Controls.Add(box);
            if (idx >= 0 && idx < parent.Controls.Count) parent.Controls.SetChildIndex(box, idx);
        }

        private static void WrapComboBoxInPlace(Control parent, ComboBox cbo)
        {
            int idx = parent.Controls.IndexOf(cbo);
            int origLeft = cbo.Left;
            int origTop = cbo.Top;
            int origWidth = Math.Max(80, cbo.Width);
            AnchorStyles origAnchor = cbo.Anchor;
            int origTab = cbo.TabIndex;

            parent.Controls.Remove(cbo);
            ErpCard box = CreateComboWrapper(cbo, origWidth, new Padding(0));
            box.Location = new Point(origLeft, Math.Max(4, origTop - 5));
            box.Anchor = origAnchor;
            box.TabIndex = origTab;
            parent.Controls.Add(box);
            if (idx >= 0 && idx < parent.Controls.Count) parent.Controls.SetChildIndex(box, idx);
        }

        private static void WrapNumericInPlace(Control parent, NumericUpDown num)
        {
            int idx = parent.Controls.IndexOf(num);
            int origLeft = num.Left;
            int origTop = num.Top;
            int origWidth = Math.Max(60, num.Width);
            AnchorStyles origAnchor = num.Anchor;
            int origTab = num.TabIndex;

            parent.Controls.Remove(num);
            ErpCard box = CreateNumericWrapper(num, origWidth, new Padding(0));
            box.Location = new Point(origLeft, Math.Max(4, origTop - 5));
            box.Anchor = origAnchor;
            box.TabIndex = origTab;
            parent.Controls.Add(box);
            if (idx >= 0 && idx < parent.Controls.Count) parent.Controls.SetChildIndex(box, idx);
        }

        public static DialogResult ShowMessage(string text)
        {
            return ShowMessage(text, "AquaBill", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static DialogResult ShowMessage(string text, string caption)
        {
            return ShowMessage(text, caption, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static DialogResult ShowMessage(string text, string caption, MessageBoxButtons buttons)
        {
            return ShowMessage(text, caption, buttons, MessageBoxIcon.Information);
        }

        public static DialogResult ShowMessage(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            Color accent = Primary;
            Color badgeBg = SurfaceTintSoft;
            string glyph = "i";
            if (icon == MessageBoxIcon.Error)
            {
                accent = Danger;
                badgeBg = Color.FromArgb(254, 242, 242);
                glyph = "!";
            }
            else if (icon == MessageBoxIcon.Warning)
            {
                accent = Warning;
                badgeBg = Color.FromArgb(255, 247, 237);
                glyph = "!";
            }
            else if (icon == MessageBoxIcon.Question)
            {
                accent = Primary;
                badgeBg = SurfaceTint;
                glyph = "?";
            }

            using (Form dlg = new Form())
            {
                dlg.FormBorderStyle = FormBorderStyle.None;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ShowInTaskbar = false;
                dlg.BackColor = Surface;
                dlg.Font = FontBody;
                dlg.KeyPreview = true;
                dlg.Width = 480;

                Panel topAccent = new Panel { Dock = DockStyle.Top, Height = 4, BackColor = accent };

                Panel hdr = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Surface };
                Label lblCap = new Label
                {
                    Text = string.IsNullOrWhiteSpace(caption) ? "AquaBill" : caption,
                    Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                    ForeColor = TextPrimary,
                    AutoSize = true,
                    UseMnemonic = false,
                    Location = new Point(18, 12)
                };
                Button btnX = new Button
                {
                    Text = "✕",
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    ForeColor = TextSecondary,
                    BackColor = Surface,
                    Size = new Size(34, 34),
                    Location = new Point(dlg.Width - 40, 5),
                    Cursor = Cursors.Hand,
                    TabStop = false
                };
                btnX.FlatAppearance.BorderSize = 0;
                btnX.FlatAppearance.MouseOverBackColor = SurfaceTintSoft;
                btnX.Click += delegate
                {
                    dlg.DialogResult = buttons == MessageBoxButtons.YesNo ? DialogResult.No : DialogResult.OK;
                    dlg.Close();
                };
                hdr.Controls.Add(lblCap);
                hdr.Controls.Add(btnX);
                EnableWindowDrag(hdr, dlg);
                EnableWindowDrag(lblCap, dlg);

                Panel body = new Panel { Dock = DockStyle.Fill, BackColor = Surface, Padding = new Padding(18, 10, 20, 14) };

                Panel badge = new Panel { Location = new Point(18, 10), Size = new Size(42, 42), BackColor = Surface };
                badge.Paint += delegate(object s, PaintEventArgs e)
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (SolidBrush br = new SolidBrush(badgeBg))
                    {
                        e.Graphics.FillEllipse(br, 1, 1, 39, 39);
                    }
                    using (Pen pen = new Pen(Color.FromArgb(90, accent), 1.5f))
                    {
                        e.Graphics.DrawEllipse(pen, 1, 1, 39, 39);
                    }
                    TextRenderer.DrawText(e.Graphics, glyph, new Font("Segoe UI", 14f, FontStyle.Bold),
                        new Rectangle(0, 0, 41, 41), accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                };

                Label lblMsg = new Label
                {
                    Text = text ?? string.Empty,
                    Font = FontBody,
                    ForeColor = TextPrimary,
                    AutoSize = true,
                    MaximumSize = new Size(378, 0),
                    Location = new Point(74, 12),
                    UseMnemonic = false
                };
                body.Controls.Add(badge);
                body.Controls.Add(lblMsg);

                int bodyH = Math.Max(74, lblMsg.PreferredHeight + 34);

                Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = SurfaceTintSoft };
                Panel fLine = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Border };
                footer.Controls.Add(fLine);

                FlowLayoutPanel btnFlow = new FlowLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    FlowDirection = FlowDirection.RightToLeft,
                    WrapContents = false,
                    Padding = new Padding(16, 11, 16, 10),
                    BackColor = SurfaceTintSoft
                };

                if (buttons == MessageBoxButtons.YesNo)
                {
                    ErpButton btnYes = new ErpButton
                    {
                        Text = "Xác nhận",
                        Kind = (icon == MessageBoxIcon.Warning || icon == MessageBoxIcon.Error) ? ErpButtonKind.Danger : ErpButtonKind.Primary,
                        Width = 112,
                        Height = 36,
                        Margin = new Padding(8, 0, 0, 0)
                    };
                    btnYes.Click += delegate { dlg.DialogResult = DialogResult.Yes; dlg.Close(); };

                    ErpButton btnNo = new ErpButton
                    {
                        Text = "Hủy bỏ",
                        Kind = ErpButtonKind.Secondary,
                        Width = 104,
                        Height = 36,
                        Margin = new Padding(0)
                    };
                    btnNo.Click += delegate { dlg.DialogResult = DialogResult.No; dlg.Close(); };

                    btnFlow.Controls.Add(btnYes);
                    btnFlow.Controls.Add(btnNo);
                }
                else
                {
                    ErpButton btnOk = new ErpButton
                    {
                        Text = "Đã hiểu",
                        Kind = icon == MessageBoxIcon.Error ? ErpButtonKind.Danger : ErpButtonKind.Primary,
                        Width = 110,
                        Height = 36,
                        Margin = new Padding(0)
                    };
                    btnOk.Click += delegate { dlg.DialogResult = DialogResult.OK; dlg.Close(); };
                    btnFlow.Controls.Add(btnOk);
                }

                footer.Controls.Add(btnFlow);

                dlg.Height = topAccent.Height + hdr.Height + bodyH + footer.Height;
                dlg.Controls.Add(body);
                dlg.Controls.Add(footer);
                dlg.Controls.Add(hdr);
                dlg.Controls.Add(topAccent);

                dlg.KeyDown += delegate(object s, KeyEventArgs e)
                {
                    if (e.KeyCode == Keys.Escape)
                    {
                        dlg.DialogResult = buttons == MessageBoxButtons.YesNo ? DialogResult.No : DialogResult.OK;
                        dlg.Close();
                    }
                    else if (e.KeyCode == Keys.Enter)
                    {
                        dlg.DialogResult = buttons == MessageBoxButtons.YesNo ? DialogResult.Yes : DialogResult.OK;
                        dlg.Close();
                    }
                };

                dlg.Paint += delegate(object s, PaintEventArgs e)
                {
                    using (Pen p = new Pen(BorderStrong, 1.5f))
                    {
                        e.Graphics.DrawRectangle(p, 0, 0, dlg.Width - 1, dlg.Height - 1);
                    }
                };
                dlg.CenterToParentPublic();
                return dlg.ShowDialog();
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
                Color bg = selected ? SurfaceTint : Surface;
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
            int cboH = Math.Max(28, cbo.Height);
            int boxH = Math.Max(36, cboH + 4);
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
                Size = new Size(Math.Max(40, width - 6), Math.Max(28, boxH - 6)),
                BackColor = Surface,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            cbo.Location = new Point(-2, Math.Min(-1, (clip.Height - cboH) / 2));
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
            int numH = num.PreferredHeight;
            int boxH = Math.Max(36, numH + 14);
            ErpCard box = new ErpCard
            {
                CornerRadius = 7,
                BorderColor = Border,
                FillColor = Surface,
                BackColor = Surface,
                Size = new Size(width, boxH),
                Margin = margin
            };
            num.Location = new Point(10, Math.Max(4, (boxH - numH) / 2));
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
                SyncToolbarLayout(toolbarCard, flow);
            };
            toolbarCard.SizeChanged += delegate { syncHeight(); };
            flow.ControlAdded += delegate { syncHeight(); };
            toolbarCard.Controls.Add(flow);
            return flow;
        }

        public static void RefreshToolbarLayout(ErpCard toolbarCard, FlowLayoutPanel flow)
        {
            if (toolbarCard == null || flow == null) return;
            SyncToolbarLayout(toolbarCard, flow);
        }

        private class FlexToolbarBinding
        {
            public Control FlexControl;
            public int MinWidth;
            public int MaxWidth;
        }

        public static void RegisterFlexToolbarControl(ErpCard toolbarCard, FlowLayoutPanel flow, Control flexControl, int minWidth, int maxWidth)
        {
            if (toolbarCard == null || flow == null || flexControl == null) return;
            toolbarCard.Tag = new FlexToolbarBinding
            {
                FlexControl = flexControl,
                MinWidth = minWidth,
                MaxWidth = maxWidth
            };
            SyncToolbarLayout(toolbarCard, flow);
        }

        private static void SyncToolbarLayout(ErpCard toolbarCard, FlowLayoutPanel flow)
        {
            int avail = Math.Max(260, toolbarCard.ClientSize.Width - toolbarCard.Padding.Horizontal);
            FlexToolbarBinding binding = toolbarCard.Tag as FlexToolbarBinding;
            if (binding != null && binding.FlexControl != null)
            {
                int fixedRowWidth = 0;
                int visibleOthers = 0;
                foreach (Control c in flow.Controls)
                {
                    if (c == binding.FlexControl || !c.Visible) continue;
                    fixedRowWidth += c.Width + c.Margin.Horizontal;
                    visibleOthers++;
                }

                int desired;
                int remainingSingleRow = avail - fixedRowWidth - binding.FlexControl.Margin.Horizontal - 4;
                if (remainingSingleRow >= binding.MinWidth)
                {
                    desired = Math.Min(binding.MaxWidth, remainingSingleRow);
                }
                else
                {
                    // Khi nhiều nút tạo thành 2 hàng, vẫn kéo dài ô nhập liệu theo tỷ lệ bề rộng cửa sổ
                    int share = Math.Max(binding.MinWidth, (int)(avail * 0.36));
                    desired = Math.Min(binding.MaxWidth, Math.Max(binding.MinWidth, share));
                }

                if (binding.FlexControl.Width != desired)
                {
                    binding.FlexControl.Width = desired;
                }
            }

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
        }

        public static void SetGridCol(DataGridView grid, string colName, float fillWeight, int minWidth)
        {
            if (grid == null || !grid.Columns.Contains(colName)) return;
            DataGridViewColumn col = grid.Columns[colName];
            col.FillWeight = fillWeight;
            col.MinimumWidth = Math.Max(40, minWidth);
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
            return new ToolStripProfessionalRenderer(new WaterMenuColorTable());
        }

        private sealed class WaterMenuColorTable : ProfessionalColorTable
        {
            public override Color MenuStripGradientBegin { get { return Surface; } }
            public override Color MenuStripGradientEnd { get { return Surface; } }
            public override Color MenuBorder { get { return Border; } }
            public override Color MenuItemBorder { get { return Accent; } }
            public override Color MenuItemSelected { get { return SurfaceTintSoft; } }
            public override Color MenuItemSelectedGradientBegin { get { return SurfaceTintSoft; } }
            public override Color MenuItemSelectedGradientEnd { get { return SurfaceTintSoft; } }
            public override Color MenuItemPressedGradientBegin { get { return SurfaceTint; } }
            public override Color MenuItemPressedGradientEnd { get { return SurfaceTint; } }
            public override Color ToolStripDropDownBackground { get { return Surface; } }
            public override Color ImageMarginGradientBegin { get { return Background; } }
            public override Color ImageMarginGradientMiddle { get { return Background; } }
            public override Color ImageMarginGradientEnd { get { return Background; } }
            public override Color SeparatorDark { get { return Border; } }
        }
    }

    public sealed class UiPagerBar : Panel
    {
        private readonly AquaBill.WinForms.Components.ErpButton btnPrev;
        private readonly AquaBill.WinForms.Components.ErpButton btnNext;
        private readonly Label lblInfo;
        private int currentPage = 1;
        private int totalPages = 1;

        public event Action<int> PageChanged;

        public UiPagerBar()
        {
            Dock = DockStyle.Bottom;
            Height = 42;
            BackColor = UiTheme.SurfaceAlt;
            Padding = new Padding(12, 6, 12, 6);

            lblInfo = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = UiTheme.FontSubtitle,
                ForeColor = UiTheme.TextSecondary,
                Text = "Trang 1 / 1 (0 bản ghi)"
            };

            FlowLayoutPanel rightFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                WrapContents = false,
                BackColor = UiTheme.SurfaceAlt
            };

            btnPrev = new AquaBill.WinForms.Components.ErpButton
            {
                Text = "< Trước",
                Kind = AquaBill.WinForms.Components.ErpButtonKind.Secondary,
                Width = 84,
                Height = 28,
                Margin = new Padding(0, 0, 6, 0),
                Enabled = false
            };
            btnPrev.Click += delegate
            {
                if (currentPage > 1 && PageChanged != null) PageChanged(currentPage - 1);
            };

            btnNext = new AquaBill.WinForms.Components.ErpButton
            {
                Text = "Sau >",
                Kind = AquaBill.WinForms.Components.ErpButtonKind.Secondary,
                Width = 84,
                Height = 28,
                Margin = new Padding(0),
                Enabled = false
            };
            btnNext.Click += delegate
            {
                if (currentPage < totalPages && PageChanged != null) PageChanged(currentPage + 1);
            };

            rightFlow.Controls.AddRange(new Control[] { btnPrev, btnNext });
            Controls.Add(lblInfo);
            Controls.Add(rightFlow);
        }

        public void SetState(int pageIndex, int pageSize, int totalCount)
        {
            currentPage = Math.Max(1, pageIndex);
            int safeSize = Math.Max(1, pageSize);
            totalPages = Math.Max(1, (int)Math.Ceiling((double)totalCount / safeSize));
            if (currentPage > totalPages) currentPage = totalPages;

            lblInfo.Text = string.Format("Trang {0} / {1}   (Tổng {2:N0} bản ghi)", currentPage, totalPages, totalCount);
            btnPrev.Enabled = currentPage > 1;
            btnNext.Enabled = currentPage < totalPages;
        }
    }
}
