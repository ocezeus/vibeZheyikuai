using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using WorkCountdown;

// 表情连击 + 卡片外气泡的离屏出图（不进正式测试套件）。
// 用法：NoteFxShot.exe <输出目录>
class NoteFxShot
{
    static BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public;

    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main(string[] args)
    {
        Environment.SetEnvironmentVariable("WC_NO_SAVE", "1");
        Environment.SetEnvironmentVariable("WC_NO_RELAY", "1");
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        string dir = args.Length > 0 ? args[0] : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "visual", "notefx");
        Directory.CreateDirectory(dir);

        var s = new Settings();
        s.lark.enabled = false;
        s.calendarEnabled = false;
        s.ui.theme = "huang-liuli";
        s.note.id = "48372";
        s.note.nickname = "小明";
        s.note.AddContact("62015", "阿哲");
        long now = NoteRelay.Now();
        s.note.Append(new NoteMessage("48372", "62015", "早，今天的评审几点？", now - 300), false);
        s.note.Append(new NoteMessage("62015", "48372", "下午 4 点，会议室 B", now - 240, "", NoteMessage.KindComic, ""), true);
        s.note.Append(new NoteMessage("48372", "62015", "收到，中午看", now - 180), false);

        // 面板：聊天态（带表情条 + 漫画标签）
        using (var p = new NotePanelForm(delegate { return s; }, Themes.Get("midnight"), new Rectangle(840, 90, 420, 282), true, null, null, null, null, null))
        {
            Call(p, "SelectContact", "62015", false);
            Set(p, "heightNow", (float)Get(p, "heightTo"));
            Set(p, "stateAt", Environment.TickCount - 800);
            Set(p, "emojiKind", "heart");
            Set(p, "emojiCount", 3);
            Set(p, "emojiLastAt", Environment.TickCount);
            RenderPanel(p, Path.Combine(dir, "panel-chat.png"));
            Set(p, "emojiCount", 0);
            Call(p, "SetState", Enum.Parse(typeof(NotePanelForm).GetNestedType("PanelState", BindingFlags.NonPublic), "History"), true);
            Set(p, "heightNow", (float)Get(p, "heightTo"));
            Set(p, "stateAt", Environment.TickCount - 1200);
            RenderPanel(p, Path.Combine(dir, "panel-history.png"));
        }

        // 卡片：A/B/C 三种随机连击
        using (var w = new WidgetForm(new SettingsStore(), s))
        {
            Set(w, "scale", 1.5f);
            w.MinimumSize = Size.Empty;
            w.Size = new Size(420, 282);
            Call(w, "Recompute");
            Call(w, "EndGoal", true);
            Call(w, "FinishAnimNow");
            Set(w, "collapsed", false);
            for (int mode = 0; mode < 3; mode++)
            {
                Set(w, "noteComboFrom", "62015");
                Set(w, "noteComboEmoji", "heart");
                Set(w, "noteComboCount", 7);
                Set(w, "noteComboMode", mode);
                Set(w, "noteComboLastHit", Environment.TickCount - 220);
                Call(w, "StartNoteCombo", "62015", "heart");
                Set(w, "noteComboCount", 7);
                Set(w, "noteComboMode", mode);
                Set(w, "noteComboLastHit", Environment.TickCount - 220);
                // 让压暗 / 粒子先走几十帧，出图才是动画中段的真实样子
                for (int i = 0; i < 16; i++) { System.Threading.Thread.Sleep(16); Call(w, "StepNoteCombo"); }
                Set(w, "noteComboLastHit", Environment.TickCount - 220);
                RenderWidget(w, Path.Combine(dir, "card-combo-" + mode + ".png"));
            }
            Call(w, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
        }

        // 气泡：三种挂法各造一个（强制指定挂法，输出和设计稿一一对应）
        string[] kinds = new string[] { "above", "above-left", "left" };
        for (int i = 0; i < kinds.Length; i++)
        {
            var card = new Rectangle(760, 260, 280, 188);
            using (var f = new NoteBubbleForm(s, Themes.Get("midnight"), delegate { return card; }, true,
                "今晚吃火锅！记得点毛肚，七点半楼下见。", "阿哲", "17:43"))
            {
                Set(f, "placement", kinds[i]);
                Call(f, "LayoutFor", card, Rectangle.Empty, false);
                Call(f, "Render");
                var frame = (Bitmap)Get(f, "frame");
                if (frame != null) frame.Save(Path.Combine(dir, "bubble-" + kinds[i] + ".png"), ImageFormat.Png);
                Console.WriteLine("bubble " + kinds[i] + " bounds=" + f.Bounds);
            }
        }

        // 强制左侧挂法 + 贴屏幕上缘的选位
        {
            var card = new Rectangle(760, 260, 280, 188);
            using (var f = new NoteBubbleForm(s, Themes.Get("midnight"), delegate { return card; }, true,
                "今晚吃火锅！记得点毛肚，七点半楼下见。", "阿哲", "17:43"))
            {
                Set(f, "placement", "left");
                Call(f, "LayoutFor", card, Rectangle.Empty, false);
                Call(f, "Render");
                var frame = (Bitmap)Get(f, "frame");
                if (frame != null) frame.Save(Path.Combine(dir, "bubble-left.png"), ImageFormat.Png);
                Console.WriteLine("bubble forced left bounds=" + f.Bounds);
            }
        }
        for (int i = 0; i < 6; i++)
        {
            var card = new Rectangle(760, 2, 280, 188);
            using (var f = new NoteBubbleForm(s, Themes.Get("midnight"), delegate { return card; }, true,
                "贴边测试：卡片在屏幕上缘时，气泡不能跑出去。", "阿哲", "17:43"))
            {
                Console.WriteLine("top-edge try " + i + " placement=" + f.Placement + " bounds=" + f.Bounds);
            }
        }
        Console.WriteLine("ok " + dir);
    }

    static void RenderPanel(NotePanelForm p, string path)
    {
        int w = (int)Get(p, "winWidth");
        int h = (int)(float)Get(p, "heightNow");
        using (var bmp = new Bitmap(w, h))
        {
            bmp.SetResolution(144, 144);
            using (var g = Graphics.FromImage(bmp))
                Call(p, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, w, h)));
            bmp.Save(path, ImageFormat.Png);
        }
        Console.WriteLine("panel " + path + " " + w + "x" + h);
    }

    static void RenderWidget(WidgetForm w, string path)
    {
        using (var bmp = new Bitmap(w.Width, w.Height))
        {
            bmp.SetResolution(144, 144);
            using (var g = Graphics.FromImage(bmp))
                Call(w, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, w.Width, w.Height)));
            bmp.Save(path, ImageFormat.Png);
        }
        Console.WriteLine("card " + path + " " + w.Width + "x" + w.Height);
    }

    static object Call(object o, string name, params object[] args)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
            foreach (var mi in t.GetMethods(F))
                if (mi.Name == name && mi.GetParameters().Length == args.Length)
                    return mi.Invoke(o, args);
        throw new Exception("no method " + name + "/" + args.Length);
    }

    static object Get(object o, string name)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
        {
            var fi = t.GetField(name, F);
            if (fi != null) return fi.GetValue(o);
        }
        throw new Exception("no field " + name);
    }

    static void Set(object o, string name, object value)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
        {
            var fi = t.GetField(name, F);
            if (fi != null) { fi.SetValue(o, value); return; }
        }
        throw new Exception("no field " + name);
    }
}
