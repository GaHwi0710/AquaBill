using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AquaBill.WinForms.Forms;

namespace AquaBill.WinForms.Components
{
    public enum ErpButtonKind
    {
        Primary,
        Secondary,
        Danger,
        Ghost
    }

    public class ErpCard : Panel
    {
        public int CornerRadius { get; set; }
        public Color BorderColor { get; set; }
        public Color FillColor { get; set; }

        public ErpCard()
        {
            CornerRadius = 10;
            BorderColor = UiTheme.Border;
            FillColor = UiTheme.Surface;
            BackColor = UiTheme.Background;
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF shadowRect = new RectangleF(1f, 2f, Math.Max(4, Width - 3), Math.Max(4, Height - 4));
            using (GraphicsPath sp = VectorIcons.CreateRoundRect(shadowRect, CornerRadius))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(14, 15, 23, 42)))
            {
                g.FillPath(sb, sp);
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, Math.Max(4, Width - 2), Math.Max(4, Height - 3));
            using (GraphicsPath path = VectorIcons.CreateRoundRect(rect, CornerRadius))
            using (SolidBrush fill = new SolidBrush(FillColor))
            using (Pen border = new Pen(BorderColor, 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }
        }
    }

    public class ErpButton : Control
    {
        private bool hovering;
        private bool pressing;

        public ErpButtonKind Kind { get; set; }
        public ErpIcon Icon { get; set; }
        public int CornerRadius { get; set; }

        public ErpButton()
        {
            Kind = ErpButtonKind.Primary;
            Icon = ErpIcon.None;
            CornerRadius = 8;
            Height = 36;
            Width = 136;
            Font = UiTheme.FontBold;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovering = false; pressing = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressing = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressing = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bg;
            Color fg;
            Color border;

            if (!Enabled)
            {
                bg = Color.FromArgb(241, 245, 249);
                fg = Color.FromArgb(148, 163, 184);
                border = UiTheme.Border;
            }
            else if (Kind == ErpButtonKind.Primary)
            {
                bg = pressing ? UiTheme.Secondary : (hovering ? Color.FromArgb(13, 102, 95) : UiTheme.Primary);
                fg = Color.White;
                border = bg;
            }
            else if (Kind == ErpButtonKind.Danger)
            {
                bg = pressing ? Color.FromArgb(185, 28, 28) : (hovering ? Color.FromArgb(200, 32, 32) : UiTheme.Danger);
                fg = Color.White;
                border = bg;
            }
            else if (Kind == ErpButtonKind.Ghost)
            {
                bg = hovering ? Color.FromArgb(241, 245, 249) : UiTheme.Surface;
                fg = UiTheme.TextPrimary;
                border = Color.Transparent;
            }
            else
            {
                bg = pressing ? Color.FromArgb(241, 245, 249) : (hovering ? Color.FromArgb(248, 250, 252) : Color.White);
                fg = UiTheme.TextPrimary;
                border = hovering ? Color.FromArgb(203, 213, 225) : UiTheme.Border;
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, Math.Max(4, Width - 2), Math.Max(4, Height - 2));
            using (GraphicsPath path = VectorIcons.CreateRoundRect(rect, CornerRadius))
            using (SolidBrush bBrush = new SolidBrush(bg))
            using (Pen bPen = new Pen(border, 1f))
            {
                g.FillPath(bBrush, path);
                if (border != Color.Transparent) g.DrawPath(bPen, path);
            }

            SizeF textSize = g.MeasureString(Text ?? string.Empty, Font);
            bool hasIcon = Icon != ErpIcon.None;
            float iconSize = 15f;
            float gap = hasIcon && !string.IsNullOrEmpty(Text) ? 7f : 0f;
            float totalW = (hasIcon ? iconSize : 0f) + gap + textSize.Width;
            float startX = Math.Max(8f, (Width - totalW) / 2f);

            if (hasIcon)
            {
                VectorIcons.Draw(g, Icon, new RectangleF(startX, (Height - iconSize) / 2f, iconSize, iconSize), fg, 1.7f);
                startX += iconSize + gap;
            }

            using (SolidBrush tBrush = new SolidBrush(fg))
            {
                g.DrawString(Text ?? string.Empty, Font, tBrush, startX, (Height - textSize.Height) / 2f);
            }
        }
    }

    public class KpiCard : ErpCard
    {
        private string titleText = string.Empty;
        private string valueText = "0";
        private string subtitleText = string.Empty;
        private ErpIcon iconType = ErpIcon.Dashboard;
        private Color accentColor = UiTheme.Primary;

        public string TitleText { get { return titleText; } set { titleText = value; Invalidate(); } }
        public string ValueText { get { return valueText; } set { valueText = value; Invalidate(); } }
        public string SubtitleText { get { return subtitleText; } set { subtitleText = value; Invalidate(); } }
        public ErpIcon IconType { get { return iconType; } set { iconType = value; Invalidate(); } }
        public Color AccentColor { get { return accentColor; } set { accentColor = value; Invalidate(); } }

        public KpiCard()
        {
            Size = new Size(228, 108);
            Margin = new Padding(0, 0, 12, 10);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF badgeRect = new RectangleF(16f, 16f, 34f, 34f);
            using (GraphicsPath bp = VectorIcons.CreateRoundRect(badgeRect, 8f))
            using (SolidBrush bb = new SolidBrush(Color.FromArgb(24, AccentColor)))
            {
                g.FillPath(bb, bp);
            }
            VectorIcons.Draw(g, IconType, new RectangleF(24f, 24f, 18f, 18f), AccentColor, 1.8f);

            using (SolidBrush titleBrush = new SolidBrush(UiTheme.TextSecondary))
            using (SolidBrush valBrush = new SolidBrush(UiTheme.TextPrimary))
            using (SolidBrush subBrush = new SolidBrush(AccentColor))
            using (Font fTitle = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (Font fVal = new Font("Segoe UI", 15f, FontStyle.Bold))
            using (Font fSub = new Font("Segoe UI", 8f, FontStyle.Regular))
            {
                g.DrawString(titleText, fTitle, titleBrush, new RectangleF(58f, 16f, Width - 70f, 34f));
                g.DrawString(valueText, fVal, valBrush, new RectangleF(16f, 54f, Width - 28f, 28f));
                if (!string.IsNullOrEmpty(subtitleText))
                {
                    g.DrawString(subtitleText, fSub, subBrush, new RectangleF(16f, 82f, Width - 28f, 18f));
                }
            }
        }
    }

    public class ScreenHeader : Panel
    {
        public ScreenHeader(string breadcrumb, string title, string subtitle)
        {
            Dock = DockStyle.Top;
            Height = 76;
            BackColor = UiTheme.Background;
            Padding = new Padding(0, 2, 0, 10);

            Label lblCrumb = new Label();
            lblCrumb.Text = breadcrumb;
            lblCrumb.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblCrumb.ForeColor = UiTheme.Primary;
            lblCrumb.Location = new Point(0, 0);
            lblCrumb.AutoSize = true;

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = UiTheme.FontTitle;
            lblTitle.ForeColor = UiTheme.TextPrimary;
            lblTitle.Location = new Point(0, 17);
            lblTitle.AutoSize = true;

            Label lblSub = new Label();
            lblSub.Text = subtitle;
            lblSub.Font = UiTheme.FontSubtitle;
            lblSub.ForeColor = UiTheme.TextSecondary;
            lblSub.Location = new Point(0, 47);
            lblSub.AutoSize = true;

            Controls.Add(lblCrumb);
            Controls.Add(lblTitle);
            Controls.Add(lblSub);
        }
    }

    public class SidebarNavItem : Control
    {
        private bool hovering;
        public string NavKey { get; set; }
        public string LabelText { get; set; }
        public ErpIcon Icon { get; set; }
        public bool Active { get; set; }
        public bool Collapsed { get; set; }

        public SidebarNavItem()
        {
            Height = 36;
            Width = 224;
            Cursor = Cursors.Hand;
            Margin = new Padding(0, 1, 0, 1);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovering = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bg = Active
                ? Color.FromArgb(15, 118, 110)
                : (hovering ? Color.FromArgb(29, 95, 118) : UiTheme.Secondary);

            RectangleF bgRect = new RectangleF(4f, 1f, Math.Max(8, Width - 8), Math.Max(8, Height - 2));
            using (GraphicsPath path = VectorIcons.CreateRoundRect(bgRect, 7f))
            using (SolidBrush bBrush = new SolidBrush(bg))
            {
                g.FillPath(bBrush, path);
            }

            if (Active)
            {
                using (SolidBrush accent = new SolidBrush(UiTheme.Accent))
                {
                    g.FillRectangle(accent, 4f, 7f, 3f, Height - 14f);
                }
            }

            Color fg = Active ? Color.White : (hovering ? Color.White : Color.FromArgb(203, 213, 225));
            Color iconColor = Active ? Color.FromArgb(204, 251, 241) : fg;
            float iconX = Collapsed ? (Width - 16f) / 2f : 16f;
            VectorIcons.Draw(g, Icon, new RectangleF(iconX, (Height - 16f) / 2f, 16f, 16f), iconColor, 1.75f);

            if (!Collapsed && !string.IsNullOrEmpty(LabelText))
            {
                using (Font f = Active ? new Font("Segoe UI", 9.5f, FontStyle.Bold) : new Font("Segoe UI", 9.5f, FontStyle.Regular))
                using (SolidBrush tb = new SolidBrush(fg))
                {
                    SizeF sz = g.MeasureString(LabelText, f);
                    g.DrawString(LabelText, f, tb, 40f, (Height - sz.Height) / 2f);
                }
            }
        }
    }
}
