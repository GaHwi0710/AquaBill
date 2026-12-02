using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using AquaBill.WinForms.Components;

namespace AquaBill.WinForms.Forms
{
    public static class UiTheme
    {
        // Official Enterprise Desktop ERP Color Tokens
        public static readonly Color Primary = Color.FromArgb(15, 118, 110);        // #0F766E
        public static readonly Color PrimaryDark = Color.FromArgb(22, 78, 99);      // #164E63 (alias Secondary)
        public static readonly Color Secondary = Color.FromArgb(22, 78, 99);        // #164E63
        public static readonly Color Accent = Color.FromArgb(20, 184, 166);         // #14B8A6
        public static readonly Color Background = Color.FromArgb(248, 250, 252);    // #F8FAFC
        public static readonly Color Surface = Color.White;                         // #FFFFFF
        public static readonly Color TextPrimary = Color.FromArgb(23, 43, 58);      // #172B3A
        public static readonly Color TextSecondary = Color.FromArgb(100, 116, 139); // #64748B
        public static readonly Color Border = Color.FromArgb(226, 232, 240);        // #E2E8F0
        public static readonly Color Success = Color.FromArgb(22, 163, 74);         // #16A34A
        public static readonly Color Warning = Color.FromArgb(217, 119, 6);         // #D97706
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);          // #DC2626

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
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            grid.ColumnHeadersHeight = 40;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.DefaultCellStyle.Font = FontBody;
            grid.DefaultCellStyle.ForeColor = TextPrimary;
            grid.DefaultCellStyle.Padding = new Padding(6, 2, 6, 2);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(204, 251, 241); // Soft Teal selection
            grid.DefaultCellStyle.SelectionForeColor = TextPrimary;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 252, 254);
            grid.RowTemplate.Height = 38;
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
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
                    if (raw == "paid" || raw == "active" || raw == "đã lập hđ")
                    {
                        e.CellStyle.ForeColor = Success;
                        e.CellStyle.Font = FontBold;
                    }
                    else if (raw == "overdue" || raw == "broken" || raw == "inactive" || raw == "cancelled")
                    {
                        e.CellStyle.ForeColor = Danger;
                        e.CellStyle.Font = FontBold;
                    }
                    else if (raw == "partial" || raw == "issued" || raw == "unpaid" || raw == "chờ lập hđ" || raw == "replaced")
                    {
                        e.CellStyle.ForeColor = Warning;
                        e.CellStyle.Font = FontBold;
                    }
                }
            };
        }

        public static void StyleModalDialog(Form dlg)
        {
            dlg.BackColor = Background;
            dlg.Font = FontBody;
            dlg.ForeColor = TextPrimary;
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
            dlg.MaximizeBox = false;
            dlg.MinimizeBox = false;
            dlg.StartPosition = FormStartPosition.CenterParent;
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
    }
}
