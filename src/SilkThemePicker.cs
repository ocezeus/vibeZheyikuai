using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WorkCountdown
{
    /// <summary>
    /// 设置 → 外观 → 绢本主题：7 张绢样排成一行（照设计稿的 .tgrid），
    /// 短名压在绢面下缘，选中的那张描一圈金线。只负责选 id；保存由 SettingsForm 写进草稿。
    /// </summary>
    public class SilkThemePicker : Control
    {
        public event EventHandler SelectedIdChanged;

        private string selectedId = SilkThemes.DefaultId;
        private int hover = -1;

        public SilkThemePicker()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = UiFont.MakeSerif(8.2f);
            Cursor = Cursors.Hand;
        }

        public string SelectedId
        {
            get { return selectedId; }
            set
            {
                if (!SilkThemes.Known(value)) value = SilkThemes.DefaultId;
                if (value == selectedId) return;
                selectedId = value;
                Invalidate();
            }
        }

        /// <summary>第 i 张绢样的位置：7 等分，间距 / 圆角都跟着控件宽度走（DPI 放大后仍然是一行）。</summary>
        private Rectangle TileAt(int index)
        {
            int n = SilkThemes.All.Length;
            if (n <= 0 || Width <= 0 || Height <= 0) return Rectangle.Empty;
            float k = (float)Width / 456f;                    // 456 = 设计稿里这排绢样的宽
            int gap = Math.Max(3, (int)Math.Round(6 * k));
            int tileW = (Width - gap * (n - 1)) / n;
            int tileH = Height;
            return new Rectangle(index * (tileW + gap), 0, tileW, tileH);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            float k = g.DpiX / 96f;
            using (var f = UiFont.MakeSerif(8f, FontStyle.Regular))
            {
                for (int i = 0; i < SilkThemes.All.Length; i++)
                {
                    var t = SilkThemes.All[i];
                    var r = TileAt(i);
                    if (r.Width <= 0 || r.Height <= 0) break;
                    bool on = t.id == selectedId;
                    SilkSkin.DrawSampleTile(g, r, t, on, t.shortName, f, t.ink, Math.Max(1f, k));
                    if (!on && i == hover)
                    {
                        using (var pen = new Pen(Color.FromArgb(150, t.gold), Math.Max(1f, k)))
                        using (var path = SilkSkin.Round(r, Math.Max(3, (int)Math.Round(r.Height * 0.12f))))
                            g.DrawPath(pen, path);
                    }
                }
            }
            g.SmoothingMode = SmoothingMode.Default;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitTest(e.Location);
            if (hit != hover)
            {
                hover = hit;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hover != -1)
            {
                hover = -1;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int hit = HitTest(e.Location);
            if (hit < 0) return;
            string id = SilkThemes.All[hit].id;
            if (id == selectedId) return;
            selectedId = id;
            Invalidate();
            if (SelectedIdChanged != null) SelectedIdChanged(this, EventArgs.Empty);
        }

        private int HitTest(Point p)
        {
            for (int i = 0; i < SilkThemes.All.Length; i++)
                if (TileAt(i).Contains(p)) return i;
            return -1;
        }
    }

    /// <summary>
    /// 绢本主题卡下面那排四色：主 / 暗 / 浅 / 金，各配一行小字（照设计稿色板卡的排法）。
    /// 只画当前选中的那套，跟着 picker 换。
    /// </summary>
    public class SilkPaletteBar : Control
    {
        private string themeId = SilkThemes.DefaultId;

        public string ThemeId
        {
            get { return themeId; }
            set
            {
                if (!SilkThemes.Known(value)) value = SilkThemes.DefaultId;
                if (value == themeId) return;
                themeId = value;
                Invalidate();
            }
        }

        public SilkPaletteBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            float k = g.DpiX / 96f;
            var t = SilkThemes.Get(themeId);
            if (t == null || Width <= 0) return;
            string[] caps = new string[] { "主色", "暗部", "浅色", "金" };
            Color[] cols = new Color[] { t.main, t.deep, t.pale, t.gold };
            int n = caps.Length;
            float gap = 8 * k;
            int cw = (int)Math.Round((Width - gap * (n - 1)) / n);
            int blockH = Math.Max(10, (int)Math.Round(26 * k));
            for (int i = 0; i < n; i++)
            {
                var box = new Rectangle((int)Math.Round(i * (cw + gap)), 0, cw, blockH);
                using (var path = SilkSkin.Round(box, Math.Max(3, (int)Math.Round(6 * k))))
                {
                    using (var b = new SolidBrush(cols[i])) g.FillPath(b, path);
                    using (var pen = new Pen(Color.FromArgb(70, t.goldD), Math.Max(1f, k))) g.DrawPath(pen, path);
                }
                using (var f = UiFont.MakeSerif(7.6f, FontStyle.Regular))
                using (var b = new SolidBrush(Ui.Muted))
                    g.DrawString(caps[i], f, b, box.X, blockH + (int)Math.Round(3 * k));
                string hex = HexOf(cols[i]);
                using (var f = UiFont.MakeNumber(7.4f, FontStyle.Regular))
                using (var b = new SolidBrush(DimInk()))
                using (var sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Far;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    g.DrawString(hex, f, b,
                        new RectangleF(box.X, blockH + (int)Math.Round(3 * k), box.Width - (int)Math.Round(2 * k), (int)Math.Round(14 * k)), sf);
                }
            }
            g.SmoothingMode = SmoothingMode.Default;
        }

        private static Color DimInk()
        {
            return Color.FromArgb(150, Ui.Dim);
        }

        private static string HexOf(Color c)
        {
            return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
        }
    }
}
