using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using WorkCountdown;

// 表情连击 / 漫画气泡的帧率实测（不进正式测试套件）。
// 用法：NoteFxPerf.exe [帧数]
// 输出：连击整帧（OnPaint）与推屏（PushFrame）的单帧耗时 → 折算 fps。
class NoteFxPerf
{
    static BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public;

    [STAThread]
    static void Main(string[] args)
    {
        Environment.SetEnvironmentVariable("WC_NO_SAVE", "1");
        Environment.SetEnvironmentVariable("WC_NO_RELAY", "1");
        Application.EnableVisualStyles();
        int frames = args.Length > 0 ? int.Parse(args[0]) : 120;

        var s = new Settings();
        s.lark.enabled = false;
        s.calendarEnabled = false;
        s.ui.theme = "huang-liuli";
        s.note.id = "48372";

        using (var w = new WidgetForm(new SettingsStore(), s))
        {
            Set(w, "scale", 1.5f);
            w.MinimumSize = Size.Empty;
            w.Size = new Size(420, 282);
            Call(w, "Recompute");
            Call(w, "FinishAnimNow");
            Set(w, "collapsed", false);

            // 连击进行中（B2，×7，命中后 220ms）
            Set(w, "noteComboFrom", "62015");
            Set(w, "noteComboEmoji", "heart");
            Set(w, "noteComboCount", 7);
            Set(w, "noteComboMode", 1);
            Set(w, "noteComboLastHit", Environment.TickCount - 220);
            Call(w, "StartNoteCombo", "62015", "heart");
            Set(w, "noteComboCount", 7);
            Set(w, "noteComboMode", 1);
            Set(w, "noteComboLastHit", Environment.TickCount - 220);

            var paint = w.GetType().GetMethod("OnPaint", F);
            using (var g = Graphics.FromHwnd(w.Handle))
            {
                for (int i = 0; i < 10; i++) paint.Invoke(w, new object[] { new PaintEventArgs(g, new Rectangle(0, 0, w.Width, w.Height)) });
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < frames; i++)
                {
                    Set(w, "noteComboLastHit", Environment.TickCount - 220);
                    paint.Invoke(w, new object[] { new PaintEventArgs(g, new Rectangle(0, 0, w.Width, w.Height)) });
                }
                sw.Stop();
                double ms = sw.Elapsed.TotalMilliseconds / frames;
                Console.WriteLine("paint   " + ms.ToString("0.00") + " ms/frame -> " + (1000.0 / ms).ToString("0.0") + " fps");
            }

            var push = w.GetType().GetMethod("PushFrame", BindingFlags.Instance | BindingFlags.NonPublic);
            Call(w, "FinishAnimNow");
            for (int i = 0; i < 5; i++) push.Invoke(w, null);
            var sw2 = Stopwatch.StartNew();
            for (int i = 0; i < frames; i++) push.Invoke(w, null);
            sw2.Stop();
            double ms2 = sw2.Elapsed.TotalMilliseconds / frames;
            Console.WriteLine("push    " + ms2.ToString("0.00") + " ms/frame -> " + (1000.0 / ms2).ToString("0.0") + " fps");

            // 普通卡片（无连击）作对照
            Set(w, "noteComboCount", 0);
            Set(w, "noteComboEmoji", "");
            using (var g = Graphics.FromHwnd(w.Handle))
            {
                for (int i = 0; i < 5; i++) paint.Invoke(w, new object[] { new PaintEventArgs(g, new Rectangle(0, 0, w.Width, w.Height)) });
                var sw3 = Stopwatch.StartNew();
                for (int i = 0; i < frames; i++)
                    paint.Invoke(w, new object[] { new PaintEventArgs(g, new Rectangle(0, 0, w.Width, w.Height)) });
                sw3.Stop();
                double ms3 = sw3.Elapsed.TotalMilliseconds / frames;
                Console.WriteLine("idle    " + ms3.ToString("0.00") + " ms/frame -> " + (1000.0 / ms3).ToString("0.0") + " fps");
            }

            Call(w, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
        }

        // 气泡：入场 170ms 内的整帧耗时
        var s2 = new Settings();
        s2.lark.enabled = false;
        s2.calendarEnabled = false;
        s2.ui.theme = "huang-liuli";
        using (var f = new NoteBubbleForm(s2, Themes.Get("huang-liuli"), delegate { return new Rectangle(760, 260, 280, 188); },
            true, "今晚吃火锅！记得点毛肚，七点半楼下见。", "阿哲", "17:43"))
        {
            var render = f.GetType().GetMethod("Render", F);
            for (int i = 0; i < 5; i++) render.Invoke(f, null);
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < 60; i++) render.Invoke(f, null);
            sw.Stop();
            double ms = sw.Elapsed.TotalMilliseconds / 60;
            Console.WriteLine("bubble  " + ms.ToString("0.00") + " ms/frame -> " + (1000.0 / ms).ToString("0.0") + " fps");
        }
        Console.WriteLine("ok");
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
