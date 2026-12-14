using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DrinkReminder
{
    // Draws the water drop used for the tray icon and the reminder card.
    static class DropArt
    {
        static GraphicsPath DropPath(RectangleF r)
        {
            // A point at the top, straight sides, and a round bottom. GDI+ angles run clockwise
            // from 3 o'clock, so the bottom arc goes from 200 degrees back through 90 to 340.
            GraphicsPath p = new GraphicsPath();
            float cx = r.X + r.Width / 2f;
            float radius = r.Width / 2f;
            float cy = r.Bottom - radius;
            double start = 200 * Math.PI / 180;
            p.AddLine(cx, r.Y, cx + radius * (float)Math.Cos(start), cy + radius * (float)Math.Sin(start));
            p.AddArc(r.X, cy - radius, r.Width, r.Width, 200, -220);
            p.CloseFigure();
            return p;
        }

        // fill is 0..1: how full the drop looks. The tray icon uses it to show today's progress.
        public static void Draw(Graphics g, RectangleF r, Color color, double fill)
        {
            fill = Math.Max(0, Math.Min(1, fill));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float stroke = Math.Max(1.5f, r.Width / 10f);

            using (GraphicsPath path = DropPath(r))
            {
                if (fill > 0)
                {
                    GraphicsState state = g.Save();
                    g.SetClip(path);
                    float h = (float)(r.Height * fill);
                    using (SolidBrush b = new SolidBrush(color))
                    {
                        g.FillRectangle(b, r.X - 1, r.Bottom - h, r.Width + 2, h + 1);
                    }
                    g.Restore(state);
                }
                using (Pen pen = new Pen(color, stroke))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, path);
                }
            }
        }

        // Makes an icon of the given pixel size. The caller owns (and disposes) the result.
        public static Icon MakeIcon(int size, Color color, double fill)
        {
            using (Bitmap bmp = new Bitmap(size, size))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    float pad = size / 16f;
                    float w = size * 0.72f;
                    Draw(g, new RectangleF((size - w) / 2f, pad, w, size - 2 * pad), color, fill);
                }
                IntPtr handle = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(handle))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    // GetHicon allocates a handle that Icon.FromHandle doesn't own; free it here.
                    try { NativeMethods.DestroyIcon(handle); }
                    catch (EntryPointNotFoundException) { }   // not on Windows (e.g. Mono previews)
                }
            }
        }
    }
}
