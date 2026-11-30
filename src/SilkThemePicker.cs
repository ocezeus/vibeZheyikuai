using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WorkCountdown
{
    /// <summary>
    /// 设置 → 外观 → 绢本主题：7 张绢样，两行（4 + 3），点一张换一套。
    /// 只负责选 id；真正的保存由 SettingsForm 写进草稿。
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
            Font = new Font("Microsoft YaHei UI", 8.5f);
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

        private Rectangle TileAt(int index)
        {
            int cols = 4;
            int tileW = 108, tileH = 58, gapX = 8, gapY = 20;
            int row = index / cols, col = index % cols;
            return new Rectangle(col * (tileW + gapX), row * (tileH + gapY), tileW, tileH);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            for (int i = 0; i < SilkThemes.All.Length; i++)
            {
                var t = SilkThemes.All[i];
                var r = TileAt(i);
                if (r.Right > Width || r.Bottom > Height) continue;
                bool on = t.id == selectedId;
                SilkSkin.DrawThumb(g, r, t, on, g.DpiX / 96f);
                var label = new Rectangle(r.X, r.Bottom + 2, r.Width, 16);
                TextRenderer.DrawText(g, t.name, Font, label, on ? Ui.Ink : Ui.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPadding
                    | TextFormatFlags.EndEllipsis);
            }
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
            {
                var r = TileAt(i);
                r.Height += 18;
                if (r.Contains(p)) return i;
            }
            return -1;
        }
    }
}
