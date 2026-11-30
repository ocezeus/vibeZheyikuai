using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using WorkCountdown;

// 绢本右键胶囊：收起时的 6 颗胶囊 + 长开的「修改主题」（7 张绢样）。
// 用法：SilkBubbleShot.exe [zhusha] [qingjin] ...
class SilkBubbleShot
{
    static BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Static;

    [STAThread]
    static void Main(string[] args)
    {
        Environment.SetEnvironmentVariable("WC_NO_SAVE", "1");
        Application.EnableVisualStyles();
        string[] themes = args != null && args.Length > 0 ? args : new string[] { "zhusha", "qingjin" };
        string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "visual");
        Directory.CreateDirectory(dir);
        foreach (string theme in themes)
        {
            Shot(dir, theme, false);
            Shot(dir, theme, true);
        }
        Console.WriteLine("ok");
    }

    static void Shot(string dir, string theme, bool expanded)
    {
        var s = new Settings();
        s.lark.enabled = false;
        s.calendarEnabled = false;
        s.ui.silk = true;
        s.ui.silkTheme = theme;
        s.ui.alwaysOnTop = false;
        s.Normalize();
        var card = new Rectangle(40, 300, 336, 102);
        using (var m = new BubbleMenuForm(s, null, card, false, null, null, null, null, null))
        {
            Set(m, "openedAt", Environment.TickCount - 5000);
            if (expanded)
            {
                Call(m, "OpenItem", 1);
                int extra = (int)Call(m, "S", (float)BubbleMenuForm.ExtraHDip(BubbleAction.Theme));
                Set(m, "animating", false);
                Set(m, "openExtra", (double)extra);
                Set(m, "openTo", (double)extra);
                Call(m, "LayoutWindow");
            }
            int pad = 40;
            using (var bmp = new Bitmap(m.Width + pad * 2, m.Height + pad * 2, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    using (var br = new LinearGradientBrush(new Rectangle(0, 0, bmp.Width, bmp.Height),
                        Color.FromArgb(242, 235, 222), Color.FromArgb(224, 212, 194), 120f))
                        g.FillRectangle(br, new Rectangle(0, 0, bmp.Width, bmp.Height));
                    g.TranslateTransform(pad, pad);
                    Call(m, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, m.Width, m.Height)));
                }
                bmp.Save(Path.Combine(dir, "silk-bubble-" + (expanded ? "theme-" : "column-") + theme + ".png"), ImageFormat.Png);
                Console.WriteLine("ok " + theme + " " + (expanded ? "theme" : "column") + " " + bmp.Width + "x" + bmp.Height);
            }
            m.CloseMenu();
        }
    }

    static void Set(object o, string name, object v)
    {
        o.GetType().GetField(name, F).SetValue(o, v);
    }

    static object Call(object o, string name, params object[] a)
    {
        var m = o.GetType().GetMethod(name, F);
        if (m == null) throw new Exception("no method " + name);
        return m.Invoke(o, a);
    }
}
