using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace AquaBill.WinForms.Components
{
    public enum ErpIcon
    {
        None,
        Drop,
        Dashboard,
        Users,
        CustomerGroup,
        Gauge,
        Clipboard,
        Layers,
        Invoice,
        CreditCard,
        AlertClock,
        BarChart,
        Printer,
        Shield,
        Settings,
        Logout,
        Exit,
        Search,
        Plus,
        Edit,
        Trash,
        Refresh,
        Menu
    }

    public static class VectorIcons
    {
        public static void Draw(Graphics g, ErpIcon icon, RectangleF rect, Color color, float strokeWidth = 1.75f)
        {
            if (icon == ErpIcon.None) return;

            SmoothingMode prevMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (Pen pen = new Pen(color, strokeWidth))
            using (SolidBrush brush = new SolidBrush(color))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                float x = rect.X;
                float y = rect.Y;
                float w = rect.Width;
                float h = rect.Height;

                switch (icon)
                {
                    case ErpIcon.Drop:
                        using (GraphicsPath gp = new GraphicsPath())
                        {
                            gp.AddBezier(x + w * 0.5f, y + h * 0.08f,
                                         x + w * 0.88f, y + h * 0.52f,
                                         x + w * 0.86f, y + h * 0.90f,
                                         x + w * 0.5f, y + h * 0.92f);
                            gp.AddBezier(x + w * 0.5f, y + h * 0.92f,
                                         x + w * 0.14f, y + h * 0.90f,
                                         x + w * 0.12f, y + h * 0.52f,
                                         x + w * 0.5f, y + h * 0.08f);
                            g.DrawPath(pen, gp);
                            g.DrawArc(pen, x + w * 0.34f, y + h * 0.52f, w * 0.32f, h * 0.26f, 20, 120);
                        }
                        break;

                    case ErpIcon.Dashboard:
                        DrawRoundBox(g, pen, x + w * 0.10f, y + h * 0.10f, w * 0.34f, h * 0.38f, 2f);
                        DrawRoundBox(g, pen, x + w * 0.56f, y + h * 0.10f, w * 0.34f, h * 0.28f, 2f);
                        DrawRoundBox(g, pen, x + w * 0.10f, y + h * 0.60f, w * 0.34f, h * 0.30f, 2f);
                        DrawRoundBox(g, pen, x + w * 0.56f, y + h * 0.50f, w * 0.34f, h * 0.40f, 2f);
                        break;

                    case ErpIcon.Users:
                        g.DrawEllipse(pen, x + w * 0.22f, y + h * 0.14f, w * 0.32f, h * 0.32f);
                        g.DrawArc(pen, x + w * 0.10f, y + h * 0.56f, w * 0.56f, h * 0.54f, 180, 180);
                        g.DrawArc(pen, x + w * 0.56f, y + h * 0.20f, w * 0.26f, h * 0.26f, -70, 180);
                        g.DrawArc(pen, x + w * 0.60f, y + h * 0.58f, w * 0.32f, h * 0.44f, 220, 120);
                        break;

                    case ErpIcon.CustomerGroup:
                        DrawRoundBox(g, pen, x + w * 0.10f, y + h * 0.22f, w * 0.80f, h * 0.64f, 2.5f);
                        g.DrawLine(pen, x + w * 0.24f, y + h * 0.46f, x + w * 0.76f, y + h * 0.46f);
                        g.DrawLine(pen, x + w * 0.24f, y + h * 0.66f, x + w * 0.58f, y + h * 0.66f);
                        break;

                    case ErpIcon.Gauge:
                        g.DrawEllipse(pen, x + w * 0.10f, y + h * 0.10f, w * 0.80f, h * 0.80f);
                        g.DrawArc(pen, x + w * 0.24f, y + h * 0.24f, w * 0.52f, h * 0.52f, 180, 180);
                        g.DrawLine(pen, x + w * 0.50f, y + h * 0.54f, x + w * 0.68f, y + h * 0.34f);
                        g.FillEllipse(brush, x + w * 0.44f, y + h * 0.48f, w * 0.12f, h * 0.12f);
                        break;

                    case ErpIcon.Clipboard:
                        DrawRoundBox(g, pen, x + w * 0.18f, y + h * 0.18f, w * 0.64f, h * 0.74f, 2.5f);
                        DrawRoundBox(g, pen, x + w * 0.34f, y + h * 0.08f, w * 0.32f, h * 0.16f, 2f);
                        g.DrawLine(pen, x + w * 0.32f, y + h * 0.46f, x + w * 0.68f, y + h * 0.46f);
                        g.DrawLine(pen, x + w * 0.32f, y + h * 0.66f, x + w * 0.56f, y + h * 0.66f);
                        break;

                    case ErpIcon.Layers:
                        g.DrawPolygon(pen, new PointF[]
                        {
                            new PointF(x + w * 0.50f, y + h * 0.12f),
                            new PointF(x + w * 0.88f, y + h * 0.34f),
                            new PointF(x + w * 0.50f, y + h * 0.56f),
                            new PointF(x + w * 0.12f, y + h * 0.34f)
                        });
                        g.DrawLines(pen, new PointF[]
                        {
                            new PointF(x + w * 0.12f, y + h * 0.54f),
                            new PointF(x + w * 0.50f, y + h * 0.74f),
                            new PointF(x + w * 0.88f, y + h * 0.54f)
                        });
                        g.DrawLines(pen, new PointF[]
                        {
                            new PointF(x + w * 0.12f, y + h * 0.72f),
                            new PointF(x + w * 0.50f, y + h * 0.90f),
                            new PointF(x + w * 0.88f, y + h * 0.72f)
                        });
                        break;

                    case ErpIcon.Invoice:
                        DrawRoundBox(g, pen, x + w * 0.20f, y + h * 0.10f, w * 0.60f, h * 0.80f, 2.5f);
                        g.DrawLine(pen, x + w * 0.34f, y + h * 0.32f, x + w * 0.66f, y + h * 0.32f);
                        g.DrawLine(pen, x + w * 0.34f, y + h * 0.50f, x + w * 0.66f, y + h * 0.50f);
                        g.DrawLine(pen, x + w * 0.34f, y + h * 0.68f, x + w * 0.54f, y + h * 0.68f);
                        break;

                    case ErpIcon.CreditCard:
                        DrawRoundBox(g, pen, x + w * 0.10f, y + h * 0.22f, w * 0.80f, h * 0.56f, 2.5f);
                        g.DrawLine(pen, x + w * 0.10f, y + h * 0.42f, x + w * 0.90f, y + h * 0.42f);
                        g.DrawLine(pen, x + w * 0.24f, y + h * 0.62f, x + w * 0.48f, y + h * 0.62f);
                        break;

                    case ErpIcon.AlertClock:
                        g.DrawEllipse(pen, x + w * 0.12f, y + h * 0.12f, w * 0.76f, h * 0.76f);
                        g.DrawLine(pen, x + w * 0.50f, y + h * 0.30f, x + w * 0.50f, y + h * 0.54f);
                        g.DrawLine(pen, x + w * 0.50f, y + h * 0.54f, x + w * 0.66f, y + h * 0.64f);
                        break;

                    case ErpIcon.BarChart:
                        g.DrawLine(pen, x + w * 0.14f, y + h * 0.84f, x + w * 0.88f, y + h * 0.84f);
                        g.DrawLine(pen, x + w * 0.28f, y + h * 0.84f, x + w * 0.28f, y + h * 0.48f);
                        g.DrawLine(pen, x + w * 0.52f, y + h * 0.84f, x + w * 0.52f, y + h * 0.22f);
                        g.DrawLine(pen, x + w * 0.76f, y + h * 0.84f, x + w * 0.76f, y + h * 0.36f);
                        break;

                    case ErpIcon.Printer:
                        DrawRoundBox(g, pen, x + w * 0.26f, y + h * 0.12f, w * 0.48f, h * 0.22f, 1.5f);
                        DrawRoundBox(g, pen, x + w * 0.12f, y + h * 0.34f, w * 0.76f, h * 0.34f, 2f);
                        DrawRoundBox(g, pen, x + w * 0.26f, y + h * 0.56f, w * 0.48f, h * 0.32f, 1.5f);
                        break;

                    case ErpIcon.Shield:
                        g.DrawPolygon(pen, new PointF[]
                        {
                            new PointF(x + w * 0.50f, y + h * 0.10f),
                            new PointF(x + w * 0.84f, y + h * 0.24f),
                            new PointF(x + w * 0.80f, y + h * 0.60f),
                            new PointF(x + w * 0.50f, y + h * 0.90f),
                            new PointF(x + w * 0.20f, y + h * 0.60f),
                            new PointF(x + w * 0.16f, y + h * 0.24f)
                        });
                        g.DrawLines(pen, new PointF[]
                        {
                            new PointF(x + w * 0.36f, y + h * 0.50f),
                            new PointF(x + w * 0.47f, y + h * 0.62f),
                            new PointF(x + w * 0.66f, y + h * 0.38f)
                        });
                        break;

                    case ErpIcon.Settings:
                        g.DrawEllipse(pen, x + w * 0.34f, y + h * 0.34f, w * 0.32f, h * 0.32f);
                        g.DrawEllipse(pen, x + w * 0.16f, y + h * 0.16f, w * 0.68f, h * 0.68f);
                        break;

                    case ErpIcon.Logout:
                        g.DrawLines(pen, new PointF[]
                        {
                            new PointF(x + w * 0.52f, y + h * 0.16f),
                            new PointF(x + w * 0.20f, y + h * 0.16f),
                            new PointF(x + w * 0.20f, y + h * 0.84f),
                            new PointF(x + w * 0.52f, y + h * 0.84f)
                        });
                        g.DrawLine(pen, x + w * 0.42f, y + h * 0.50f, x + w * 0.84f, y + h * 0.50f);
                        g.DrawLines(pen, new PointF[]
                        {
                            new PointF(x + w * 0.68f, y + h * 0.32f),
                            new PointF(x + w * 0.86f, y + h * 0.50f),
                            new PointF(x + w * 0.68f, y + h * 0.68f)
                        });
                        break;

                    case ErpIcon.Exit:
                        g.DrawArc(pen, x + w * 0.16f, y + h * 0.18f, w * 0.68f, h * 0.68f, -50, 280);
                        g.DrawLine(pen, x + w * 0.50f, y + h * 0.10f, x + w * 0.50f, y + h * 0.46f);
                        break;

                    case ErpIcon.Search:
                        g.DrawEllipse(pen, x + w * 0.16f, y + h * 0.16f, w * 0.52f, h * 0.52f);
                        g.DrawLine(pen, x + w * 0.62f, y + h * 0.62f, x + w * 0.86f, y + h * 0.86f);
                        break;

                    case ErpIcon.Plus:
                        g.DrawLine(pen, x + w * 0.50f, y + h * 0.20f, x + w * 0.50f, y + h * 0.80f);
                        g.DrawLine(pen, x + w * 0.20f, y + h * 0.50f, x + w * 0.80f, y + h * 0.50f);
                        break;

                    case ErpIcon.Edit:
                        g.DrawLine(pen, x + w * 0.22f, y + h * 0.78f, x + w * 0.78f, y + h * 0.22f);
                        g.DrawLine(pen, x + w * 0.64f, y + h * 0.14f, x + w * 0.86f, y + h * 0.36f);
                        g.DrawLine(pen, x + w * 0.16f, y + h * 0.84f, x + w * 0.36f, y + h * 0.80f);
                        break;

                    case ErpIcon.Trash:
                        g.DrawLine(pen, x + w * 0.18f, y + h * 0.26f, x + w * 0.82f, y + h * 0.26f);
                        g.DrawLine(pen, x + w * 0.38f, y + h * 0.14f, x + w * 0.62f, y + h * 0.14f);
                        DrawRoundBox(g, pen, x + w * 0.26f, y + h * 0.28f, w * 0.48f, h * 0.58f, 2f);
                        break;

                    case ErpIcon.Refresh:
                        g.DrawArc(pen, x + w * 0.16f, y + h * 0.16f, w * 0.68f, h * 0.68f, -30, 290);
                        g.DrawLines(pen, new PointF[]
                        {
                            new PointF(x + w * 0.68f, y + h * 0.14f),
                            new PointF(x + w * 0.84f, y + h * 0.32f),
                            new PointF(x + w * 0.64f, y + h * 0.38f)
                        });
                        break;

                    case ErpIcon.Menu:
                        g.DrawLine(pen, x + w * 0.16f, y + h * 0.28f, x + w * 0.84f, y + h * 0.28f);
                        g.DrawLine(pen, x + w * 0.16f, y + h * 0.50f, x + w * 0.84f, y + h * 0.50f);
                        g.DrawLine(pen, x + w * 0.16f, y + h * 0.72f, x + w * 0.84f, y + h * 0.72f);
                        break;
                }
            }

            g.SmoothingMode = prevMode;
        }

        private static void DrawRoundBox(Graphics g, Pen pen, float x, float y, float w, float h, float r)
        {
            using (GraphicsPath path = CreateRoundRect(new RectangleF(x, y, w, h), r))
            {
                g.DrawPath(pen, path);
            }
        }

        public static GraphicsPath CreateRoundRect(RectangleF bounds, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            if (d <= 0f)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
