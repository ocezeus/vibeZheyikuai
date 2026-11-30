using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using WorkCountdown;

// 绢本皮肤出图：7 套 ×（展开 280×188 + 收起 224×68），1x（scale=2 输出 2x 像素）
class SilkShot
{
    static BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Static;
    static void Set(object o, string n, object v) { o.GetType().GetField(n, F).SetValue(o, v); }
    static object Call(object o, string n, params object[] a) { return o.GetType().GetMethod(n, F).Invoke(o, a); }

    [STAThread]
    static void Main()
    {
        Environment.SetEnvironmentVariable("WC_NO_SAVE", "1");
        Application.EnableVisualStyles();
        var store = new SettingsStore();
        var s = new Settings();
        s.mode = "fixed";
        s.startTime = "09:00";
        s.endTime = "18:00";
        s.workdays = new[] { false, true, true, true, true, true, false };
        s.ui.silk = true;
        s.ui.opacity = 100;
        s.ui.showLunch = true;
        s.Normalize();

        var snap = new AttendanceSnapshot();
        snap.ok = true;
        snap.clockIn = DateTime.Today.AddHours(9).AddMinutes(2);
        snap.fetchedAt = DateTime.Now;

        string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "visual");
        Directory.CreateDirectory(dir);

        int scale = 2;
        int cardW = 280 * scale, cardH = 188 * scale, pillW = 224 * scale, pillH = 68 * scale;
        int gap = 24, pad = 24, rowH = cardH + 42;

        using (var form = new WidgetForm(store, s))
        {
            Set(form, "scale", (float)scale);
            Set(form, "snapshot", snap);
            form.MinimumSize = Size.Empty;
            int h = (int)form.GetType().GetProperty("ExpandedH", F).GetValue(form, null);

            using (var canvas = new Bitmap(pad * 2 + cardW + gap + pillW, pad + rowH * SilkThemes.All.Length + 8))
            {
                canvas.SetResolution(96 * scale, 96 * scale);
                using (var g = Graphics.FromImage(canvas))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    using (var bg = new SolidBrush(Color.FromArgb(236, 228, 214))) g.FillRectangle(bg, 0, 0, canvas.Width, canvas.Height);
                    int y = pad;
                    foreach (var t in SilkThemes.All)
                    {
                        s.ui.silkTheme = t.id;
                        Set(form, "collapsed", false);
                        form.Size = new Size(cardW, h);
                        Call(form, "Recompute");
                        using (var card = Shot(form, cardW, h)) g.DrawImage(card, pad, y);
                        using (var ink = new SolidBrush(Color.FromArgb(70, 52, 38)))
                            g.DrawString(t.name + (t.lightText ? " · 浅字" : " · 深字"), UiFont.Make(9f, FontStyle.Regular), ink, pad, y + cardH + 6);

                        Set(form, "collapsed", true);
                        form.Size = new Size(pillW, pillH);
                        Call(form, "Recompute");
                        using (var pill = Shot(form, pillW, pillH)) g.DrawImage(pill, pad + cardW + gap, y);
                        y += rowH;
                    }
                }
                canvas.Save(Path.Combine(dir, "silk-cards.png"));
            }
            Console.WriteLine("ok");
        }
    }

    static Bitmap Shot(WidgetForm form, int w, int h)
    {
        var bmp = new Bitmap(w, h);
        bmp.SetResolution(192, 192);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, w, h)));
        }
        return bmp;
    }
}
