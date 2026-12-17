using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

namespace WorkCountdown
{
    /// <summary>
    /// 一套绢本主题：四色 + 绢面资源 + 字色（浅字/深字）。
    /// 和 ThemeDef 分开：ThemeDef 是现有 39 套色卡的数据结构，绢本还要多一张图、
    /// 一条金线、以及「进度条从深到浅还是从浅到深」。
    /// </summary>
    public sealed class SilkTheme
    {
        public string id;           // zhusha / qingjin / ...
        public string name;         // 朱砂金辉
        public string shortName;    // 朱砂（色卡 / 胶囊里的两字短名）
        public Color main;          // 主色（绢面主调）
        public Color deep;          // 暗部
        public Color pale;          // 浅色
        public Color gold;          // 金
        public Color goldL;         // 亮金
        public Color goldD;         // 暗金
        public Color ink;           // 字色
        public Color paper;         // 纸面（设置/纸条内容区）
        public Color paper2;
        public Color paperInk;      // 纸面上的字（和绢面字色分开）
        // ---- 设置窗口 / 纸卡用的派生色（对应设计稿 silk-themes.css 里的 --rail / --line / --glass）----
        public Color rail;          // 左栏底（比纸面深半档）
        public Color card;          // 纸卡底（接近白，但暖）
        public Color cardTop;       // 纸卡渐变上端
        public Color cardBottom;    // 纸卡渐变下端
        public Color line;          // 金线（卡片描边 / 分隔）
        public Color lineSoft;      // 极淡分隔线
        public Color input;         // 输入框底
        public Color sealInk;       // 压在 main→deep 色块上的字（浅米）
        public bool lightText;      // true = 深色绢、用浅字；false = 浅色绢、用深字
        public string artFile;      // assets\silk\silk-zhusha.jpg
        public ThemeDef theme;      // 给现有绘制代码用的映射
    }

    /// <summary>7 套绢本主题的注册表（与参考图一一对应）。</summary>
    public static class SilkThemes
    {
        public const string DefaultId = "zhusha";

        public static readonly SilkTheme[] All = Build();

        public static SilkTheme Get(string id)
        {
            foreach (var t in All) if (t.id == id) return t;
            foreach (var t in All) if (t.id == DefaultId) return t;
            return All[0];
        }

        public static bool Known(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            foreach (var t in All) if (t.id == id) return true;
            return false;
        }

        private static SilkTheme[] Build()
        {
            var list = new List<SilkTheme>();
            // 01 朱砂金辉：红绢偏深，用浅字
            list.Add(Make("zhusha", "朱砂金辉", "#B9412E", "#571408", "#F4E7D2", "#C79A55", "#F0D6A4", "#8E6430",
                "#FFF3DC", "#FBF2E2", "#F6E9D5", "#472B23", true));
            // 02 青金月白：蓝白绢偏亮，用深字
            list.Add(Make("qingjin", "青金月白", "#2C4F8E", "#152949", "#F3F0E7", "#B98A46", "#C9A063", "#7A5A28",
                "#1E3350", "#F8F5EC", "#F1EDE2", "#22314D", false));
            // 03 石榴绯霞
            list.Add(Make("shiliu", "石榴绯霞", "#C84C5A", "#6E1C2B", "#F6E8DB", "#C08F52", "#D2AC70", "#87562A",
                "#5A2331", "#FCF1E7", "#F7E7DB", "#5A2A31", false));
            // 04 孔雀翠影
            list.Add(Make("kongque", "孔雀翠影", "#1F7C6D", "#0E4A41", "#F1E7D6", "#B49355", "#C9AE78", "#7C6230",
                "#17352F", "#F8F1E2", "#F2EAD8", "#1F3A33", false));
            // 05 紫檀香雾
            list.Add(Make("zitan", "紫檀香雾", "#6C4A79", "#38223F", "#EFE8E0", "#B79A5F", "#CDB47E", "#7E6634",
                "#3A2741", "#F8F2EB", "#F1E9E2", "#3B2C42", false));
            // 06 琥珀秋赭
            list.Add(Make("hupo", "琥珀秋赭", "#A85D2A", "#5E2C12", "#F3DEC0", "#D3A25C", "#F0D6A4", "#8A5D24",
                "#FFF2D8", "#FBF0DA", "#F6E6C9", "#402B18", true));
            // 07 宝相青珊
            list.Add(Make("baoxiang", "宝相青珊", "#278C97", "#0F505B", "#F3E8D8", "#B99A5B", "#CDB47E", "#7E6534",
                "#17454A", "#FAF2E3", "#F4E9D7", "#1F3639", false));
            return list.ToArray();
        }

