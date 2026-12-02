using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WorkCountdown
{
    /// <summary>
    /// 小纸条里的三种矢量表情：爱心 / 叹号 / 咖啡。
    /// 不依赖 Segoe UI Emoji 的彩色字体（GDI+ 在透明分层窗上画彩色 emoji 不可靠），
    /// 面板的小按钮和卡片左上角的连击表情共用这一套路径。
    /// </summary>
    internal static class NoteEmoji
    {
        public const string Heart = "heart";
        public const string Bang = "bang";
        public const string Coffee = "coffee";

        public static readonly string[] All = new string[] { Heart, Bang, Coffee };

        public static string Normalize(string key)
        {
            key = (key ?? "").Trim().ToLowerInvariant();
            switch (key)
            {
                case Heart:
                case "love":
                case "爱心":
                    return Heart;
                case Bang:
                case "exclaim":
                case "exclamation":
                case "叹号":
                case "感叹号":
                    return Bang;
                case Coffee:
                case "cup":
                case "咖啡":
                    return Coffee;
                default:
                    return "";
            }
        }

        public static bool IsValid(string key)
        {
            return Normalize(key).Length > 0;
        }

        public static string Label(string key)
        {
            switch (Normalize(key))
            {
                case Heart: return "爱心";
                case Bang: return "叹号";
                case Coffee: return "咖啡";
                default: return "";
            }
        }

        /// <summary>按 24×24 设计坐标画一个表情；r 是目标矩形，alpha 0..1。</summary>
        public static void Draw(Graphics g, string key, RectangleF r, float alpha, Color? glow = null)
        {
            key = Normalize(key);
            if (key.Length == 0 || r.Width <= 0 || r.Height <= 0) return;
            alpha = Math.Max(0f, Math.Min(1f, alpha));
            if (alpha <= 0.01f) return;

            var old = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // 很轻的一圈柔光：深色卡片上更容易看见，浅色卡片上也不会脏
            if (glow.HasValue)
            {
                using (var b = new SolidBrush(Color.FromArgb((int)(42 * alpha), glow.Value)))
                    g.FillEllipse(b, r.X - r.Width * 0.18f, r.Y - r.Height * 0.18f, r.Width * 1.36f, r.Height * 1.36f);
            }

            float u = r.Width / 24f;
            if (key == Heart) DrawHeart(g, r, u, alpha);
            else if (key == Bang) DrawBang(g, r, u, alpha);
            else DrawCoffee(g, r, u, alpha);

            g.Restore(old);
        }

        private static PointF P(RectangleF r, float x, float y)
        {
            return new PointF(r.X + x * r.Width / 24f, r.Y + y * r.Height / 24f);
        }

        private static void DrawHeart(Graphics g, RectangleF r, float u, float a)
        {
            using (var p = new GraphicsPath())
            {
                p.StartFigure();
                p.AddBezier(P(r, 12f, 20.8f), P(r, 9.2f, 18.4f), P(r, 2.6f, 13.7f), P(r, 2.6f, 9.2f));
                p.AddBezier(P(r, 2.6f, 9.2f), P(r, 2.6f, 6.2f), P(r, 5.0f, 3.8f), P(r, 8.0f, 3.8f));
                p.AddBezier(P(r, 8.0f, 3.8f), P(r, 9.8f, 3.8f), P(r, 11.3f, 4.8f), P(r, 12f, 6.2f));
                p.AddBezier(P(r, 12f, 6.2f), P(r, 12.7f, 4.8f), P(r, 14.2f, 3.8f), P(r, 16f, 3.8f));
                p.AddBezier(P(r, 16f, 3.8f), P(r, 19f, 3.8f), P(r, 21.4f, 6.2f), P(r, 21.4f, 9.2f));
                p.AddBezier(P(r, 21.4f, 9.2f), P(r, 21.4f, 13.7f), P(r, 14.8f, 18.4f), P(r, 12f, 20.8f));
                p.CloseFigure();

                using (var b = new LinearGradientBrush(r, Color.FromArgb((int)(255 * a), 255, 154, 168),
                    Color.FromArgb((int)(255 * a), 210, 28, 61), 90f))
                    g.FillPath(b, p);
                using (var pen = new Pen(Color.FromArgb((int)(190 * a), 158, 18, 43), Math.Max(0.7f, 0.8f * u)))
                    g.DrawPath(pen, p);
            }
            // 左上高光
            using (var b = new SolidBrush(Color.FromArgb((int)(150 * a), Color.White)))
                g.FillEllipse(b, P(r, 6.8f, 6.2f).X, P(r, 6.8f, 6.2f).Y, 3.4f * u, 2.2f * u);
        }

        private static void DrawBang(Graphics g, RectangleF r, float u, float a)
        {
            using (var bar = RoundRect(P(r, 9.6f, 3.1f).X, P(r, 9.6f, 3.1f).Y, 4.8f * u, 11.3f * u, 2.4f * u))
            using (var b = new LinearGradientBrush(r, Color.FromArgb((int)(255 * a), 255, 154, 118),
                Color.FromArgb((int)(255 * a), 214, 44, 27), 90f))
                g.FillPath(b, bar);
            using (var bar = RoundRect(P(r, 9.6f, 3.1f).X, P(r, 9.6f, 3.1f).Y, 4.8f * u, 11.3f * u, 2.4f * u))
            using (var pen = new Pen(Color.FromArgb((int)(190 * a), 163, 29, 18), Math.Max(0.7f, 0.8f * u)))
                g.DrawPath(pen, bar);
            using (var dot = RoundRect(P(r, 9.6f, 16.1f).X, P(r, 9.6f, 16.1f).Y, 4.8f * u, 4.8f * u, 2.4f * u))
            using (var b = new LinearGradientBrush(r, Color.FromArgb((int)(255 * a), 255, 154, 118),
                Color.FromArgb((int)(255 * a), 214, 44, 27), 90f))
                g.FillPath(b, dot);
            using (var dot = RoundRect(P(r, 9.6f, 16.1f).X, P(r, 9.6f, 16.1f).Y, 4.8f * u, 4.8f * u, 2.4f * u))
            using (var pen = new Pen(Color.FromArgb((int)(190 * a), 163, 29, 18), Math.Max(0.7f, 0.8f * u)))
                g.DrawPath(pen, dot);
        }

        private static void DrawCoffee(Graphics g, RectangleF r, float u, float a)
        {
            // 杯身
            using (var cup = new GraphicsPath())
            {
                cup.StartFigure();
                cup.AddBezier(P(r, 4.6f, 9.6f), P(r, 5.4f, 14.6f), P(r, 7.4f, 17.9f), P(r, 10.2f, 17.9f));
                cup.AddBezier(P(r, 10.2f, 17.9f), P(r, 13.0f, 17.9f), P(r, 14.6f, 14.6f), P(r, 15.4f, 9.6f));
                cup.CloseFigure();
                using (var b = new LinearGradientBrush(r, Color.FromArgb((int)(255 * a), 255, 250, 240),
                    Color.FromArgb((int)(255 * a), 232, 207, 162), 90f))
                    g.FillPath(b, cup);
                using (var pen = new Pen(Color.FromArgb((int)(210 * a), 122, 74, 34), Math.Max(0.7f, 0.8f * u)))
                    g.DrawPath(pen, cup);
            }
            // 咖啡液面
            using (var b = new SolidBrush(Color.FromArgb((int)(255 * a), 107, 63, 29)))
                g.FillEllipse(b, P(r, 4.6f, 8.25f).X, P(r, 4.6f, 8.25f).Y, 11.2f * u, 2.7f * u);
            // 把手
            using (var hp = new GraphicsPath())
            {
                hp.AddBezier(P(r, 15.8f, 10.6f), P(r, 18.4f, 10.1f), P(r, 18.8f, 15.0f), P(r, 15.7f, 15.6f));
                using (var pen = new Pen(Color.FromArgb((int)(230 * a), 122, 74, 34), Math.Max(1f, 1.3f * u)))
                    g.DrawPath(pen, hp);
            }
            // 蒸汽
            using (var pen = new Pen(Color.FromArgb((int)(210 * a), 255, 248, 230), Math.Max(0.8f, 1.05f * u)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawBezier(pen, P(r, 7.8f, 3.4f), P(r, 6.9f, 4.5f), P(r, 8.7f, 5.2f), P(r, 7.8f, 6.4f));
                g.DrawBezier(pen, P(r, 11.2f, 2.8f), P(r, 10.3f, 3.9f), P(r, 12.1f, 4.6f), P(r, 11.2f, 5.8f));
                g.DrawBezier(pen, P(r, 14.4f, 3.6f), P(r, 13.6f, 4.6f), P(r, 15.2f, 5.3f), P(r, 14.4f, 6.4f));
            }
            // 碟子
            using (var pen = new Pen(Color.FromArgb((int)(210 * a), 122, 74, 34), Math.Max(1f, 1.4f * u)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, P(r, 3.6f, 19.6f), P(r, 17.2f, 19.6f));
            }
        }

        private static GraphicsPath RoundRect(float x, float y, float w, float h, float radius)
        {
            var p = new GraphicsPath();
            float d = Math.Min(Math.Min(w, h), radius * 2f);
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}
