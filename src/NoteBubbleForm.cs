using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WorkCountdown
{
    /// <summary>
    /// 卡片外面的漫画气泡：独立的分层窗，不抢焦点，跟着卡片走。
    /// 视觉按 design\emoji\bubble-3a.html 的 3A 规格重画：
    ///   3A-1 头顶泡（卡片正上方、向下箭头）/ 3A-2 左上斜挂（-1.2° 倾斜 + 胶带）/
    ///   3A-3 左侧横挂（水平箭头）；贴边或面板挡住时自动翻到下方 / 右侧。
    /// 气泡本体（阴影 + 纸面 + 箭头 + 文字）缓存成位图，入场 / 退场只做缩放与透明合成，
    /// 跟随卡片按 60fps 直接推窗（不重绘），避免拖动时气泡一顿一顿。
    /// </summary>
    internal class NoteBubbleForm : Form
    {
        private const int WsExLayered = 0x00080000;
        private const int WsExNoActivate = 0x08000000;
        private const int WsExToolWindow = 0x00000080;
        private const int UlwAlpha = 0x00000002;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)]
        private struct NativeSize { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct BlendFunction
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll")]
        private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref NativePoint pptDst,
            ref NativeSize psize, IntPtr hdcSrc, ref NativePoint pptSrc, int crKey, ref BlendFunction pblend, int dwFlags);

        // ---- 设计稿尺寸（DIP，96dpi） ----
        private const int ShadowPadDip = 22;     // 窗口四周留给阴影 / 缩放的血边
        private const int PadXDip = 12;
        private const int PadTopDip = 10;
        private const int PadBottomDip = 9;
        private const int KickerHDip = 10;
        private const int KickerGapDip = 4;
        private const int LineHDip = 20;          // 13px × 1.55
        private const int MetaGapDip = 4;
        private const int MetaHDip = 10;
        private const int RadiusDip = 14;
        private const int TailWDip = 26;
        private const int TailLDip = 17;
        private const int GapAboveDip = 18;
        private const int GapAboveLeftDip = 10;
        private const int GapLeftDip = 12;
        private const int MaxLines = 3;
        private const int OpenMs = 340;
        private const int CloseMs = 160;
        private const int LifeMs = 8000;

        private readonly Func<Rectangle> cardProvider;
        private readonly Func<Rectangle> avoidProvider;
        private readonly string text;
        private readonly string fromLabel;
        private readonly string timeLabel;
        private readonly ThemeDef theme;
        private readonly bool topMost;
        private readonly float scale;
        private readonly Random random = new Random();
        private readonly Stopwatch clock = Stopwatch.StartNew();

        private readonly Font fBody;
        private readonly Font fKicker;
        private readonly Font fMeta;
        private readonly Font fClose;

        private readonly Timer anim;
        private readonly Timer follow;
        private readonly Timer hideT;
        private readonly HighResTicker ticker;

        private Bitmap frame;
        private Bitmap faceBmp;
        private Bitmap shadowBmp;
        private double openedAtMs;
        private bool opening = true;
        private bool shown;
        private bool closing;
        private double closingAtMs;
        private string placement = "";
        private Rectangle lastCard;
        private Rectangle bubbleRect;
        private Point anchorPoint;
        private Point cardAnchorPoint;
        private List<string> lines = new List<string>();
        private int formW, formH;

        private Color BubbleBg { get { return Color.FromArgb(255, 255, 249, 232); } }
        private Color BubbleBg2 { get { return Color.FromArgb(255, 253, 241, 211); } }
        private Color BubbleInk { get { return Color.FromArgb(255, 42, 34, 6); } }
        private Color BubbleBorder { get { return Themes.Alpha(theme.accent, 0.75); } }
        private Color KickerColor { get { return Color.FromArgb(255, 168, 134, 42); } }
        private Color MetaColor { get { return Color.FromArgb(255, 160, 138, 85); } }

        public string Placement { get { return placement; } }

        /// <summary>箭头落在卡片上的位置（卡片坐标，物理像素）；卡片用它画那颗小金点。</summary>
        public Point CardAnchor { get { return cardAnchorPoint; } }

        /// <summary>给测试 / 探针用：不真正显示窗口，只算三种主位置里哪些放得下。</summary>
        internal static List<string> FittingKinds(Rectangle card, Size[] sizes, Rectangle work, Rectangle avoid)
        {
            var list = new List<string>();
            string[] all = new string[] { "above", "above-left", "left", "below", "right" };
            for (int i = 0; i < all.Length; i++)
            {
                var form = FormRect(all[i], card, sizes[i].Width, sizes[i].Height, 12);
                if (work.Contains(form) && (avoid.IsEmpty || !avoid.IntersectsWith(form))) list.Add(all[i]);
            }
            return list;
        }

        public NoteBubbleForm(Settings settings, ThemeDef theme, Func<Rectangle> cardProvider, bool topMost,
            string text, string fromLabel, string timeLabel, Func<Rectangle> avoidProvider = null)
        {
            this.cardProvider = cardProvider;
            this.avoidProvider = avoidProvider;
            this.text = (text ?? "").Trim();
            this.fromLabel = string.IsNullOrEmpty(fromLabel) ? "小纸条" : fromLabel;
            this.timeLabel = string.IsNullOrEmpty(timeLabel) ? "" : timeLabel;
            this.topMost = topMost;
            this.theme = theme ?? Themes.Get(settings != null ? settings.ui.theme : "midnight");

            using (var g = Graphics.FromHwnd(IntPtr.Zero)) scale = Math.Max(0.75f, Math.Min(3f, g.DpiX / 96f));

            fBody = UiFont.Make(9.75f, FontStyle.Bold);      // 13px
            fKicker = UiFont.MakeFamily("Bahnschrift", 5.6f, FontStyle.Bold);
            fMeta = UiFont.Make(6f, FontStyle.Regular);      // 8px
            fClose = UiFont.Make(9f, FontStyle.Regular);     // × 12px

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            BackColor = Color.Black;
            DoubleBuffered = false;
            TopMost = topMost;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            var card = cardProvider == null ? Rectangle.Empty : cardProvider();
            if (!card.IsEmpty) LayoutFor(card, avoidProvider == null ? Rectangle.Empty : avoidProvider(), true);

            anim = new Timer();
            anim.Interval = DisplayTiming.IntervalMs();
            anim.Tick += delegate { StepAnim(); };

            // 跟随卡片：和动画同频，卡片动就直接挪窗，不必重绘气泡
            follow = new Timer();
            follow.Interval = DisplayTiming.IntervalMs();
            follow.Tick += delegate { FollowCard(); };

            hideT = new Timer();
            hideT.Interval = LifeMs;
            hideT.Tick += delegate { hideT.Stop(); CloseBubble(); };

            ticker = new HighResTicker();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WsExLayered | WsExNoActivate | WsExToolWindow;
                return cp;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            openedAtMs = clock.Elapsed.TotalMilliseconds;
            opening = true;
            shown = true;
            hideT.Start();
            if (ticker.Available) ticker.Start(this, BubbleTick, DisplayTiming.FrameMs());
            else { follow.Start(); anim.Start(); }
            Invalidate();
        }

        private int S(float dip) { return (int)Math.Round(dip * scale); }

        // ---------------------------------------------------------------- 位置

        private static Rectangle FormRect(string kind, Rectangle card, int formW, int formH, int gap)
        {
            switch (kind)
            {
                case "above":
                    return new Rectangle(card.Left + (card.Width - formW) / 2, card.Top - gap - formH, formW, formH + gap);
                case "above-left":
                    return new Rectangle(card.Left - formW, card.Top - gap - formH, formW, formH + gap);
                case "left":
                    return new Rectangle(card.Left - gap - formW, card.Top + (card.Height - formH) / 2, formW + gap, formH);
                case "below":
                    return new Rectangle(card.Left + (card.Width - formW) / 2, card.Bottom, formW, formH + gap);
                case "right":
                    return new Rectangle(card.Right, card.Top + (card.Height - formH) / 2, formW + gap, formH);
                default:
                    return Rectangle.Empty;
            }
        }

        private static int WidthFor(string kind)
        {
            return kind == "above" || kind == "below" ? 280 : 300;
        }

        private int HeightFor(string kind)
        {
            int w = S(WidthFor(kind));
            lines = Wrap(text, w - S(PadXDip) * 2, MaxLines);
            int h = S(PadTopDip) + S(KickerHDip) + S(KickerGapDip)
                + lines.Count * S(LineHDip) + S(MetaGapDip) + S(MetaHDip) + S(PadBottomDip);
            return h;
        }

        private void LayoutFor(Rectangle card, Rectangle avoid, bool allowNew)
        {
            int pad = S(ShadowPadDip);
            var work = Screen.FromRectangle(card).WorkingArea;
            work.Inflate(-S(4), -S(4));

            string[] kinds = new string[] { "above", "above-left", "left", "below", "right" };
            var sizes = new Size[kinds.Length];
            for (int i = 0; i < kinds.Length; i++)
                sizes[i] = new Size(S(WidthFor(kinds[i])) + pad * 2, HeightFor(kinds[i]) + pad * 2);

            var fitting = new List<string>();
            for (int i = 0; i < kinds.Length; i++)
            {
                var fr = LayoutFormRect(kinds[i], card, sizes[i].Width, sizes[i].Height, pad);
                if (work.Contains(fr) && (avoid.IsEmpty || !avoid.IntersectsWith(fr))) fitting.Add(kinds[i]);
            }

            string pick = null;
            if (!string.IsNullOrEmpty(placement) && fitting.Contains(placement) && !allowNew) pick = placement;
            if (pick == null)
            {
                var primary = new List<string>();
                for (int i = 0; i < fitting.Count; i++)
                    if (fitting[i] == "above" || fitting[i] == "above-left" || fitting[i] == "left") primary.Add(fitting[i]);
                var pool = primary.Count > 0 ? primary : fitting;
                if (pool.Count > 0) pick = pool[random.Next(pool.Count)];
            }
            if (pick == null)
                pick = card.Top - work.Top >= work.Bottom - card.Bottom ? "above" : "below";

            int w = S(WidthFor(pick));
            int h = HeightFor(pick);
            var form = LayoutFormRect(pick, card, w + pad * 2, h + pad * 2, pad);
            if (!work.Contains(form))
            {
                int x = Math.Max(work.Left, Math.Min(form.Left, work.Right - form.Width));
                int y = Math.Max(work.Top, Math.Min(form.Top, work.Bottom - form.Height));
                form = new Rectangle(x, y, form.Width, form.Height);
            }

            placement = pick;
            lastCard = card;
            bubbleRect = BubbleRectFor(pick, w, h, pad);
            anchorPoint = AnchorFor(pick, bubbleRect);
            cardAnchorPoint = CardAnchorFor(pick, card);
            formW = form.Width;
            formH = form.Height;
            lines = Wrap(text, w - S(PadXDip) * 2, MaxLines);
            if (Bounds != form) Bounds = form;
            BuildFace();
            Invalidate();
        }

        /// <summary>
        /// 窗口矩形：气泡本体 + 外侧阴影血边。窗口**不压到卡片上**（否则透明阴影像素会挡住
        /// 卡片右上角的 ✈ / ¥ / ⚙），所以血边只加在远离卡片的那几边。
        /// </summary>
        private Rectangle LayoutFormRect(string kind, Rectangle card, int formW, int formH, int pad)
        {
            int bw = formW - pad * 2;
            int bh = formH - pad * 2;
            switch (kind)
            {
                case "above":
                    return new Rectangle(card.Left + (card.Width - bw) / 2 - pad,
                        card.Top - bh - S(GapAboveDip) - pad, formW, bh + S(GapAboveDip) + pad);
                case "above-left":
                    return new Rectangle(card.Left - bw - pad,
                        card.Top - bh - S(GapAboveLeftDip) - pad, bw + pad + S(1), bh + S(GapAboveLeftDip) + pad);
                case "left":
                    return new Rectangle(card.Left - bw - S(GapLeftDip) - pad,
                        card.Top + (card.Height - bh) / 2 - pad, bw + S(GapLeftDip) + pad, formH);
                case "below":
                    return new Rectangle(card.Left + (card.Width - bw) / 2 - pad,
                        card.Bottom, formW, S(GapAboveDip) + bh + pad);
                case "right":
                    return new Rectangle(card.Right, card.Top + (card.Height - bh) / 2 - pad,
                        bw + S(GapLeftDip) + pad + S(1), formH);
                default:
                    return Rectangle.Empty;
            }
        }


        private Rectangle BubbleRectFor(string kind, int w, int h, int pad)
        {
            switch (kind)
            {
                case "below":
                    return new Rectangle(pad, pad + S(GapAboveDip), w, h);
                case "right":
                    return new Rectangle(pad + S(GapLeftDip), pad, w, h);
                default:
                    return new Rectangle(pad, pad, w, h);
            }
        }

        private Point AnchorFor(string kind, Rectangle bubble)
        {
            switch (kind)
            {
                case "above":
                    return new Point(bubble.Left + bubble.Width / 2, bubble.Bottom + S(GapAboveDip));
                case "above-left":
                    return new Point(bubble.Right + S(2), bubble.Bottom + S(GapAboveLeftDip));
                case "left":
                    return new Point(bubble.Right + S(GapLeftDip), bubble.Top + bubble.Height / 2);
                case "below":
                    return new Point(bubble.Left + bubble.Width / 2, bubble.Top - S(GapAboveDip));
                case "right":
                    return new Point(bubble.Left - S(GapLeftDip), bubble.Top + bubble.Height / 2);
                default:
                    return new Point(bubble.Left + bubble.Width / 2, bubble.Bottom);
            }
        }

        private Point CardAnchorFor(string kind, Rectangle card)
        {
            switch (kind)
            {
                case "above":
                    return new Point(card.Left + card.Width / 2, card.Top);
                case "above-left":
                    return new Point(card.Left + S(3), card.Top + S(3));
                case "left":
                    return new Point(card.Left, card.Top + card.Height / 2);
                case "below":
                    return new Point(card.Left + card.Width / 2, card.Bottom);
                case "right":
                    return new Point(card.Right, card.Top + card.Height / 2);
                default:
                    return new Point(card.Left + card.Width / 2, card.Top);
            }
        }

        private void FollowCard()
        {
            if (closing || IsDisposed) return;
            var card = cardProvider == null ? Rectangle.Empty : cardProvider();
            if (card.IsEmpty) { CloseBubble(); return; }
            var avoid = avoidProvider == null ? Rectangle.Empty : avoidProvider();
            bool relocate = card != lastCard;
            if (!relocate && !avoid.IsEmpty && avoid.IntersectsWith(Bounds)) relocate = true;
            if (relocate)
            {
                // 位置变了：还在同一挂法就只挪窗（不重绘），放不下才重新选位
                lastCard = card;
                if (!avoid.IsEmpty && avoid.IntersectsWith(Bounds))
                {
                    LayoutFor(card, avoid, false);
                    return;
                }
                var target = LayoutFormRect(placement, card, formW, formH, S(ShadowPadDip));
                if (Bounds != target)
                {
                    Bounds = target;
                    Push();
                }
            }
        }

        // ---------------------------------------------------------------- 动画 / 关闭

        private void StepAnim()
        {
            if (IsDisposed) return;
            double now = clock.Elapsed.TotalMilliseconds;
            if (closing)
            {
                if (now - closingAtMs >= CloseMs)
                {
                    anim.Stop();
                    Close();
                    return;
                }
            }
            else if (opening && now - openedAtMs >= OpenMs + 60)
            {
                opening = false;
                anim.Stop();
            }
            // 直接出帧推屏：入场 / 退场只受计时器和刷新率限制
            Render();
            Push();
        }

        public void CloseBubble()
        {
            if (closing || IsDisposed) return;
            closing = true;
            closingAtMs = clock.Elapsed.TotalMilliseconds;
            hideT.Stop();
            follow.Stop();
            if (!ticker.Available && !anim.Enabled) anim.Start();
        }

        /// <summary>高精度节拍：入场 / 退场出帧，其余时间只做「跟着卡片走」。</summary>
        private void BubbleTick()
        {
            if (IsDisposed) return;
            double now = clock.Elapsed.TotalMilliseconds;
            if (closing)
            {
                if (now - closingAtMs >= CloseMs) { Close(); return; }
            }
            else if (opening && now - openedAtMs >= OpenMs + 60) opening = false;
            FollowCard();
            if (closing || opening)
            {
                Render();
                Push();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left) CloseBubble();
        }

        // ---------------------------------------------------------------- 绘制

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 0 || Height <= 0) return;
            Render();
            if (e.Graphics != null) e.Graphics.DrawImageUnscaled(frame, 0, 0);
            Push();
        }

        private void Render()
        {
            if (frame == null || frame.Width != Width || frame.Height != Height)
            {
                if (frame != null) frame.Dispose();
                frame = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
                frame.SetResolution(96f * scale, 96f * scale);
            }
            if (faceBmp == null) BuildFace();
            using (var g = Graphics.FromImage(frame))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                double now = clock.Elapsed.TotalMilliseconds;
                double p = (opening && shown) ? Math.Min(1, Math.Max(0, (now - openedAtMs) / OpenMs)) : 1;
                double spring = CssBack(p);
                double sc = 0.9 + 0.1 * spring;
                double a = shown ? Math.Min(1, (now - openedAtMs) / 180.0) : 1;
                if (closing)
                {
                    double cp = Math.Min(1, Math.Max(0, (now - closingAtMs) / CloseMs));
                    a *= 1 - cp;
                    sc = 1 - 0.06 * cp;
                }
                if (a <= 0.01) return;

                // 从锚点（箭头尖）往上长：缩放原点在箭头尖，另外带 7px 的轻微上浮
                float ox = anchorPoint.X, oy = anchorPoint.Y;
                var saved = g.Save();
                g.TranslateTransform(ox, oy);
                g.ScaleTransform((float)sc, (float)sc);
                g.TranslateTransform(-ox, -oy);
                g.TranslateTransform(0, (float)((1 - EaseOutCubic(p)) * S(7)));

                if (shadowBmp != null)
                {
                    using (var ia = new ImageAttributes())
                    {
                        var cm = new ColorMatrix();
                        cm.Matrix33 = (float)a;
                        ia.SetColorMatrix(cm);
                        g.DrawImage(shadowBmp, new Rectangle(0, 0, shadowBmp.Width, shadowBmp.Height),
                            0, 0, shadowBmp.Width, shadowBmp.Height, GraphicsUnit.Pixel, ia);
                    }
                }
                if (faceBmp != null)
                {
                    var center = new PointF(bubbleRect.Left + bubbleRect.Width / 2f, bubbleRect.Top + bubbleRect.Height / 2f);
                    using (var ia = new ImageAttributes())
                    {
                        var cm = new ColorMatrix();
                        cm.Matrix33 = (float)a;
                        ia.SetColorMatrix(cm);
                        if (placement == "above-left")
                        {
                            var s2 = g.Save();
                            g.TranslateTransform(center.X, center.Y);
                            g.RotateTransform(-1.2f);
                            g.TranslateTransform(-center.X, -center.Y);
                            g.DrawImage(faceBmp, new Rectangle(0, 0, faceBmp.Width, faceBmp.Height),
                                0, 0, faceBmp.Width, faceBmp.Height, GraphicsUnit.Pixel, ia);
                            g.Restore(s2);
                        }
                        else
                            g.DrawImage(faceBmp, new Rectangle(0, 0, faceBmp.Width, faceBmp.Height),
                                0, 0, faceBmp.Width, faceBmp.Height, GraphicsUnit.Pixel, ia);
                    }
                }
                g.Restore(saved);
            }
        }

        private static double EaseOutCubic(double t) { t = Math.Max(0, Math.Min(1, t)); double u = 1 - t; return 1 - u * u * u; }

        /// <summary>cubic-bezier(.2,1.45,.5,1)：入场有一点回弹。</summary>
        private static double CssBack(double x)
        {
            x = Math.Max(0, Math.Min(1, x));
            double t = x;
            for (int i = 0; i < 5; i++)
            {
                double mt = 1 - t;
                double bx = 3 * mt * mt * t * 0.2 + 3 * mt * t * t * 0.5 + t * t * t;
                double dx = 3 * mt * mt * 0.2 + 6 * mt * t * (0.5 - 0.2) + 3 * t * t * (1 - 0.5);
                if (Math.Abs(dx) < 1e-6) break;
                t -= (bx - x) / dx;
                if (t < 0) t = 0; else if (t > 1) t = 1;
            }
            double m = 1 - t;
            return 3 * m * m * t * 1.45 + 3 * m * t * t * 1 + t * t * t;
        }

        /// <summary>把阴影 + 纸面 + 箭头 + 文字全部画进缓存位图（只在布局变化时重建）。</summary>
        private void BuildFace()
        {
            int pad = S(ShadowPadDip);
            var bubble = bubbleRect;
            if (bubble.Width <= 0 || bubble.Height <= 0 || Width <= 0) return;

            if (shadowBmp != null) shadowBmp.Dispose();
            shadowBmp = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
            shadowBmp.SetResolution(96f * scale, 96f * scale);
            using (var g = Graphics.FromImage(shadowBmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                // 设计 0 18 38 rgba(20,14,2,.28)：用多层外扩近似高斯，边缘不留硬台阶
                for (int i = 18; i >= 1; i--)
                {
                    int grow = S(i * 0.88f);
                    var r = new Rectangle(bubble.X - grow, bubble.Y - grow + S(7), bubble.Width + grow * 2, bubble.Height + grow * 2);
                    using (var path = RoundPath(r, S(RadiusDip + i * 1.2f)))
                    using (var br = new SolidBrush(Color.FromArgb(5, 20, 14, 2)))
                        g.FillPath(br, path);
                }
            }

            if (faceBmp != null) faceBmp.Dispose();
            faceBmp = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
            faceBmp.SetResolution(96f * scale, 96f * scale);
            using (var g = Graphics.FromImage(faceBmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                bool tilted = placement == "above-left";
                Color bg1 = BubbleBg;
                Color bg2 = tilted ? BubbleBg2 : BubbleBg;

                using (var path = RoundPath(bubble, S(RadiusDip)))
                {
                    if (tilted)
                        using (var br = new LinearGradientBrush(bubble, Color.FromArgb(255, 255, 250, 240), bg2, 90f))
                            g.FillPath(br, path);
                    else
                        using (var br = new SolidBrush(bg1))
                            g.FillPath(br, path);
                    using (var pen = new Pen(BubbleBorder, Math.Max(1f, S(1.5f))))
                        g.DrawPath(pen, path);
                    // inset 0 1px 0 rgba(255,255,255,.8)：纸面顶部一条高光
                    using (var hl = new Pen(Color.FromArgb(150, 255, 255, 255), Math.Max(1f, scale)))
                    {
                        var hr = new Rectangle(bubble.X + S(RadiusDip), bubble.Y + S(1), bubble.Width - S(RadiusDip) * 2, S(1));
                        g.DrawLine(hl, hr.Left, hr.Top, hr.Right, hr.Top);
                    }
                    // 左上斜挂：一段半透明胶带，强调「贴在外面」
                    if (tilted)
                    {
                        var tape = new Rectangle(bubble.X + bubble.Width / 2 - S(24), bubble.Y - S(8), S(48), S(13));
                        var ts = g.Save();
                        g.TranslateTransform(tape.X + tape.Width / 2f, tape.Y + tape.Height / 2f);
                        g.RotateTransform(-3f);
                        g.TranslateTransform(-(tape.X + tape.Width / 2f), -(tape.Y + tape.Height / 2f));
                        using (var tp = RoundPath(tape, S(2)))
                        {
                            using (var tb = new SolidBrush(Themes.Alpha(theme.accent, 0.42)))
                                g.FillPath(tb, tp);
                            using (var tp2 = new Pen(Themes.Alpha(theme.accent, 0.62), Math.Max(1f, scale)))
                                g.DrawPath(tp2, tp);
                        }
                        g.Restore(ts);
                    }
                }
                // 箭头压在气泡边框上（底边不描边），看起来和气泡是同一张纸
                DrawTail(g, bubble);

                int padX = S(PadXDip);
                int x = bubble.X + padX;
                int y = bubble.Y + S(PadTopDip);
                // 眉标：漫画纸条（Bahnschrift 800 + .15em 字距）
                DrawTracked(g, "漫画纸条", fKicker, KickerColor, x, y + S(KickerHDip) / 2f, S(0.9f));
                y += S(KickerHDip) + S(KickerGapDip);
                for (int i = 0; i < lines.Count; i++)
                {
                    DrawLineText(g, lines[i], fBody, BubbleInk, x, y + S(LineHDip) / 2f);
                    y += S(LineHDip);
                }
                string meta = fromLabel + (string.IsNullOrEmpty(timeLabel) ? "" : " · " + timeLabel);
                DrawLineText(g, meta, fMeta, MetaColor, x, bubble.Bottom - S(PadBottomDip) - S(MetaHDip) / 2f);
                // 右上角 ×
                var close = new Rectangle(bubble.Right - S(22), bubble.Y + S(3), S(18), S(18));
                using (var br = new SolidBrush(Color.FromArgb(255, 138, 122, 74)))
                    g.DrawString("×", fClose, br, close, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
            }
        }

        private void DrawTail(Graphics g, Rectangle bubble)
        {
            // 3A-1 朝下；3A-2 右下斜指卡片左上角；3A-3 水平朝右
            PointF baseCenter, tip;
            if (placement == "above")
            {
                baseCenter = new PointF(anchorPoint.X, bubble.Bottom - S(1));
                tip = new PointF(anchorPoint.X, anchorPoint.Y);
            }
            else if (placement == "above-left")
            {
                baseCenter = new PointF(bubble.Right - S(10), bubble.Bottom - S(2));
                tip = new PointF(anchorPoint.X, anchorPoint.Y);
            }
            else if (placement == "below")
            {
                baseCenter = new PointF(anchorPoint.X, bubble.Top + S(1));
                tip = new PointF(anchorPoint.X, anchorPoint.Y);
            }
            else if (placement == "right")
            {
                baseCenter = new PointF(bubble.Left + S(1), anchorPoint.Y);
                tip = new PointF(anchorPoint.X, anchorPoint.Y);
            }
            else
            {
                baseCenter = new PointF(bubble.Right - S(1), anchorPoint.Y);
                tip = new PointF(anchorPoint.X, anchorPoint.Y);
            }

            float dx = tip.X - baseCenter.X, dy = tip.Y - baseCenter.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1) return;
            float ux = dx / len, uy = dy / len;
            float half = S(TailWDip) / 2f;
            var b1 = new PointF(baseCenter.X - uy * half, baseCenter.Y + ux * half);
            var b2 = new PointF(baseCenter.X + uy * half, baseCenter.Y - ux * half);
            var tipPt = new PointF(baseCenter.X + ux * S(TailLDip), baseCenter.Y + uy * S(TailLDip));

            using (var path = new GraphicsPath())
            {
                path.AddPolygon(new PointF[] { b1, tipPt, b2 });
                path.CloseFigure();
                using (var br = new SolidBrush(placement == "above-left" ? BubbleBg2 : BubbleBg))
                    g.FillPath(br, path);
            }
            using (var pen = new Pen(BubbleBorder, Math.Max(1f, S(1.6f))))
            {
                pen.LineJoin = LineJoin.Round;
                g.DrawLine(pen, b1, tipPt);
                g.DrawLine(pen, tipPt, b2);
            }
        }

        private float MeasureWidth(Graphics g, string s)
        {
            using (var sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                return g.MeasureString(s, fBody, 100000, sf).Width;
            }
        }

        private List<string> Wrap(string value, int maxWidth, int maxLines)
        {
            var result = new List<string>();
            value = (value ?? "").Replace("\r", "").Replace("\n", " ");
            if (value.Length == 0) return result;
            using (var g = Graphics.FromHwnd(IntPtr.Zero))
            {
                var line = "";
                for (int i = 0; i < value.Length; i++)
                {
                    string next = line + value[i];
                    if (MeasureWidth(g, next) > maxWidth && line.Length > 0)
                    {
                        if (result.Count == maxLines - 1)
                        {
                            string rest = value.Substring(i);
                            string last = line;
                            while (rest.Length > 0 && MeasureWidth(g, last + "…") > maxWidth)
                                last = last.Substring(0, Math.Max(0, last.Length - 1));
                            result.Add(last + "…");
                            return result;
                        }
                        result.Add(line);
                        line = value[i].ToString();
                    }
                    else line = next;
                }
                if (line.Length > 0) result.Add(line);
            }
            return result;
        }

        private static GraphicsPath RoundPath(Rectangle r, int radius)
        {
            var p = new GraphicsPath();
            int d = Math.Max(2, Math.Min(Math.Min(radius * 2, r.Width), r.Height));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private static void DrawLineText(Graphics g, string text, Font font, Color color, float x, float centerY)
        {
            if (string.IsNullOrEmpty(text)) return;
            float h = font.GetHeight(g);
            var r = new RectangleF(x, centerY - h / 2f, 10000f, h + 2f);
            using (var b = new SolidBrush(color))
            using (var sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                g.DrawString(text, font, b, r, sf);
            }
        }

        /// <summary>GDI+ 没有字间距，眉标按字符逐个排（设计里 7.5px × .15em）。</summary>
        private static void DrawTracked(Graphics g, string text, Font font, Color color, float x, float centerY, float tracking)
        {
            if (string.IsNullOrEmpty(text)) return;
            float h = font.GetHeight(g);
            using (var b = new SolidBrush(color))
            using (var sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                float cx = x;
                for (int i = 0; i < text.Length; i++)
                {
                    string ch = text.Substring(i, 1);
                    g.DrawString(ch, font, b, new RectangleF(cx, centerY - h / 2f, 100f, h + 2f), sf);
                    cx += g.MeasureString(ch, font, 1000, sf).Width + tracking;
                }
            }
        }

        // ---------------------------------------------------------------- 分层窗

        private void Push()
        {
            if (frame == null || !IsHandleCreated) return;
            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memDc = CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero, oldBitmap = IntPtr.Zero;
            try
            {
                hBitmap = frame.GetHbitmap(Color.FromArgb(0, 0, 0, 0));
                oldBitmap = SelectObject(memDc, hBitmap);
                var size = new NativeSize();
                size.cx = frame.Width;
                size.cy = frame.Height;
                var src = new NativePoint();
                var dst = new NativePoint();
                dst.X = Left;
                dst.Y = Top;
                var blend = new BlendFunction();
                blend.BlendOp = 0;
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = 1; // AC_SRC_ALPHA
                UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, UlwAlpha);
            }
            catch { }
            finally
            {
                if (oldBitmap != IntPtr.Zero) SelectObject(memDc, oldBitmap);
                if (hBitmap != IntPtr.Zero) DeleteObject(hBitmap);
                DeleteDC(memDc);
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            anim.Stop(); follow.Stop(); hideT.Stop();
            anim.Dispose(); follow.Dispose(); hideT.Dispose();
            // 节拍器的 Dispose 要 Join 后台线程，而此刻可能正跑在它的 Invoke 里；
            // 交给线程池收尾，既不卡 UI 也不会漏句柄。
            ticker.Stop();
            var dying = ticker;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate { try { dying.Dispose(); } catch { } });
            foreach (var f in new Font[] { fBody, fKicker, fMeta, fClose }) if (f != null) f.Dispose();
            if (frame != null) { frame.Dispose(); frame = null; }
            if (faceBmp != null) { faceBmp.Dispose(); faceBmp = null; }
            if (shadowBmp != null) { shadowBmp.Dispose(); shadowBmp = null; }
            base.OnFormClosed(e);
        }
    }
}
