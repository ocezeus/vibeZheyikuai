using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace WorkCountdown
{
    /// <summary>
    /// 高刷新率屏幕（120/144Hz）上把动画间隔压到 8ms，普通 60Hz 屏仍是 16ms。
    /// 用 GetDeviceCaps(VREFRESH) 读刷新率，读不到按 60 处理。
    /// </summary>
    internal static class DisplayTiming
    {
        private const int VRefresh = 116;
        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern int GetDeviceCaps(IntPtr hdc, int index);
        private static int cachedHz;

        public static int RefreshHz()
        {
            if (cachedHz > 0) return cachedHz;
            int hz = 0;
            try
            {
                using (var g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    IntPtr dc = g.GetHdc();
                    try { hz = GetDeviceCaps(dc, VRefresh); }
                    finally { g.ReleaseHdc(dc); }
                }
            }
            catch { }
            cachedHz = hz >= 50 && hz <= 360 ? hz : 60;
            return cachedHz;
        }

        /// <summary>WinForms Timer 兜底用的间隔（落在 15.6ms 系统节拍以内）。</summary>
        public static int IntervalMs() { return 8; }

        /// <summary>高精度节拍器用的帧间隔：120Hz → 8ms，60Hz → 16ms。</summary>
        public static int FrameMs()
        {
            int hz = RefreshHz();
            int ms = (int)Math.Round(1000.0 / hz);
            return Math.Max(4, Math.Min(100, ms));
        }
    }

    /// <summary>
    /// 小纸条的「表情连击」：接收方卡片左上角的表情 + 2ABC 三种连击效果。
    /// 视觉按 design\emoji\index.html 的 B2 / C2 / A2 规格重画：
    ///   A2 = 内联表情 + 细光环 + 小计数 + 整卡边光（不压暗正文）
    ///   B2 = 金色放射光轮 + 双扩散环 + ×N + 「连击」小旗 + 粒子 + 压暗 + 5 连震卡
    ///   C2 = 漫画星爆 + ×N 贴纸 + 「连击!」+ 粒子 + 压暗 + 3 连震卡
    /// 动画统一用 Stopwatch 计时（不靠 15.6ms 的 TickCount），逐帧只做增量绘制；
    /// 压暗期间正文画进缓存位图，避免每帧重排整卡文字（60fps 的主要开销）。
    /// </summary>
    public partial class WidgetForm
    {
        private const int NoteComboGapMs = 800;
        private const int NoteComboIdleMs = 1500;
        private const int NoteEmojiHoldMs = 2200;

        private readonly Stopwatch noteFxClock = Stopwatch.StartNew();
        private readonly List<NoteParticle> noteParticles = new List<NoteParticle>();
        private readonly Random noteRand = new Random();
        private readonly SolidBrush[] noteDotBrush = new SolidBrush[48];
        private readonly StringFormat sfCombo = new StringFormat(StringFormat.GenericTypographic)
        {
            FormatFlags = StringFormatFlags.NoWrap
        };

        private double noteComboHitAtMs;
        private double noteComboStartAtMs;
        private double noteComboBumpAtMs;
        private double noteComboShakeAtMs = double.MinValue;
        private double noteLastStepMs;
        private int notePushedFrames;
        private double noteRenderMs, notePushMs;
        private bool noteFxLive;
        private HighResTicker noteTicker;

        /// <summary>探针用：连击动画实际推了多少帧。</summary>
        internal int NotePushedFrames { get { return notePushedFrames; } }
        internal double NoteRenderMs { get { return noteRenderMs; } }
        internal double NotePushMs { get { return notePushMs; } }
        private double noteDimA;
        private double noteLayerAtMs = double.MinValue;
        private Bitmap noteLayerBmp;
        private ImageAttributes noteLayerIA;
        private ColorMatrix noteLayerCM;
        private Bitmap noteRaysBmp;
        private int noteRaysKey = -1;
        private Bitmap noteBackdropBmp;
        private int noteBackdropKey = -1;
        private Bitmap noteBurstBmp;
        private int noteBurstKey = -1;
        private ImageAttributes noteFxIA;
        private ColorMatrix noteFxCM;
        private float noteShakeDx;
        private float noteShakeDy;

        private Font fontComboBig, fontComboX, fontComboCMid, fontComboBanner, fontComboSmall;

        private static readonly Color ComboGold = Color.FromArgb(255, 255, 216, 107);
        private static readonly Color ComboGoldLight = Color.FromArgb(255, 255, 233, 166);
        private static readonly Color ComboShadow = Color.FromArgb(255, 90, 63, 0);
        private static readonly Color ComboInk = Color.FromArgb(255, 36, 26, 5);
        private static readonly Color ComboPaper = Color.FromArgb(255, 255, 247, 226);

        private sealed class NoteParticle
        {
            public float x, y;          // 起点（卡片坐标）
            public float dx, dy;        // 终点位移
            public float size;          // 4..7 左右
            public float scaleTo;       // 结束时缩放
            public double born;         // 出生（noteFxClock ms）
            public double delay;        // 0..60ms
            public int life;            // 900ms
            public int color;           // 0..2
            public int shape;           // 0 圆 / 1 心形块
        }

        private void CreateNoteComboFonts()
        {
            DisposeNoteComboFonts();
            fontComboBig = UiFont.MakeFamily("Bahnschrift", 31.5f, FontStyle.Bold);
            fontComboX = UiFont.MakeFamily("Bahnschrift", 16.5f, FontStyle.Bold);
            fontComboCMid = UiFont.MakeFamily("Bahnschrift", 14.25f, FontStyle.Bold);
            fontComboBanner = UiFont.Make(6.75f, FontStyle.Bold);
            fontComboSmall = UiFont.Make(6f, FontStyle.Bold);
        }

        private void DisposeNoteComboFonts()
        {
            foreach (var f in new Font[] { fontComboBig, fontComboX, fontComboCMid, fontComboBanner, fontComboSmall })
                if (f != null) f.Dispose();
            fontComboBig = fontComboX = fontComboCMid = fontComboBanner = fontComboSmall = null;
        }

        private static double NoteClamp01(double v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }

        private static double EaseOutBack(double t)
        {
            t = NoteClamp01(t);
            const double c1 = 1.70158;
            const double c3 = c1 + 1;
            double u = t - 1;
            return 1 + c3 * u * u * u + c1 * u * u;
        }

        /// <summary>CSS cubic-bezier(x1,y1,x2,y2) 的 y(x)：牛顿法解 x(t)=x，取 y(t)。</summary>
        private static double CssBezier(double x, double x1, double y1, double x2, double y2)
        {
            x = NoteClamp01(x);
            if (x <= 0) return 0;
            if (x >= 1) return 1;
            double t = x;
            for (int i = 0; i < 5; i++)
            {
                double mt = 1 - t;
                double bx = 3 * mt * mt * t * x1 + 3 * mt * t * t * x2 + t * t * t;
                double dx = 3 * mt * mt * x1 + 6 * mt * t * (x2 - x1) + 3 * t * t * (1 - x2);
                if (Math.Abs(dx) < 1e-6) break;
                t -= (bx - x) / dx;
                if (t < 0) t = 0; else if (t > 1) t = 1;
            }
            double m = 1 - t;
            return 3 * m * m * t * y1 + 3 * m * t * t * y2 + t * t * t;
        }

        private double NoteFxNowMs() { return noteFxClock.Elapsed.TotalMilliseconds; }

        /// <summary>
        /// 连击经过的时间。优先用高精度时钟；截图探针会直接改 noteComboLastHit，
        /// 这时 TickCount 明显更大，按它算（保证探针能停在动画中段出图）。
        /// </summary>
        private double NoteComboElapsedMs()
        {
            double clock = NoteFxNowMs() - noteComboHitAtMs;
            double tick = Environment.TickCount - noteComboLastHit;
            if (tick - clock > 40) return Math.Max(0, tick);
            return Math.Max(0, clock);
        }

        // ---------------- 状态 ----------------

        private void StartNoteCombo(string from, string emoji)
        {
            emoji = NoteEmoji.Normalize(emoji);
            if (emoji.Length == 0) return;
            double now = NoteFxNowMs();
            int tick = Environment.TickCount;
            bool same = noteComboCount > 0
                && string.Equals(noteComboFrom, from ?? "", StringComparison.Ordinal)
                && string.Equals(noteComboEmoji, emoji, StringComparison.Ordinal)
                && (now - noteComboHitAtMs) <= NoteComboGapMs
                && (tick - noteComboLastHit) <= NoteComboGapMs;
            if (!same)
            {
                noteComboCount = 1;
                noteComboMode = noteRand.Next(3);   // 0 = 轻量 A，1 = 射线 B，2 = 漫画 C
                noteComboStartAtMs = now;
                noteParticles.Clear();
                noteDimA = 0;
            }
            else noteComboCount++;
            noteComboFrom = from ?? "";
            noteComboEmoji = emoji;
            noteComboHitAtMs = now;
            noteComboLastHit = tick;
            noteComboBumpAtMs = now;

            bool quiet = settings.ui.reducedMotion || SystemInformation.HighContrast;
            if (noteComboCount >= 2 && !quiet)
                SpawnNoteParticles(emoji, noteComboMode == 0 ? 5 : (noteComboMode == 2 ? 6 : 9), now);
            if (!quiet && ((noteComboMode == 1 && noteComboCount >= 5) || (noteComboMode == 2 && noteComboCount >= 3)))
                noteComboShakeAtMs = now;
            if (noteBubble != null) CloseNoteBubble();
            noteLastStepMs = now;
            NoteFxBegin();
            Invalidate();
        }

        /// <summary>压暗目标：B/C 的连击层打开时正文降到 12%（A 不动正文）。</summary>
        private double NoteComboDimTarget()
        {
            if (noteComboCount < 2 || collapsed || noteComboMode == 0) return 0;
            return NoteComboElapsedMs() < NoteComboIdleMs + 160 ? 1 : 0;
        }

        private void StepNoteCombo()
        {
            if (noteComboCount <= 0)
            {
                noteDimA = 0;
                NoteFxEnd();
                return;
            }
            double now = NoteFxNowMs();
            double dt = Math.Max(0, Math.Min(60, now - noteLastStepMs));
            noteLastStepMs = now;

            double target = NoteComboDimTarget();
            if (noteDimA < target) noteDimA = Math.Min(target, noteDimA + dt / 220.0);
            else if (noteDimA > target) noteDimA = Math.Max(target, noteDimA - dt / 220.0);

            double elapsed = NoteComboElapsedMs();
            if (elapsed > NoteComboIdleMs + NoteEmojiHoldMs + 320 && noteDimA <= 0.001)
            {
                noteComboCount = 0;
                noteComboFrom = "";
                noteComboEmoji = "";
                noteParticles.Clear();
                noteShakeDx = noteShakeDy = 0;
                NoteFxEnd();
                PumpNoteFrame();
                return;
            }
            UpdateNoteShake(now);
            PumpNoteFrame();
        }

        /// <summary>
        /// 连击动画直接出帧并推屏，不走 Invalidate → WM_PAINT。
        /// 这样帧率只受计时器和显示器刷新率限制，不会被消息循环里的 WM_PAINT 合并吃掉。
        /// </summary>
        private void PumpNoteFrame()
        {
            if (!IsHandleCreated || !Visible || screenReminder || !noteFxLive)
            {
                Invalidate();
                return;
            }
            double t0 = NoteFxNowMs();
            if (!RenderFrame()) return;
            double t1 = NoteFxNowMs();
            PushFrame();
            double t2 = NoteFxNowMs();
            noteRenderMs += t1 - t0;
            notePushMs += t2 - t1;
            notePushedFrames++;
        }

        /// <summary>连击动画开跑：优先用高精度节拍器（120Hz 屏能跑满），失败退回 WinForms Timer。</summary>
        private void NoteFxBegin()
        {
            noteFxLive = true;
            if (noteTicker == null) noteTicker = new HighResTicker();
            if (noteTicker.Available)
            {
                if (noteFxT != null && noteFxT.Enabled) noteFxT.Stop();
                noteTicker.Start(this, StepNoteCombo, DisplayTiming.FrameMs());
                return;
            }
            if (noteFxT != null)
            {
                noteFxT.Interval = DisplayTiming.IntervalMs();
                if (!noteFxT.Enabled) noteFxT.Start();
            }
        }

        private void NoteFxEnd()
        {
            noteFxLive = false;
            if (noteTicker != null) noteTicker.Stop();
            if (noteFxT != null && noteFxT.Enabled) noteFxT.Stop();
        }

        private void UpdateNoteShake(double now)
        {
            noteShakeDx = noteShakeDy = 0;
            if (collapsed || settings.ui.reducedMotion || SystemInformation.HighContrast) return;
            double age = now - noteComboShakeAtMs;
            if (age < 0 || age > 340) return;
            double t = age / 340.0;
            double amp = S(2.2f) * (1 - t);
            noteShakeDx = (float)(Math.Sin(t * Math.PI * 2 * 3.2) * amp);
            noteShakeDy = (float)(-Math.Sin(t * Math.PI * 2 * 6.4) * amp * 0.5);
        }

        // ---------------- 粒子 ----------------

        private void SpawnNoteParticles(string emoji, int count, double now)
        {
            float ox = S(noteComboMode == 0 ? 30f : 31f);
            float oy = S(noteComboMode == 0 ? 22f : (noteComboMode == 2 ? 27f : 30f));
            for (int i = 0; i < count && noteParticles.Count < 60; i++)
            {
                double ang = noteRand.NextDouble() * Math.PI * 2;
                double dist = S(26f + (float)noteRand.NextDouble() * 62f);
                var p = new NoteParticle();
                p.x = ox; p.y = oy;
                p.dx = (float)(Math.Cos(ang) * dist);
                p.dy = (float)(Math.Sin(ang) * dist * 0.8 - S(14f));
                p.size = S(3.2f + (float)noteRand.NextDouble() * 4f);
                p.scaleTo = 0.4f + (float)noteRand.NextDouble();
                p.born = now;
                p.delay = noteRand.Next(60);
                p.life = 900;
                p.color = i % 3;
                p.shape = (emoji == NoteEmoji.Heart && i % 3 == 0) ? 1 : 0;
                noteParticles.Add(p);
            }
        }

        private SolidBrush NoteDotBrush(int color, double alpha)
        {
            int a = (int)Math.Round(NoteClamp01(alpha) * 15);
            int idx = color * 16 + a;
            if (idx < 0 || idx >= noteDotBrush.Length) return null;
            if (noteDotBrush[idx] == null)
            {
                Color c;
                if (color == 0) c = Color.FromArgb(255, 255, 107, 125);
                else if (color == 1) c = Color.FromArgb(255, 255, 216, 107);
                else c = Color.FromArgb(255, 255, 240, 201);
                noteDotBrush[idx] = new SolidBrush(Color.FromArgb(a * 17, c.R, c.G, c.B));
            }
            return noteDotBrush[idx];
        }

        private void DrawNoteParticles(Graphics g, double now, double alpha)
        {
            for (int i = noteParticles.Count - 1; i >= 0; i--)
            {
                var p = noteParticles[i];
                double age = now - p.born - p.delay;
                if (age >= p.life) { noteParticles.RemoveAt(i); continue; }
                if (age < 0) continue;
                double t = age / p.life;
                double e = CssBezier(t, 0.16, 0.7, 0.3, 1);
                float x = p.x + p.dx * (float)e;
                float y = p.y + p.dy * (float)e;
                double a;
                if (t < 0.12) a = t / 0.12;
                else a = 1 - (t - 0.12) / 0.88;
                float size = p.size * (float)(0.3 + (p.scaleTo - 0.3) * e);
                var brush = NoteDotBrush(p.color, a * alpha);
                if (brush == null) continue;
                if (p.shape == 1) g.FillEllipse(brush, x - size / 2f, y - size / 2f, size, size * 0.86f);
                else g.FillEllipse(brush, x - size / 2f, y - size / 2f, size, size);
            }
        }

        // ---------------- 绘制 ----------------

        private static string NoteCountText(int count)
        {
            return count > 99 ? "99+" : count.ToString(CultureInfo.InvariantCulture);
        }

        private static void SetFxAlpha(ImageAttributes ia, ColorMatrix cm, double alpha)
        {
            cm.Matrix00 = 1; cm.Matrix11 = 1; cm.Matrix22 = 1; cm.Matrix33 = (float)NoteClamp01(alpha);
            cm.Matrix44 = 1; cm.Matrix40 = cm.Matrix41 = cm.Matrix42 = 0;
            ia.SetColorMatrix(cm);
        }

        /// <summary>表情的显隐（A 模式还要靠它把状态行往右让出内联表情的位置）。</summary>
        private double NoteEmojiFade()
        {
            if (noteComboCount <= 0) return 0;
            double elapsed = NoteComboElapsedMs();
            double holdEnd = NoteComboIdleMs + NoteEmojiHoldMs;
            double a = elapsed <= holdEnd ? 1 : NoteClamp01(1 - (elapsed - holdEnd) / 280.0);
            return Math.Min(a, NoteClamp01(elapsed / 110.0));
        }

        /// <summary>A 模式把状态行右移，给左上角的内联表情腾位置（其它模式为 0）。</summary>
        private int NoteInlineShiftPx()
        {
            if (noteComboMode != 0 || collapsed) return 0;
            return (int)Math.Round(S(26) * NoteEmojiFade());
        }

        /// <summary>收起态：左上角贴纸 + ×N 占 34 DIP，状态点 / 文案右移让位。</summary>
        private int NoteCollapsedShiftPx()
        {
            if (!collapsed || reminding || noteComboCount <= 0) return 0;
            return (int)Math.Round(S(34) * NoteEmojiFade());
        }

        private void DrawNoteCombo(Graphics g, GraphicsPath cardPath)
        {
            if (noteComboCount <= 0) return;
            double now = NoteFxNowMs();
            double elapsed = NoteComboElapsedMs();
            if (elapsed > NoteComboIdleMs + NoteEmojiHoldMs + 320) return;

            bool quiet = settings.ui.reducedMotion || SystemInformation.HighContrast;
            bool comboing = noteComboCount >= 2 && elapsed < NoteComboIdleMs + 160;
            double age = NoteComboAge();
            double inA = NoteClamp01(age / 140.0);
            double outA = elapsed <= NoteComboIdleMs ? 1 : NoteClamp01(1 - (elapsed - NoteComboIdleMs) / 160.0);
            double effectA = NoteClamp01(Math.Min(inA, outA));
            double emojiA = NoteEmojiFade();

            var saved = g.Save();
            g.SetClip(cardPath, CombineMode.Intersect);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // 连击层：先铺一层靠左上的暗底（B/C），让 ×N 和射线不跟时钟数字打架
            if (comboing && !collapsed && noteComboMode != 0)
                DrawComboBackdrop(g, effectA);

            if (comboing && !collapsed && effectA > 0.01)
            {
                if (noteComboMode == 1) DrawComboRays(g, effectA, now);
                else if (noteComboMode == 2) DrawComboBurst(g, effectA);
            }

            // 每次命中都重新扩散的两圈细环（A/B；收起态只留贴纸，不铺特效）
            if (comboing && !collapsed && noteComboMode != 2)
                DrawComboRings(g, effectA);

            if (!collapsed && comboing && effectA > 0.01)
            {
                if (noteComboMode == 0) { DrawComboRimPulse(g, cardPath, effectA); DrawComboBadge(g, effectA, noteComboCount, S(30), S(8)); }
                else if (noteComboMode == 1) DrawComboNumB(g, effectA);
                else DrawComboNumC(g, effectA);

                if (noteComboMode == 1 && noteComboCount >= 3) DrawComboBanner(g, effectA, false);
                if (noteComboMode == 2 && noteComboCount >= 2) DrawComboBanner(g, effectA, true);
            }
            else if (collapsed)
            {
                DrawComboBadge(g, emojiA, noteComboCount, S(34), S(9));
            }

            // 表情贴纸（B/C 有奶油底框，A 是内联小图标）
            DrawComboEmoji(g, emojiA, now, quiet);

            if (comboing && !quiet) DrawNoteParticles(g, now, effectA);
            g.Restore(saved);
        }

        /// <summary>连击层出现多久（探针会直接改 lastHit，所以取两者较大值）。</summary>
        private double NoteComboAge()
        {
            return Math.Max(NoteComboElapsedMs(), NoteFxNowMs() - noteComboStartAtMs);
        }

        private void DrawComboBackdrop(Graphics g, double a)
        {
            EnsureBackdrop();
            if (noteBackdropBmp == null) return;
            if (noteFxIA == null) { noteFxIA = new ImageAttributes(); noteFxCM = new ColorMatrix(); }
            SetFxAlpha(noteFxIA, noteFxCM, a);
            g.DrawImage(noteBackdropBmp, new Rectangle(S(-16), S(-16), noteBackdropBmp.Width, noteBackdropBmp.Height),
                0, 0, noteBackdropBmp.Width, noteBackdropBmp.Height, GraphicsUnit.Pixel, noteFxIA);
        }

        /// <summary>暗底是静态的（170×140 两段径向渐变），烘成位图后每帧只做一次 DrawImage。</summary>
        private void EnsureBackdrop()
        {
            int w = Math.Max(8, S(170)), h = Math.Max(6, S(140));
            int key = w * 10000 + h;
            if (noteBackdropBmp != null && noteBackdropKey == key) return;
            if (noteBackdropBmp != null) { noteBackdropBmp.Dispose(); noteBackdropBmp = null; }
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            bmp.SetResolution(96f * scale, 96f * scale);
            using (var bgg = Graphics.FromImage(bmp))
            {
                bgg.Clear(Color.Transparent);
                bgg.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(0, 0, w, h);
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(r);
                    using (var br = new PathGradientBrush(path))
                    {
                        br.CenterPoint = new PointF(w * 0.42f, h * 0.42f);
                        br.CenterColor = Color.FromArgb(158, 10, 7, 0);
                        br.SurroundColors = new Color[] { Color.FromArgb(0, 10, 7, 0) };
                        br.FocusScales = new PointF(0.42f, 0.42f);
                        bgg.FillPath(br, path);
                    }
                }
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(w * 0.16f, h * 0.16f, w * 0.68f, h * 0.68f);
                    using (var br = new PathGradientBrush(path))
                    {
                        br.CenterColor = Color.FromArgb(158, 10, 7, 0);
                        br.SurroundColors = new Color[] { Color.FromArgb(80, 10, 7, 0) };
                        bgg.FillPath(br, path);
                    }
                }
            }
            noteBackdropBmp = bmp;
            noteBackdropKey = key;
        }

        private void DrawComboRays(Graphics g, double a, double now)
        {
            int tier = noteComboCount >= 5 ? 5 : 2;
            EnsureRays(tier);
            if (noteRaysBmp == null) return;
            if (noteFxIA == null) { noteFxIA = new ImageAttributes(); noteFxCM = new ColorMatrix(); }
            SetFxAlpha(noteFxIA, noteFxCM, a);
            float cx = S(32), cy = S(32);
            int d = noteRaysBmp.Width;
            var saved = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform((float)((now % 9000.0) / 9000.0 * 360.0));
            g.TranslateTransform(-cx, -cy);
            g.DrawImage(noteRaysBmp, new Rectangle(S(-48), S(-48), d, d), 0, 0, d, d, GraphicsUnit.Pixel, noteFxIA);
            g.Restore(saved);
        }

        private void EnsureRays(int tier)
        {
            int size = Math.Max(16, S(160));
            int key = tier * 100000 + size;
            if (noteRaysBmp != null && noteRaysKey == key) return;
            if (noteRaysBmp != null) { noteRaysBmp.Dispose(); noteRaysBmp = null; }
            var bmp = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
            var bits = bmp.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            try
            {
                int stride = bits.Stride;
                byte[] buf = new byte[stride * size];
                double cx = size / 2.0, cy = size / 2.0, R = size / 2.0;
                double period = tier >= 5 ? 15.0 : 16.0;
                double width = tier >= 5 ? 6.0 : 5.0;
                double baseA = tier >= 5 ? 0.8 : 0.58;
                for (int py = 0; py < size; py++)
                {
                    for (int px = 0; px < size; px++)
                    {
                        double dx = px + 0.5 - cx, dy = py + 0.5 - cy;
                        double rr = Math.Sqrt(dx * dx + dy * dy);
                        double rad = rr / R;
                        if (rad >= 0.7) continue;
                        double f;
                        if (rad <= 0.24) f = 1;
                        else if (rad <= 0.45) f = 1 - (rad - 0.24) / 0.21 * 0.5;
                        else f = 0.5 * (1 - (rad - 0.45) / 0.25);
                        double ang = Math.Atan2(dy, dx) * 180.0 / Math.PI + 90.0;
                        if (ang < 0) ang += 360;
                        double pos = ang % period;
                        if (pos >= width) continue;
                        double al = baseA * f;
                        int ia = (int)Math.Round(al * 255);
                        int off = py * stride + px * 4;
                        // 预乘：B=107*0.8? 颜色 #ffd86b → B 107, G 216, R 255
                        buf[off + 0] = (byte)Math.Round(107 * al);
                        buf[off + 1] = (byte)Math.Round(216 * al);
                        buf[off + 2] = (byte)Math.Round(255 * al);
                        buf[off + 3] = (byte)ia;
                    }
                }
                System.Runtime.InteropServices.Marshal.Copy(buf, 0, bits.Scan0, buf.Length);
            }
            finally { bmp.UnlockBits(bits); }
            // 设计稿里射线外面还有一层金色柔光（放射光整体发亮），烘进同一张图
            using (var hg = Graphics.FromImage(bmp))
            {
                hg.SmoothingMode = SmoothingMode.AntiAlias;
                float inset = size * 0.06f;
                var hr = new RectangleF(inset, inset, size - inset * 2, size - inset * 2);
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(hr);
                    using (var br = new PathGradientBrush(path))
                    {
                        br.CenterColor = Color.FromArgb(tier >= 5 ? 88 : 62, 255, 214, 110);
                        br.SurroundColors = new Color[] { Color.FromArgb(0, 255, 214, 110) };
                        br.FocusScales = new PointF(0.1f, 0.1f);
                        hg.FillPath(br, path);
                    }
                }
            }
            noteRaysBmp = bmp;
            noteRaysKey = key;
        }

        private void EnsureComicBurst()
        {
            int w = Math.Max(8, S(112)), h = Math.Max(6, S(90));
            int key = w * 10000 + h;
            if (noteBurstBmp != null && noteBurstKey == key) return;
            if (noteBurstBmp != null) { noteBurstBmp.Dispose(); noteBurstBmp = null; }
            if (noteBackdropBmp != null) { noteBackdropBmp.Dispose(); noteBackdropBmp = null; }
            float k = w / 120f;
            float ox = -S(2), oy = -S(6);
            PointF[] src = new PointF[]
            {
                new PointF(60,2), new PointF(72,26), new PointF(98,14), new PointF(92,40),
                new PointF(118,46), new PointF(94,60), new PointF(108,84), new PointF(80,78),
                new PointF(72,94), new PointF(56,76), new PointF(36,92), new PointF(32,68),
                new PointF(6,74), new PointF(18,50), new PointF(0,40), new PointF(24,32),
                new PointF(14,8), new PointF(40,20)
            };
            var pts = new PointF[src.Length];
            for (int i = 0; i < src.Length; i++) pts[i] = new PointF(ox + src[i].X * k, oy + src[i].Y * k);
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = new GraphicsPath())
                {
                    path.AddPolygon(pts);
                    path.CloseFigure();
                    using (var br = new SolidBrush(Color.FromArgb(255, 255, 216, 107)))
                        g.FillPath(br, path);
                    // 半调网点（设计稿 6px 一格、1.05 半径、32% 墨）
                    var old = g.Clip;
                    g.SetClip(path, CombineMode.Intersect);
                    using (var dot = new SolidBrush(Color.FromArgb(82, 42, 28, 5)))
                    {
                        float step = Math.Max(2.2f, S(6));
                        float rad = Math.Max(0.5f, S(1.05f));
                        for (float yy = 0; yy < h + step; yy += step)
                            for (float xx = 0; xx < w + step; xx += step)
                                g.FillEllipse(dot, xx, yy, rad * 2, rad * 2);
                    }
                    g.Clip = old;
                    using (var pen = new Pen(ComboInk, Math.Max(2.2f, S(3.2f))))
                    {
                        pen.LineJoin = LineJoin.Round;
                        g.DrawPath(pen, path);
                    }
                }
            }
            noteBurstBmp = bmp;
            noteBurstKey = key;
        }

        private void DrawComboBurst(Graphics g, double a)
        {
            EnsureComicBurst();
            if (noteBurstBmp == null) return;
            if (noteFxIA == null) { noteFxIA = new ImageAttributes(); noteFxCM = new ColorMatrix(); }
            SetFxAlpha(noteFxIA, noteFxCM, a);
            g.DrawImage(noteBurstBmp, new Rectangle(S(-2), S(-6), noteBurstBmp.Width, noteBurstBmp.Height),
                0, 0, noteBurstBmp.Width, noteBurstBmp.Height, GraphicsUnit.Pixel, noteFxIA);
        }

        private void DrawComboRings(Graphics g, double a)
        {
            double age = NoteFxNowMs() - noteComboBumpAtMs;
            float cx = noteComboMode == 0 ? 30f : 27f;
            float cy = noteComboMode == 0 ? 22f : 25f;
            // ring1：0.62s，ring2：0.82s + 60ms 延迟；scale 0.55 → 2.2
            DrawOneRing(g, age, 620, 0, noteComboMode == 0 ? 32 : 36, cx, cy, noteComboMode == 0 ? 2f : 1.5f, 0.65, a, Color.FromArgb(242, 204, 19));
            DrawOneRing(g, age, 820, 60, noteComboMode == 0 ? 40 : 48, cx, cy, 1.5f, 0.35, a, Color.FromArgb(255, 235, 160));
        }

        private void DrawOneRing(Graphics g, double age, int dur, int delay, float sizeDip,
            float cxDip, float cyDip, float widthDip, double peak, double a, Color color)
        {
            double t = (age - delay) / dur;
            if (t < 0 || t >= 1) return;
            double scale = 0.55 + 1.65 * EaseOutCubic(t);
            double alpha = (t < 0.7 ? 0.9 - (0.55 * (t / 0.7)) : 0.35 * (1 - (t - 0.7) / 0.3));
            float d = S(sizeDip) * (float)scale;
            float cx = S(cxDip), cy = S(cyDip);
            using (var pen = new Pen(Color.FromArgb((int)(Math.Max(0, Math.Min(1, alpha * a)) * peak * 255), color), Math.Max(1f, S(widthDip))))
                g.DrawEllipse(pen, cx - d / 2f, cy - d / 2f, d, d);
        }

        private void DrawComboRimPulse(Graphics g, GraphicsPath cardPath, double a)
        {
            double age = NoteFxNowMs() - noteComboBumpAtMs;
            if (age < 0 || age > 720) return;
            double t = age / 720.0;
            double env = t < 0.12 ? t / 0.12 : (t < 0.46 ? 1 - 0.65 * (t - 0.12) / 0.34 : 0.35 * (1 - (t - 0.46) / 0.54));
            using (var pen = new Pen(Color.FromArgb((int)(Math.Max(0, env) * 128 * a), 242, 204, 19), Math.Max(1.2f, S(1.5f))))
                g.DrawPath(pen, cardPath);
            var saved = g.Save();
            g.SetClip(cardPath, CombineMode.Intersect);
            for (int i = 3; i >= 1; i--)
                using (var pen = new Pen(Fade(theme.accent, Math.Max(0, env) * a * 0.16 * i), Math.Max(2f, S(6 * i))))
                    g.DrawPath(pen, cardPath);
            g.Restore(saved);
        }

        private void DrawComboBadge(Graphics g, double a, int count, int x, int y)
        {
            string label = "×" + NoteCountText(count);
            var f = fontComboSmall;
            float tw = g.MeasureString(label, f, 1000, sfCombo).Width;
            var r = new Rectangle(x, y, Math.Max(S(19), (int)tw + S(9)), S(15));
            using (var path = RoundPath(r, r.Height / 2))
            {
                using (var br = new SolidBrush(Fade(theme.accent, a)))
                    g.FillPath(br, path);
                using (var pen = new Pen(Fade(Color.FromArgb(36, 26, 2), a * 0.9), Math.Max(1f, S(1.5f))))
                    g.DrawPath(pen, path);
            }
            using (var br = new SolidBrush(Fade(Color.FromArgb(42, 30, 0), a)))
                g.DrawString(label, f, br, r, sfCenter);
        }

        private void DrawComboEmoji(Graphics g, double a, double now, bool quiet)
        {
            if (a <= 0.01) return;
            string emoji = noteComboEmoji;
            if (emoji.Length == 0) return;

            // 命中抖动：CSS emojiShake 0.55s，旋转 ±9° 衰减 + 位移 + 轻微放大
            double shake = now - noteComboBumpAtMs;
            double rot = 0, sx = 0, sy = 0, ss = 1;
            if (!quiet && shake >= 0 && shake <= 550)
            {
                double t = shake / 550.0;
                double decay = Math.Exp(-3.4 * t);
                rot = 9.0 * Math.Cos(t * Math.PI * 2 * 2.4) * decay;
                sx = Math.Sin(t * Math.PI * 2 * 3.1) * S(1.5f) * decay;
                sy = -Math.Sin(t * Math.PI * 2 * 2.2) * S(1f) * decay;
                ss = 1 + 0.06 * Math.Sin(Math.PI * Math.Min(1, t * 2.2)) * decay;
            }

            if (collapsed)
            {
                NoteEmoji.Draw(g, emoji, new RectangleF(S(14) + (float)sx, S(9) + (float)sy, S(18), S(18)), (float)a, theme.accent);
                return;
            }

            if (noteComboMode == 0)
            {
                // A：内联图标 22，带一点主题色柔光
                var rect = new RectangleF(S(18) + (float)sx, S(11) + (float)sy, S(22), S(22));
                DrawRotatedEmoji(g, emoji, rect, (float)a, rot, (float)ss, true);
                return;
            }

            // B：34×34 奶油圆贴纸；C：38×38 圆角 9 的印章
            RectangleF frame = noteComboMode == 1 ? new RectangleF(S(10), S(8), S(34), S(34))
                                                  : new RectangleF(S(9), S(7), S(38), S(38));
            float cx = frame.X + frame.Width / 2f, cy = frame.Y + frame.Height / 2f;
            var saved = g.Save();
            g.TranslateTransform(cx + (float)sx, cy + (float)sy);
            g.RotateTransform((float)rot + (noteComboMode == 2 ? -2f : 0f));
            g.ScaleTransform((float)ss, (float)ss);
            g.TranslateTransform(-cx, -cy);

            if (noteComboMode == 1)
            {
                using (var shadow = new SolidBrush(Color.FromArgb((int)(72 * a), 40, 24, 0)))
                    g.FillEllipse(shadow, frame.X, frame.Y + S(2), frame.Width, frame.Height);
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(frame);
                    using (var br = new LinearGradientBrush(frame, Color.FromArgb(255, 255, 249, 227),
                        Color.FromArgb(255, 255, 231, 173), 90f))
                        g.FillPath(br, path);
                    using (var pen = new Pen(Color.FromArgb((int)(255 * a), 255, 253, 244), Math.Max(1.5f, S(2f))))
                        g.DrawPath(pen, path);
                }
                NoteEmoji.Draw(g, emoji, new RectangleF(frame.X + S(3.5f), frame.Y + S(3.5f), S(27), S(27)), (float)a, null);
            }
            else
            {
                using (var shadow = new SolidBrush(Color.FromArgb((int)(66 * a), 36, 26, 5)))
                using (var sp = RoundPath(new Rectangle((int)frame.X + S(2), (int)frame.Y + S(2), (int)frame.Width, (int)frame.Height), S(9)))
                    g.FillPath(shadow, sp);
                using (var path = RoundPath(new Rectangle((int)frame.X, (int)frame.Y, (int)frame.Width, (int)frame.Height), S(9)))
                {
                    using (var br = new SolidBrush(Color.FromArgb((int)(255 * a), 255, 247, 226)))
                        g.FillPath(br, path);
                    using (var pen = new Pen(Color.FromArgb((int)(255 * a), 255, 255, 255), Math.Max(1.5f, S(2f))))
                        g.DrawPath(pen, path);
                }
                NoteEmoji.Draw(g, emoji, new RectangleF(frame.X + S(4), frame.Y + S(4), S(30), S(30)), (float)a, null);
            }
            g.Restore(saved);
        }

        private void DrawRotatedEmoji(Graphics g, string emoji, RectangleF rect, float a, double rot, float scale, bool glow)
        {
            float cx = rect.X + rect.Width / 2f, cy = rect.Y + rect.Height / 2f;
            var saved = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform((float)rot);
            g.ScaleTransform(scale, scale);
            g.TranslateTransform(-cx, -cy);
            NoteEmoji.Draw(g, emoji, rect, a, glow ? theme.accent : (Color?)null);
            g.Restore(saved);
        }

        private void DrawComboNumB(Graphics g, double a)
        {
            int count = noteComboCount;
            string num = NoteCountText(count);
            double enter = NoteClamp01(NoteComboAge() / 200.0);
            double scale = 0.72 + 0.28 * EaseOutBack(enter);
            double bumpAge = NoteFxNowMs() - noteComboBumpAtMs;
            double bump = 1, brot = 0;
            if (bumpAge >= 0 && bumpAge < 300)
            {
                double t = bumpAge / 300.0;
                if (t < 0.4) { double u = EaseOutCubic(t / 0.4); bump = 1 + 0.22 * u; brot = -2 * u; }
                else { double u = EaseOutCubic((t - 0.4) / 0.6); bump = 1.22 - 0.22 * u; brot = -2 * (1 - u); }
            }

            var f = fontComboBig;
            var fx = fontComboX;
            float x = S(13), y = S(45);
            var saved = g.Save();
            // CSS transform-origin: 20% 60%
            g.TranslateTransform(x + S(8), y + S(25));
            g.RotateTransform((float)brot);
            g.ScaleTransform((float)(scale * bump), (float)(scale * bump));
            g.TranslateTransform(-(x + S(8)), -(y + S(25)));
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            Color gold = count >= 10 ? Color.White : ComboGoldLight;
            float nx = S(27);

            if (count >= 10)
            {
                // 10 连：白字 + 橙色外发光
                for (int i = 2; i >= 1; i--)
                {
                    using (var glow = new SolidBrush(Color.FromArgb((int)(22 * a / i), 255, 179, 71)))
                    {
                        g.DrawString("×", fx, glow, x - S(i) / 2f, y + S(19) - S(i) / 2f);
                        g.DrawString(num, f, glow, nx - S(i) / 2f, y - S(i) / 2f);
                    }
                }
            }
            using (var shadow = new SolidBrush(Color.FromArgb((int)(235 * a), 90, 63, 0)))
            {
                g.DrawString("×", fx, shadow, x, y + S(19) + S(2));
                g.DrawString(num, f, shadow, nx, y + S(2));
            }
            using (var br = new SolidBrush(Color.FromArgb((int)(255 * a), gold)))
            {
                g.DrawString("×", fx, br, x, y + S(19));
                g.DrawString(num, f, br, nx, y);
            }
            g.Restore(saved);
        }

        private void DrawComboNumC(Graphics g, double a)
        {
            string label = "×" + NoteCountText(noteComboCount);
            var f = fontComboCMid;
            var size = g.MeasureString(label, f, 1000, sfCombo);
            double enter = NoteClamp01(NoteComboAge() / 200.0);
            double scale = 0.72 + 0.28 * EaseOutBack(enter);
            double bumpAge = NoteFxNowMs() - noteComboBumpAtMs;
            if (bumpAge >= 0 && bumpAge < 300)
            {
                double t = bumpAge / 300.0;
                scale *= t < 0.4 ? 1 + 0.22 * EaseOutCubic(t / 0.4) : 1.22 - 0.22 * EaseOutCubic((t - 0.4) / 0.6);
            }
            int w = (int)Math.Ceiling(size.Width) + S(10), h = S(27);
            int x = S(44), y = S(27);
            var saved = g.Save();
            g.TranslateTransform(x + w / 2f, y + h / 2f);
            g.ScaleTransform((float)scale, (float)scale);
            g.TranslateTransform(-(x + w / 2f), -(y + h / 2f));

            using (var shadow = new SolidBrush(Color.FromArgb((int)(210 * a), 36, 26, 5)))
            using (var sp = RoundPath(new Rectangle(x + S(2), y + S(2), w, h), S(6)))
                g.FillPath(shadow, sp);
            using (var path = RoundPath(new Rectangle(x, y, w, h), S(6)))
            {
                using (var br = new SolidBrush(Color.FromArgb((int)(255 * a), 255, 247, 226)))
                    g.FillPath(br, path);
                using (var pen = new Pen(Color.FromArgb((int)(255 * a), ComboInk), Math.Max(1.6f, S(2))))
                    g.DrawPath(pen, path);
            }
            using (var br = new SolidBrush(Color.FromArgb((int)(255 * a), ComboInk)))
                g.DrawString(label, f, br, new RectangleF(x, y, w, h), sfCenter);
            g.Restore(saved);
        }

        private void DrawComboBanner(Graphics g, double a, bool comic)
        {
            string text = comic ? "连击!" : "连击";
            var f = comic ? fontComboSmall : fontComboBanner;
            var size = g.MeasureString(text, f, 1000, sfCombo);
            int w = (int)Math.Ceiling(size.Width) + S(14), h = S(18);
            int x = comic ? S(7) : S(61);
            int y = comic ? S(79) : S(9);
            double enter = NoteClamp01((NoteComboAge() - 80) / 200.0);
            double scale = 0.9 + 0.1 * EaseOutBack(enter);
            var saved = g.Save();
            g.TranslateTransform(x + w / 2f, y + h / 2f);
            g.RotateTransform(-3f);
            g.ScaleTransform((float)scale, (float)scale);
            g.TranslateTransform(-(x + w / 2f), -(y + h / 2f));

            var r = new Rectangle(x, y, w, h);
            using (var path = RoundPath(r, comic ? S(3) : S(4)))
            {
                if (comic)
                {
                    using (var br = new SolidBrush(Fade(theme.accent, a)))
                        g.FillPath(br, path);
                }
                else
                {
                    using (var br = new LinearGradientBrush(r, Color.FromArgb(255, 255, 157, 92),
                        Color.FromArgb(255, 255, 216, 107), 0f))
                        g.FillPath(br, path);
                    using (var shadowPath = RoundPath(new Rectangle(x, y + S(2), w, h), S(4)))
                    using (var shadow = new SolidBrush(Color.FromArgb((int)(56 * a), 70, 40, 0)))
                        g.FillPath(shadow, shadowPath);
                }
            }
            using (var br = new SolidBrush(Fade(comic ? ComboInk : Color.FromArgb(58, 34, 0), a)))
                g.DrawString(text, f, br, r, sfCenter);
            g.Restore(saved);
        }

        // ---------------- 压暗：正文层缓存 ----------------

        /// <summary>当前正文应该画多实（1 = 正常，0.12 = 连击时压暗）。</summary>
        private double NoteContentAlpha()
        {
            if (noteDimA <= 0.001) return 1;
            return 1 - 0.88 * noteDimA;
        }

        /// <summary>
        /// 把正文画进一张缓存位图再按 alpha 合成。压暗期间每帧重排整卡文字太贵，
        /// 这里最多 180ms 重建一次（12% 透明度下看不出来），其余帧只做一次 DrawImage。
        /// </summary>
        private void PaintNoteContentDimmed(Graphics g, double alpha)
        {
            int w = Width, h = Height;
            if (noteLayerBmp == null || noteLayerBmp.Width != w || noteLayerBmp.Height != h)
            {
                if (noteLayerBmp != null) noteLayerBmp.Dispose();
                noteLayerBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                if (frame != null) noteLayerBmp.SetResolution(frame.HorizontalResolution, frame.VerticalResolution);
                noteLayerAtMs = double.MinValue;
            }
            double now = NoteFxNowMs();
            if (now - noteLayerAtMs > 180)
            {
                noteLayerAtMs = now;
                using (var g2 = Graphics.FromImage(noteLayerBmp))
                {
                    g2.Clear(Color.Transparent);
                    g2.SmoothingMode = SmoothingMode.AntiAlias;
                    g2.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g2.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    PaintExpanded(g2);
                }
            }
            if (noteLayerIA == null) { noteLayerIA = new ImageAttributes(); noteLayerCM = new ColorMatrix(); }
            SetFxAlpha(noteLayerIA, noteLayerCM, alpha);
            g.DrawImage(noteLayerBmp, new Rectangle(0, 0, w, h), 0, 0, w, h, GraphicsUnit.Pixel, noteLayerIA);
        }

        private void DisposeNoteComboCache()
        {
            NoteFxEnd();
            if (noteTicker != null) { noteTicker.Dispose(); noteTicker = null; }
            if (noteLayerBmp != null) { noteLayerBmp.Dispose(); noteLayerBmp = null; }
            if (noteRaysBmp != null) { noteRaysBmp.Dispose(); noteRaysBmp = null; }
            if (noteBurstBmp != null) { noteBurstBmp.Dispose(); noteBurstBmp = null; }
            if (noteBackdropBmp != null) { noteBackdropBmp.Dispose(); noteBackdropBmp = null; }
            if (noteLayerIA != null) { noteLayerIA.Dispose(); noteLayerIA = null; }
            if (noteFxIA != null) { noteFxIA.Dispose(); noteFxIA = null; }
            for (int i = 0; i < noteDotBrush.Length; i++)
                if (noteDotBrush[i] != null) { noteDotBrush[i].Dispose(); noteDotBrush[i] = null; }
        }
    }
}
