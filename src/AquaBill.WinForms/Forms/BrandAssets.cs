using System.Drawing;
using System.IO;
using System;
using System.Reflection;

namespace AquaBill.WinForms.Forms
{
    internal static class BrandAssets
    {
        private static Image logo;

        public static Image Logo
        {
            get
            {
                if (logo == null)
                {
                    using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("AquaBill.WinForms.logo.png"))
                    {
                        if (stream == null) return null;
                        using (Image source = Image.FromStream(stream))
                        using (Bitmap bitmap = new Bitmap(source))
                        {
                            int left = bitmap.Width, top = bitmap.Height, right = 0, bottom = 0;
                            for (int y = 0; y < bitmap.Height; y += 2)
                                for (int x = 0; x < bitmap.Width; x += 2)
                                {
                                    Color c = bitmap.GetPixel(x, y);
                                    if (c.R < 242 || c.G < 242 || c.B < 242)
                                    {
                                        if (x < left) left = x;
                                        if (y < top) top = y;
                                        if (x > right) right = x;
                                        if (y > bottom) bottom = y;
                                    }
                                }
                            int pad = Math.Max(8, Math.Min(bitmap.Width, bitmap.Height) / 35);
                            left = Math.Max(0, left - pad); top = Math.Max(0, top - pad);
                            right = Math.Min(bitmap.Width - 1, right + pad); bottom = Math.Min(bitmap.Height - 1, bottom + pad);
                            logo = bitmap.Clone(new Rectangle(left, top, right - left + 1, bottom - top + 1), bitmap.PixelFormat);
                        }
                    }
                }
                return logo;
            }
        }
    }
}
