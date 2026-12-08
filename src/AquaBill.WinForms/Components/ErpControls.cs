using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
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
            BackColor = UiTheme.Surface;
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color outerBg = Parent != null ? Parent.BackColor : UiTheme.Background;
            g.Clear(outerBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF shadowRect = new RectangleF(1f, 2f, Math.Max(4, Width - 3), Math.Max(4, Height - 4));
            using (GraphicsPath sp = VectorIcons.CreateRoundRect(shadowRect, CornerRadius))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(14, 12, 74, 110)))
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
        private ErpIcon icon = ErpIcon.None;
        private bool autoFitWidth = true;

        public ErpButtonKind Kind { get; set; }
        public ErpIcon Icon
        {
            get { return icon; }
            set { icon = value; FitToText(); Invalidate(); }
        }
        public int CornerRadius { get; set; }
        public bool AutoFitWidth
        {
            get { return autoFitWidth; }
            set { autoFitWidth = value; if (autoFitWidth) FitToText(); }
        }

        public ErpButton()
        {
            Kind = ErpButtonKind.Primary;
            CornerRadius = 8;
            Height = 36;
            Width = 136;
            Font = UiTheme.FontBold;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        private Size MeasureMinSize()
        {
            string label = Text ?? string.Empty;
            if (string.IsNullOrEmpty(label)) return new Size(36, 36);
            Size textSize = TextRenderer.MeasureText(label, Font, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            int iconW = icon != ErpIcon.None ? 15 + 8 : 0;
            return new Size(textSize.Width + iconW + 28, Math.Max(36, textSize.Height + 14));
        }

        public void FitToText()
        {
            if (!autoFitWidth || Dock == DockStyle.Fill || Dock == DockStyle.Top || Dock == DockStyle.Bottom) return;
            if (string.IsNullOrEmpty(Text)) return;
            Size min = MeasureMinSize();
            if (Width < min.Width) Width = min.Width;
            if (Height < min.Height) Height = min.Height;
        }

        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            if (autoFitWidth && Dock != DockStyle.Fill && Dock != DockStyle.Top && Dock != DockStyle.Bottom && !string.IsNullOrEmpty(Text))
            {
                Size min = MeasureMinSize();
                if ((specified & BoundsSpecified.Width) != 0 && width < min.Width) width = min.Width;
                if ((specified & BoundsSpecified.Height) != 0 && height < min.Height) height = min.Height;
            }
            base.SetBoundsCore(x, y, width, height, specified);
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); FitToText(); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); FitToText(); Invalidate(); }
        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); FitToText(); Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovering = false; pressing = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressing = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressing = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color bg;
            Color fg;
            Color border;

            if (!Enabled)
            {
                bg = UiTheme.SurfaceTintSoft;
                fg = Color.FromArgb(148, 163, 184);
                border = UiTheme.Border;
            }
            else if (Kind == ErpButtonKind.Primary)
            {
                bg = pressing ? UiTheme.PrimaryDark : (hovering ? UiTheme.PrimaryHover : UiTheme.Primary);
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
                bg = hovering ? UiTheme.SurfaceTintSoft : UiTheme.Surface;
                fg = UiTheme.TextPrimary;
                border = Color.Transparent;
            }
            else
            {
                bg = pressing ? UiTheme.SurfaceTint : (hovering ? UiTheme.SurfaceTintSoft : Color.White);
                fg = UiTheme.TextPrimary;
                border = hovering ? UiTheme.Primary : UiTheme.Border;
            }

            RectangleF rect = new RectangleF(0.5f, 0.5f, Math.Max(4, Width - 2), Math.Max(4, Height - 2));
            using (GraphicsPath path = VectorIcons.CreateRoundRect(rect, CornerRadius))
            using (SolidBrush bBrush = new SolidBrush(bg))
            using (Pen bPen = new Pen(border, 1f))
            {
                g.FillPath(bBrush, path);
                if (border != Color.Transparent) g.DrawPath(bPen, path);
            }

            string label = Text ?? string.Empty;
            Size textSize = string.IsNullOrEmpty(label)
                ? Size.Empty
                : TextRenderer.MeasureText(g, label, Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            bool hasIcon = icon != ErpIcon.None;
            float iconSize = 15f;
            float gap = hasIcon && !string.IsNullOrEmpty(label) ? 7f : 0f;
            float totalW = (hasIcon ? iconSize : 0f) + gap + textSize.Width;
            float startX = Math.Max(10f, (Width - totalW) / 2f);

            if (hasIcon)
            {
                VectorIcons.Draw(g, icon, new RectangleF(startX, (Height - iconSize) / 2f, iconSize, iconSize), fg, 1.75f);
                startX += iconSize + gap;
            }

            if (!string.IsNullOrEmpty(label))
            {
                int ix = (int)Math.Round(startX);
                Rectangle textRect = new Rectangle(ix, 0, Math.Max(10, Width - ix - 2), Height);
                TextRenderer.DrawText(g, label, Font, textRect, fg,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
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
            Size = new Size(228, GetRecommendedHeight());
            Margin = new Padding(0, 0, 12, 10);
        }

        public static int GetRecommendedHeight()
        {
            using (Font fTitle = new Font("Segoe UI", 8.8f, FontStyle.Bold))
            using (Font fVal = new Font("Segoe UI", 15f, FontStyle.Bold))
            using (Font fSub = new Font("Segoe UI", 8.2f, FontStyle.Regular))
            {
                int titleH = Math.Max(34, fTitle.Height * 2 + 2);
                int valTop = Math.Max(52, 12 + titleH + 4);
                int valH = Math.Max(30, TextRenderer.MeasureText("ĐÁgpy", fVal).Height + 4);
                int subTop = Math.Max(84, valTop + valH + 2);
                int subH = Math.Max(22, TextRenderer.MeasureText("ĐÁgpy", fSub).Height + 4);
                return Math.Max(122, subTop + subH + 10);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF barRect = new RectangleF(1f, 14f, 3.5f, Math.Max(20f, Height - 28f));
            using (GraphicsPath barPath = VectorIcons.CreateRoundRect(barRect, 1.75f))
            using (SolidBrush barBrush = new SolidBrush(AccentColor))
            {
                g.FillPath(barBrush, barPath);
            }

            RectangleF badgeRect = new RectangleF(16f, 14f, 34f, 34f);
            using (GraphicsPath bp = VectorIcons.CreateRoundRect(badgeRect, 8f))
            using (SolidBrush bb = new SolidBrush(Color.FromArgb(28, AccentColor)))
            {
                g.FillPath(bb, bp);
            }
            VectorIcons.Draw(g, IconType, new RectangleF(24f, 22f, 18f, 18f), AccentColor, 1.8f);

            using (Font fTitle = new Font("Segoe UI", 8.8f, FontStyle.Bold))
            using (Font fVal = new Font("Segoe UI", 15f, FontStyle.Bold))
            using (Font fSub = new Font("Segoe UI", 8.2f, FontStyle.Regular))
            {
                int titleH = Math.Max(34, fTitle.Height * 2 + 2);
                Rectangle titleRect = new Rectangle(58, 12, Math.Max(40, Width - 72), titleH);
                TextRenderer.DrawText(g, titleText ?? string.Empty, fTitle, titleRect, UiTheme.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

                int valTop = Math.Max(52, titleRect.Bottom + 4);
                int valH = Math.Max(30, TextRenderer.MeasureText("ĐÁgpy", fVal).Height + 4);
                Rectangle valRect = new Rectangle(16, valTop, Math.Max(40, Width - 32), valH);
                TextRenderer.DrawText(g, valueText ?? string.Empty, fVal, valRect, UiTheme.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                if (!string.IsNullOrEmpty(subtitleText))
                {
                    int subTop = Math.Max(84, valRect.Bottom + 2);
                    int subH = Math.Max(22, TextRenderer.MeasureText("ĐÁgpy", fSub).Height + 4);
                    Rectangle subRect = new Rectangle(16, subTop, Math.Max(40, Width - 32), subH);
                    TextRenderer.DrawText(g, subtitleText, fSub, subRect, AccentColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
        }
    }

    public class ScreenHeader : Panel
    {
        public ScreenHeader(string breadcrumb, string title, string subtitle)
        {
            Dock = DockStyle.Top;
            BackColor = UiTheme.Background;
            Padding = new Padding(0, 2, 0, 8);

            Label lblCrumb = new Label();
            lblCrumb.Text = breadcrumb;
            lblCrumb.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblCrumb.ForeColor = UiTheme.Primary;
            lblCrumb.Location = new Point(0, 2);
            lblCrumb.AutoSize = true;
            lblCrumb.UseMnemonic = false;

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = UiTheme.FontTitle;
            lblTitle.ForeColor = UiTheme.TextPrimary;
            lblTitle.Location = new Point(0, lblCrumb.PreferredHeight + 3);
            lblTitle.AutoSize = true;
            lblTitle.UseMnemonic = false;

            Label lblSub = new Label();
            lblSub.Text = subtitle;
            lblSub.Font = UiTheme.FontSubtitle;
            lblSub.ForeColor = UiTheme.TextSecondary;
            lblSub.Location = new Point(0, lblTitle.Top + lblTitle.PreferredHeight + 3);
            lblSub.Size = new Size(Math.Max(200, Width - 8), lblSub.PreferredHeight + 4);
            lblSub.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblSub.AutoEllipsis = true;
            lblSub.UseMnemonic = false;

            Height = Math.Max(78, lblSub.Top + lblSub.Height + 8);
            SizeChanged += delegate
            {
                int w = Math.Max(200, ClientSize.Width - 8);
                if (lblSub.Width != w) lblSub.Width = w;
            };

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
            Height = Math.Max(34, TextRenderer.MeasureText("ĐÁgpy", UiTheme.FontBold).Height + 13);
            Width = 264;
            Cursor = Cursors.Hand;
            Margin = new Padding(0, 1, 0, 2);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public int MeasurePreferredWidth()
        {
            if (string.IsNullOrEmpty(LabelText)) return 68;
            using (Font f = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            {
                Size sz = TextRenderer.MeasureText(LabelText, f, new Size(int.MaxValue, int.MaxValue),
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                return sz.Width + 82;
            }
        }

        protected override void OnMouseEnter(EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovering = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color bg = Active
                ? UiTheme.Primary
                : (hovering ? Color.FromArgb(19, 86, 133) : UiTheme.Secondary);

            RectangleF bgRect = new RectangleF(2f, 2f, Math.Max(8, Width - 4), Math.Max(8, Height - 4));
            using (GraphicsPath path = VectorIcons.CreateRoundRect(bgRect, 9f))
            using (SolidBrush bBrush = new SolidBrush(bg))
            {
                g.FillPath(bBrush, path);
            }

            if (Active)
            {
                using (SolidBrush accent = new SolidBrush(UiTheme.AccentLight))
                {
                    g.FillRectangle(accent, 2f, 8f, 3.5f, Math.Max(8f, Height - 16f));
                }
            }

            Color fg = Active ? Color.White : (hovering ? Color.White : Color.FromArgb(224, 238, 254));
            Color iconColor = Active ? Color.FromArgb(224, 242, 254) : fg;
            float iconSize = Height >= 44 ? 18.5f : 17f;
            float iconX = Collapsed ? (Width - iconSize) / 2f : 16f;
            VectorIcons.Draw(g, Icon, new RectangleF(iconX, (Height - iconSize) / 2f, iconSize, iconSize), iconColor, 1.85f);

            if (!Collapsed && !string.IsNullOrEmpty(LabelText))
            {
                float fontPt = Height >= 46 ? 10.6f : (Height >= 40 ? 10.2f : 9.8f);
                using (Font f = Active ? new Font("Segoe UI", fontPt, FontStyle.Bold) : new Font("Segoe UI", fontPt, FontStyle.Regular))
                {
                    Rectangle textRect = new Rectangle(44, 0, Math.Max(20, Width - 50), Height);
                    TextRenderer.DrawText(g, LabelText, f, textRect, fg,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
        }
    }

    public class SoftwarePrintPreviewControl : Panel
    {
        private readonly List<Bitmap> pages = new List<Bitmap>();
        private bool autoZoom = true;
        private double zoomFactor = 1.0;

        public bool AutoZoom
        {
            get { return autoZoom; }
            set { autoZoom = value; RecalcScrollAndPaint(); }
        }

        public double Zoom
        {
            get { return zoomFactor; }
            set { zoomFactor = Math.Max(0.3, Math.Min(3.0, value)); autoZoom = false; RecalcScrollAndPaint(); }
        }

        public int PageCount { get { return pages.Count; } }

        public SoftwarePrintPreviewControl()
        {
            BackColor = Color.FromArgb(221, 235, 247);
            AutoScroll = true;
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void SetPages(List<Bitmap> renderedPages)
        {
            ClearPages();
            if (renderedPages != null)
            {
                pages.AddRange(renderedPages);
            }
            AutoScrollPosition = new Point(0, 0);
            RecalcScrollAndPaint();
        }

        public void ClearPages()
        {
            foreach (Bitmap bmp in pages)
            {
                if (bmp != null) bmp.Dispose();
            }
            pages.Clear();
        }

        public List<Bitmap> GetPageCopies()
        {
            List<Bitmap> list = new List<Bitmap>();
            foreach (Bitmap b in pages)
            {
                if (b != null) list.Add(new Bitmap(b));
            }
            return list;
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            RecalcScrollAndPaint();
        }

        private float ComputeScaleForPage(Bitmap bmp)
        {
            if (bmp == null) return 1f;
            int availW = Math.Max(220, ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 40);
            int availH = Math.Max(220, ClientSize.Height - 36);
            if (autoZoom)
            {
                float sx = (float)availW / bmp.Width;
                float sy = (float)availH / bmp.Height;
                return Math.Max(0.25f, Math.Min(sx, sy));
            }
            // Các trang được render ở 150 DPI (1.5x so với điểm logical 100 DPI)
            return (float)(zoomFactor / 1.5);
        }

        private void RecalcScrollAndPaint()
        {
            if (pages.Count == 0)
            {
                AutoScrollMinSize = Size.Empty;
                Invalidate();
                return;
            }
            int maxW = 0;
            int totalH = 18;
            foreach (Bitmap bmp in pages)
            {
                float sc = ComputeScaleForPage(bmp);
                int dw = Math.Max(120, (int)Math.Round(bmp.Width * sc));
                int dh = Math.Max(120, (int)Math.Round(bmp.Height * sc));
                if (dw > maxW) maxW = dw;
                totalH += dh + 22;
            }
            AutoScrollMinSize = autoZoom ? Size.Empty : new Size(maxW + 40, totalH);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.Clear(BackColor);

            if (pages.Count == 0)
            {
                TextRenderer.DrawText(g, "Chưa có dữ liệu bản xem trước.", UiTheme.FontSubtitle, ClientRectangle, UiTheme.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int scrollX = AutoScrollPosition.X;
            int y = 18 + AutoScrollPosition.Y;
            int viewW = Math.Max(240, ClientSize.Width);

            for (int i = 0; i < pages.Count; i++)
            {
                Bitmap bmp = pages[i];
                float sc = ComputeScaleForPage(bmp);
                int dw = Math.Max(120, (int)Math.Round(bmp.Width * sc));
                int dh = Math.Max(120, (int)Math.Round(bmp.Height * sc));
                int x = Math.Max(18, (viewW - dw) / 2) + scrollX;

                using (SolidBrush sh = new SolidBrush(Color.FromArgb(26, 15, 76, 129)))
                {
                    g.FillRectangle(sh, x + 3, y + 4, dw, dh);
                }
                g.FillRectangle(Brushes.White, x, y, dw, dh);
                g.DrawImage(bmp, new Rectangle(x, y, dw, dh));
                using (Pen bd = new Pen(Color.FromArgb(148, 184, 215), 1f))
                {
                    g.DrawRectangle(bd, x, y, dw, dh);
                }

                y += dh + 22;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ClearPages();
            base.Dispose(disposing);
        }
    }
}
