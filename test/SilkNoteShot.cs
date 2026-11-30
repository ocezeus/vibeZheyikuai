using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using WorkCountdown;

// 绢本小纸条出图：抽屉（群聊 / 1:1）+ 双栏 + 历史，看对齐、间距和名字色块。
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

        Montage(dir, "silk-note.png", new[] { "zhusha", "qingjin" }, false, "Chat", false);
        Montage(dir, "silk-note-columns.png", new[] { "zhusha", "kongque" }, true, "Chat", false);
        Montage(dir, "silk-note-history.png", new[] { "zhusha", "qingjin" }, false, "History", false);
        Montage(dir, "silk-note-contacts.png", new[] { "zhusha", "hupo" }, false, "Contacts", true);
        Montage(dir, "silk-note-add.png", new[] { "zhusha", "qingjin" }, false, "Add", false);
        Console.WriteLine("ok");
    }

    static void Montage(string dir, string file, string[] themes, bool columns, string stateName, bool many)
    {
        int w = columns ? 470 : 392;
        int rows = many ? 2 : 1;
        int h = stateName == "History" ? (columns ? 512 : 476)
            : stateName == "Contacts" ? (columns ? 298 : 124 + (rows - 1) * 34)
            : (columns ? 298 : 282);
        using (var canvas = new Bitmap(w * themes.Length + 12 * (themes.Length + 1), h + 24))
        {
            using (var g = Graphics.FromImage(canvas))
            {
                g.Clear(Color.FromArgb(236, 228, 214));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                int x = 12;
                foreach (string theme in themes)
                {
                    var s = BuildSettings(theme, columns, many);
                    using (var p = new NotePanelForm(s, null, new Rectangle(0, 0, 420, h), true,
                               null, null, null, null, null))
                    {
                        int ww = (int)Get(p, "winWidth");
                        int hh = (int)Math.Round((double)h * ww / w);
                        if (stateName != "Contacts" && stateName != "Add")
                            Set(p, "selectedId", columns ? "XMPT1" : "62015");
                        var st = Enum.Parse(p.GetType().GetNestedType("PanelState", BindingFlags.NonPublic), stateName);
                        Call(p, "SetState", st, stateName == "History");
                        Set(p, "heightAnimating", false);
                        Set(p, "heightNow", (float)hh);
                        Set(p, "heightTo", (float)hh);
                        Set(p, "stateAt", Environment.TickCount - 2000);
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
            canvas.Save(Path.Combine(dir, file));
        }
    }

    static Settings BuildSettings(string theme, bool columns, bool many)
    {
        var s = new Settings();
        s.lark.enabled = false;
        s.calendarEnabled = false;
        s.note.id = "48372";
        s.note.nickname = "小明";
        s.note.style = columns ? "columns" : "drawer";
        s.ui.silk = true;
        s.ui.silkTheme = theme;
        // 1:1
        s.note.AddContact("62015", "阿哲");
        s.note.Append(new NoteMessage("62015", "48372", "晚上的评审推迟到 8 点", Now(-420)), true);
        s.note.Append(new NoteMessage("48372", "62015", "收到，我改完就过去", Now(-360)), false);
        // 对话码房间
        s.note.AddConversation("XMPT1", "项目群");
        s.note.Append(new NoteMessage("93183", "XMPT1", "我下午补一页数据", Now(-300), "小满"), true);
        s.note.Append(new NoteMessage("48372", "XMPT1", "好，我先看下前两页", Now(-240)), false);
        s.note.Append(new NoteMessage("10825", "XMPT1", "周五那版也一起带上", Now(-120), "阿哲"), true);
        if (many)
        {
            s.note.AddContact("11223", "老周");
            s.note.AddContact("33445", "小满");
            s.note.AddContact("55667", "");
            s.note.AddContact("77889", "老王");
        }
        return s;
    }

    static long Now(int secondsAgo)
    {
        return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds + secondsAgo;
    }
}
