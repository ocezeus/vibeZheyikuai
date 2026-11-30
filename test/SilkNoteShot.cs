using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using WorkCountdown;

class SilkNoteShot
{
    static BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static object Get(object o, string n) { return o.GetType().GetField(n, F).GetValue(o); }
    static void Set(object o, string n, object v) { o.GetType().GetField(n, F).SetValue(o, v); }
    static object Call(object o, string n, params object[] a)
    {
        foreach (var m in o.GetType().GetMethods(F))
            if (m.Name == n && m.GetParameters().Length == (a == null ? 0 : a.Length)) return m.Invoke(o, a);
        throw new MissingMethodException(o.GetType().Name + "." + n);
    }

    [STAThread]
    static void Main()
    {
        Environment.SetEnvironmentVariable("WC_NO_SAVE", "1");
        Environment.SetEnvironmentVariable("WC_NO_RELAY", "1");
        Application.EnableVisualStyles();
        string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "visual");
        Directory.CreateDirectory(dir);

        int w = 392, h = 282;   // 逻辑尺寸；真实像素按 DPI 算
        using (var canvas = new Bitmap(w * 2 + 36, h + 24))
        {
            using (var g = Graphics.FromImage(canvas))
            {
                g.Clear(Color.FromArgb(236, 228, 214));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                int x = 12;
                foreach (string theme in new[] { "zhusha", "qingjin" })
                {
                    var s = new Settings();
                    s.lark.enabled = false;
                    s.calendarEnabled = false;
                    s.note.id = "48372";
                    s.note.nickname = "小明";
                    s.ui.silk = true;
                    s.ui.silkTheme = theme;
                    s.note.AddContact("11111", "项目群");
                    s.note.Append(new NoteMessage("48372", "11111", "收到，我先看下", Now(-300)), false);
                    s.note.Append(new NoteMessage("11111", "48372", "小满：我下午补一页数据", Now(-200)), true);
                    s.note.Append(new NoteMessage("11111", "48372", "小满：周五那版也一起带上", Now(-100)), true);

                    using (var p = new NotePanelForm(s, null, new Rectangle(0, 0, 420, h), true,
                               null, null, null, null, null))
                    {
                        int ww = (int)Get(p, "winWidth");
                        int hh = (int)Math.Round(282.0 * ww / 392.0);
                        Set(p, "selectedId", "11111");
                        var st = Enum.Parse(p.GetType().GetNestedType("PanelState", BindingFlags.NonPublic), "Chat");
                        Call(p, "SetState", st, false);
                        Set(p, "heightAnimating", false);
                        Set(p, "heightNow", (float)hh);
                        Set(p, "heightTo", (float)hh);
                        p.SetBounds(0, 0, ww, hh);
                        Call(p, "BuildHits");
                        using (var bmp = new Bitmap(ww, hh))
                        {
                            using (var bg = Graphics.FromImage(bmp))
                            {
                                bg.Clear(Color.Transparent);
                                Call(p, "OnPaint", new PaintEventArgs(bg, new Rectangle(0, 0, ww, hh)));
                            }
                            g.DrawImage(bmp, x, 12, w, h);
                            x += w + 12;
                        }
                    }
                }
            }
            canvas.Save(Path.Combine(dir, "silk-note.png"));
        }
        Console.WriteLine("ok");
    }

    static long Now(int secondsAgo)
    {
        return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds + secondsAgo;
    }
}
