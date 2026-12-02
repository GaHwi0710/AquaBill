using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AquaBill.WinForms.Forms
{
    public static class UiTheme
    {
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
        public static readonly Color Primary = Color.FromArgb(2, 132, 199);       // #0284C7 Water Blue
        public static readonly Color PrimaryDark = Color.FromArgb(12, 74, 110);   // #0C4A6E
        public static readonly Color Background = Color.FromArgb(248, 250, 252);  // #F8FAFC
        public static readonly Color Surface = Color.White;
        public static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);    // #0F172A
        public static readonly Color TextSecondary = Color.FromArgb(100, 116, 139); // #64748B
        public static readonly Color Border = Color.FromArgb(226, 232, 240);      // #E2E8F0
        public static readonly Color Success = Color.FromArgb(22, 163, 74);       // #16A34A
        public static readonly Color Warning = Color.FromArgb(217, 119, 6);       // #D97706
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);        // #DC2626

        public static readonly Font FontTitle = new Font("Segoe UI", 15f, FontStyle.Bold);
        public static readonly Font FontSubtitle = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        public static readonly Font FontSection = new Font("Segoe UI", 11f, FontStyle.Bold);
        public static readonly Font FontBody = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        public static readonly Font FontBold = new Font("Segoe UI", 9.5f, FontStyle.Bold);

        public static void StylePrimaryButton(Button btn)
        {
            btn.BackColor = Primary;
            btn.ForeColor = Color.White;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Font = FontBold;
            btn.Cursor = Cursors.Hand;
            btn.Height = 34;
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
            btn.Height = 34;
        }

        public static void StyleDangerButton(Button btn)
        {
            btn.BackColor = Danger;
            btn.ForeColor = Color.White;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Font = FontBold;
            btn.Cursor = Cursors.Hand;
            btn.Height = 34;
        }

        public static void StyleGrid(DataGridView grid)
        {
            grid.BackgroundColor = Surface;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Border;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = TextSecondary;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            grid.ColumnHeadersHeight = 36;
            grid.DefaultCellStyle.Font = FontBody;
            grid.DefaultCellStyle.ForeColor = TextPrimary;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 242, 254);
            grid.DefaultCellStyle.SelectionForeColor = TextPrimary;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            grid.RowTemplate.Height = 34;
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.ReadOnly = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        public static Panel CreateHeaderBanner(string title, string subtitle)
        {
            Panel panel = new Panel();
            panel.Dock = DockStyle.Top;
            panel.Height = 68;
            panel.BackColor = Background;
            panel.Padding = new Padding(0, 4, 0, 8);

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = FontTitle;
            lblTitle.ForeColor = TextPrimary;
            lblTitle.Location = new Point(0, 4);
            lblTitle.AutoSize = true;

            Label lblSub = new Label();
            lblSub.Text = subtitle;
            lblSub.Font = FontSubtitle;
            lblSub.ForeColor = TextSecondary;
            lblSub.Location = new Point(0, 34);
            lblSub.AutoSize = true;

            panel.Controls.Add(lblTitle);
            panel.Controls.Add(lblSub);
            return panel;
        }
    }
}