        private static SilkTheme Make(string id, string name, string main, string deep, string pale,
            string gold, string goldL, string goldD, string ink, string paper, string paper2, string paperInk, bool lightText)
        {
            var s = new SilkTheme();
            s.id = id;
            s.name = name;
            s.shortName = name != null && name.Length > 2 ? name.Substring(0, 2) : (name ?? "");
            s.main = Hex(main);
            s.deep = Hex(deep);
            s.pale = Hex(pale);
            s.gold = Hex(gold);
            s.goldL = Hex(goldL);
            s.goldD = Hex(goldD);
            s.ink = Hex(ink);
            s.paper = Hex(paper);
            s.paper2 = Hex(paper2);
            s.paperInk = Hex(paperInk);
            s.lightText = lightText;
            s.artFile = "silk-" + id + ".jpg";
            // 纸卡 / 左栏 / 金线：设计稿里都是同一套四色算出来的，这里按同样的比例推
            s.rail = Mix(s.paper, s.paper2, 0.52);
            s.card = Mix(s.paper, Color.White, 0.62);
            s.cardTop = Mix(s.card, Color.White, 0.30);
            s.cardBottom = Mix(s.card, s.paper2, 0.26);
            s.line = Color.FromArgb(74, s.goldD);
            s.lineSoft = Color.FromArgb(26, s.paperInk);
            s.input = Mix(s.paper, Color.White, 0.52);
            s.sealInk = s.pale;

            Color bottom = lightText ? s.deep : s.paper2;
            var t = new ThemeDef();
            t.id = "silk-" + id;
            t.name = "绢本 · " + name;
            t.accent = lightText ? s.goldL : s.goldD;
            t.success = lightText ? Color.FromArgb(0x7F, 0xD8, 0xA8) : Color.FromArgb(0x2E, 0x9E, 0x6B);
            t.bgTop = lightText ? s.main : s.paper;
            t.bgBottom = bottom;
            t.track = Color.FromArgb(60, s.ink);
            t.textMain = s.ink;
            t.textMuted = Mix(s.ink, bottom, 0.26);
            t.textDim = Mix(s.ink, bottom, 0.46);
            t.edge = Color.FromArgb(140, s.goldL);
            s.theme = t;
            return s;
        }

        private static Color Hex(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return Color.Magenta;
            hex = hex.TrimStart('#');
            if (hex.Length == 8)
                return Color.FromArgb(Convert.ToInt32(hex.Substring(0, 2), 16),
                    Convert.ToInt32(hex.Substring(2, 2), 16),
                    Convert.ToInt32(hex.Substring(4, 2), 16),
                    Convert.ToInt32(hex.Substring(6, 2), 16));
            return Color.FromArgb(Convert.ToInt32(hex.Substring(0, 2), 16),
                Convert.ToInt32(hex.Substring(2, 2), 16),
                Convert.ToInt32(hex.Substring(4, 2), 16));
        }

        internal static Color Mix(Color a, Color b, double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * t),
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }
    }

    /// <summary>
    /// 绢本皮肤：铺 7 张无字绢面、压深浅、描金线、画金箔进度条。
    /// 资源优先用嵌入的 JPG（WorkCountdown.Silk.<id>.jpg），没有就退回 assets\silk\。
    /// 缺图时返回 null，调用方回落到原版渐变，不让测试/无资源环境崩掉。
    /// </summary>
    public static class SilkSkin
    {
        private static readonly Dictionary<string, Image> sources = new Dictionary<string, Image>();
        private static readonly Dictionary<string, Bitmap> scaled = new Dictionary<string, Bitmap>();
        private static readonly List<string> scaledOrder = new List<string>();

        public static bool On(UiSettings ui)
        {
            return ui != null && ui.silk;
        }

        public static SilkTheme Current(UiSettings ui)
        {
            return SilkThemes.Get(ui == null ? null : ui.silkTheme);
        }

        /// <summary>给现有绘制代码用的主题：绢本时返回映射好的 ThemeDef，否则原版主题。</summary>
        public static ThemeDef ThemeFor(UiSettings ui)
        {
            return On(ui) ? Current(ui).theme : Themes.Current(ui);
        }

        private static readonly Dictionary<string, ThemeDef> paperThemes = new Dictionary<string, ThemeDef>();

        /// <summary>绢本时纸条 / 设置内容区的纸面主题：深墨字 + 暖纸底，和绢面字色分开。</summary>
        public static ThemeDef PaperThemeFor(UiSettings ui)
        {
            SilkTheme t = Current(ui);
            ThemeDef cached;
            lock (paperThemes)
            {
                if (paperThemes.TryGetValue(t.id, out cached)) return cached;
                var p = new ThemeDef();
                p.id = t.theme.id + "-paper";
                p.name = t.theme.name;
                p.accent = t.goldD;
                p.success = t.theme.success;
                p.bgTop = t.paper;
                p.bgBottom = t.paper2;
                p.track = Color.FromArgb(60, t.paperInk);
                p.textMain = t.paperInk;
                p.textMuted = SilkThemes.Mix(t.paperInk, t.paper2, 0.28);
                p.textDim = SilkThemes.Mix(t.paperInk, t.paper2, 0.48);
                p.edge = Color.FromArgb(120, t.goldD);
                paperThemes[t.id] = p;
                return p;
            }
        }

        /// <summary>一张宽度/高度定好的绢面（已 cover 裁切、已缓存）。缺图返回 null。</summary>
        public static Bitmap Art(SilkTheme t, int w, int h)
        {
            if (t == null || w <= 0 || h <= 0) return null;
            string key = t.id + "|" + w + "x" + h;
            lock (scaled)
            {
                Bitmap bmp;
                if (scaled.TryGetValue(key, out bmp)) return bmp;
                Image src = Source(t);
                if (src == null) return null;
                bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    float s = Math.Max(w / (float)src.Width, h / (float)src.Height);
                    float iw = src.Width * s, ih = src.Height * s;
                    g.DrawImage(src, new RectangleF((w - iw) / 2f, (h - ih) / 2f, iw, ih));
                }
                scaled[key] = bmp;
                scaledOrder.Add(key);
                if (scaledOrder.Count > 18)
                {
                    string old = scaledOrder[0];
                    scaledOrder.RemoveAt(0);
                    Bitmap oldBmp;
                    if (scaled.TryGetValue(old, out oldBmp))
                    {
                        scaled.Remove(old);
                        oldBmp.Dispose();
                    }
                }
                return bmp;
            }
        }

        public static Image Source(SilkTheme t)
        {
            if (t == null) return null;
            lock (sources)
            {
                Image img;
                if (sources.TryGetValue(t.id, out img)) return img;
                img = LoadArt(t);
                sources[t.id] = img;
                return img;
            }
        }

        private static Image LoadArt(SilkTheme t)
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (var s = asm.GetManifestResourceStream("WorkCountdown.Silk." + t.id + ".jpg"))
                {
                    if (s != null) return new Bitmap(s);
                }
            }
            catch { }
            string[] roots =
            {
                AppDomain.CurrentDomain.BaseDirectory,
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", ".."),
                Environment.CurrentDirectory
            };
            foreach (string root in roots)
            {
                try
                {
                    string path = Path.Combine(root, "assets", "silk", t.artFile);
                    if (File.Exists(path)) return new Bitmap(path);
                }
                catch { }
            }
            return null;
        }

        /// <summary>卡片/头部：铺绢面 + 横向压光 + 顶部压光 + 右上角收光 + 金线。</summary>
        public static bool PaintSurface(Graphics g, GraphicsPath clip, Rectangle r, SilkTheme t, float scale, bool topVeil, bool drawBorder = true, bool resizing = false)
        {
            // 展开时直接取原画的居中裁切区，避免逐帧生成不同尺寸的高质量缓存。
            Image art = resizing ? Source(t) : Art(t, r.Width, r.Height);
            if (art == null) return false;
            var saved = g.Save();
            if (clip != null) g.SetClip(clip, CombineMode.Intersect);
            if (resizing)
            {
                float ratio = Math.Min(art.Width / (float)r.Width, art.Height / (float)r.Height);
                float sw = ratio * r.Width, sh = ratio * r.Height;
                g.InterpolationMode = InterpolationMode.Bilinear;
                g.DrawImage(art, r, (art.Width - sw) / 2, (art.Height - sh) / 2, sw, sh, GraphicsUnit.Pixel);
            }
            else
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(art, r);
            }

            Color veil = t.lightText ? Color.FromArgb(30, 6, 2) : Color.FromArgb(250, 248, 242);
            int a0 = t.lightText ? 214 : 240;   // 左边最深
            using (var br = new LinearGradientBrush(r, Color.Black, Color.Black, 0f))
            {
                br.InterpolationColors = new ColorBlend
                {
                    Positions = new[] { 0f, 0.52f, 1f },
                    Colors = new[]
                    {
                        Color.FromArgb(a0, veil),
                        Color.FromArgb((int)(a0 * 0.66), veil),
                        Color.FromArgb((int)(a0 * 0.12), veil)
                    }
                };
                g.FillRectangle(br, r);
            }
            if (topVeil)
            {
                int at = t.lightText ? 112 : 158;
                using (var br = new LinearGradientBrush(r, Color.Black, Color.Black, 90f))
                {
                    br.InterpolationColors = new ColorBlend
                    {
                        Positions = new[] { 0f, 0.36f, 1f },
                        Colors = new[]
                        {
                            Color.FromArgb(at, veil),
                            Color.FromArgb(0, veil),
                            Color.FromArgb(0, veil)
                        }
                    };
                    g.FillRectangle(br, r);
                }
            }
            // 右上角收光：给图标/胶囊一个底
            int corner = t.lightText ? 100 : 140;
            if (corner > 0)
            {
                float w = Math.Min(r.Width * 0.9f, r.Height * 2.2f);
                float h = Math.Min(r.Height * 1.4f, r.Width * 0.7f);
                var ellipse = new RectangleF(r.Right - w * 0.55f, r.Top - h * 0.55f, w, h);
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(ellipse);
                    using (var br = new PathGradientBrush(path))
                    {
                        br.CenterPoint = new PointF(r.Right, r.Top);
                        br.CenterColor = Color.FromArgb(corner, veil);
                        br.SurroundColors = new[] { Color.FromArgb(0, veil) };
                        g.FillPath(br, path);
                    }
                }
            }
            if (clip != null && drawBorder)
            {
                using (var pen = new Pen(Color.FromArgb(120, t.goldL), Math.Max(1f, scale)))
                    g.DrawPath(pen, clip);
            }
            g.Restore(saved);
            return true;
        }

        /// <summary>金箔进度条：深色主题左深右浅，浅色主题左浅右深。</summary>
        public static void PaintProgress(Graphics g, Rectangle r, SilkTheme t, double progress, double alpha, int radius)
        {
            if (t == null || alpha <= 0.01 || r.Width <= 0 || r.Height <= 0) return;
            using (var track = Round(r, radius))
            using (var br = new SolidBrush(Color.FromArgb((int)(42 * alpha), t.ink)))
                g.FillPath(br, track);

            int filled = (int)Math.Round(r.Width * Math.Max(0, Math.Min(1, progress)));
            if (filled < Math.Max(2, r.Height)) return;
            var bar = new Rectangle(r.X, r.Y, filled, r.Height);
            Color from = t.lightText ? t.goldD : t.goldL;
            Color to = t.lightText ? t.goldL : t.goldD;
            using (var path = Round(bar, radius))
            using (var br = new LinearGradientBrush(bar, Color.FromArgb((int)(255 * alpha), from),
                Color.FromArgb((int)(255 * alpha), to), 0f))
                g.FillPath(br, path);

            // 前缘小菱形（HTML 的 .pbar b）
            float d = Math.Max(3f, r.Height * 1.4f);
            float cx = r.X + filled, cy = r.Y + r.Height / 2f;
            var pts = new[]
            {
                new PointF(cx, cy - d / 2), new PointF(cx + d / 2, cy),
                new PointF(cx, cy + d / 2), new PointF(cx - d / 2, cy)
            };
            using (var br = new SolidBrush(Color.FromArgb((int)(230 * alpha), t.lightText ? t.goldL : t.goldD)))
                g.FillPolygon(br, pts);
        }

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            var p = new GraphicsPath();
            int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            if (d < 2)
            {
                p.AddRectangle(r);
                return p;
            }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>
        /// 主题色块（main→deep）：选中的左栏项、主按钮、印章、自己的名字块都用它。
        /// border = true 时描一圈亮金细边（设计稿里的 inset 金线）。
        /// </summary>
        public static void PaintSeal(Graphics g, Rectangle r, SilkTheme t, int radius, float scale,
            int alpha = 255, bool border = true)
        {
            if (t == null || r.Width <= 0 || r.Height <= 0 || alpha <= 0) return;
            alpha = Math.Max(0, Math.Min(255, alpha));
            using (var path = Round(r, radius))
            {
                using (var br = new LinearGradientBrush(r,
                    Color.FromArgb(alpha, t.main), Color.FromArgb(alpha, t.deep), 35f))
                    g.FillPath(br, path);
                if (border)
                    using (var pen = new Pen(Color.FromArgb((int)(alpha * 0.46), t.goldL), Math.Max(1f, scale)))
                        g.DrawPath(pen, path);
            }
        }

        /// <summary>纸卡：暖白渐变 + 金线细边（设置页的每张卡）。</summary>
        public static void PaintPaperCard(Graphics g, Rectangle r, SilkTheme t, int radius, float scale, int alpha = 255)
        {
            if (t == null || r.Width <= 0 || r.Height <= 0) return;
            alpha = Math.Max(0, Math.Min(255, alpha));
            using (var path = Round(r, radius))
            {
                using (var br = new LinearGradientBrush(r,
                    Color.FromArgb(alpha, t.cardTop), Color.FromArgb(alpha, t.cardBottom), 90f))
                    g.FillPath(br, path);
                using (var pen = new Pen(Color.FromArgb(alpha, t.line), Math.Max(1f, scale)))
                    g.DrawPath(pen, path);
            }
        }

        /// <summary>绢样小卡：铺绢面 + 底部压深 + 名字压在底部（设置页 7 张、胶囊面板 7 张）。</summary>
        public static void DrawSampleTile(Graphics g, Rectangle r, SilkTheme t, bool selected, string label,
            Font font, Color labelInk, float scale, int alpha = 255)
        {
            if (t == null || r.Width <= 0 || r.Height <= 0) return;
            alpha = Math.Max(0, Math.Min(255, alpha));
            int radius = Math.Max(3, (int)Math.Round(r.Height * (selected ? 0.14f : 0.12f)));
            Bitmap art = Art(t, r.Width, r.Height);
            using (var path = Round(r, radius))
            {
                if (art != null)
                {
                    var saved = g.Save();
                    g.SetClip(path, CombineMode.Intersect);
                    using (var ia = new ImageAttributes())
                    {
                        var cm = new ColorMatrix();
                        cm.Matrix33 = alpha / 255f;
                        ia.SetColorMatrix(cm);
                        g.DrawImage(art, new Rectangle(r.X, r.Y, r.Width, r.Height),
                            0, 0, art.Width, art.Height, GraphicsUnit.Pixel, ia);
                    }
                    g.Restore(saved);
                }
                else
                {
                    using (var b = new LinearGradientBrush(r, Color.FromArgb(alpha, t.main),
                        Color.FromArgb(alpha, t.deep), 90f))
                        g.FillPath(b, path);
                }
                // 底部渐隐：让两字短名压在花绢上也能读（HTML 的 .tile::after）。
                // 深色绢用深色渐隐 + 浅字；浅色绢用浅色渐隐 + 深字。
                Color fadeColor = t.lightText ? t.deep : t.pale;
                int fadeTop = r.Y + (int)Math.Round(r.Height * 0.34f);
                using (var b = new LinearGradientBrush(new Rectangle(r.X, fadeTop, r.Width, Math.Max(1, r.Bottom - fadeTop)),
                    Color.FromArgb(0, fadeColor), Color.FromArgb((int)(alpha * (t.lightText ? 0.86 : 0.94)), fadeColor), 90f))
                {
                    var saved2 = g.Save();
                    g.SetClip(path, CombineMode.Intersect);
                    g.FillRectangle(b, new Rectangle(r.X, fadeTop, r.Width, r.Bottom - fadeTop));
                    g.Restore(saved2);
                }
                if (!string.IsNullOrEmpty(label) && font != null)
                {
                    var box = new Rectangle(r.X + 2, r.Bottom - (int)Math.Round(15 * scale) - 2,
                        r.Width - 4, (int)Math.Round(15 * scale));
                    var sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    using (var fb = new SolidBrush(Color.FromArgb(alpha, labelInk)))
                        g.DrawString(label, font, fb, box, sf);
                }
                if (selected)
                {
                    using (var pen = new Pen(Color.FromArgb(alpha, t.gold), Math.Max(1.6f, 1.6f * scale)))
                        g.DrawPath(pen, path);
                    using (var outer = Round(new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4), Math.Max(2, radius - 1)))
                    using (var pen = new Pen(Color.FromArgb((int)(alpha * 0.55), t.goldL), Math.Max(1f, scale)))
                        g.DrawPath(pen, outer);
                }
                else
                {
                    using (var pen = new Pen(Color.FromArgb((int)(alpha * 0.35), t.goldD), Math.Max(1f, scale)))
                        g.DrawPath(pen, path);
                }
            }
        }

        /// <summary>设置页的绢样缩略图：圆角 + 金线。</summary>
        public static void DrawThumb(Graphics g, Rectangle r, SilkTheme t, bool selected, float scale)
        {
            Bitmap art = Art(t, r.Width, r.Height);
            if (art == null) return;
            using (var path = Round(r, Math.Max(4, (int)(r.Height * 0.12f))))
            {
                var saved = g.Save();
                g.SetClip(path, CombineMode.Intersect);
                g.DrawImage(art, r);
                g.Restore(saved);
                using (var pen = new Pen(selected ? t.goldL : Color.FromArgb(90, t.goldL), Math.Max(1f, scale)))
                    g.DrawPath(pen, path);
                if (selected)
                {
                    var inner = new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
                    using (var p2 = Round(inner, Math.Max(3, (int)(r.Height * 0.10f))))
                    using (var pen = new Pen(Color.FromArgb(200, 255, 248, 236), Math.Max(1f, scale)))
                        g.DrawPath(pen, p2);
                }
            }
        }
    }
}
