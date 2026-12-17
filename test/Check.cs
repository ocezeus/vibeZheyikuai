using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using WorkCountdown;

// 独立验收：主题色卡占比、浅色主题提醒动画不留亮边、休息提醒触发、日程快捷时间。
class Check
{
    static BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public;
    static int pass, fail;

    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr after,
        int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);
    static readonly IntPtr HwndTopMost = new IntPtr(-1);
    static readonly IntPtr HwndNotTopMost = new IntPtr(-2);
    const int GwlExStyle = -20;
    const int WsExTopMost = 0x8;
    const uint SwpNoMoveNoSizeNoActivate = 0x1 | 0x2 | 0x10 | 0x200;

    static void Ok(string name, bool cond, string detail)
    {
        if (cond) { pass++; Console.WriteLine("PASS  " + name + "  " + detail); }
        else { fail++; Console.WriteLine("FAIL  " + name + "  " + detail); }
    }

    /// <summary>会自己画文字 / 接受输入、参与「不许重叠」体检的控件。</summary>
    static bool Textual(Control c)
    {
        return c is Label || c is CheckBox || c is RadioButton || c is Button
            || c is ComboBox || c is TextBox || c is NumericUpDown || c is ListBox
            || c is CheckedListBox || c is DateTimePicker;
    }

    static string Name(Control c)
    {
        string t = (c.Text ?? "").Replace("\r", " ").Replace("\n", " ");
        if (t.Length > 16) t = t.Substring(0, 16) + "…";
        return c.GetType().Name + "[" + t + "]";
    }

    static string Short(string s)
    {
        s = (s ?? "").Replace("\r", " ").Replace("\n", " ");
        return s.Length > 24 ? s.Substring(0, 24) + "…" : s;
    }

    static object Call(object o, string name, params object[] args)
    {
        MethodInfo found = null;
        foreach (var mi in o.GetType().GetMethods(F))
        {
            if (mi.Name != name) continue;
            if (mi.GetParameters().Length != args.Length) continue;
            found = mi;
            break;
        }
        if (found == null) throw new Exception("no method " + name + "/" + args.Length);
        return found.Invoke(o, args);
    }

    static void CollectQuickChips(Control root, System.Collections.Generic.List<Button> into)
    {
        foreach (Control c in root.Controls)
        {
            var b = c as Button;
            if (b != null && b.Tag is int) into.Add(b);
            if (c.Controls.Count > 0) CollectQuickChips(c, into);
        }
    }

    static void Set(object o, string name, object value)
    {
        var f = o.GetType().GetField(name, F);
        if (f == null) throw new Exception("no field " + name);
        f.SetValue(o, value);
    }

    static object Get(object o, string name)
    {
        var f = o.GetType().GetField(name, F);
        if (f == null) throw new Exception("no field " + name);
        return f.GetValue(o);
    }

    /// <summary>把主题目录指到新的空临时目录并重扫：注册表回到内置 39 套，测试不受本机用户主题影响。</summary>
    static void IsolateThemes()
    {
        string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wc-check-themes-" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(root);
        ThemeFiles.Configure(root);
        Themes.Reload();
    }

    static TextBox FindTextBox(Control root)
    {
        if (root == null) return null;
        foreach (Control c in root.Controls)
        {
            var tb = c as TextBox;
            if (tb != null) return tb;
            var inner = FindTextBox(c);
            if (inner != null) return inner;
        }
        return null;
    }

    /// <summary>把面板离屏画到 bitmap（和 NoteShot 一样直接调 OnPaint），用于像素级验收。</summary>
    static Bitmap RenderPanel(NotePanelForm p)
    {
        int w = (int)Get(p, "winWidth");
        int h = (int)(float)Get(p, "heightNow");
        var bmp = new Bitmap(Math.Max(1, w), Math.Max(1, h));
        bmp.SetResolution(144, 144);
        using (var g = Graphics.FromImage(bmp))
            Call(p, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, bmp.Width, bmp.Height)));
        return bmp;
    }

    /// <summary>把任意分层窗（卡片 / 气泡）离屏画到 bitmap。</summary>
    static Bitmap RenderForm(Form form, int w, int h)
    {
        var bmp = new Bitmap(Math.Max(1, w), Math.Max(1, h));
        bmp.SetResolution(144, 144);
        using (var g = Graphics.FromImage(bmp))
            Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, bmp.Width, bmp.Height)));
        return bmp;
    }

    /// <summary>两张同尺寸图里「明显不一样」的像素占比（庆祝层有没有真的画上去）。</summary>
    static double PixelDiff(Bitmap a, Bitmap b)
    {
        if (a == null || b == null || a.Width != b.Width || a.Height != b.Height) return 0;
        int diff = 0, total = 0;
        for (int y = 0; y < a.Height; y += 2)
            for (int x = 0; x < a.Width; x += 2)
            {
                total++;
                Color p = a.GetPixel(x, y), q = b.GetPixel(x, y);
                if (Math.Abs(p.R - q.R) + Math.Abs(p.G - q.G) + Math.Abs(p.B - q.B) > 18) diff++;
            }
        return total == 0 ? 0 : diff / (double)total;
    }

    /// <summary>位图指纹：同一套绘制应该稳定，不同版本不应该撞。</summary>
    static long BitmapSum(Bitmap b)
    {
        long sum = 0;
        for (int y = 0; y < b.Height; y += 3)
            for (int x = 0; x < b.Width; x += 3)
            {
                Color c = b.GetPixel(x, y);
                long v = (c.R << 16) | (c.G << 8) | c.B;
                sum += v * ((x * 31 + y * 17) % 97 + 1);
            }
        return sum;
    }

    /// <summary>矩形里的平均颜色（皮肤底色像素级验收用）。</summary>
    static Color AverageColor(Bitmap bmp, Rectangle r)
    {
        long rr = 0, gg = 0, bb = 0;
        int n = 0;
        int top = Math.Max(0, r.Top), bottom = Math.Min(bmp.Height, r.Bottom);
        int left = Math.Max(0, r.Left), right = Math.Min(bmp.Width, r.Right);
        for (int y = top; y < bottom; y++)
            for (int x = left; x < right; x++)
            {
                Color c = bmp.GetPixel(x, y);
                rr += c.R; gg += c.G; bb += c.B; n++;
            }
        if (n == 0) return Color.Empty;
        return Color.FromArgb((int)(rr / n), (int)(gg / n), (int)(bb / n));
    }

    /// <summary>
    /// 控件「期望可见」状态：设置窗在验收里不 Show，Control.Visible 会因为父窗不可见恒为 false，
    /// 所以直接读 Control 内部 state 位（0x02 = Visible）判断 Visible 属性有没有被设成 true。
    /// </summary>
    static bool DesiredVisible(Control c)
    {
        var mi = typeof(Control).GetMethod("GetState", BindingFlags.Instance | BindingFlags.NonPublic);
        return mi != null && (bool)mi.Invoke(c, new object[] { 2 });
    }

    /// <summary>
    /// 统计矩形里的「硬不透明」（a ≥ 250）和「半透明」（120 ≤ a &lt; 250）像素数：
    /// 实心背景整块是 255，磨砂玻璃（Frost）底色是半透明，用来判断背景风格真的走了不同的绘制。
    /// </summary>
    static void AlphaSpread(Bitmap bmp, Rectangle r, out int soft, out int hard)
    {
        soft = hard = 0;
        int top = Math.Max(0, r.Top), bottom = Math.Min(bmp.Height, r.Bottom);
        int left = Math.Max(0, r.Left), right = Math.Min(bmp.Width, r.Right);
        for (int y = top; y < bottom; y++)
            for (int x = left; x < right; x++)
            {
                int a = bmp.GetPixel(x, y).A;
                if (a >= 250) hard++;
                else if (a >= 120) soft++;
            }
    }

    static int Brightness(Color c) { return Math.Max(c.R, Math.Max(c.G, c.B)); }

    static int Distance(Color a, Color b)
    {
        int dr = a.R - b.R, dg = a.G - b.G, db = a.B - b.B;
        return (int)Math.Sqrt(dr * dr + dg * dg + db * db);
    }

    static string fmt(Color c) { return c.R + "," + c.G + "," + c.B; }

    static double RelLum(Color c)
    {
        double[] v = new double[] { c.R / 255.0, c.G / 255.0, c.B / 255.0 };
        for (int i = 0; i < 3; i++)
            v[i] = v[i] <= 0.03928 ? v[i] / 12.92 : Math.Pow((v[i] + 0.055) / 1.055, 2.4);
        return 0.2126 * v[0] + 0.7152 * v[1] + 0.0722 * v[2];
    }

    static double Contrast(Color a, Color b)
    {
        double la = RelLum(a), lb = RelLum(b);
        double hi = Math.Max(la, lb), lo = Math.Min(la, lb);
        return (hi + 0.05) / (lo + 0.05);
    }

    [STAThread]
    static int Main()
    {
        // 探针只读配置，绝不回写用户自己的设置
        Environment.SetEnvironmentVariable("WC_NO_SAVE", "1");
        Environment.SetEnvironmentVariable("WC_NO_RELAY", "1");
        try
        {
            return RunAll();
        }
        catch (Exception ex)
        {
            Console.WriteLine("EXCEPTION: " + ex.GetType().FullName);
            Console.WriteLine(ex.Message);
            Console.WriteLine(ex.StackTrace);
            return 99;
        }
    }

    static int RunAll()
    {
        Application.EnableVisualStyles();

        // 测试隔离：主题注册表从内置 39 套开始，绝不读用户 %APPDATA%\WorkCountdown\themes 里的自建主题。
        // （v5.0.0 起用户主题是文件；跑验收的机器上如果已经有自建主题，色卡/滚动/条数断言会被污染）
        IsolateThemes();

        // ---- 1. 主题色卡：底色为主，高亮色只占一条 ----
        {
            var picker = new ThemePicker();
            picker.Size = new Size(456, 104);
            picker.SelectedId = "";
            picker.CreateControl();
            int bad = 0;
            double minShare = 1, maxShare = 0;
            using (var bmp = new Bitmap(picker.Width, picker.Height))
            {
                picker.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                for (int i = 0; i < Themes.All.Length; i++)
                {
                    var t = Themes.All[i];
                    var r = (Rectangle)Call(picker, "ChipRect", i);
                    int accent = 0, total = 0;
                    for (int y = r.Top + 1; y < r.Bottom - 1; y++)
                        for (int x = r.Left + 1; x < r.Right - 1; x++)
                        {
                            Color c = bmp.GetPixel(x, y);
                            total++;
                            if (Math.Abs(c.R - t.accent.R) < 30 && Math.Abs(c.G - t.accent.G) < 30 && Math.Abs(c.B - t.accent.B) < 30)
                                accent++;
                        }
                    if (total == 0) continue;
                    double share = (double)accent / total;
                    if (share < minShare) minShare = share;
                    if (share > maxShare) maxShare = share;
                    if (share < 0.08 || share > 0.42)
                    {
                        bad++;
                        Ok("色卡占比 " + t.name, false, (share * 100).ToString("0.0") + "%");
                    }
                }
            }
            picker.Dispose();
            Ok("主题色卡占比", bad == 0,
                "39 套高亮色占比 " + (minShare * 100).ToString("0") + "%~" + (maxShare * 100).ToString("0") + "%（底色为主）");
        }

        // ---- 2. 浅色主题提醒动画不留亮边 ----
        foreach (string themeId in new string[] { "midnight", "lv-kongque", "ivory" })
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.ui.edge = "free";
            s.ui.reminderEffect = "none";   // 取色断言只看色块本身，不要氛围层
            s.ui.theme = themeId;
            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                Set(form, "scale", 1.5f);
                Set(form, "collapsed", false);
                form.MinimumSize = Size.Empty;
                form.Size = new Size(420, 315);
                Call(form, "Recompute");
                var t = Themes.Get(themeId);
                Set(form, "remindEvent", new ReminderEvent
                {
                    title = "长标题占位：产品需求评审与下一阶段排期",
                    detail = "确认交互方案",
                    place = "12F · 会议室 A",
                    start = Reminders.FormatStart(DateTime.Now.AddMinutes(5)),
                    end = Reminders.FormatStart(DateTime.Now.AddMinutes(35)),
                    source = "local"
                });
                Set(form, "reminding", true);
                Set(form, "remindAt", DateTime.Now.AddMilliseconds(-2000));   // 完全覆盖的停留段
                using (var bmp = new Bitmap(420, 315))
                {
                    bmp.SetResolution(144, 144);
                    using (var g = Graphics.FromImage(bmp))
                        Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 315)));

                    bool light = Brightness(t.bgBottom) > 200;
                    // 整个卡片都是提醒的色块：边上不该露出任何卡片底色。
                    // 日程提醒跟主题走，所以这里比对「这套主题折算出的两层色」，而不是死看深浅。
                    Color expectA, expectB, expectInk;
                    ReminderStyles.Resolve(ReminderStyles.Follow, t, out expectA, out expectB, out expectInk);
                    Color rightEdge = bmp.GetPixel(419, 150);
                    Color bottomEdge = bmp.GetPixel(210, 313);
                    Color inner = bmp.GetPixel(300, 150);
                    bool covered = (Distance(rightEdge, expectA) <= 10 || Distance(rightEdge, expectB) <= 10)
                        && (Distance(bottomEdge, expectA) <= 10 || Distance(bottomEdge, expectB) <= 10)
                        && (Distance(inner, expectA) <= 10 || Distance(inner, expectB) <= 10);
                    Ok("提醒覆盖 " + themeId + (light ? "(浅色)" : "(深色)"), covered,
                        "右边=" + rightEdge.R + "," + rightEdge.G + "," + rightEdge.B
                        + " 下边=" + bottomEdge.R + "," + bottomEdge.G + "," + bottomEdge.B
                        + " 期望=" + expectA.R + "," + expectA.G + "," + expectA.B
                        + " / " + expectB.R + "," + expectB.G + "," + expectB.B);
                }
                Set(form, "reminding", false);
                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }
        }

        // ---- 3. 午休 / 晚休到点触发提醒动画 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.ui.edge = "free";
            s.ui.reminderEffect = "none";   // 取色断言只看色块本身，不要氛围层
            s.mode = "fixed";
            s.startTime = "09:00";
            s.endTime = "18:00";
            s.workdays = new bool[] { true, true, true, true, true, true, true };
            s.exceptions = new System.Collections.Generic.List<HolidayEntry>();
            s.lunchStart = "11:50";
            s.lunchEnd = "13:30";
            s.eveningEnabled = true;
            s.eveningStart = "18:00";
            s.eveningEnd = "18:45";
            s.breakNotify = true;
            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                Set(form, "status", null);     // 这一节只验固定日程，别让下班常驻状态参与
                Set(form, "reminding", false);
                object moved = Call(form, "AdvanceReminders", DateTime.Today.AddHours(11).AddMinutes(50).AddSeconds(20));
                var ev = (ReminderEvent)Get(form, "remindEvent");
                Ok("午休开始触发", (bool)moved && ev != null && ev.title == "午休时间到" && ev.source == "break",
                    "title=" + (ev == null ? "null" : ev.title) + " source=" + (ev == null ? "" : ev.source));

                Set(form, "reminding", false);
                object again = Call(form, "AdvanceReminders", DateTime.Today.AddHours(11).AddMinutes(50).AddSeconds(40));
                Ok("同一天不重复响", !(bool)again, "再次检查 => " + again);

                Set(form, "reminding", false);
                object early = Call(form, "AdvanceReminders", DateTime.Today.AddHours(11).AddMinutes(49));
                Ok("未到点不响", !(bool)early, "11:49 => " + early);

                Set(form, "reminding", false);
                object lunchEnd = Call(form, "AdvanceReminders", DateTime.Today.AddHours(13).AddMinutes(30));
                var evEnd = (ReminderEvent)Get(form, "remindEvent");
                Ok("午休结束触发", (bool)lunchEnd && evEnd != null && evEnd.title == "午休结束",
                    "title=" + (evEnd == null ? "null" : evEnd.title));

                Set(form, "reminding", false);
                object evening = Call(form, "AdvanceReminders", DateTime.Today.AddHours(18));
                var evEve = (ReminderEvent)Get(form, "remindEvent");
                Ok("晚休开始触发", (bool)evening && evEve != null && evEve.title == "晚休时间到",
                    "title=" + (evEve == null ? "null" : evEve.title));

                // 关掉晚休后不应再响（现在真相在固定日程里）
                s.eveningEnabled = false;
                s.ScheduleOf("evening").enabled = false;
                Set(form, "settings", s);
                Set(form, "reminding", false);
                object noEvening = Call(form, "AdvanceReminders", DateTime.Today.AddHours(18).AddMinutes(45));
                Ok("关掉晚休后不响", !(bool)noEvening, "18:45 => " + noEvening);

                // 自己加的固定日程（非午休/晚休）也要能响，并且用这条自己的名字和颜色
                var extra = FixedSchedule.Make("my-standup", "custom", "站会", "10:30", "", "lan-yuming");
                extra.repeat = "daily";
                extra.styleId = "zi-jiegeng";
                s.schedules.Add(extra);
                Set(form, "settings", s);
                Set(form, "reminding", false);
                Set(form, "remindEvent", null);
                object custom = Call(form, "AdvanceReminders", DateTime.Today.AddHours(10).AddMinutes(30).AddSeconds(5));
                var evCustom = (ReminderEvent)Get(form, "remindEvent");
                Ok("自建固定日程也会响", (bool)custom && evCustom != null && evCustom.title == "站会时间到"
                    && evCustom.source == "break" && evCustom.id.StartsWith("fix:my-standup"),
                    "title=" + (evCustom == null ? "null" : evCustom.title) + " id=" + (evCustom == null ? "-" : evCustom.id));
                var schedOf = (FixedSchedule)Call(form, "FixedOf", evCustom);
                Ok("提醒带的是这条日程的配色", schedOf != null && schedOf.styleId == "zi-jiegeng",
                    schedOf == null ? "找不到日程" : schedOf.styleId);

                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }
        }

        // ---- 3b. 特征测试：同刻多事项、普通日程打断下班提醒、全屏/卡片关闭路径 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.ui.edge = "free";
            s.ui.reminderEffect = "none";
            s.ui.reducedMotion = true;
            s.Normalize();
            foreach (var f in s.schedules) if (!f.IsOffWork) { f.enabled = false; f.notify = false; }
            DateTime now = DateTime.Now;
            var a = new ReminderEvent();
            a.id = "local:same-a"; a.source = "local"; a.title = "同刻事项 A";
            a.start = Reminders.FormatStart(now.AddMinutes(-2));
            a.end = Reminders.FormatStart(now.AddMinutes(20));
            var b = new ReminderEvent();
            b.id = "local:same-b"; b.source = "local"; b.title = "同刻事项 B";
            b.start = a.start; b.end = a.end;
            s.events.Add(a);
            s.events.Add(b);
            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                Call(form, "AdvanceReminders", DateTime.Now);
                var first = (ReminderEvent)Get(form, "remindEvent");
                Call(form, "AdvanceReminders", DateTime.Now);
                var second = (ReminderEvent)Get(form, "remindEvent");
                bool distinct = first != null && second != null && first.title != second.title
                    && (first.title == "同刻事项 A" || first.title == "同刻事项 B")
                    && (second.title == "同刻事项 A" || second.title == "同刻事项 B");
                Ok("同刻多事项：每 tick 只起一条，两条各起一次", distinct,
                    (first == null ? "-" : first.title) + " / " + (second == null ? "-" : second.title));
                Call(form, "AdvanceReminders", DateTime.Now);
                var third = (ReminderEvent)Get(form, "remindEvent");
                Ok("同刻多事项：重复推进不重复产生", third != null && third.title == second.title,
                    third == null ? "null" : third.title);

                // 常驻下班提醒被普通日程打断后，日程收起要能恢复
                Call(form, "EndReminder");
                var st = (CardStatus)Get(form, "status");
                if (st != null)
                {
                    st.offAlert = true;
                    st.targetIso = now.Date.ToString("yyyy-MM-dd") + "T20:04";
                    Call(form, "AdvanceReminders", DateTime.Now);
                    var firstAlert = (ReminderEvent)Get(form, "remindEvent");
                    bool alertOn = (bool)Get(form, "reminding") && firstAlert != null && firstAlert.source == "alert";
                    var meet = new ReminderEvent();
                    meet.id = "local:interrupt"; meet.source = "local"; meet.title = "插进来的会";
                    meet.start = Reminders.FormatStart(now.AddMinutes(-1));
                    meet.end = Reminders.FormatStart(now.AddMinutes(30));
                    Call(form, "StartReminder", meet);
                    var meetShown = (ReminderEvent)Get(form, "remindEvent");
                    bool interrupted = meetShown != null && meetShown.title == "插进来的会";
                    Call(form, "EndReminder");
                    Call(form, "AdvanceReminders", DateTime.Now);
                    var back = (ReminderEvent)Get(form, "remindEvent");
                    Ok("普通日程打断下班提醒后恢复常驻", alertOn && interrupted
                        && (bool)Get(form, "reminding") && back != null && back.source == "alert",
                        "常驻=" + alertOn + " 打断=" + interrupted + " 恢复=" + (back == null ? "null" : back.source));
                }

                // 全屏与卡片两条关闭路径的展示差异
                var card = new ReminderEvent();
                card.id = "local:card"; card.source = "local"; card.title = "卡片提醒";
                card.start = Reminders.FormatStart(now.AddMinutes(-1));
                card.end = Reminders.FormatStart(now.AddMinutes(30));
                Call(form, "StartReminder", card);
                Call(form, "DismissReminder");
                bool cardExit = (bool)Get(form, "reminding") && (bool)Get(form, "remindExiting");
                Set(form, "remindExitAt", now.AddSeconds(-3));
                Call(form, "StepReminder");
                Ok("卡片关闭：先退场再收起", cardExit && !(bool)Get(form, "reminding")
                    && Get(form, "remindEvent") == null, "cardExit=" + cardExit);

                s.ui.reducedMotion = false;
                s.SetStyleOf(Reminders.KindLocal, new ReminderStyleDef("screen", "circle", ReminderStyles.Follow));
                Set(form, "settings", s);
                var full = new ReminderEvent();
                full.id = "local:screen"; full.source = "local"; full.title = "全屏提醒";
                full.start = Reminders.FormatStart(now.AddMinutes(-1));
                full.end = Reminders.FormatStart(now.AddMinutes(30));
                Call(form, "StartReminder", full);
                bool opened = Get(form, "screenForm") != null;
                Call(form, "DismissReminder");
                Ok("全屏关闭：立即结束，不走卡片退场", opened && !(bool)Get(form, "reminding")
                    && Get(form, "remindEvent") == null, "opened=" + opened);
                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }
        }

        // ---- 4. 日程时间输入：快捷按钮 + 自动算结束 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            using (var dlg = new SettingsForm(new SettingsStore(), s))
            {
                Call(dlg, "QuickEvent", -1, 9 * 60 + 30);
                // out 参数不好走反射，直接读控件确认结果
                var dp = (DateTimePicker)Get(dlg, "dpEvent");
                var cmbTime = (ComboBox)Get(dlg, "cmbEventTime");
                var cmbDur = (ComboBox)Get(dlg, "cmbEventDur");
                var lbl = (Label)Get(dlg, "lblEventEnd");
                Ok("明天 09:30 快捷填入",
                    dp.Value.Date == DateTime.Today.AddDays(1) && cmbTime.Text == "09:30",
                    "日期=" + dp.Value.ToString("yyyy-MM-dd") + " 时间=" + cmbTime.Text);

                cmbDur.SelectedIndex = 3;   // 60 分钟
                Ok("结束时间自动推算", lbl.Text == "结束 10:30", "标签=" + lbl.Text);

                cmbTime.Text = "23:50";
                cmbDur.SelectedIndex = 6;   // 180 分钟 -> 跨天
                Ok("跨天也能算", lbl.Text == "结束 02:50", "标签=" + lbl.Text);

                Call(dlg, "QuickEvent", 30, -1);
                DateTime soon = DateTime.Now.AddMinutes(29);
                Ok("30 分钟后快捷填入", dp.Value.Date == soon.Date && cmbTime.Text == DateTime.Now.AddMinutes(30).ToString("HH:mm"),
                    "日期=" + dp.Value.ToString("yyyy-MM-dd") + " 时间=" + cmbTime.Text);

                // 五个快速选项：标签、Tag 和点击后算出来的时间
                {
                    var chips = new System.Collections.Generic.List<Button>();
                    CollectQuickChips(dlg, chips);
                    bool labelsOk = chips.Count == 5;
                    if (labelsOk)
                    {
                        string[] wants = new string[] { "3 分钟后", "5 分钟后", "15 分钟后", "30 分钟后", "1 小时后" };
                        int[] tags = new int[] { 3, 5, 15, 30, 60 };
                        for (int qi = 0; qi < chips.Count; qi++)
                        {
                            if (chips[qi].Text != wants[qi] || (int)chips[qi].Tag != tags[qi]) labelsOk = false;
                        }
                    }
                    Ok("五个快速选项就位", labelsOk, chips.Count + " 个");
                    bool allMoved = true;
                    foreach (var chip in chips)
                    {
                        cmbTime.Text = "00:05";
                        dp.Value = new DateTime(2026, 1, 1);
                        Call(dlg, "QuickEvent", (int)chip.Tag, -1);
                        DateTime want = DateTime.Now.AddMinutes((int)chip.Tag);
                        if (dp.Value.Date != want.Date || cmbTime.Text != want.ToString("HH:mm")) allMoved = false;
                    }
                    Ok("每个快速选项都把时间挪到对的地方", allMoved, "");
                }

                var tabs = (TabControl)Get(dlg, "tabs");
                foreach (TabPage page in tabs.TabPages) LayoutCheck(page, page.Text);
            }
        }

        // ---- 5. 四类提醒配色互不相同，且每类双层色块 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.ui.edge = "free";
            s.ui.reminderEffect = "none";   // 取色断言只看色块本身，不要氛围层
            s.ui.theme = "lv-kongque";
            var kinds = new string[] { "meeting", "lunch", "evening", "event" };
            var bandA = new Color[kinds.Length];
            var bandB = new Color[kinds.Length];
            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                Set(form, "scale", 1.5f);
                Set(form, "collapsed", false);
                form.MinimumSize = Size.Empty;
                form.Size = new Size(420, 273);
                Call(form, "Recompute");
                for (int i = 0; i < kinds.Length; i++)
                {
                    var e = new ReminderEvent();
                    e.title = "产品需求评审与排期";
                    e.detail = "确认交互方案";
                    e.place = "12F · 会议室 A";
                    e.start = Reminders.FormatStart(DateTime.Now.AddMinutes(5));
                    e.end = Reminders.FormatStart(DateTime.Now.AddMinutes(35));
                    if (kinds[i] == "meeting") { e.source = "lark"; e.id = "lark:1"; }
                    else if (kinds[i] == "lunch") { e.source = "break"; e.id = "fix:lunch"; }
                    else if (kinds[i] == "evening") { e.source = "break"; e.id = "fix:evening"; }
                    else { e.source = "local"; e.id = "local:1"; }
                    Set(form, "remindEvent", e);
                    Set(form, "reminding", true);
                    Set(form, "remindAt", DateTime.Now.AddMilliseconds(-2000));
                    using (var bmp = new Bitmap(420, 273))
                    {
                        bmp.SetResolution(144, 144);
                        using (var g = Graphics.FromImage(bmp))
                            Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 273)));
                        bandA[i] = bmp.GetPixel(300, 40);    // 分界线之上
                        bandB[i] = bmp.GetPixel(300, 262);   // 分界线之下
                        string outDir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "visual");
                        System.IO.Directory.CreateDirectory(outDir);
                        bmp.Save(System.IO.Path.Combine(outDir, "reminder-kind-" + kinds[i] + ".png"));
                    }
                    Ok("双层色块 " + kinds[i],
                        Distance(bandA[i], bandB[i]) > 25,
                        "A=" + fmt(bandA[i]) + " B=" + fmt(bandB[i]));
                    // 会议/日程跟随主题；午休、晚休用固定日程自己的配色
                    {
                        Color ink;
                        string sid = kinds[i] == "lunch" ? s.ui.lunchReminderStyle
                            : kinds[i] == "evening" ? s.ui.eveningReminderStyle : "theme";
                        Color ia, ib;
                        ReminderStyles.Resolve(sid, Themes.Get(s.ui.theme), out ia, out ib, out ink);
                        double cA = Contrast(ink, bandA[i]);
                        double cB = Contrast(ink, bandB[i]);
                        Ok("文字对比度 " + kinds[i], cA >= 4.5 && cB >= 4.5,
                            "对比 " + cA.ToString("0.0") + ":1 / " + cB.ToString("0.0") + ":1");
                    }
                }
            }
            bool distinct = true;
            for (int i = 0; i < kinds.Length; i++)
                for (int j = i + 1; j < kinds.Length; j++)
                {
                    // 会议和日程现在都跟随主题，本来就是同一个颜色
                    if ((kinds[i] == "meeting" && kinds[j] == "event")
                        || (kinds[i] == "event" && kinds[j] == "meeting")) continue;
                    int d = Distance(bandA[i], bandA[j]);
                    if (d <= 40) { distinct = false; Ok("配色区分 " + kinds[i] + "/" + kinds[j], false, "距离 " + d); }
                }
            Ok("主题色与固定日程配色可区分", distinct, "午休青绿 / 晚休靛蓝 / 会议与日程=主题色");
        }

        // ---- 5b. 午休/晚休/下班的配色从已有主题里挑 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.ui.edge = "free";
            s.ui.reminderEffect = "none";   // 取色断言只看色块本身，不要氛围层
            Ok("默认配色取自主题（玉茗/桔梗/松林绿）",
                s.ui.lunchReminderStyle == "lan-yuming" && s.ui.eveningReminderStyle == "zi-jiegeng"
                && s.ui.offReminderStyle == "forest",
                s.ui.lunchReminderStyle + " / " + s.ui.eveningReminderStyle + " / " + s.ui.offReminderStyle);

            // 选项 = 跟随当前主题 + 全部主题，一个都不多
            var ids = ReminderStyles.Ids;
            bool allTheme = ids.Length == Themes.All.Length + 1 && ids[0] == ReminderStyles.Follow;
            foreach (var t in Themes.All)
            {
                bool found = false;
                foreach (var id in ids) if (id == t.id) found = true;
                if (!found) allTheme = false;
            }
            Ok("下拉里就是 39 套主题 + 跟随当前主题", allTheme, ids.Length + " 项");

            // 每一套主题折算出来都得能看清、两块得能分开
            Color badA = Color.Empty, badB = Color.Empty, badInk = Color.Empty;
            double worstContrast = 99, worstGap = 999;
            string worstName = "-";
            foreach (var id in ids)
            {
                Color a2, b2, ink2;
                var probe = Themes.Get("midnight");
                ReminderStyles.Resolve(id, probe, out a2, out b2, out ink2);
                double c1 = Contrast(ink2, a2), c2 = Contrast(ink2, b2);
                double gap = Distance(a2, b2);
                if (Math.Min(c1, c2) < worstContrast) { worstContrast = Math.Min(c1, c2); worstName = ReminderStyles.NameOf(id); }
                if (gap < worstGap) worstGap = gap;
                if (Math.Min(c1, c2) < 4.5) { badA = a2; badB = b2; badInk = ink2; }
            }
            Ok("40 套折算出来文字都够清楚", badA == Color.Empty, "最低 " + worstContrast.ToString("0.0") + ":1（" + worstName + "）");
            Ok("40 套的两块都分得开", worstGap > 25, "最小色距 " + worstGap.ToString("0"));

            Color a, b, ink;
            ReminderStyles.Resolve("huang-hupo", Themes.Get(s.ui.theme), out a, out b, out ink);
            Color hupoAccent = Themes.Get("huang-hupo").accent;
            Ok("黄·琥珀能折成卡片色", a.R > a.B + 15 && Contrast(ink, a) >= 4.5 && Distance(a, Themes.Get(s.ui.theme).bgTop) > 24,
                "主色 " + fmt(hupoAccent) + " -> " + fmt(a) + " / " + fmt(b));

            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                Set(form, "scale", 1.5f);
                Set(form, "collapsed", false);
                form.MinimumSize = Size.Empty;
                form.Size = new Size(420, 273);
                Call(form, "Recompute");

                // 午休挑黄·琥珀、下班挑蓝·藏青，看画出来的像素是不是那套主题
                s.ScheduleOf("lunch").styleId = "huang-hupo";
                s.ui.reminderEffect = "none";
                s.ScheduleOf("offwork").styleId = "lan-zangqing";
                Call(form, "Recompute");
                Color expectLunchA, expectLunchB, expectInk;
                ReminderStyles.Resolve("huang-hupo", Themes.Get(s.ui.theme), out expectLunchA, out expectLunchB, out expectInk);
                var lunch = new ReminderEvent();
                lunch.id = "fix:lunch"; lunch.source = "break"; lunch.title = "午休时间到";
                lunch.start = Reminders.FormatStart(DateTime.Now.AddMinutes(-1));
                Set(form, "remindEvent", lunch);
                Set(form, "reminding", true);
                Set(form, "remindAt", DateTime.Now.AddMilliseconds(-2000));
                Color lunchBand;
                using (var bmp = new Bitmap(420, 273))
                {
                    bmp.SetResolution(144, 144);
                    using (var g = Graphics.FromImage(bmp))
                        Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 273)));
                    lunchBand = bmp.GetPixel(300, 40);
                }
                Ok("午休换成 黄·琥珀", Distance(lunchBand, expectLunchA) <= 6,
                    fmt(lunchBand) + " 期望 " + fmt(expectLunchA));

                Color expectAlertA, expectAlertB, expectAlertInk;
                ReminderStyles.ResolveNoFit("lan-zangqing", Themes.Get(s.ui.theme), out expectAlertA, out expectAlertB, out expectAlertInk);
                var alert = new ReminderEvent();
                alert.id = "alert:offwork"; alert.source = "alert"; alert.title = "该下班啦";
                alert.detail = "在飞书发「2」打卡后自动消失";
                alert.start = Reminders.FormatStart(DateTime.Now);
                Set(form, "remindEvent", alert);
                Set(form, "remindAt", DateTime.Now.AddMilliseconds(-2000));
                Color alertBand;
                using (var bmp = new Bitmap(420, 273))
                {
                    bmp.SetResolution(144, 144);
                    using (var g = Graphics.FromImage(bmp))
                        Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 273)));
                    alertBand = bmp.GetPixel(300, 40);
                }
                Ok("下班换成 蓝·藏青", Distance(alertBand, expectAlertA) <= 6,
                    fmt(alertBand) + " 期望 " + fmt(expectAlertA));

                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }

            // 存了非法 id 时回落到默认，不至于画成黑色
            var bad = new Settings();
            bad.ui.lunchReminderStyle = "no-such-style";
            bad.ui.offReminderStyle = null;
            bad.ui.eveningReminderStyle = "";
            bad.Normalize();
            Ok("非法配色 id 回落默认",
                bad.ui.lunchReminderStyle == "lan-yuming" && bad.ui.eveningReminderStyle == "zi-jiegeng"
                && bad.ui.offReminderStyle == "forest",
                bad.ui.lunchReminderStyle + " / " + bad.ui.eveningReminderStyle + " / " + bad.ui.offReminderStyle);

            // 存盘再读回来，三个配色不会丢
            var pick = new Settings();
            pick.ui.lunchReminderStyle = "hong-fengye";
            pick.ui.eveningReminderStyle = "sand";
            pick.ui.offReminderStyle = "lan-zangqing";
            pick.ui.eveningReminderStyle = "bai-zhenzhu";
            var ser = new System.Web.Script.Serialization.JavaScriptSerializer();
            var back = ser.Deserialize<Settings>(ser.Serialize(pick));
            back.Normalize();
            Ok("配色设置能存能读",
                back.ui.lunchReminderStyle == "hong-fengye" && back.ui.offReminderStyle == "lan-zangqing"
                && back.ui.eveningReminderStyle == "bai-zhenzhu",
                back.ui.lunchReminderStyle + " / " + back.ui.eveningReminderStyle + " / " + back.ui.offReminderStyle);
        }

        // ---- 5c. 提醒扩散范围 / 样式：默认 + 回落 + 存读 ----
        {
            var s = new Settings();
            Ok("提醒扩散默认（仅卡片 / 圆形）",
                s.ui.reminderSpread == "card" && s.ui.reminderSpreadStyle == "circle",
                s.ui.reminderSpread + " / " + s.ui.reminderSpreadStyle);

            var bad = new Settings();
            bad.ui.reminderSpread = "bogus";
            bad.ui.reminderSpreadStyle = "bogus";
            bad.Normalize();
            Ok("非法扩散设置回落默认",
                bad.ui.reminderSpread == "card" && bad.ui.reminderSpreadStyle == "circle",
                bad.ui.reminderSpread + " / " + bad.ui.reminderSpreadStyle);

            var pick = new Settings();
            pick.ui.reminderSpread = "screen";
            pick.ui.reminderSpreadStyle = "bar";
            var ser = new System.Web.Script.Serialization.JavaScriptSerializer();
            var back = ser.Deserialize<Settings>(ser.Serialize(pick));
            back.Normalize();
            Ok("扩散设置能存能读",
                back.ui.reminderSpread == "screen" && back.ui.reminderSpreadStyle == "bar",
                back.ui.reminderSpread + " / " + back.ui.reminderSpreadStyle);

            // 警戒带（tape）是第三种扩散样式：要能存能读，也不能被 Normalize 打回 circle
            var tape = new Settings();
            tape.ui.reminderSpread = "screen";
            tape.ui.reminderSpreadStyle = "tape";
            var tapeBack = ser.Deserialize<Settings>(ser.Serialize(tape));
            tapeBack.Normalize();
            Ok("警戒带样式能存能读",
                tapeBack.ui.reminderSpread == "screen" && tapeBack.ui.reminderSpreadStyle == "tape",
                tapeBack.ui.reminderSpread + " / " + tapeBack.ui.reminderSpreadStyle);

            var tapeBad = new Settings();
            tapeBad.ui.reminderSpreadStyle = "tape ";
            tapeBad.Normalize();
            Ok("警戒带只认精确值（多余空格回落圆形）",
                tapeBad.ui.reminderSpreadStyle == "circle", tapeBad.ui.reminderSpreadStyle);

            Ok("警戒带几何：60 DIP、斜纹 8 DIP，按 layout 缩放",
                ScreenReminderForm.TapeBandHeight(1f) == 60 && ScreenReminderForm.TapeBandHeight(2f) == 120 &&
                ScreenReminderForm.TapeRailHeight(1f) == 8,
                ScreenReminderForm.TapeBandHeight(1f) + " / " + ScreenReminderForm.TapeBandHeight(2f) +
                " / " + ScreenReminderForm.TapeRailHeight(1f));
        }

        // ---- 5e. 背景光效设置 + 自建主题的背景/进度条分开 ----
        {
            var s = new Settings();
            Ok("背景光效默认原样式", s.ui.cardGlow == "classic", s.ui.cardGlow);
            var bad = new Settings();
            bad.ui.cardGlow = "bogus";
            bad.Normalize();
            Ok("非法背景光效回落原样式", bad.ui.cardGlow == "classic", bad.ui.cardGlow);

            Color darkThemeA, darkThemeB, darkInk;
            ReminderStyles.Resolve(ReminderStyles.Follow, Themes.Get("zi-fengxin"), out darkThemeA, out darkThemeB, out darkInk);
            Color accent = Themes.Get("zi-fengxin").accent;
            Func<string, Color> corner = delegate (string mode)
            {
                var st = new Settings();
                st.lark.enabled = false;
                st.calendarEnabled = false;
                st.ui.edge = "free";
                st.ui.theme = "zi-fengxin";
                st.ui.cardGlow = mode;
                using (var form = new WidgetForm(new SettingsStore(), st))
                {
                    Set(form, "scale", 1.5f);
                    Set(form, "collapsed", false);
                    form.MinimumSize = Size.Empty;
                    form.Size = new Size(420, 273);
                    Set(form, "snapshot", new AttendanceSnapshot { ok = true, clockIn = DateTime.Today.AddHours(9) });
                    Call(form, "Recompute");
                    using (var bmp = new Bitmap(420, 273))
                    {
                        bmp.SetResolution(144, 144);
                        using (var g = Graphics.FromImage(bmp))
                            Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 273)));
                        var px = bmp.GetPixel(12, 12);
                        Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
                        return px;
                    }
                }
            };
            Color plainCorner = corner("none");
            Color litCorner = corner("corner");
            Ok("角落光效确实让角落更接近主题色",
                Distance(litCorner, accent) + 8 < Distance(plainCorner, accent),
                fmt(plainCorner) + " -> " + fmt(litCorner) + " 主题 " + fmt(accent));

            var theme = Themes.FromColors("my-test", "夜航橙", "#101C2E", "#FFB454");
            Ok("自建主题背景/进度条分开",
                theme.bgTop.R == 0x10 && theme.bgTop.G == 0x1C && theme.bgTop.B == 0x2E
                && theme.accent.R == 0xFF && theme.accent.G == 0xB4 && theme.accent.B == 0x54,
                fmt(theme.bgTop) + " / " + fmt(theme.accent));

            // 自建主题：两色推导 + 主题文件存读（v5 起唯一真源是 themes\*.theme.json）
            string packRoot = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wc-check-pack-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(packRoot);
            try
            {
                string packPath = System.IO.Path.Combine(packRoot, "pack.theme.json");
                var packTheme = Themes.FromColors("my-pack", "存读", "#101C2E", "#FFB454");
                string packErr;
                bool packSaved = ThemeFiles.TrySave(packTheme, packPath, out packErr);
                ThemeDef packBack = null;
                if (packSaved) ThemeFiles.TryRead(packPath, out packBack, out packErr);
                Ok("自建主题能存能读（bg/bar）",
                    packSaved && packBack != null && packBack.name == "存读"
                    && packBack.accent.R == 0xFF && packBack.accent.G == 0xB4 && packBack.accent.B == 0x54
                    && packBack.bgTop.B == 0x2E,
                    packErr + " theme=" + (packBack == null ? "-" : fmt(packBack.bgTop) + " / " + fmt(packBack.accent)));
            }
            finally { try { System.IO.Directory.Delete(packRoot, true); } catch { } }

            // 调色方块点一下要真的改当前颜色（之前 Changed 只同步面板，没把 sv 的 sat/val 收回表单，点了会弹回去）
            using (var dlg = new ColorWheelForm("测试", "测试",
                Color.FromArgb(16, 28, 46), Color.FromArgb(255, 180, 84)))
            {
                var sv = (Control)Get(dlg, "sv");
                var hex = (Label)Get(dlg, "lblHex");
                string before = hex.Text;
                sv.GetType().GetMethod("Pick", F).Invoke(sv, new object[] { new Point(sv.Width / 2, sv.Height / 2) });
                Ok("调色方块点击能改色", hex.Text != before, before.Replace("\r\n", " | ") + " -> " + hex.Text.Replace("\r\n", " | "));
            }
        }

        // ---- 5d. 新提醒动画：扩散从条子末端开始，停留时两块色 + 全屏模式 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.ui.edge = "free";
            s.ui.theme = "lv-kongque";
            s.ui.reminderSpread = "card";
            s.ui.reminderSpreadStyle = "circle";
            s.ui.cardGlow = "none";
            var ev = new ReminderEvent();
            ev.title = "需求对齐会";
            ev.place = "3F · 会议室 A";
            ev.detail = "带上排期";
            ev.source = "local";
            ev.start = Reminders.FormatStart(DateTime.Now.AddMinutes(12));
            ev.end = Reminders.FormatStart(DateTime.Now.AddMinutes(40));
            Color a, b, ink;
            ReminderStyles.Resolve(ReminderStyles.Follow, Themes.Get(s.ui.theme), out a, out b, out ink);
            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                Set(form, "scale", 1.5f);
                Set(form, "collapsed", false);
                form.MinimumSize = Size.Empty;
                form.Size = new Size(420, 282);
                Set(form, "snapshot", new AttendanceSnapshot { ok = true, clockIn = DateTime.Today.AddHours(9) });
                Set(form, "remindEvent", ev);
                Set(form, "reminding", true);
                Set(form, "remindAt", DateTime.Now.AddMilliseconds(-300));
                Call(form, "Recompute");
                var st = Get(form, "status");
                st.GetType().GetProperty("progress").SetValue(st, 0.85, null);
                using (var bmp = new Bitmap(420, 282))
                {
                    bmp.SetResolution(144, 144);
                    using (var g = Graphics.FromImage(bmp))
                        Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 282)));
                    Color nearTip = bmp.GetPixel(380, 240);
                    Color far = bmp.GetPixel(10, 10);
                    Ok("卡片扩散从条子末端开始", Distance(nearTip, a) < 14 && Distance(far, a) > 30,
                        "近端=" + nearTip.R + "," + nearTip.G + "," + nearTip.B + " 远端=" + far.R + "," + far.G + "," + far.B);
                }
                Set(form, "remindAt", DateTime.Now.AddMilliseconds(-900));
                using (var bmp = new Bitmap(420, 282))
                {
                    bmp.SetResolution(144, 144);
                    using (var g = Graphics.FromImage(bmp))
                        Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 282)));
                    Ok("卡片停留 = 两块主题色", Distance(bmp.GetPixel(300, 40), a) < 12 && Distance(bmp.GetPixel(300, 262), b) < 12,
                        "A=" + bmp.GetPixel(300, 40) + " B=" + bmp.GetPixel(300, 262));
                }
                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }

        }

        // ---- 6. 展开卡片更紧凑，且提醒分界线落在两行之间 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.ui.edge = "free";
            s.ui.reminderEffect = "none";   // 取色断言只看色块本身，不要氛围层
            s.ui.showLunch = true;
            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                Set(form, "scale", 1.5f);
                Set(form, "collapsed", false);
                form.MinimumSize = Size.Empty;
                Call(form, "Recompute");
                // 卡片高度由「行高之和 + 行距」算出来；行距只有一个值，所以每行之间必然等距
                int gap = (int)typeof(WidgetForm).GetField("RowGapDip", F).GetValue(null);
                int big = (int)typeof(WidgetForm).GetField("BigDip", F).GetValue(null);
                int hLunch = (int)form.GetType().GetProperty("ExpandedH", F).GetValue(form, null);
                int wantLunch = (int)Call(form, "S", 12f + (20 + 18 + big + 4 + 18 + 18 + 16) + gap * 6 + 12f);
                s.ui.showLunch = false;
                Set(form, "settings", s);
                Call(form, "Recompute");
                int hPlain = (int)form.GetType().GetProperty("ExpandedH", F).GetValue(form, null);
                int wantPlain = (int)Call(form, "S", 12f + (20 + 18 + big + 4 + 18 + 16) + gap * 5 + 12f);
                Ok("卡片高度按行距算", hLunch == wantLunch && hPlain == wantPlain,
                    "含午休 " + hLunch + "/" + wantLunch + "px，不含 " + hPlain + "/" + wantPlain + "px（行距 " + gap + " / 大号行 " + big + " DIP）");
                form.Size = new Size(420, hPlain);
                // 分界线 64 DIP：标题行 30~62，时间行 64~86，理应压在行间
                int seam = (int)Call(form, "S", 64f);
                Ok("分界线在行间", seam == 96 && seam > (int)Call(form, "S", 62f) && seam <= (int)Call(form, "S", 64f),
                    "seam=" + seam + "px，标题行止于 " + (int)Call(form, "S", 62f) + "px");
                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }
        }

        // ---- 7. 常驻「该下班啦」：到点触发、每 5 分钟重播、打卡后收起 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.ui.edge = "free";
            s.ui.reminderEffect = "none";   // 取色断言只看色块本身，不要氛围层
            s.ui.theme = "midnight";
            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                Set(form, "scale", 1.5f);
                Set(form, "collapsed", false);
                form.MinimumSize = Size.Empty;
                form.Size = new Size(420, 273);
                Call(form, "Recompute");
                foreach (var f in s.schedules) if (!f.IsOffWork) { f.enabled = false; f.notify = false; }

                var st = (CardStatus)Get(form, "status");
                st.offAlert = true;
                st.targetIso = DateTime.Today.ToString("yyyy-MM-dd") + "T20:04";
                Call(form, "AdvanceReminders", DateTime.Now);

                bool reminding = (bool)Get(form, "reminding");
                var ev = (ReminderEvent)Get(form, "remindEvent");
                Ok("到点触发常驻提醒", reminding && ev != null && ev.source == "alert",
                    "reminding=" + reminding + " source=" + (ev == null ? "-" : ev.source));
                string kindText = WidgetForm.KindLabel(ev, false, null);
                Ok("第一行 注意", kindText == "注意", kindText);
                string titleText = ev == null ? "-" : ev.title;
                Ok("第二行 该下班啦", titleText == "该下班啦", titleText);

                // 色块
                DateTime stamp = DateTime.Now.AddMilliseconds(-2000);
                Set(form, "remindAt", stamp);
                using (var bmp = new Bitmap(420, 273))
                {
                    bmp.SetResolution(144, 144);
                    using (var g = Graphics.FromImage(bmp))
                        Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 273)));
                    Color a = bmp.GetPixel(300, 40), b = bmp.GetPixel(300, 262);
                    Color expA, expB, expInk;
                    ReminderStyles.ResolveNoFit(s.ScheduleOf("offwork").styleId, Themes.Get(s.ui.theme), out expA, out expB, out expInk);
                    Ok("下班提醒是绿色系", a.G > a.R + 40 && a.G > a.B + 20,
                        "A=" + fmt(a) + " B=" + fmt(b));
                    Ok("不用红色", a.R < 120 && b.R < 200, "红分量 " + a.R + " / " + b.R);
                    Ok("色块和卡面明显不同", Distance(a, b) >= 60, "色距 " + Distance(a, b));
                    double ca = Contrast(expInk, a);
                    double cb = Contrast(expInk, b);
                    Ok("深绿字看得清", ca >= 4.5 && cb >= 4.5,
                        ca.ToString("0.0") + ":1 / " + cb.ToString("0.0") + ":1");
                    Ok("全天候都在（不随时间退回卡片）",
                    Distance(a, expA) <= 6, "t=2s 仍是 " + fmt(a));
                    string vdir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "visual");
                    System.IO.Directory.CreateDirectory(vdir);
                    bmp.Save(System.IO.Path.Combine(vdir, "reminder-kind-alert.png"));
                }

                // 右上角的 × 画出来了，点它能把这条提醒关掉
                var box = (RectangleF)Get(form, "rectDismiss");
                Ok("提醒上有关闭按钮", box.Width > 20 && box.Right <= 420 && box.Top < 40,
                    "x=" + (int)box.X + " y=" + (int)box.Y + " " + (int)box.Width + "px");

                // 顺带把「距晚休」那一行的样子存下来
                st.lunch = LunchState.EveningBefore;
                st.lunchLabel = "距晚休";
                st.lunchValue = "45m";
                st.lunchCounting = true;
                st.headline = "工作中";
                st.bigLabel = "距离下班";
                st.big = "02:45:00";
                st.sub = "上班 09:34 · 预计下班 20:04";
                st.extra = "已工作 7h41m · 应勤 10h30m";
                st.progress = 0.73;
                st.offAlert = false;
                Set(form, "remindEvent", null);
                Set(form, "reminding", false);
                using (var bmp = new Bitmap(420, 273))
                {
                    bmp.SetResolution(144, 144);
                    using (var g = Graphics.FromImage(bmp))
                        Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 273)));
                    string vdir2 = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "visual");
                    bmp.Save(System.IO.Path.Combine(vdir2, "lunch-evening-row.png"));
                }

                // 下一次重播安排在 5 分钟后：4 分钟不动，6 分钟重播
                DateTime repeatBase = DateTime.Now;
                st.offAlert = true;
                Set(form, "remindEvent", ev);
                Set(form, "reminding", true);
                DateTime repeatMarker = repeatBase.AddMinutes(-10);
                Set(form, "remindAt", repeatMarker);
                Call(form, "AdvanceReminders", repeatBase.AddMinutes(4));
                bool earlyRepeat = (DateTime)Get(form, "remindAt") != repeatMarker;
                Call(form, "AdvanceReminders", repeatBase.AddMinutes(6));
                double replayed = ((DateTime)Get(form, "remindAt") - repeatBase).TotalMinutes;
                Ok("每 5 分钟重播一次（4 分钟不重播、6 分钟重播）", !earlyRepeat && replayed > 5.5 && replayed < 6.5,
                    "4 分钟=" + (earlyRepeat ? "重播" : "没动") + "，6 分钟偏差 " + (replayed - 6).ToString("0.0") + " 分");

                // 打卡后收起
                st.offAlert = false;
                Call(form, "AdvanceReminders", DateTime.Now);
                Ok("打卡后收起常驻提醒",
                    !(bool)Get(form, "reminding") && Get(form, "remindEvent") == null, "reminding=False");

                // 手动「忽略今天」也能收掉，且第二天自动恢复
                st.offAlert = true;
                Call(form, "AdvanceReminders", DateTime.Now);
                Call(form, "MuteOffAlert");
                bool muted = !(bool)Get(form, "reminding");
                Call(form, "AdvanceReminders", DateTime.Now);
                Ok("忽略今天后不再弹", muted && !(bool)Get(form, "reminding"), "reminding=False");
                Call(form, "AdvanceReminders", DateTime.Now.AddDays(1));
                Ok("第二天自动恢复", (bool)Get(form, "reminding"), "reminding=True");
                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }
        }

        // ---- 8. 所有提醒常驻到时段结束 + × 手动关闭 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.ui.edge = "free";
            s.ui.reminderEffect = "none";   // 取色断言只看色块本身，不要氛围层
            s.ui.reminderHoldSeconds = 6;
            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                Set(form, "scale", 1.5f);
                Set(form, "collapsed", false);
                form.MinimumSize = Size.Empty;
                form.Size = new Size(420, 273);
                Call(form, "Recompute");

                DateTime now = DateTime.Now;
                foreach (var f in s.schedules) if (!f.IsOffWork) { f.enabled = false; f.notify = false; }

                // 会议：还有 50 分钟结束，到点提醒后应当撑到结束，而不是 6 秒
                var meet = new ReminderEvent();
                meet.id = "lark:1"; meet.source = "lark"; meet.title = "需求评审";
                meet.start = Reminders.FormatStart(now.AddMinutes(-10));
                meet.end = Reminders.FormatStart(now.AddMinutes(50));
                meet.place = "12F";
                Call(form, "StartReminder", meet);
                var until = (DateTime)Get(form, "remindUntil");
                double keepMinutes = (until - DateTime.Now).TotalMinutes;
                Ok("会议常驻到结束时间", keepMinutes > 48 && keepMinutes <= 51,
                    "常驻 " + keepMinutes.ToString("0") + " 分钟（到 " + until.ToString("HH:mm") + "）");
                Set(form, "remindAt", now.AddSeconds(-30));       // 已经播完入场 30 秒
                Call(form, "StepReminder");
                Ok("30 秒后还在（不再 6 秒就走）", (bool)Get(form, "reminding"), "reminding=True");

                // 时段过了才退场
                Set(form, "remindUntil", now.AddSeconds(-1));
                Call(form, "CheckSticky");
                Ok("时段结束开始退场", (bool)Get(form, "remindExiting") && (bool)Get(form, "reminding"), "exiting=True");
                Set(form, "remindExitAt", now.AddSeconds(-3));
                Call(form, "StepReminder");
                Ok("退场动画放完就收起", !(bool)Get(form, "reminding"), "reminding=False");

                // 午休：还有 55 分钟结束，常驻到那一刻
                var lunch = new ReminderEvent();
                lunch.id = "fix:lunch"; lunch.source = "break"; lunch.title = "午休时间到";
                lunch.start = Reminders.FormatStart(now.AddMinutes(-5));
                lunch.end = Reminders.FormatStart(now.AddMinutes(55));
                Call(form, "StartReminder", lunch);
                var lunchKeep = ((DateTime)Get(form, "remindUntil") - DateTime.Now).TotalMinutes;
                Ok("午休常驻到休息结束", lunchKeep > 53 && lunchKeep <= 56,
                    "常驻 " + lunchKeep.ToString("0") + " 分钟");

                // 午休「结束」那一刻的提醒没有结束时间：只按最短停留
                var lunchEnd = new ReminderEvent();
                lunchEnd.id = "fix:lunch:end"; lunchEnd.source = "break"; lunchEnd.title = "午休结束";
                lunchEnd.start = Reminders.FormatStart(now.Date.AddHours(13).AddMinutes(30));
                Call(form, "StartReminder", lunchEnd);
                var endUntil = (DateTime)Get(form, "remindUntil");
                Ok("休息结束提醒只停最短时间", (endUntil - DateTime.Now).TotalSeconds <= 7,
                    Math.Round((endUntil - DateTime.Now).TotalSeconds) + " 秒");

                // 日程没有结束时间：给 30 分钟
                var noEnd = new ReminderEvent();
                noEnd.id = "local:9"; noEnd.source = "local"; noEnd.title = "取快递";
                noEnd.start = Reminders.FormatStart(now);
                s.events.Add(noEnd);
                Call(form, "StartReminder", noEnd);
                var half = ((DateTime)Get(form, "remindUntil") - DateTime.Now).TotalMinutes;
                Ok("没有结束时间的日程给 30 分钟", half > 29 && half <= 30, half.ToString("0") + " 分钟");

                // × 关掉：立刻进退场，并且今天不再弹同一条
                Call(form, "OnPaint", new PaintEventArgs(Graphics.FromImage(new Bitmap(420, 273)), new Rectangle(0, 0, 420, 273)));
                var hitBox = (RectangleF)Get(form, "rectDismiss");
                int hx = (int)(hitBox.X + hitBox.Width / 2), hy = (int)(hitBox.Y + hitBox.Height / 2);
                Call(form, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, hx, hy, 0));
                Ok("点 × 真的能关", (bool)Get(form, "remindExiting"), "点击 (" + hx + "," + hy + ") → exiting=True");
                Set(form, "remindExitAt", now.AddSeconds(-3));
                Call(form, "StepReminder");
                Ok("关掉后回到普通卡片", !(bool)Get(form, "reminding") && Get(form, "remindEvent") == null, "reminding=False");

                var stNoAlert = (CardStatus)Get(form, "status");
                stNoAlert.offAlert = false;
                Call(form, "AdvanceReminders", now.AddSeconds(1));
                Ok("关掉后今天不再重复弹",
                    !(bool)Get(form, "reminding") && Get(form, "remindEvent") == null, "去重生效");

                // 中途启动（比如刚开机）正处在午休里：直接立起「午休中」的常驻卡片
                var s2 = new Settings();
                s2.lark.enabled = false;
                s2.ui.edge = "free";
                s2.breakNotify = true;
                s2.lunchStart = DateTime.Now.AddMinutes(-30).ToString("HH:mm");
                s2.lunchEnd = DateTime.Now.AddMinutes(30).ToString("HH:mm");
                s2.eveningEnabled = false;
                Set(form, "settings", s2);
                bool fired = (bool)Call(form, "AdvanceReminders", DateTime.Now);
                var rev = (ReminderEvent)Get(form, "remindEvent");
                Ok("休息中途启动也有常驻卡片", fired && rev != null && rev.title == "午休中",
                    rev == null ? "没触发" : rev.title);
                bool again = (bool)Call(form, "AdvanceReminders", DateTime.Now);
                Ok("同一天不会重复立卡片", !again, "第二次 " + again);
                Set(form, "reminding", false);
                Set(form, "remindEvent", null);
                Set(form, "settings", s);

                // 下班提醒的 × = 忽略今天
                var st2 = (CardStatus)Get(form, "status");
                st2.offAlert = true;
                st2.targetIso = now.Date.ToString("yyyy-MM-dd") + "T20:04";
                Call(form, "AdvanceReminders", DateTime.Now);
                Call(form, "DismissReminder");
                Ok("下班提醒 × = 忽略今天",
                    !(bool)Get(form, "reminding") && Get(form, "remindEvent") == null, "reminding=False");
                Call(form, "AdvanceReminders", DateTime.Now);
                Ok("忽略今天后不再弹", !(bool)Get(form, "reminding"), "reminding=False");
                Call(form, "AdvanceReminders", DateTime.Now.AddDays(1));
                var nextDayAlert = (ReminderEvent)Get(form, "remindEvent");
                Ok("第二天自动恢复下班提醒",
                    (bool)Get(form, "reminding") && nextDayAlert != null && nextDayAlert.source == "alert",
                    nextDayAlert == null ? "没恢复" : nextDayAlert.source);

                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }
        }

        // ---- 9. 固定日程：重复规则 / 重复至 / 自定义主题存取 / 「位置」文案 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.NormalizeSchedules();

            var lunch = s.ScheduleOf("lunch");
            var evening = s.ScheduleOf("evening");
            var off = s.ScheduleOf("offwork");
            Ok("内置三条固定日程", lunch != null && evening != null && off != null,
                (lunch == null ? "-" : lunch.name) + " / " + (evening == null ? "-" : evening.name)
                + " / " + (off == null ? "-" : off.name));
            Ok("下班这条不填时间、按班次算", off != null && off.IsOffWork && off.start.Length == 0,
                "start=空 role=" + (off == null ? "-" : off.role));

            // 单双周：同一个周一下周必然换一边
            DateTime monday = new DateTime(2026, 1, 5);
            var odd = FixedSchedule.Make("t-odd", "custom", "单周会", "10:00", "", "theme");
            var even = FixedSchedule.Make("t-even", "custom", "双周会", "10:00", "", "theme");
            var daily = FixedSchedule.Make("t-daily", "custom", "每天都开", "10:00", "", "theme");
            s.schedules.Add(odd);
            s.schedules.Add(even);
            s.schedules.Add(daily);
            odd.repeat = "odd";
            even.repeat = "even";
            bool oddNow = odd.OccursOn(monday), oddNext = odd.OccursOn(monday.AddDays(7));
            Ok("单数周隔一周响一次", oddNow != oddNext, monday.ToString("yyyy-MM-dd") + "=" + oddNow + " 下周=" + oddNext);
            Ok("双数周正好反过来", even.OccursOn(monday) == oddNext && even.OccursOn(monday.AddDays(7)) == oddNow,
                "周一=" + even.OccursOn(monday) + " 下周=" + even.OccursOn(monday.AddDays(7)));
            Ok("每天两天都响", daily.OccursOn(monday) && daily.OccursOn(monday.AddDays(7)), "两天都 True");

            odd.until = monday.ToString("yyyy-MM-dd");
            Ok("重复至当天照常响", odd.OccursOn(monday) == oddNow, "含当天");
            Ok("过了重复至就停", !odd.OccursOn(monday.AddDays(14)) && !odd.OccursOn(monday.AddDays(21)),
                "两周后 False");
            Ok("重复标签带截止日", odd.RepeatLabel.Contains("单数周") && odd.RepeatLabel.Contains("至"),
                odd.RepeatLabel);

            var at = odd.StartAt(monday);
            Ok("开始时间贴到当天", at == monday.Date.AddHours(10), at.ToString("yyyy-MM-dd HH:mm"));

            // 午休扣工时要同步回旧字段，Policy 还是看旧字段
            lunch.deduct = true;
            s.NormalizeSchedules();
            Ok("午休扣工时同步给班次计算", s.lunchDeduct, "lunchDeduct=" + s.lunchDeduct);

            // 自定义主题：两色推导出来的主题（真正的落盘由 ThemeFiles 负责，见上面的主题文件用例）
            var mine = Themes.FromColors("my-test", "苔绿", "#14180E", "#6F9E6A");
            Ok("自定义主题能推导出来", mine.name == "苔绿" && mine.accent.R == 0x6F && mine.accent.G == 0x9E && mine.accent.B == 0x6A,
                mine.name + " " + mine.accent.R + "," + mine.accent.G + "," + mine.accent.B);

            string tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wc-check-" + Guid.NewGuid().ToString("N") + ".json");
            var store = new SettingsStore();
            var exported = store.Export(s, tmp);
            var imported = exported.Succeeded ? store.Import(tmp) : null;
            var back = imported == null ? null : imported.Settings;
            Ok("固定日程能存能读",
                back != null && back.schedules != null && back.schedules.Count >= 4,
                back == null ? "读不出来" : ("日程 " + back.schedules.Count + " 条"));
            try { System.IO.File.Delete(tmp); } catch { }

            // 设置窗口：改一条再存回去，不能把改动丢了
            using (var dlg = new SettingsForm(new SettingsStore(), s))
            {
                var draft = (Settings)Get(dlg, "s");
                var list = (ScheduleList)Get(dlg, "listSched");
                Ok("列表里能看到全部固定日程", list != null && draft.schedules.Count >= 4, draft.schedules.Count + " 条");

                int index = -1;
                for (int i = 0; i < draft.schedules.Count; i++) if (draft.schedules[i].id == "t-odd") index = i;
                Call(dlg, "SelectSched", index);
                ((TextBox)Get(dlg, "tbSchedStart")).Text = "10:20";
                ((TextBox)Get(dlg, "tbSchedName")).Text = "单周站会";
                Call(dlg, "StoreSchedEditor");
                Ok("编辑器改动写回草稿日程", draft.schedules[index].start == "10:20" && draft.schedules[index].name == "单周站会",
                    draft.schedules[index].name + " " + draft.schedules[index].start);

                var cmbRepeat = (ComboBox)Get(dlg, "cmbRepeat");
                Ok("重复下拉是每天/单数周/双数周 + 三种上班期间循环",
                    cmbRepeat.Items.Count == 6 && cmbRepeat.Items[1].ToString() == "单数周"
                    && cmbRepeat.Items[3].ToString() == "每 30 分钟（上班期间）"
                    && cmbRepeat.Items[4].ToString() == "每小时（上班期间）"
                    && cmbRepeat.Items[5].ToString() == "每 2 小时（上班期间）",
                    string.Join("/", new string[] { cmbRepeat.Items[0].ToString(), cmbRepeat.Items[1].ToString(),
                        cmbRepeat.Items[2].ToString(), cmbRepeat.Items[3].ToString(), cmbRepeat.Items[4].ToString(),
                        cmbRepeat.Items[5].ToString() }));

                var tabs = (TabControl)Get(dlg, "tabs");
                Ok("七个页签", tabs.TabPages.Count == 7,
                    string.Join("/", new string[] { tabs.TabPages[0].Text, tabs.TabPages[1].Text,
                        tabs.TabPages[2].Text, tabs.TabPages[3].Text, tabs.TabPages[4].Text, tabs.TabPages[5].Text, tabs.TabPages[6].Text }));

                // 「会议室」改名「位置」
                bool hasPlace = false, hasRoom = false;
                foreach (Control c in tabs.TabPages[2].Controls)
                    foreach (Control ch in c.Controls)
                        if (ch is Label)
                        {
                            if (ch.Text == "位置") hasPlace = true;
                            if (ch.Text == "会议室") hasRoom = true;
                        }
                Ok("日程字段写「位置」", hasPlace && !hasRoom, "位置=" + hasPlace + " 会议室=" + hasRoom);
            }
        }

        // ---- 10. 自建主题进列表 + 小卡片点开放大 ----
        {
            // 用户主题的唯一真源是主题文件：写进临时主题目录、Reload 后进色卡
            string tmpThemeRoot = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wc-check-list-theme-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(tmpThemeRoot);
            ThemeFiles.Configure(tmpThemeRoot);
            try
            {
                var userTheme = Themes.FromColors("my-moss", "苔绿", "#14180E", "#6F9E6A");
                string terr;
                bool userSaved = ThemeFiles.TrySave(userTheme, null, out terr);
                Themes.Reload();
                int builtinThemes = Themes.BuiltIn.Length;
                Ok("自建主题进了色卡", userSaved && Themes.All.Length == builtinThemes + 1 && Themes.Get("my-moss").name == "苔绿",
                    "色卡 " + builtinThemes + " -> " + Themes.All.Length + " 格 / err=" + terr);
                int at = Array.IndexOf(ReminderStyles.Ids, "my-moss");
                Ok("自建主题也在提醒配色下拉里", at >= 0 && ReminderStyles.ShortNameOf("my-moss").Length > 0,
                    "位置 " + at + " / 共 " + ReminderStyles.Ids.Length + " 项");

                var picker = new ThemePicker();
                picker.SetBounds(0, 0, 456, 122);
                picker.SelectedId = "my-moss";
                var chip = (Rectangle)Call(picker, "ChipRect", Themes.All.Length - 1);
                Ok("最后一格色卡画在框内", chip.Width > 8 && chip.Height > 8 && chip.Bottom <= picker.Height,
                    "格子 " + chip.Width + "x" + chip.Height + " 底部 " + chip.Bottom + "/" + picker.Height);
            }
            finally
            {
                try { System.IO.Directory.Delete(tmpThemeRoot, true); } catch { }
                IsolateThemes();
            }

            var e1 = new ReminderEvent();
            e1.id = "local:a"; e1.source = "local"; e1.title = "取快递";
            e1.place = "1F 大厅";
            e1.start = Reminders.FormatStart(DateTime.Today.AddHours(18).AddMinutes(10));
            e1.end = Reminders.FormatStart(DateTime.Today.AddHours(18).AddMinutes(25));
            var e2 = new ReminderEvent();
            e2.id = "local:b"; e2.source = "local"; e2.title = "提交周报";
            e2.start = Reminders.FormatStart(DateTime.Today.AddDays(1).AddHours(17));
            var cards = new EventCardList();
            cards.SetBounds(0, 0, 232, 236);
            cards.Items = new System.Collections.Generic.List<ReminderEvent>(new ReminderEvent[] { e1, e2 });
            var down = typeof(EventCardList).GetMethod("OnMouseDown", F);
            down.Invoke(cards, new object[] { new MouseEventArgs(MouseButtons.Left, 1, 12, 12, 0) });
            Ok("日程小卡片点一下放大", (int)Get(cards, "expanded") == 0 && (int)Get(cards, "selected") == 0,
                "expanded=" + Get(cards, "expanded") + " selected=" + Get(cards, "selected"));
            down.Invoke(cards, new object[] { new MouseEventArgs(MouseButtons.Left, 1, 12, 12, 0) });
            Ok("再点一下收起", (int)Get(cards, "expanded") == -1, "expanded=" + Get(cards, "expanded"));

            var sc = new Settings();
            sc.NormalizeSchedules();
            var rows = new ScheduleList();
            rows.SetBounds(0, 0, 466, 150);
            rows.Items = sc.schedules;
            bool raised = false;
            rows.SelectedIndexChanged += delegate { raised = true; };
            var rowDown = typeof(ScheduleList).GetMethod("OnMouseDown", F);
            rowDown.Invoke(rows, new object[] { new MouseEventArgs(MouseButtons.Left, 1, 20, 20, 0) });
            Ok("固定日程列表点第一条", raised && rows.SelectedIndex == 0, "selected=" + rows.SelectedIndex);
        }

        // ---- 11. 固定日程列表：超过三条也能看全，新建不会顶掉旧的 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.NormalizeSchedules();
            for (int i = 0; i < 4; i++)
                s.schedules.Add(FixedSchedule.Make("more-" + i, "custom", "自建" + (i + 1), "10:0" + i, "", "theme"));

            using (var dlg = new SettingsForm(new SettingsStore(), s))
            {
                var list = (ScheduleList)Get(dlg, "listSched");
                Ok("七条固定日程一条不少", list.Items.Count == 7, list.Items.Count + " 条");

                int last = list.Items.Count - 1;
                Ok("新加的排在最后，不顶掉内置三条",
                    list.Items[0].role == "lunch" && list.Items[last].id == "more-3",
                    list.Items[0].name + " … " + list.Items[last].name);
                Ok("内容超出一屏时会滚动", list.MaxScroll > 0,
                    "可滚 " + list.MaxScroll + "px / 控件高 " + list.Height + "px");

                var r0 = (Rectangle)Call(list, "RowRect", 0);
                var rLast = (Rectangle)Call(list, "RowRect", last);
                Ok("没滚动时最后一条在屏幕外", rLast.Bottom > list.Height, "bottom=" + rLast.Bottom + " > " + list.Height);

                list.SelectedIndex = last;      // 选中会自动滚到可见
                rLast = (Rectangle)Call(list, "RowRect", last);
                r0 = (Rectangle)Call(list, "RowRect", 0);
                Ok("选中最后一条会自动滚过去", rLast.Top >= 0 && rLast.Bottom <= list.Height,
                    "top=" + rLast.Top + " bottom=" + rLast.Bottom + " / 高 " + list.Height);
                Ok("滚下去后第一条移出视野", r0.Bottom <= 0, "第一条 bottom=" + r0.Bottom);

                list.Scroll = 0;
                var wheel = typeof(ScheduleList).GetMethod("OnMouseWheel", F);
                wheel.Invoke(list, new object[] { new MouseEventArgs(MouseButtons.None, 0, 20, 20, -120) });
                int afterWheel = list.Scroll;
                Ok("滚轮能往下滚", afterWheel < 0, "scroll=" + afterWheel);
                wheel.Invoke(list, new object[] { new MouseEventArgs(MouseButtons.None, 0, 20, 20, 120) });
                Ok("滚轮能滚回来，且不会滚过头", list.Scroll > afterWheel && list.Scroll <= 0, "scroll=" + list.Scroll);

                int before = list.Items.Count;
                Call(dlg, "AddSched");
                Call(dlg, "AddSched");
                var added = (Rectangle)Call(list, "RowRect", list.Items.Count - 1);
                Ok("连点两次新建后旧条目都还在", list.Items.Count == before + 2,
                    before + " -> " + list.Items.Count + " 条");
                Ok("新建的自动滚到眼前", added.Top >= 0 && added.Bottom <= list.Height,
                    "top=" + added.Top + " bottom=" + added.Bottom + " / 高 " + list.Height);

                // 滚动之后点哪条就选哪条（行位置带偏移）
                list.Scroll = -list.MaxScroll;   // 滚到底
                var target = (Rectangle)Call(list, "RowRect", last);
                typeof(ScheduleList).GetMethod("OnMouseDown", F).Invoke(list,
                    new object[] { new MouseEventArgs(MouseButtons.Left, 1, 20, target.Top + target.Height / 2, 0) });
                Ok("滚动后点击命中正确的那条", list.SelectedIndex == last, "selected=" + list.SelectedIndex);
            }
        }

        // ---- 13. 行距 6 DIP + 午休行加粗 + 进度条最后 30 分钟变彩色 ----
        {
            int gap = (int)typeof(WidgetForm).GetField("RowGapDip", F).GetValue(null);
            Ok("行距是 6 DIP", gap == 6, gap + " DIP");

            bool boldOk = false;
            using (var form = new WidgetForm(new SettingsStore(), new Settings()))
            {
                var f = typeof(WidgetForm).GetField("fontSmallBold", F).GetValue(form) as Font;
                var plain = typeof(WidgetForm).GetField("fontSmall", F).GetValue(form) as Font;
                // 苹方有独立的「粗体」族，这种字体的 Style 是 Regular，靠族名区分
                boldOk = f != null && plain != null
                    && ((f.Style & FontStyle.Bold) != 0 || f.FontFamily.Name != plain.FontFamily.Name);
            }
            Ok("午休那一行有专门的粗体字", boldOk, "fontSmallBold");

            Func<double, bool> hot = delegate(double m)
            {
                return (bool)typeof(WidgetForm).GetMethod("HotBar", F).Invoke(null, new object[] { m });
            };
            Ok("剩 30 分钟整开始变彩色", hot(30), "30 分钟");
            Ok("剩 30 分钟多一点还不算", !hot(30.5), "30.5 分钟");
            Ok("刚到点不再算彩色", !hot(0) && !hot(-3), "0 / -3 分钟");
            Ok("还剩几小时不彩色", !hot(240), "240 分钟");
        }

        // ---- 12. 提醒出场：两张色块先后落定，退场时下面的先走 ----
        // ---- 11b. 最后 60 分钟走厘秒，刷新率跟着提上来 ----
        {
            var s = new Settings();
            var snap = new AttendanceSnapshot();
            snap.ok = true;
            snap.clockIn = DateTime.Now.AddHours(-9).AddMinutes(-40);
            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                Set(form, "scale", 1.5f);
                Set(form, "snapshot", snap);
                Call(form, "Recompute");
                object st = Get(form, "status");
                st.GetType().GetProperty("targetIso").SetValue(st, DateTime.Now.AddSeconds(95).ToString("s"), null);
                st.GetType().GetProperty("big").SetValue(st, Policy.Clock(TimeSpan.FromSeconds(95)), null);
                st.GetType().GetProperty("bigIsClock").SetValue(st, true, null);
                Call(form, "UpdateTickRate");
                string big = (string)st.GetType().GetProperty("big").GetValue(st, null);
                var tick = (System.Windows.Forms.Timer)Get(form, "tick");
                Ok("不足一小时换成分:秒.厘秒", big == "01:35.00", big);
                Ok("厘秒模式把刷新提到 50ms", tick.Interval == 50, tick.Interval + "ms");
                st.GetType().GetProperty("big").SetValue(st, Policy.Clock(TimeSpan.FromHours(5)), null);
                Call(form, "UpdateTickRate");
                Ok("一小时以上还是一秒一跳", tick.Interval == 1000, tick.Interval + "ms");
            }
        }

        {
            var s = new Settings();
            s.ui.theme = "midnight";
            s.ui.edge = "free";
            s.ui.reducedMotion = false;
            s.ui.reminderHoldSeconds = 5;
            Func<double, bool, Bitmap> shot = delegate(double ms, bool exiting)
            {
                using (var form = new WidgetForm(new SettingsStore(), s))
                {
                    Set(form, "scale", 1.5f);
                    Set(form, "collapsed", false);
                    Set(form, "reminding", true);
                    form.MinimumSize = Size.Empty;
                    form.Size = new Size(420, 282);
                    var ev = new ReminderEvent();
                    ev.title = "需求对齐会"; ev.place = "位置 A"; ev.source = "meeting";
                    Set(form, "remindEvent", ev);
                    Call(form, "Recompute");
                    if (exiting)
                    {
                        Set(form, "remindAt", DateTime.Now.AddMilliseconds(-6000));
                        Set(form, "remindExiting", true);
                        Set(form, "remindExitAt", DateTime.Now.AddMilliseconds(-ms));
                    }
                    else Set(form, "remindAt", DateTime.Now.AddMilliseconds(-ms));
                    var bmp = new Bitmap(420, 282);
                    bmp.SetResolution(144, 144);
                    using (var g = Graphics.FromImage(bmp))
                        Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 282)));
                    Set(form, "reminding", false);
                    Set(form, "remindExiting", false);
                    Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
                    return bmp;
                }
            };
            // 150% 下分界线在 96px：上块盖 0..96，下块盖 96..282
            Color bandA, bandB, plainA, floodA, floodB, floodInk;
            ReminderStyles.Resolve(ReminderStyles.Follow, Themes.Get(s.ui.theme), out floodA, out floodB, out floodInk);
            using (var b0 = shot(0, false))
            {
                plainA = b0.GetPixel(300, 20);
            }
            using (var early = shot(120, false))
            using (var flooded = shot(520, false))
            using (var hold = shot(1200, false))
            {
                Color nearSeamEarly = early.GetPixel(300, 90);
                bool moved = Distance(nearSeamEarly, plainA) < 30
                          && Distance(flooded.GetPixel(300, 90), floodA) < 20;
                Ok("扩散是逐渐铺开的（不是一下子出现）", moved,
                    "120ms=" + fmt(nearSeamEarly) + " 520ms=" + fmt(flooded.GetPixel(300, 90)));
                Ok("铺满后整张卡都是色块", Distance(flooded.GetPixel(300, 6), floodA) < 20
                    && Distance(flooded.GetPixel(300, 260), floodA) < 20, "");
                bandA = hold.GetPixel(300, 6);
                bandB = hold.GetPixel(300, 260);
                Ok("停留时上下两块色不同", Distance(bandA, bandB) > 20, fmt(bandA) + " / " + fmt(bandB));
            }
            // 退场：先擦字，然后整块色收回去
            using (var e1 = shot(320, true))
            using (var e2 = shot(900, true))
            {
                bool stillFlooded = Distance(e1.GetPixel(300, 20), floodA) < 20;
                bool topGone = Distance(e2.GetPixel(300, 20), plainA) < 20;
                Ok("退场先擦内容、色块还铺着", stillFlooded,
                    "顶部 " + fmt(e1.GetPixel(300, 20)) + " / 色块 " + fmt(floodA));
                Ok("最后整张卡回到普通卡片", topGone, fmt(e2.GetPixel(300, 20)) + " / " + fmt(plainA));
            }

            // 圆角是像素 alpha 收的边：角上应该半透明，中间完全不透明
            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                Set(form, "scale", 1.5f);
                Set(form, "collapsed", false);
                form.MinimumSize = Size.Empty;
                form.Size = new Size(420, 282);
                Call(form, "Recompute");
                using (var canvas = new Bitmap(420, 282))
                using (var g = Graphics.FromImage(canvas))
                    Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 282)));
                var frame = (Bitmap)Get(form, "frame");
                // 沿对角线扫一圈，弧线上一定有几个像素是「半透明」的——那才是抗锯齿
                int partial = 0, hard = 0;
                for (int yy = 0; yy < 40; yy++)
                for (int xx = 0; xx < 40; xx++)
                {
                    int a = frame.GetPixel(xx, yy).A;
                    if (a > 8 && a < 248) partial++;
                }
                for (int i = 0; i < 0; i++)
                {
                    int a = frame.GetPixel(i, i).A;
                    if (a > 8 && a < 248) partial++;
                }
                Color corner = frame.GetPixel(0, 0);
                if (corner.A > 250) hard++;
                Color mid = frame.GetPixel(210, 140);
                Ok("圆角是抗锯齿的（不是硬边）", partial >= 3 && hard == 0, "半透明像素 " + partial + " 个，纯色角 " + hard + " 个");
                Ok("卡面本身不透明", mid.A == 255, "alpha=" + mid.A);
                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }

            // 展开错峰：时间/进度条先动，最后一行要晚好几帧才出现
            Func<int, Bitmap> stage = delegate(int ms)
            {
                using (var form = new WidgetForm(new SettingsStore(), s))
                {
                    Set(form, "scale", 1.5f);
                    Set(form, "collapsed", false);
                    form.MinimumSize = Size.Empty;
                    form.Size = new Size(420, 282);
                    Call(form, "Recompute");
                    Set(form, "expandAnim", true);
                    Set(form, "expandStart", Environment.TickCount - ms);
                    var bmp = new Bitmap(420, 282);
                    bmp.SetResolution(144, 144);
                    using (var g = Graphics.FromImage(bmp))
                        Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 282)));
                    Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
                    return bmp;
                }
            };
            using (var first = stage(0))
            using (var early = stage(60))
            using (var done = stage(700))
            {
                int focalStep = 0, footStep = 0;
                for (int y = 108; y < 158; y++)
                    for (int x = 24; x < 380; x++)
                        if (Distance(first.GetPixel(x, y), early.GetPixel(x, y)) > 12) focalStep++;
                for (int y = 242; y < 276; y++)
                    for (int x = 24; x < 380; x++)
                        if (Distance(first.GetPixel(x, y), early.GetPixel(x, y)) > 12) footStep++;
                int footDiff = 0;
                for (int y = 242; y < 276; y++)
                    for (int x = 24; x < 380; x++)
                        if (Distance(early.GetPixel(x, y), done.GetPixel(x, y)) > 12) footDiff++;
                Ok("展开时时间先出来、最后一行后出来", focalStep > 200 && footStep == 0 && footDiff > 200,
                    "主视觉变了 " + focalStep + " 点，末行此时还没动，末尾共变 " + footDiff + " 点");
            }
        }


            // ── 13. 展开/收起的点击路径（v2.6.1 修的就是这里） ──
            {
                // 缩起来时点一下必须变大；即使 collapsed 字段和窗口尺寸不同步也要自愈
                var s = new Settings();
                using (var form = new WidgetForm(new SettingsStore(), s))
                {
                    Set(form, "scale", 1.5f);
                    form.MinimumSize = Size.Empty;
                    Call(form, "Recompute");
                    Set(form, "collapsed", false);        // 故意让字段和尺寸对不上
                    form.Size = new Size(336, 102);
                    Call(form, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 168, 51, 0));
                    bool started = (bool)Get(form, "animating");
                    Set(form, "animStart", Environment.TickCount - 900);
                    Call(form, "StepAnim");
                    Ok("主卡使用全局展开时长", (int)Get(form, "animDuration") == 780, Get(form, "animDuration").ToString());
                    Ok("点小卡片能展开（尺寸不同步也能救回来）",
                        started && form.Width == 420 && form.Height == 282 && !(bool)Get(form, "collapsed"),
                        "animating=" + started + " 现在 " + form.Width + "x" + form.Height);
                }

                // 展开状态下点右上角箭头要收起来；没画过（命中区为空）也要能点中
                using (var form = new WidgetForm(new SettingsStore(), s))
                {
                    Set(form, "scale", 1.5f);
                    form.MinimumSize = Size.Empty;
                    Call(form, "Recompute");
                    Set(form, "collapsed", false);
                    form.Size = new Size(420, 282);
                    Call(form, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 381, 30, 0));
                    bool started = (bool)Get(form, "animating");
                    Set(form, "animStart", Environment.TickCount - 900);
                    Call(form, "StepAnim");
                    Ok("点右上角箭头能收起（没画过也算数）",
                        started && form.Width == 336 && form.Height == 102 && (bool)Get(form, "collapsed"),
                        "animating=" + started + " 现在 " + form.Width + "x" + form.Height);
                }

                // 动画被卡住时，点击不能失灵：SetCollapsed 会先把上一段收尾
                using (var form = new WidgetForm(new SettingsStore(), s))
                {
                    Set(form, "scale", 1.5f);
                    form.MinimumSize = Size.Empty;
                    Call(form, "Recompute");
                    Set(form, "collapsed", true);
                    form.Size = new Size(336, 102);
                    Set(form, "animating", true);           // 假装上一段动画还没走完
                    Set(form, "animToW", 336);
                    Set(form, "animToH", 102);
                    Call(form, "SetCollapsed", false);
                    bool started = (bool)Get(form, "animating");
                    Set(form, "animStart", Environment.TickCount - 900);
                    Call(form, "StepAnim");
                    Ok("上一段动画卡住时点击仍然有效",
                        started && form.Width == 420 && !(bool)Get(form, "collapsed"),
                        "animating=" + started + " 现在 " + form.Width + "x" + form.Height);
                }

                // v2.6.3 的老毛病：分层窗口一旦开双缓冲，WinForms 就再也不调 OnPaint，
                // 第一帧永远出不来 → 窗口全透明，既看不见也点不动。这条守住它。
                using (var form = new WidgetForm(new SettingsStore(), s))
                {
                    bool dbl = (bool)Call(form, "GetStyle", ControlStyles.OptimizedDoubleBuffer);
                    Ok("分层窗口没有开双缓冲（开了就永远不画第一帧）", !dbl,
                        "OptimizedDoubleBuffer=" + dbl);
                }

                // 手抖：按下后只挪了 2 像素就松手，仍然算点击——窗口要挪回原位，不能变成拖动
                using (var form = new WidgetForm(new SettingsStore(), s))
                {
                    Set(form, "scale", 1.5f);
                    form.MinimumSize = Size.Empty;
                    Call(form, "Recompute");
                    Set(form, "collapsed", true);
                    form.Size = new Size(336, 102);
                    var origin = new Point(900, 500);
                    form.Location = origin;
                    Call(form, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, 168, 51, 0));
                    form.Location = new Point(origin.X + 2, origin.Y + 1);   // 手抖 2 像素
                    Set(form, "moved", true);                                // 模拟 OnMouseMove 已经置过
                    Call(form, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 168, 51, 0));
                    Ok("手抖拖 2 像素仍算点击（窗口挪回原位）",
                        form.Location == origin && (bool)Get(form, "animating"),
                        "位置 " + form.Location + " animating=" + Get(form, "animating"));
                }

                // 对称面：真拖动（挪了 40 像素）不能被当成点击，也不该展开
                using (var form = new WidgetForm(new SettingsStore(), s))
                {
                    Set(form, "scale", 1.5f);
                    form.MinimumSize = Size.Empty;
                    Call(form, "Recompute");
                    Set(form, "collapsed", true);
                    form.Size = new Size(336, 102);
                    var origin = new Point(600, 400);
                    form.Location = origin;
                    Call(form, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, 168, 51, 0));
                    form.Location = new Point(origin.X + 40, origin.Y + 30);
                    Set(form, "moved", true);
                    Call(form, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 168, 51, 0));
                    Ok("真拖动 40 像素不当成点击",
                        !(bool)Get(form, "animating") && (bool)Get(form, "collapsed"),
                        "animating=" + Get(form, "animating") + " collapsed=" + Get(form, "collapsed"));
                }
            }

            // ── 14. 置顶看门狗 + 流光在尽头淡出（v2.6.4） ──
            {
                // 设置里默认「窗口置顶」：建句柄后必须真的带 WS_EX_TOPMOST；
                // 被系统 / 别的程序摘掉后，看门狗要能补回来；关掉开关就不再强制。
                var s = new Settings();
                using (var form = new WidgetForm(new SettingsStore(), s))
                {
                    form.MinimumSize = Size.Empty;
                    IntPtr h = form.Handle;
                    Call(form, "KeepTopMost");
                    bool on = (GetWindowLong(h, GwlExStyle) & WsExTopMost) != 0;
                    SetWindowPos(h, HwndNotTopMost, 0, 0, 0, 0, SwpNoMoveNoSizeNoActivate);
                    bool lost = (GetWindowLong(h, GwlExStyle) & WsExTopMost) == 0;
                    Call(form, "KeepTopMost");
                    bool back = (GetWindowLong(h, GwlExStyle) & WsExTopMost) != 0;
                    Ok("置顶被摘掉后看门狗能补回来", on && lost && back,
                        "初始置顶=" + on + " 摘掉后=" + (!lost) + " 补回=" + back);

                    s.ui.alwaysOnTop = false;
                    form.ApplySettings();
                    bool off = (GetWindowLong(h, GwlExStyle) & WsExTopMost) == 0;
                    Ok("关掉置顶后不再强制最上层", off, "WS_EX_TOPMOST=" + (!off));
                }

                // 流光不透明度曲线：中段全亮，两头（尤其走到尽头）平滑降到 0
                double o02 = WidgetForm.FlowOpacity(0.02);
                double o18 = WidgetForm.FlowOpacity(0.18);
                double o50 = WidgetForm.FlowOpacity(0.50);
                double o80 = WidgetForm.FlowOpacity(0.80);
                double o90 = WidgetForm.FlowOpacity(0.90);
                double o995 = WidgetForm.FlowOpacity(0.995);
                Ok("流光两头淡入淡出（尽头不是突然消失）",
                    WidgetForm.FlowOpacity(0) == 0 && WidgetForm.FlowOpacity(1) == 0 &&
                    o50 == 1 && o80 > o90 && o995 < 0.02 && o02 < 0.06 && o18 > 0.99,
                    "0.02=" + o02.ToString("0.000") + " 0.18=" + o18.ToString("0.000") +
                    " 0.50=" + o50.ToString("0.000") + " 0.80=" + o80.ToString("0.000") +
                    " 0.90=" + o90.ToString("0.000") + " 0.995=" + o995.ToString("0.000"));

                // 真正画出来也要对：中段有亮带，走到尽头时亮带应该已经淡没了
                Func<double, Bitmap> flowShot = delegate(double phase)
                {
                    var fs = new Settings();
                    fs.ui.reducedMotion = false;
                    var snap = new AttendanceSnapshot();
                    snap.ok = true;
                    snap.clockIn = DateTime.Today.AddHours(9);
                    using (var form = new WidgetForm(new SettingsStore(), fs))
                    {
                        Set(form, "scale", 1.5f);
                        Set(form, "snapshot", snap);
                        Set(form, "collapsed", false);
                        form.MinimumSize = Size.Empty;
                        form.Size = new Size(420, 282);
                        Call(form, "Recompute");
                        var st = Get(form, "status");
                        st.GetType().GetProperty("progress").SetValue(st, 0.6, null);
                        Set(form, "flowPhase", phase);
                        var bmp = new Bitmap(420, 282);
                        using (var g = Graphics.FromImage(bmp))
                            Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 282)));
                        Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
                        return bmp;
                    }
                };
                int mid = 0, end = 0;
                using (var a = flowShot(0.50))
                using (var b = flowShot(0.995))
                {
                    for (int y = 153; y < 159; y++)
                        for (int x = 30; x < 240; x++)
                        {
                            mid = Math.Max(mid, (int)Math.Round(RelLum(a.GetPixel(x, y)) * 255));
                            end = Math.Max(end, (int)Math.Round(RelLum(b.GetPixel(x, y)) * 255));
                        }
                }
                Ok("流光淡出已经接进绘制（尽头不再有亮带）", mid - end >= 8,
                    "中段最亮 " + mid + " / 尽头 " + end);
            }

        // ---- 5f. 警戒带之后的抽屉卡（方案 A：实心黄 + 同色系三阶文字） ----
        {
            Ok("抽屉卡几何：440×68、压进卡片 24、内容宽 382",
                DrawerForm.WidthDip == 440 && DrawerForm.HeightDip == 68
                && DrawerForm.OverlapDip == 24 && DrawerForm.GapDip == 12 && DrawerForm.FarPadDip == 22
                && DrawerForm.WidthDip - DrawerForm.OverlapDip - DrawerForm.GapDip - DrawerForm.FarPadDip == 382,
                DrawerForm.WidthDip + " x " + DrawerForm.HeightDip + "，内容 " +
                (DrawerForm.WidthDip - DrawerForm.OverlapDip - DrawerForm.GapDip - DrawerForm.FarPadDip));

            double cTitle = Contrast(DrawerForm.InkColor, DrawerForm.TapeColor);
            double cMeta = Contrast(DrawerForm.Ink2Color, DrawerForm.TapeColor);
            double cLeft = Contrast(DrawerForm.Ink3Color, DrawerForm.TapeColor);
            Ok("抽屉卡三阶文字都在暖色系且够读",
                cTitle >= 8.5 && cMeta >= 4.5 && cLeft >= 4.5 && cTitle > cMeta && cMeta > cLeft,
                "标题 " + cTitle.ToString("0.0") + ":1 副行 " + cMeta.ToString("0.0") + ":1 剩余 " + cLeft.ToString("0.0") + ":1");
            Ok("抽屉卡底色就是警示黄 #F5C400",
                DrawerForm.TapeColor.R == 245 && DrawerForm.TapeColor.G == 196 && DrawerForm.TapeColor.B == 0,
                fmt(DrawerForm.TapeColor));

            double e20 = CardExpansion.Progress(DrawerForm.SlideMs / 5);
            double e50 = CardExpansion.Progress(DrawerForm.SlideMs / 2);
            double e100 = CardExpansion.Progress(DrawerForm.SlideMs);
            Ok("提醒抽屉滑出 780 ms，半程到达约 19.89%",
                DrawerForm.SlideMs == 780 && Math.Abs(e20 - .1420714184) < 1e-8
                    && Math.Abs(e50 - .1989148237) < 1e-8 && e100 == 1,
                "0.2->" + e20.ToString("0.000") + " 0.5->" + e50.ToString("0.000") + " 1.0->" + e100.ToString("0.000"));

            var ds = new Settings();
            ds.lark.enabled = false;
            ds.calendarEnabled = false;
            var dev = new ReminderEvent();
            dev.title = "产品评审会 · Q4 排期";
            dev.place = "3F · 云杉会议室";
            dev.source = "lark";
            dev.start = Reminders.FormatStart(DateTime.Now.AddMinutes(10));
            dev.end = Reminders.FormatStart(DateTime.Now.AddMinutes(40));
            var cardRect = new Rectangle(800, 200, 224, 68);
            using (var d = new DrawerForm(ds, dev, cardRect, false, 1f, false, null))
            {
                var full = (Bitmap)Call(d, "BuildFrame", 440);
                var center = full.GetPixel(300, 34);
                Ok("抽屉卡画的是实心黄",
                    center.R == 245 && center.G == 196 && center.B == 0, fmt(center));
                Ok("抽屉卡外角是圆的（左上角透明）", full.GetPixel(1, 1).A < 40,
                    "alpha=" + full.GetPixel(1, 1).A);

                int dark = 0;
                for (int y = 6; y < 62; y++)
                    for (int x = 24; x < 436; x++)
                    {
                        var px = full.GetPixel(x, y);
                        if (px.R < 110 && px.G < 95) dark++;
                    }
                Ok("抽屉卡有标题和副行（有字，没留白）", dark > 300, dark + " 个深色像素");

                var thin = (Bitmap)Call(d, "BuildFrame", 20);
                int leak = 0;
                for (int y = 0; y < thin.Height; y++)
                    for (int x = 0; x < thin.Width; x++)
                    {
                        var px = thin.GetPixel(x, y);
                        if (px.A > 40 && px.R < 110 && px.G < 95) leak++;
                    }
                Ok("抽屉卡没拉够时不提前露内容", leak == 0, leak + " 个提前露出的深色像素");
            }

            // 警戒带模式下卡片只画普通卡片：不做色块覆盖
            Func<bool, Color> cardShot = delegate(bool tape)
            {
                var st = new Settings();
                st.lark.enabled = false;
                st.calendarEnabled = false;
                st.ui.edge = "free";
                st.ui.theme = "lv-kongque";
                st.ui.reminderSpread = "screen";
                st.ui.reminderSpreadStyle = "tape";
                st.ui.cardGlow = "none";
                using (var form = new WidgetForm(new SettingsStore(), st))
                {
                    Set(form, "scale", 1.5f);
                    Set(form, "collapsed", false);
                    form.MinimumSize = Size.Empty;
                    form.Size = new Size(420, 282);
                    Set(form, "snapshot", new AttendanceSnapshot { ok = true, clockIn = DateTime.Today.AddHours(9) });
                    Set(form, "remindEvent", dev);
                    Set(form, "reminding", true);
                    Set(form, "tapeActive", tape);
                    Set(form, "remindAt", DateTime.Now.AddMilliseconds(-900));
                    Call(form, "Recompute");
                    using (var bmp = new Bitmap(420, 282))
                    {
                        bmp.SetResolution(144, 144);
                        using (var g = Graphics.FromImage(bmp))
                            Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 282)));
                        Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
                        return bmp.GetPixel(210, 140);
                    }
                }
            };
            Color tapeCard = cardShot(true);
            Color plainTape = cardShot(false);
            Color a, b, ink;
            ReminderStyles.Resolve(ReminderStyles.Follow, Themes.Get("lv-kongque"), out a, out b, out ink);
            Ok("警戒带模式下卡片不做覆盖", Distance(tapeCard, a) > 60,
                "卡片中心 " + fmt(tapeCard) + " / 提醒色 " + fmt(a));
            Ok("非警戒带仍然做覆盖（对照）", Distance(plainTape, a) < 60,
                "卡片中心 " + fmt(plainTape) + " / 提醒色 " + fmt(a));

            // 提醒触发时先展开再放全屏：StartReminder 之后立刻就是「展开中 + 等全屏」
            var fs = new Settings();
            fs.lark.enabled = false;
            fs.calendarEnabled = false;
            fs.ui.edge = "right";
            // 警戒带现在是「飞书会议」这一类自己的样式（四类各一套）
            fs.SetStyleOf(Reminders.KindLark, new ReminderStyleDef("screen", "tape", ReminderStyles.Follow));
            using (var form = new WidgetForm(new SettingsStore(), fs))
            {
                Set(form, "scale", 1f);
                Set(form, "collapsed", true);
                Set(form, "snapshot", new AttendanceSnapshot { ok = true, clockIn = DateTime.Today.AddHours(9) });
                Call(form, "Recompute");
                Call(form, "StartReminder", dev);
                bool expanding = (bool)Get(form, "animating")
                    && (int)Get(form, "animToW") == (int)Call(form, "S", 280f);
                bool waiting = (int)Get(form, "tapePhase") == 1 && (bool)Get(form, "tapeActive");
                Ok("提醒触发时先把小卡展开，再等全屏", expanding && waiting,
                    "animating=" + Get(form, "animating") + " 目标宽=" + Get(form, "animToW") +
                    " phase=" + Get(form, "tapePhase"));
                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }
        }

        // ---- 5f2. 四类日程各自的样式真的进了渲染（ScreenReminderForm 里取到的值） ----
        {
            var st = new Settings();
            st.lark.enabled = false;
            st.calendarEnabled = false;
            st.Normalize();
            st.SetStyleOf(Reminders.KindOutlook, new ReminderStyleDef("screen", "tape", "lv-kongque"));
            st.SetStyleOf(Reminders.KindLark, new ReminderStyleDef("screen", "bar", "lan-yuming"));
            st.SetStyleOf(Reminders.KindLocal, new ReminderStyleDef("card", "circle", ReminderStyles.Follow));
            st.SetStyleOf(Reminders.KindFixed, new ReminderStyleDef("card", "circle", ReminderStyles.Follow));

            var theme = Themes.Get("midnight");
            var scr = Screen.PrimaryScreen.Bounds;
            var tip = new Point(scr.Left + 20, scr.Top + 20);

            Func<string, string, ReminderEvent> mk = delegate(string source, string title)
            {
                var e = new ReminderEvent();
                e.title = title;
                e.source = source;
                e.start = Reminders.FormatStart(DateTime.Now.AddMinutes(10));
                e.end = Reminders.FormatStart(DateTime.Now.AddMinutes(40));
                return e;
            };

            Color ea, eb, eink;
            ReminderStyles.Resolve("lv-kongque", theme, out ea, out eb, out eink);
            using (var f = new ScreenReminderForm(st, mk("outlook", "Outlook 的会"), theme, scr, tip, null))
            {
                Ok("Outlook 类走它自己的警戒带", (bool)Get(f, "tape") && !(bool)Get(f, "bar"),
                    "tape=" + Get(f, "tape") + " bar=" + Get(f, "bar"));
                Ok("Outlook 类用孔雀配色", Distance((Color)Get(f, "a"), ea) < 4 && Distance((Color)Get(f, "b"), eb) < 4,
                    fmt((Color)Get(f, "a")) + " / 期望 " + fmt(ea));
                Ok("Outlook 的类型标签", (string)Get(f, "kind") == "Outlook 日程", (string)Get(f, "kind"));
            }

            ReminderStyles.Resolve("lan-yuming", theme, out ea, out eb, out eink);
            using (var f = new ScreenReminderForm(st, mk("lark", "飞书的会"), theme, scr, tip, null))
            {
                Ok("飞书类走进度条拉伸", (bool)Get(f, "bar") && !(bool)Get(f, "tape"),
                    "bar=" + Get(f, "bar") + " tape=" + Get(f, "tape"));
                Ok("飞书类用玉茗配色", Distance((Color)Get(f, "a"), ea) < 4, fmt((Color)Get(f, "a")) + " / 期望 " + fmt(ea));
            }

            ReminderStyles.Resolve(ReminderStyles.Follow, theme, out ea, out eb, out eink);
            using (var f = new ScreenReminderForm(st, mk("local", "普通日程"), theme, scr, tip, null))
            {
                Ok("普通日程走圆形柔光、跟随主题", !(bool)Get(f, "bar") && !(bool)Get(f, "tape")
                    && Distance((Color)Get(f, "a"), ea) < 4,
                    "bar=" + Get(f, "bar") + " tape=" + Get(f, "tape") + " " + fmt((Color)Get(f, "a")));
            }

            // 固定日程：每条自己的 styleId 优先于「固定日程」类的配色（旧规则不回退）
            var lunch = st.ScheduleOf("lunch");
            lunch.styleId = "lv-kongque";
            var fixEv = mk("break", "午休");
            fixEv.id = "fix:" + lunch.id;
            ReminderStyles.Resolve("lv-kongque", theme, out ea, out eb, out eink);
            using (var f = new ScreenReminderForm(st, fixEv, theme, scr, tip, null))
            {
                Ok("固定日程的自己配色优先于类别配色", Distance((Color)Get(f, "a"), ea) < 4,
                    fmt((Color)Get(f, "a")) + " / 期望 " + fmt(ea));
            }
        }

        // ---- 5g. 卡片第二行：午休没配好，也不能把晚休一起吞掉 ----
        {
            Func<Settings, DateTime, CardStatus> build = delegate(Settings st2, DateTime at)
            {
                var snap = new AttendanceSnapshot();
                snap.ok = true;
                snap.clockIn = at.Date.AddHours(9);
                return StatusBuilder.Build(st2, snap, at, Themes.Get("ivory"));
            };

            // 内置午休只填了开始时间、没有结束时间（用户把午休改成 17:00 就是这个状态）
            var broken = new Settings();
            broken.lark.enabled = false;
            broken.calendarEnabled = false;
            broken.NormalizeSchedules();
            broken.lunchStart = "17:00";
            broken.lunchEnd = "17:00";
            broken.ScheduleOf("lunch").start = "17:00";
            broken.ScheduleOf("lunch").end = "";
            broken.eveningEnabled = true;
            broken.eveningStart = "17:50";
            broken.eveningEnd = "19:00";
            broken.ScheduleOf("evening").start = "17:50";
            broken.ScheduleOf("evening").end = "19:00";
            var nowAt = DateTime.Today.AddHours(11).AddMinutes(16);
            var stb = build(broken, nowAt);
            Ok("午休没配好时晚休照样显示",
                stb.lunch == LunchState.EveningBefore && stb.lunchLabel == "距晚休",
                stb.lunch + " / " + stb.lunchLabel + " " + stb.lunchValue);

            // 老版本把午休时段建成普通日程：内置午休坏掉时拿它顶上
            var withCustom = new Settings();
            withCustom.lark.enabled = false;
            withCustom.calendarEnabled = false;
            withCustom.NormalizeSchedules();
            withCustom.lunchStart = "17:00";
            withCustom.lunchEnd = "17:00";
            withCustom.ScheduleOf("lunch").start = "17:00";
            withCustom.ScheduleOf("lunch").end = "";
            withCustom.schedules.Add(FixedSchedule.Make("c-lunch", "custom", "午休", "11:50", "13:30", "theme"));
            var stc = build(withCustom, nowAt);
            Ok("午休没配好时用午休时段的普通日程顶上",
                stc.lunch == LunchState.Before && stc.lunchLabel == "距午休" && stc.lunchValue == "34m",
                stc.lunch + " / " + stc.lunchLabel + " " + stc.lunchValue);

            // 正常配置下还是「距午休」
            var normal = new Settings();
            normal.lark.enabled = false;
            normal.calendarEnabled = false;
            normal.NormalizeSchedules();
            normal.lunchStart = "11:50";
            normal.lunchEnd = "13:30";
            normal.ScheduleOf("lunch").start = "11:50";
            normal.ScheduleOf("lunch").end = "13:30";
            var stn = build(normal, nowAt);
            Ok("午休正常时显示距午休",
                stn.lunch == LunchState.Before && stn.lunchLabel == "距午休" && stn.lunchValue == "34m",
                stn.lunch + " / " + stn.lunchLabel + " " + stn.lunchValue);
        }

        // ---- 5h. 进度条外发光的颜色跟着条子走（最后半小时条子是彩虹，光也得是） ----
        {
            var gs = new Settings();
            gs.lark.enabled = false;
            gs.calendarEnabled = false;
            gs.ui.edge = "free";
            gs.ui.theme = "lv-kongque";
            gs.ui.cardGlow = "none";
            gs.ui.reducedMotion = true;
            using (var form = new WidgetForm(new SettingsStore(), gs))
            {
                Set(form, "scale", 1.5f);
                Set(form, "collapsed", false);
                form.MinimumSize = Size.Empty;
                form.Size = new Size(420, 282);
                Set(form, "snapshot", new AttendanceSnapshot { ok = true, clockIn = DateTime.Today.AddHours(9) });
                Call(form, "Recompute");
                var st2 = Get(form, "status");
                st2.GetType().GetProperty("progress").SetValue(st2, 0.55, null);
                st2.GetType().GetProperty("targetIso").SetValue(
                    st2, DateTime.Now.AddMinutes(10).ToString("yyyy-MM-ddTHH:mm:ss"), null);
                using (var bmp = new Bitmap(420, 282))
                {
                    bmp.SetResolution(144, 144);
                    using (var g = Graphics.FromImage(bmp))
                        Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 282)));
                    int barY = (int)Call(form, "S", 102f);
                    int barH = (int)Call(form, "S", 4f);
                    Color barPx = bmp.GetPixel(200, barY + barH / 2);
                    Color haloPx = bmp.GetPixel(200, Math.Max(0, barY - 4));
                    Color accent = Themes.Get("lv-kongque").accent;
                    Ok("进度条外发光的颜色跟着条子走",
                        Distance(haloPx, barPx) < Distance(haloPx, accent),
                        "光 " + fmt(haloPx) + " / 条 " + fmt(barPx) + " / 主题色 " + fmt(accent));
                }
                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }
        }

        // ---- 5h2. 进度条光效「自然均匀」（v5.0.1 视觉修复）：平滑衰减、左端不串色、光带无硬折角 ----
        {
            Func<Settings, double, bool, bool, Bitmap> shot = delegate(Settings cfg, double progress, bool hot, bool flow)
            {
                cfg.lark.enabled = false;
                cfg.calendarEnabled = false;
                cfg.ui.edge = "free";
                cfg.ui.cardGlow = "none";
                cfg.ui.reducedMotion = !flow;
                using (var form = new WidgetForm(new SettingsStore(), cfg))
                {
                    Set(form, "scale", 1.5f);
                    Set(form, "snapshot", new AttendanceSnapshot { ok = true, clockIn = DateTime.Today.AddHours(9) });
                    Set(form, "collapsed", false);
                    form.MinimumSize = Size.Empty;
                    form.Size = new Size(420, 282);
                    Call(form, "Recompute");
                    var st = Get(form, "status");
                    st.GetType().GetProperty("progress").SetValue(st, progress, null);
                    // 探针按 scale=1.5 出图，字号也跟着 1.5× 放大后，那颗大数字会盖住
                    // 取样点（barY-30 那行）；这里只验进度条光效，把大数字清掉再画。
                    st.GetType().GetProperty("big").SetValue(st, "", null);
                    if (hot)
                        st.GetType().GetProperty("targetIso").SetValue(st,
                            DateTime.Now.AddMinutes(10).ToString("yyyy-MM-ddTHH:mm:ss"), null);
                    Set(form, "flowPhase", flow ? 0.5 : 0.0);
                    var bmp = new Bitmap(420, 282);
                    using (var g = Graphics.FromImage(bmp))
                        Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, 420, 282)));
                    Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
                    return bmp;
                }
            };
            int barY = 153, barH = 6;

            using (var nm = shot(new Settings(), 0.62, false, false))
            {
                Color bg = nm.GetPixel(150, barY - 30);
                double inner = RelLum(nm.GetPixel(150, barY - 2)) - RelLum(bg);
                double outer = RelLum(nm.GetPixel(150, Math.Max(0, barY - 13))) - RelLum(bg);
                double prev = inner, maxStep = 0;
                bool mono = true;
                for (int d = 3; d <= 13; d++)
                {
                    double v = RelLum(nm.GetPixel(150, barY - d)) - RelLum(bg);
                    if (v > prev + 0.003) mono = false;
                    maxStep = Math.Max(maxStep, prev - v);
                    prev = v;
                }
                Ok("进度条外发光由内向外平滑衰减（没有硬边）",
                    inner > 0.02 && outer < inner * 0.30 && mono && maxStep < inner * 0.45,
                    "内 " + (inner * 255).ToString("0.0") + "/255 外 " + (outer * 255).ToString("0.0")
                    + "/255 单调=" + mono + " 最大跳变 " + (maxStep * 255).ToString("0.0"));
            }

            using (var hotShot = shot(new Settings(), 0.55, true, false))
            {
                Color left = hotShot.GetPixel(22, barY + barH / 2);
                Ok("进度条热模式外发光左端不串右端粉色（渐变没有平铺）",
                    left.R > left.B + 2, "左端光 " + fmt(left) + "（应偏黄绿，不能偏粉）");
            }

            using (var on = shot(new Settings(), 0.60, false, true))
            using (var off = shot(new Settings(), 0.60, false, false))
            {
                double peak = 0, maxStep = 0, prevExtra = 0;
                int peakAt = 0;
                for (int x = 30; x <= 245; x++)
                {
                    double extra = RelLum(on.GetPixel(x, barY + barH / 2)) - RelLum(off.GetPixel(x, barY + barH / 2));
                    if (extra > peak) { peak = extra; peakAt = x; }
                    if (x > 30) maxStep = Math.Max(maxStep, Math.Abs(extra - prevExtra));
                    prevExtra = extra;
                }
                Ok("进度条流光横向平滑（光带两头没有硬折角）",
                    peak > 0.01 && maxStep < peak * 0.16,
                    "峰值 " + (peak * 255).ToString("0.0") + "/255 @x=" + peakAt
                    + " 最大跳变 " + (maxStep * 255).ToString("0.0"));
            }
        }
        // ---- 5i. 右键胶囊菜单：几何、主题配色、原地长开 ----
        {
            // v3.6.0：菜单从 4 颗加到 6 颗（多了「预览通知」「检查更新」），列高 = 6×40 + 5×8 = 280
            Ok("胶囊几何：6 颗 124×40、间距 8、列高 280、长开 246",
                BubbleMenuForm.PillWDip == 124 && BubbleMenuForm.PillHDip == 40
                && BubbleMenuForm.PillGapDip == 8 && BubbleMenuForm.PillRadiusDip == 20
                && BubbleMenuForm.Labels.Length == 6 && BubbleMenuForm.ColumnHDip == 280
                && BubbleMenuForm.PanelWDip == 246
                && BubbleMenuForm.ExtraHDip(BubbleAction.Theme) == 168
                && BubbleMenuForm.ExtraHDip(BubbleAction.Clock) == 130
                && BubbleMenuForm.ExtraHDip(BubbleAction.Schedule) == 222
                && BubbleMenuForm.ExtraHDip(BubbleAction.Preview) == 258
                && BubbleMenuForm.ExtraHDip(BubbleAction.Update) == 378
                && BubbleMenuForm.ItemHDip(BubbleAction.Theme) == 208
                && BubbleMenuForm.ItemHDip(BubbleAction.Clock) == 170
                && BubbleMenuForm.ItemHDip(BubbleAction.Schedule) == 262
                && BubbleMenuForm.ItemHDip(BubbleAction.Preview) == 298
                && BubbleMenuForm.ItemHDip(BubbleAction.Update) == 418,
                BubbleMenuForm.PillWDip + "x" + BubbleMenuForm.PillHDip + " 列高 " + BubbleMenuForm.ColumnHDip
                + " 长开 168/130/222/258/378（+40 头 = 208/170/262/298/418）");

            var bs = new Settings();
            bs.lark.enabled = false;
            bs.calendarEnabled = false;
            bs.ui.theme = "midnight";
            bs.ui.alwaysOnTop = true;
            var card = new Rectangle(0, 300, 224, 68);
            using (var m = new BubbleMenuForm(bs, Themes.Get("midnight"), card, true, null, null, null, null, null))
            {
                float sc = (float)Get(m, "scale");
                Func<float, int> s = delegate(float d) { return (int)Math.Round(d * sc); };
                var rects = (Rectangle[])Get(m, "pillRects");
                Ok("六颗胶囊同宽同高、竖排等距",
                    rects.Length == 6 && rects[0].Width == s(124) && rects[0].Height == s(40)
                    && rects[3].Width == s(124) && rects[3].Height == s(40)
                    && rects[1].Top - rects[0].Top == s(48) && rects[5].Top - rects[4].Top == s(48)
                    && rects[5].Bottom <= m.Height,
                    rects.Length + " 颗，第一颗 " + rects[0].Width + "x" + rects[0].Height + "，末颗底边 " + rects[5].Bottom);
                Ok("卡片贴左时胶囊开在右边", (bool)Get(m, "toRight"), "toRight=" + Get(m, "toRight"));

                Set(m, "openedAt", Environment.TickCount - 5000);
                using (var bmp = new Bitmap(m.Width, m.Height))
                {
                    using (var g = Graphics.FromImage(bmp))
                        Call(m, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, m.Width, m.Height)));
                    Color center = bmp.GetPixel(rects[0].Left + rects[0].Width / 2, rects[0].Top + rects[0].Height / 2);
                    Color corner = bmp.GetPixel(1, 1);
                    Color round = bmp.GetPixel(rects[0].Left + 1, rects[0].Top + 1);
                    Color bg = Themes.Get("midnight").bgTop;
                    Ok("胶囊底色跟主题走（不是固定黑）",
                        Distance(center, bg) < 50 && center.A > 200 && corner.A < 30 && round.A < 90,
                        "中心 " + fmt(center) + " / 主题底 " + fmt(bg) + " / 角 a=" + corner.A);

                    // 点「修改主题」：原地长开，头还在，下面出 8 个色卡
                    Call(m, "OpenItem", 1);
                    int extra = (int)Call(m, "S", (float)BubbleMenuForm.ExtraHDip(BubbleAction.Theme));
                    Set(m, "animating", false);
                    Set(m, "openExtra", (double)extra);
                    Set(m, "openTo", (double)extra);
                    var item = (Rectangle)Call(m, "ItemRect", 1);
                    using (var g = Graphics.FromImage(bmp))
                        Call(m, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, m.Width, m.Height)));
                    Color head = bmp.GetPixel(item.Left + item.Width / 2, item.Top + s(20));
                    Ok("点开后胶囊头还在、宽度长到 246",
                        item.Width == s(246) && item.Height == s(208) && head.A > 200,
                        item.Width + "x" + item.Height + " 头 a=" + head.A);

                    int chips = 0;
                    for (int y = item.Top + s(50); y < item.Top + s(112); y++)
                        for (int x = item.Left + s(12); x < item.Right - s(12); x++)
                        {
                            Color px = bmp.GetPixel(x, y);
                            if (px.A > 180 && Math.Abs(px.R - px.G) + Math.Abs(px.G - px.B) > 40) chips++;
                        }
                    Ok("长开的卡片里有主题色卡", chips > 30, chips + " 个有色像素");

                    // 主题面板：一屏 4×3 = 12 张 + 底部「新建主题」，滚轮能往下滚
                    int themeHits = 0, itemHits = 0;
                    bool hasNew = false;
                    foreach (object h in (System.Collections.IEnumerable)Get(m, "hits"))
                    {
                        string key = (string)h.GetType().GetField("key").GetValue(h);
                        if (key != null && key.StartsWith("theme:", StringComparison.Ordinal)) themeHits++;
                        if (key == "newtheme") hasNew = true;
                        itemHits++;
                    }
                    Ok("主题面板一屏 12 张色卡 + 新建主题",
                        themeHits == 12 && hasNew, themeHits + " 张 / 新建=" + hasNew + " / 总命中 " + itemHits);

                    var view = (Rectangle)Call(m, "ThemeView", item);
                    int scroll0 = (int)Get(m, "themeScroll");
                    Call(m, "OnMouseWheel", new MouseEventArgs(MouseButtons.None, 0, view.Left + s(6), view.Top + s(20), -120));
                    int scroll1 = (int)Get(m, "themeScroll");
                    Ok("滚轮往下滚一行", scroll1 == scroll0 + s(40), scroll0 + " → " + scroll1 + "（期望 +" + s(40) + "）");

                    for (int i = 0; i < 20; i++)
                        Call(m, "OnMouseWheel", new MouseEventArgs(MouseButtons.None, 0, view.Left + s(6), view.Top + s(20), -120));
                    int scroll2 = (int)Get(m, "themeScroll");
                    int max = (int)Call(m, "ThemeMaxScroll", view);
                    Ok("滚到底就停住", scroll2 == max && max > 0, scroll2 + " / max " + max);

                    themeHits = 0;
                    foreach (object h in (System.Collections.IEnumerable)Get(m, "hits"))
                    {
                        string key = (string)h.GetType().GetField("key").GetValue(h);
                        if (key != null && key.StartsWith("theme:", StringComparison.Ordinal)) themeHits++;
                    }
                    // 39 套 = 9 行整 + 最后一行 3 张，滚到底看到的是 4+4+3 = 11~12 张
                    Ok("滚过之后只留窗口里的那几张", themeHits >= 11 && themeHits <= 12, themeHits + " 张");

                    // v3.6.0：第 5 颗「预览通知」——2 列 × 3 行 6 个 chip，命中区跟着绘制位置走
                    Call(m, "OpenItem", (int)BubbleAction.Preview);
                    int pExtra = (int)Call(m, "S", (float)BubbleMenuForm.ExtraHDip(BubbleAction.Preview));
                    Set(m, "animating", false);
                    Set(m, "openExtra", (double)pExtra);
                    Set(m, "openTo", (double)pExtra);
                    Set(m, "closeExtra", 0.0);
                    Set(m, "closeTo", 0.0);
                    Call(m, "LayoutWindow");
                    var pItem = (Rectangle)Call(m, "ItemRect", (int)BubbleAction.Preview);
                    var pChips = new Rectangle[BubbleMenuForm.PreviewKeys.Length];
                    for (int i = 0; i < pChips.Length; i++)
                        pChips[i] = (Rectangle)Call(m, "PreviewChipRect", pItem, i);
                    var pKeys = new System.Collections.Generic.List<string>();
                    foreach (object h in (System.Collections.IEnumerable)Get(m, "hits"))
                        pKeys.Add((string)h.GetType().GetField("key").GetValue(h));
                    bool pKeyOk = pKeys.Count == 7;
                    for (int i = 0; pKeyOk && i < 7; i++)
                        pKeyOk = pKeys[i] == "preview:" + BubbleMenuForm.PreviewKeys[i];
                    bool pChipOk = pItem.Width == s(246) && pItem.Height == s(40) + pExtra
                        && pChips[0].X == pItem.X + s(12) && pChips[0].Y == pItem.Y + s(62)
                        && pChips[0].Height == s(42)
                        && pChips[1].Y == pChips[0].Y && pChips[1].X == pChips[0].Right + s(8)
                        && pChips[2].X == pChips[0].X && pChips[2].Y == pChips[0].Y + s(50)
                        && pChips[5].Y == pChips[2].Y + s(50) && pChips[5].Bottom <= pItem.Bottom
                        && pChips[6].X == pChips[4].X && pChips[6].Y == pChips[4].Y + s(50)
                        && pChips[6].Bottom <= pItem.Bottom;
                    Ok("预览面板 2 列 × 4 行 7 个 chip（含目标达成），命中区和绘制位置一一对应",
                        pKeyOk && pChipOk,
                        pKeys.Count + " 个命中区 / chip0=" + pChips[0] + " chip5=" + pChips[5]);

                    // v3.6.0：第 6 颗「检查更新」——Widget 推状态，胶囊里的按钮跟着变
                    Call(m, "OpenItem", (int)BubbleAction.Update);
                    int uExtra = (int)Call(m, "S", (float)BubbleMenuForm.ExtraHDip(BubbleAction.Update));
                    Set(m, "animating", false);
                    Set(m, "openExtra", (double)uExtra);
                    Set(m, "openTo", (double)uExtra);
                    Set(m, "closeExtra", 0.0);
                    Set(m, "closeTo", 0.0);
                    Call(m, "LayoutWindow");
                    Func<string[]> uKeys = delegate
                    {
                        var ks = new System.Collections.Generic.List<string>();
                        foreach (object h in (System.Collections.IEnumerable)Get(m, "hits"))
                            ks.Add((string)h.GetType().GetField("key").GetValue(h));
                        return ks.ToArray();
                    };
                    bool idleHasCheck = Array.IndexOf(uKeys(), "update:check") >= 0
                        && Array.IndexOf(uKeys(), "update:page") >= 0;
                    m.SetUpdateState(UpdatePhase.Checking, "", "正在检查", "", 0, false);
                    bool checking = m.CurrentUpdatePhase == UpdatePhase.Checking
                        && Array.IndexOf(uKeys(), "update:check") < 0;
                    m.SetUpdateState(UpdatePhase.Available, "3.6.1", "有新版本", "1. 预览通知\n2. 磨砂玻璃", 0, true);
                    bool avail = m.CurrentUpdatePhase == UpdatePhase.Available
                        && Array.IndexOf(uKeys(), "update:apply") >= 0;
                    m.SetUpdateState(UpdatePhase.Downloading, "3.6.1", "", "", 42, true);
                    bool downloading = m.CurrentUpdatePhase == UpdatePhase.Downloading
                        && Array.IndexOf(uKeys(), "update:check") < 0 && Array.IndexOf(uKeys(), "update:apply") < 0;
                    m.SetUpdateState(UpdatePhase.Ready, "3.6.1", "", "", 100, true);
                    bool ready = m.CurrentUpdatePhase == UpdatePhase.Ready
                        && Array.IndexOf(uKeys(), "update:apply") >= 0;
                    m.SetUpdateState(UpdatePhase.UpToDate, "3.6.0", "已经是最新", "", 0, false);
                    bool upToDate = m.CurrentUpdatePhase == UpdatePhase.UpToDate
                        && Array.IndexOf(uKeys(), "update:check") >= 0;
                    m.SetUpdateState(UpdatePhase.Error, "", "网络不通", "", 0, false);
                    bool errored = m.CurrentUpdatePhase == UpdatePhase.Error
                        && Array.IndexOf(uKeys(), "update:check") >= 0;
                    Ok("检查更新面板：七个状态对应的按钮（检查 / 立即更新 / 链接）都对",
                        idleHasCheck && checking && avail && downloading && ready && upToDate && errored,
                        "idle=" + idleHasCheck + " checking=" + checking + " available=" + avail
                        + " downloading=" + downloading + " ready=" + ready + " upToDate=" + upToDate + " error=" + errored);

                    // v4.0.0：检查更新页底部「更新记录」——一屏 5 行，滚轮看完所有大版本
                    // （上面的状态断言已经把 Update 展开并停在 openExtra=openTo，这里不再 OpenItem，
                    //   否则会命中「再点一次收起」而把面板关掉）
                    Set(m, "animating", false);
                    Set(m, "openExtra", (double)uExtra);
                    Set(m, "openTo", (double)uExtra);
                    Set(m, "closeExtra", 0.0);
                    Set(m, "closeTo", 0.0);
                    Call(m, "LayoutWindow");
                    Set(m, "openedAt", Environment.TickCount - 5000);
                    m.SetUpdateState(UpdatePhase.Available, "4.0.1", "有新版本", "4.0.0", 0, true);
                    var uItem = (Rectangle)Call(m, "ItemRect", (int)BubbleAction.Update);
                    var logView = (Rectangle)Call(m, "ChangelogView", uItem);
                    int logMax = (int)Call(m, "ChangelogMaxScroll", logView);
                    int logRows = BubbleMenuForm.UpdateLogViewHDip / BubbleMenuForm.UpdateLogRowHDip;
                    Ok("检查更新卡片长高到能放下可展开的变更记录区（216 → 418）",
                        BubbleMenuForm.ExtraHDip(BubbleAction.Update) > 216
                        && uItem.Height == s(BubbleMenuForm.PillHDip + BubbleMenuForm.ExtraHDip(BubbleAction.Update))
                        && uItem.Bottom <= m.Height,
                        "extra=" + BubbleMenuForm.ExtraHDip(BubbleAction.Update)
                        + " item=" + uItem.Width + "x" + uItem.Height + " window=" + m.Height);
                    Ok("变更记录是可滚动列表（默认展开最新一条），按钮 / 链接都不压列表",
                        logRows >= 5 && UpdateChangelog.Entries.Count > logRows
                        && logView.Top >= ((Rectangle)Call(m, "UpdateLinkRect", uItem)).Bottom
                        && logView.Bottom <= uItem.Bottom && logMax > 0
                        && (int)Call(m, "ChangelogContentHeight") > logView.Height,
                        logRows + " 行 / 条目 " + UpdateChangelog.Entries.Count + " / view=" + logView
                        + " / max=" + logMax + " / 内容=" + Call(m, "ChangelogContentHeight"));

                    int log0 = (int)Get(m, "changelogScroll");
                    Call(m, "OnMouseWheel", new MouseEventArgs(MouseButtons.None, 0,
                        logView.Left + s(6), logView.Top + s(10), -120));
                    int log1 = (int)Get(m, "changelogScroll");
                    Ok("变更记录滚轮往下滚一行",
                        log1 == log0 + s(BubbleMenuForm.UpdateLogRowHDip) && log1 > 0,
                        log0 + " → " + log1 + "（期望 +" + s(BubbleMenuForm.UpdateLogRowHDip) + "）");

                    for (int i = 0; i < 300; i++)
                        Call(m, "OnMouseWheel", new MouseEventArgs(MouseButtons.None, 0,
                            logView.Left + s(6), logView.Top + s(10), -120));
                    int logBottom = (int)Get(m, "changelogScroll");
                    for (int i = 0; i < 300; i++)
                        Call(m, "OnMouseWheel", new MouseEventArgs(MouseButtons.None, 0,
                            logView.Left + s(6), logView.Top + s(10), 120));
                    int logTop = (int)Get(m, "changelogScroll");
                    Ok("变更记录滚到底 / 滚到顶都 clamp 在 0..max",
                        logBottom == logMax && logTop == 0 && logMax > 0,
                        "bottom=" + logBottom + " / max=" + logMax + " / top=" + logTop);

                    using (var log0Bmp = new Bitmap(m.Width, m.Height))
                    using (var log1Bmp = new Bitmap(m.Width, m.Height))
                    {
                        using (var g = Graphics.FromImage(log0Bmp))
                            Call(m, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, m.Width, m.Height)));
                        for (int i = 0; i < 30; i++)
                            Call(m, "OnMouseWheel", new MouseEventArgs(MouseButtons.None, 0,
                                logView.Left + s(6), logView.Top + s(10), -120));
                        using (var g = Graphics.FromImage(log1Bmp))
                            Call(m, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, m.Width, m.Height)));
                        int diff = 0;
                        for (int y = logView.Top; y < logView.Bottom; y++)
                            for (int x = logView.Left; x < logView.Right; x++)
                                if (log0Bmp.GetPixel(x, y) != log1Bmp.GetPixel(x, y)) diff++;
                        Ok("变更记录区真的画了内容，滚动会换行", diff > 100, diff + " 个像素不同");
                    }
                }
                m.CloseMenu();
            }

            // ---- v4.0.0 更新记录：一句话摘要 + 点行展开完整要点 ----
            {
                var cs = new Settings();
                cs.lark.enabled = false;
                cs.calendarEnabled = false;
                cs.ui.theme = "midnight";
                cs.ui.alwaysOnTop = true;
                var card2 = new Rectangle(0, 300, 224, 68);
                using (var m = new BubbleMenuForm(cs, Themes.Get("midnight"), card2, true, null, null, null, null, null))
                {
                    Call(m, "OpenItem", (int)BubbleAction.Update);
                    int extra = (int)Call(m, "S", (float)BubbleMenuForm.ExtraHDip(BubbleAction.Update));
                    Set(m, "animating", false);
                    Set(m, "openExtra", (double)extra);
                    Set(m, "openTo", (double)extra);
                    Set(m, "closeExtra", 0.0);
                    Set(m, "closeTo", 0.0);
                    Call(m, "LayoutWindow");
                    Set(m, "openedAt", Environment.TickCount - 5000);
                    float sc = (float)Get(m, "scale");
                    Func<float, int> s = delegate(float d) { return (int)Math.Round(d * sc); };
                    var item = (Rectangle)Call(m, "ItemRect", (int)BubbleAction.Update);
                    var view = (Rectangle)Call(m, "ChangelogView", item);
                    int open0 = (int)Get(m, "changelogOpen");
                    int h0open = (int)Call(m, "ChangelogRowHeight", 0);
                    int h1closed = (int)Call(m, "ChangelogRowHeight", 1);
                    int contentOpen = (int)Call(m, "ChangelogContentHeight");
                    int maxOpen = (int)Call(m, "ChangelogMaxScroll", view);
                    Ok("更新记录默认展开最新一条，展开行比收起行高",
                        open0 == 0 && h0open > h1closed && h1closed > 0 && contentOpen > view.Height,
                        "open=" + open0 + " 行高0=" + h0open + " 行高1=" + h1closed
                        + " 内容=" + contentOpen + " 视口=" + view.Height);

                    Call(m, "RunHit", "changelog:0");
                    int openC = (int)Get(m, "changelogOpen");
                    int h0closed = (int)Call(m, "ChangelogRowHeight", 0);
                    int contentClosed = (int)Call(m, "ChangelogContentHeight");
                    int maxClosed = (int)Call(m, "ChangelogMaxScroll", view);
                    Ok("点已展开的行收起，行高与滚动范围同步变小",
                        openC == -1 && h0closed < h0open && contentClosed < contentOpen && maxClosed < maxOpen,
                        "open=" + openC + " 行高 " + h0open + "→" + h0closed + " 内容 "
                        + contentOpen + "→" + contentClosed + " max " + maxOpen + "→" + maxClosed);

                    Call(m, "RunHit", "changelog:0");
                    int openE = (int)Get(m, "changelogOpen");
                    int h0again = (int)Call(m, "ChangelogRowHeight", 0);
                    Ok("再点一次重新展开，行高回到展开态",
                        openE == 0 && h0again == h0open
                        && (int)Call(m, "ChangelogContentHeight") == contentOpen,
                        "open=" + openE + " 行高=" + h0again);

                    Call(m, "RunHit", "changelog:1");
                    int open1 = (int)Get(m, "changelogOpen");
                    int h0when1 = (int)Call(m, "ChangelogRowHeight", 0);
                    int h1open = (int)Call(m, "ChangelogRowHeight", 1);
                    bool rowHitKeys = false;
                    foreach (object h in (System.Collections.IEnumerable)Get(m, "hits"))
                    {
                        string key = (string)h.GetType().GetField("key").GetValue(h);
                        if (key == "changelog:0" || key == "changelog:1") rowHitKeys = true;
                    }
                    Ok("点另一行改成展开它（同时只展开一条），行命中区存在",
                        open1 == 1 && h0when1 == h0closed && h1open > h1closed && rowHitKeys,
                        "open=" + open1 + " 行高0=" + h0when1 + " 行高1=" + h1open + " hits=" + rowHitKeys);

                    Call(m, "RunHit", "changelog:1");
                    Ok("再点已展开的行就全部收起",
                        (int)Get(m, "changelogOpen") == -1, "open=" + Get(m, "changelogOpen"));

                    // 展开后滚到底再收起：scroll 必须按新内容高度 clamp
                    Call(m, "RunHit", "changelog:1");
                    // 滚到不能再滚为止（条目数量会随版本增加，别写死次数）
                    int lastScroll = -1;
                    for (int i = 0; i < 500; i++)
                    {
                        Call(m, "OnMouseWheel", new MouseEventArgs(MouseButtons.None, 0,
                            view.Left + s(6), view.Top + s(10), -120));
                        int nowScroll = (int)Get(m, "changelogScroll");
                        if (nowScroll == lastScroll) break;
                        lastScroll = nowScroll;
                    }
                    int atBottom = (int)Get(m, "changelogScroll");
                    int maxExpanded = (int)Call(m, "ChangelogMaxScroll", view);
                    Call(m, "RunHit", "changelog:1");
                    int afterCollapse = (int)Get(m, "changelogScroll");
                    int maxCollapsed2 = (int)Call(m, "ChangelogMaxScroll", view);
                    Ok("展开 / 收起后滚动范围重算，滚轮位置 clamp 在新范围内",
                        atBottom == maxExpanded && afterCollapse <= maxCollapsed2 && maxCollapsed2 < maxExpanded,
                        "滚到底=" + atBottom + "/" + maxExpanded + " 收起后=" + afterCollapse + "/" + maxCollapsed2);

                    // 完整要点真的画出来：收起 / 展开同一区域像素明显不同
                    Set(m, "changelogOpen", -1);
                    Call(m, "BuildHits");
                    int diffPx = 0;
                    using (var closedBmp = RenderForm(m, m.Width, m.Height))
                    {
                        Call(m, "RunHit", "changelog:0");
                        using (var openBmp = RenderForm(m, m.Width, m.Height))
                        {
                            for (int y = view.Top; y < view.Bottom; y++)
                                for (int x = view.Left; x < view.Right; x++)
                                    if (closedBmp.GetPixel(x, y) != openBmp.GetPixel(x, y)) diffPx++;
                        }
                    }
                    Ok("展开后完整要点在可视区里画出来（收起 / 展开像素不同）",
                        diffPx > 300, diffPx + " 个像素不同");
                }
            }

            // ---- v4.0.0 检查更新：下载读条留在气泡里，点下载不关气泡 ----
            {
                var ds = new Settings();
                ds.lark.enabled = false;
                ds.calendarEnabled = false;
                ds.ui.theme = "midnight";
                ds.ui.alwaysOnTop = true;
                var card3 = new Rectangle(0, 300, 224, 68);
                int applyCalls = 0;
                using (var m = new BubbleMenuForm(ds, Themes.Get("midnight"), card3, true, null, null, null, null, null,
                    null, null, null, delegate { applyCalls++; }))
                {
                    Call(m, "OpenItem", (int)BubbleAction.Update);
                    int extra = (int)Call(m, "S", (float)BubbleMenuForm.ExtraHDip(BubbleAction.Update));
                    Set(m, "animating", false);
                    Set(m, "openExtra", (double)extra);
                    Set(m, "openTo", (double)extra);
                    Set(m, "closeExtra", 0.0);
                    Set(m, "closeTo", 0.0);
                    Call(m, "LayoutWindow");
                    Set(m, "openedAt", Environment.TickCount - 5000);
                    float sc = (float)Get(m, "scale");
                    Func<float, int> s = delegate(float d) { return (int)Math.Round(d * sc); };
                    var item = (Rectangle)Call(m, "ItemRect", (int)BubbleAction.Update);
                    var btn = (Rectangle)Call(m, "UpdatePrimaryRect", item);
                    var bar = new Rectangle(btn.X, item.Y + s(100), btn.Width, s(8));

                    m.SetUpdateState(UpdatePhase.Available, "4.0.1", "有新版本", "4.0.0", 0, true);
                    Call(m, "RunHit", "update:apply");
                    Ok("Available 点「立即更新（全量）」：开始下载但气泡不关",
                        applyCalls == 1 && !m.IsDisposed && !m.IsClosing,
                        "apply=" + applyCalls + " disposed=" + m.IsDisposed + " closing=" + m.IsClosing);

                    m.SetUpdateState(UpdatePhase.Downloading, "4.0.1", "", "", 42, true);
                    bool busyKey = false, noApplyHit = true;
                    foreach (object h in (System.Collections.IEnumerable)Get(m, "hits"))
                    {
                        string key = (string)h.GetType().GetField("key").GetValue(h);
                        if (key == "update:busy") busyKey = true;
                        if (key == "update:apply" || key == "update:check") noApplyHit = false;
                    }
                    Call(m, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1,
                        btn.Left + btn.Width / 2, btn.Top + btn.Height / 2, 0));
                    Ok("Downloading：主按钮显示下载中、命中区吞掉点击、不重复下载也不关气泡",
                        (int)Get(m, "updatePercent") == 42 && busyKey && noApplyHit
                        && applyCalls == 1 && !m.IsDisposed && !m.IsClosing,
                        "percent=" + Get(m, "updatePercent") + " busy=" + busyKey + " applyHit=" + !noApplyHit
                        + " apply=" + applyCalls + " disposed=" + m.IsDisposed);

                    Color accent = Themes.Get("midnight").accent;
                    Color bar42, bar0;
                    using (var bmp = RenderForm(m, m.Width, m.Height))
                        bar42 = bmp.GetPixel(bar.X + bar.Width / 4, bar.Y + bar.Height / 2);
                    m.SetUpdateState(UpdatePhase.Downloading, "4.0.1", "", "", 0, true);
                    using (var bmp = RenderForm(m, m.Width, m.Height))
                        bar0 = bmp.GetPixel(bar.X + bar.Width / 4, bar.Y + bar.Height / 2);
                    Ok("下载中气泡内画进度条，填充比例跟着 updatePercent",
                        Distance(bar42, accent) + 24 < Distance(bar0, accent),
                        "42% " + fmt(bar42) + " / 0% " + fmt(bar0) + " / 主题色 " + fmt(accent));

                    m.SetUpdateState(UpdatePhase.Downloading, "4.0.1", "", "", 42, true);
                    int textDiff = 0;
                    using (var b42 = RenderForm(m, m.Width, m.Height))
                    {
                        m.SetUpdateState(UpdatePhase.Downloading, "4.0.1", "", "", 87, true);
                        using (var b87 = RenderForm(m, m.Width, m.Height))
                        {
                            int top = item.Y + s(68), bottom = item.Y + s(92);
                            for (int y = top; y < bottom; y++)
                                for (int x = btn.X; x < btn.Right; x++)
                                    if (b42.GetPixel(x, y) != b87.GetPixel(x, y)) textDiff++;
                        }
                    }
                    Ok("下载百分比文案随 updatePercent 同步（42% → 87%）",
                        textDiff > 30, textDiff + " 个像素不同");

                    m.SetUpdateState(UpdatePhase.Error, "", "下载失败：网络不通", "", 0, false);
                    bool errHit = false;
                    foreach (object h in (System.Collections.IEnumerable)Get(m, "hits"))
                    {
                        string key = (string)h.GetType().GetField("key").GetValue(h);
                        if (key == "update:check") errHit = true;
                    }
                    Ok("下载失败在页面显示错误状态与原因（按钮回到检查更新）",
                        m.CurrentUpdatePhase == UpdatePhase.Error && errHit
                        && (string)Get(m, "updateDetail") == "下载失败：网络不通",
                        "phase=" + m.CurrentUpdatePhase + " detail=" + Get(m, "updateDetail") + " checkHit=" + errHit);

                    m.SetUpdateState(UpdatePhase.Ready, "4.0.1", "", "", 100, true);
                    Call(m, "RunHit", "update:apply");
                    Ok("Ready 点按钮才关闭气泡并执行替换重启",
                        applyCalls == 2 && m.IsDisposed, "apply=" + applyCalls + " disposed=" + m.IsDisposed);
                }

                // Checking：只显示「正在检查…」，点主按钮也不关气泡、不重复检查
                int checkCalls = 0, apply2 = 0;
                using (var m = new BubbleMenuForm(ds, Themes.Get("midnight"), card3, true, null, null, null, null, null,
                    null, null, delegate { checkCalls++; }, delegate { apply2++; }))
                {
                    Call(m, "OpenItem", (int)BubbleAction.Update);
                    int firstCheck = checkCalls;
                    m.SetUpdateState(UpdatePhase.Checking, "", "正在检查", "", 0, false);
                    int extra = (int)Call(m, "S", (float)BubbleMenuForm.ExtraHDip(BubbleAction.Update));
                    Set(m, "animating", false);
                    Set(m, "openExtra", (double)extra);
                    Set(m, "openTo", (double)extra);
                    Set(m, "closeExtra", 0.0);
                    Set(m, "closeTo", 0.0);
                    Call(m, "LayoutWindow");
                    var item = (Rectangle)Call(m, "ItemRect", (int)BubbleAction.Update);
                    var btn = (Rectangle)Call(m, "UpdatePrimaryRect", item);
                    Call(m, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1,
                        btn.Left + btn.Width / 2, btn.Top + btn.Height / 2, 0));
                    Ok("Checking：显示「正在检查…」，点主按钮不关气泡也不重复检查",
                        firstCheck == 1 && checkCalls == 1 && apply2 == 0
                        && !m.IsDisposed && !m.IsClosing,
                        "检查=" + checkCalls + " apply=" + apply2 + " disposed=" + m.IsDisposed);
                }
            }

            // 浅色主题：胶囊也跟着变浅（主题统一）
            var ls = new Settings();
            ls.lark.enabled = false;
            ls.calendarEnabled = false;
            ls.ui.theme = "bai-yudu";
            ls.ui.alwaysOnTop = true;
            using (var m = new BubbleMenuForm(ls, Themes.Get("bai-yudu"), card, true, null, null, null, null, null))
            {
                Set(m, "openedAt", Environment.TickCount - 5000);
                var rects = (Rectangle[])Get(m, "pillRects");
                using (var bmp = new Bitmap(m.Width, m.Height))
                {
                    using (var g = Graphics.FromImage(bmp))
                        Call(m, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, m.Width, m.Height)));
                    Color center = bmp.GetPixel(rects[0].Left + rects[0].Width / 2, rects[0].Top + rects[0].Height / 2);
                    Ok("浅色主题下胶囊也是浅色",
                        BubbleMenuForm.Luminance(center) > 0.6 && center.A > 200,
                        fmt(center) + " 亮度 " + BubbleMenuForm.Luminance(center).ToString("0.00"));
                }
                m.CloseMenu();
            }

            // v3.2：气泡改成主题色细边、去掉投影，关闭时先淡出再关窗
            {
                var ds = new Settings();
                ds.lark.enabled = false;
                ds.calendarEnabled = false;
                ds.ui.theme = "midnight";
                ds.ui.alwaysOnTop = true;
                var m = new BubbleMenuForm(ds, Themes.Get("midnight"), card, true, null, null, null, null, null);
                try
                {
                    Set(m, "openedAt", Environment.TickCount - 5000);
                    float sc = (float)Get(m, "scale");
                    Func<float, int> s = delegate(float d) { return (int)Math.Round(d * sc); };
                    var rects = (Rectangle[])Get(m, "pillRects");
                    int cx = rects[0].Left + rects[0].Width / 2;
                    int cy = rects[0].Top + rects[0].Height / 2;
                    Color accent = Themes.Get("midnight").accent;
                    Color edge, center;
                    using (var bmp = new Bitmap(m.Width, m.Height))
                    {
                        using (var g = Graphics.FromImage(bmp))
                            Call(m, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, m.Width, m.Height)));
                        edge = bmp.GetPixel(cx, rects[0].Top);
                        center = bmp.GetPixel(cx, cy);
                        Color under = bmp.GetPixel(cx, Math.Min(m.Height - 1, rects[0].Bottom + s(6)));
                        // 边线是「主题色按透明度压到底色上」的混色：比胶囊内部更偏主题色（午夜蓝 → 更蓝）
                        Ok("气泡有一圈主题色细边",
                            edge.A > 240 && (edge.B - edge.R) >= (center.B - center.R) + 12
                            && Distance(edge, accent) < Distance(center, accent),
                            "边 " + fmt(edge) + " / 内部 " + fmt(center) + " / 主题色 " + fmt(accent));
                        Ok("气泡不再画投影", under.A < 12, "胶囊下方 6 DIP 的像素 a=" + under.A);
                    }

                    // 淡出：退场 1/4 处同一位置的透明度要明显掉下来
                    Set(m, "closingForm", true);
                    Set(m, "exitAt", Environment.TickCount - BubbleMenuForm.ExitMs / 4);
                    int halfA;
                    using (var bmp = new Bitmap(m.Width, m.Height))
                    {
                        using (var g = Graphics.FromImage(bmp))
                            Call(m, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, m.Width, m.Height)));
                        halfA = bmp.GetPixel(cx, cy).A;
                    }
                    Ok("收起时气泡整体淡出", halfA > 20 && halfA < center.A * 0.8,
                        "a " + center.A + " → " + halfA);

                    // 退场走完：StepAnim 自己把窗口关掉
                    Set(m, "exitAt", Environment.TickCount - BubbleMenuForm.ExitMs - 10);
                    Call(m, "StepAnim");
                    Ok("淡出走完才关窗口", m.IsDisposed, "disposed=" + m.IsDisposed);
                }
                finally { if (!m.IsDisposed) m.Dispose(); }
            }

            // 日程提醒常驻时，点小卡要能展开大卡
            var ws = new Settings();
            ws.lark.enabled = false;
            ws.calendarEnabled = false;
            ws.ui.edge = "free";
            using (var form = new WidgetForm(new SettingsStore(), ws))
            {
                Set(form, "collapsed", true);
                Set(form, "reminding", true);
                Set(form, "remindEvent", new ReminderEvent
                {
                    id = "probe-expand",
                    title = "产品评审会",
                    source = "local",
                    start = Reminders.FormatStart(DateTime.Now.AddMinutes(-2)),
                    end = Reminders.FormatStart(DateTime.Now.AddMinutes(28))
                });
                Call(form, "SetCollapsed", false);
                bool animating = (bool)Get(form, "animating");
                int toW = (int)Get(form, "animToW");
                Ok("提醒期间点小卡能展开大卡",
                    animating && toW == (int)Call(form, "S", 280f),
                    "animating=" + animating + " 目标宽 " + toW);
                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }
        }

        // ---- 5i2. v3.6.0 主题背景磨砂玻璃（卡片 / 纸条面板 / 胶囊气泡）----
        {
            // 1) 卡片：bgStyle=glass 时 Frost 画半透明底 + 噪点；solid 时整块不透明
            Func<string, Settings> widgetSettings = delegate(string style)
            {
                var ws = new Settings();
                ws.lark.enabled = false;
                ws.calendarEnabled = false;
                ws.ui.edge = "free";
                ws.ui.theme = "midnight";
                ws.ui.cardGlow = "none";
                ws.ui.reducedMotion = true;
                ws.ui.bgStyle = style;
                return ws;
            };
            int solidSoft = 0, solidHard = 0, glassSoft = 0, glassHard = 0;
            using (var form = new WidgetForm(new SettingsStore(), widgetSettings("solid")))
            {
                Set(form, "scale", 1.5f);
                Set(form, "collapsed", false);
                form.MinimumSize = Size.Empty;
                form.Size = new Size(420, 282);
                Call(form, "Recompute");
                using (var bmp = RenderForm(form, 420, 282))
                    AlphaSpread(bmp, new Rectangle(0, 0, 420, 282), out solidSoft, out solidHard);
                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }
            using (var form = new WidgetForm(new SettingsStore(), widgetSettings("glass")))
            {
                Set(form, "scale", 1.5f);
                Set(form, "collapsed", false);
                form.MinimumSize = Size.Empty;
                form.Size = new Size(420, 282);
                Call(form, "Recompute");
                using (var bmp = RenderForm(form, 420, 282))
                    AlphaSpread(bmp, new Rectangle(0, 0, 420, 282), out glassSoft, out glassHard);
                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }
            Ok("卡片「磨砂玻璃」背景是半透明的（实心背景整块不透明）",
                solidHard > solidSoft * 4 && glassSoft > glassHard * 2,
                "实心 硬/软=" + solidHard + "/" + solidSoft + "，玻璃 硬/软=" + glassHard + "/" + glassSoft);

            // 2) 纸条面板：同一套 Frost，面板底色也跟着变半透明
            var glassCard = new Rectangle(600, 200, 420, 282);
            Func<string, Settings> noteSettings = delegate(string style)
            {
                var ns = new Settings();
                ns.lark.enabled = false;
                ns.calendarEnabled = false;
                ns.note.style = "drawer";
                ns.note.id = "48372";
                ns.ui.theme = "midnight";
                ns.ui.bgStyle = style;
                return ns;
            };
            int nSolidSoft = 0, nSolidHard = 0, nGlassSoft = 0, nGlassHard = 0;
            using (var p = new NotePanelForm(noteSettings("solid"), Themes.Get("midnight"), glassCard, true, null, null, null, null, null))
            using (var bmp = RenderPanel(p))
                AlphaSpread(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height), out nSolidSoft, out nSolidHard);
            using (var p = new NotePanelForm(noteSettings("glass"), Themes.Get("midnight"), glassCard, true, null, null, null, null, null))
            using (var bmp = RenderPanel(p))
                AlphaSpread(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height), out nGlassSoft, out nGlassHard);
            Ok("纸条面板「磨砂玻璃」背景是半透明的（实心背景整块不透明）",
                nSolidHard > nSolidSoft * 4 && nGlassSoft > nGlassHard * 2,
                "实心 硬/软=" + nSolidHard + "/" + nSolidSoft + "，玻璃 硬/软=" + nGlassHard + "/" + nGlassSoft);

            // 3) 胶囊气泡：glass 时胶囊底色也是半透明
            int bSolidSoft = 0, bSolidHard = 0, bGlassSoft = 0, bGlassHard = 0;
            Func<string, Settings> bubbleSettings = delegate(string style)
            {
                var bset = new Settings();
                bset.lark.enabled = false;
                bset.calendarEnabled = false;
                bset.ui.theme = "midnight";
                bset.ui.alwaysOnTop = true;
                bset.ui.bgStyle = style;
                return bset;
            };
            Func<string, int[]> pillSpread = delegate(string style)
            {
                var bset = bubbleSettings(style);
                int soft = 0, hard = 0;
                using (var m = new BubbleMenuForm(bset, Themes.Get("midnight"), glassCard, true, null, null, null, null, null))
                {
                    Set(m, "openedAt", Environment.TickCount - 5000);
                    var prects = (Rectangle[])Get(m, "pillRects");
                    using (var bmp = RenderForm(m, m.Width, m.Height))
                        AlphaSpread(bmp, prects[0], out soft, out hard);
                    m.CloseMenu();
                }
                return new int[] { soft, hard };
            };
            var bSolid = pillSpread("solid");
            var bGlass = pillSpread("glass");
            bSolidSoft = bSolid[0]; bSolidHard = bSolid[1];
            bGlassSoft = bGlass[0]; bGlassHard = bGlass[1];
            Ok("胶囊气泡「磨砂玻璃」底色半透明（实心时不透明）",
                bSolidHard > bSolidSoft * 4 && bGlassSoft > bGlassHard * 2,
                "实心 硬/软=" + bSolidHard + "/" + bSolidSoft + "，玻璃 硬/软=" + bGlassHard + "/" + bGlassSoft);

            // 4) 展开「检查更新」胶囊会自动查一次；已经在检查时再展开不重复触发
            int checkCalls = 0;
            var us = bubbleSettings("solid");
            using (var um = new BubbleMenuForm(us, Themes.Get("midnight"), glassCard, true, null, null, null, null, null,
                null, null, delegate { checkCalls++; }, null))
            {
                Call(um, "OpenItem", (int)BubbleAction.Update);
                int afterFirst = checkCalls;
                um.SetUpdateState(UpdatePhase.Checking, "", "正在检查", "", 0, false);
                Call(um, "OpenItem", (int)BubbleAction.Update);     // 再点一次 = 收起
                Call(um, "OpenItem", (int)BubbleAction.Update);     // 再展开：正在检查，不重复触发
                Ok("展开「检查更新」胶囊自动查一次，正在检查时不重复触发",
                    afterFirst == 1 && checkCalls == 1, "第一次 " + afterFirst + " / 共 " + checkCalls);
                um.CloseMenu();
            }

            // 5) 「预览通知」chip → onPreview(kind)；Widget 造 id=preview 的临时日程，只放一遍
            string previewKind = null;
            var pvs = bubbleSettings("solid");
            using (var pm = new BubbleMenuForm(pvs, Themes.Get("midnight"), glassCard, true, null, null, null, null, null,
                null, delegate(string k) { previewKind = k; }, null, null))
            {
                Call(pm, "OpenItem", (int)BubbleAction.Preview);
                Call(pm, "RunHit", "preview:local");
                Ok("点预览 chip 把类型交给 Widget（onPreview）", previewKind == "local", "kind=" + previewKind);
            }

            var pv = new Settings();
            pv.lark.enabled = false;
            pv.calendarEnabled = false;
            pv.ui.edge = "free";
            pv.ui.theme = "midnight";
            pv.ui.reminderHoldSeconds = 6;
            pv.Normalize();
            using (var form = new WidgetForm(new SettingsStore(), pv))
            {
                Set(form, "scale", 1.5f);
                form.MinimumSize = Size.Empty;
                form.Size = new Size(420, 282);
                Call(form, "Recompute");
                Call(form, "PreviewNotification", "off");
                var prevEv = (ReminderEvent)Get(form, "remindEvent");
                DateTime prevUntil = (DateTime)Get(form, "remindUntil");
                double prevSecs = (prevUntil - DateTime.Now).TotalSeconds;
                Ok("预览「下班提醒」造临时日程：id=preview、按最短停留退场（不常驻）",
                    prevEv != null && prevEv.id == "preview" && prevEv.source == "alert"
                    && (bool)Get(form, "reminding") && prevSecs > 2 && prevSecs <= 7,
                    "id=" + (prevEv == null ? "-" : prevEv.id) + " source=" + (prevEv == null ? "-" : prevEv.source)
                    + " 剩余 " + prevSecs.ToString("0.0") + "s");
                Ok("预览只放一遍：不写进用户日程", pv.events.Count == 0, "events=" + pv.events.Count);
                Call(form, "PreviewNotification", "lunch");
                var prevEv2 = (ReminderEvent)Get(form, "remindEvent");
                Ok("预览「午休提醒」换成休息类临时日程",
                    prevEv2 != null && prevEv2.id == "preview" && prevEv2.source == "break",
                    "id=" + (prevEv2 == null ? "-" : prevEv2.id) + " source=" + (prevEv2 == null ? "-" : prevEv2.source));
                // 关闭预览只结束展示，不写真实提醒决策状态（真实下班提醒仍会弹）
                var stPv = (CardStatus)Get(form, "status");
                stPv.offAlert = true;
                stPv.targetIso = DateTime.Today.ToString("yyyy-MM-dd") + "T20:04";
                foreach (var f in pv.schedules) if (!f.IsOffWork) { f.enabled = false; f.notify = false; }
                Call(form, "DismissReminder");
                Call(form, "AdvanceReminders", DateTime.Now);
                var pvAlert = (ReminderEvent)Get(form, "remindEvent");
                Ok("关闭预览不会静音真实下班提醒",
                    (bool)Get(form, "reminding") && pvAlert != null && pvAlert.source == "alert",
                    pvAlert == null ? "没弹" : pvAlert.source);
                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }
        }

        // ---- 5j. 胶囊菜单的点击路由 ----
        {
            var cs = new Settings();
            cs.lark.enabled = false;
            cs.calendarEnabled = false;
            cs.ui.theme = "midnight";
            cs.ui.alwaysOnTop = true;
            var card = new Rectangle(0, 300, 224, 68);

            string pickedTheme = null, addTitle = null, addPlace = null;
            bool? pinTo = null, clockTo = null;
            int addMin = -1, settingsTab = -1;

            Func<BubbleMenuForm> make = delegate
            {
                return new BubbleMenuForm(cs, Themes.Get("midnight"), card, true,
                    delegate(string id) { pickedTheme = id; },
                    delegate(bool on) { pinTo = on; },
                    delegate(bool inClock) { clockTo = inClock; },
                    delegate(string t, string p, int min) { addTitle = t; addPlace = p; addMin = min; },
                    delegate(int tab) { settingsTab = tab; });
            };
            Func<Rectangle, Point> mid = delegate(Rectangle r) { return new Point(r.Left + r.Width / 2, r.Top + r.Height / 2); };
            Func<object, float> scaleOf = delegate(object o) { return (float)Get(o, "scale"); };
            Func<object, Rectangle, int> openAt = delegate(object form, Rectangle pill)
            {
                Call(form, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, mid(pill).X, mid(pill).Y, 0));
                return 0;
            };
            Action<object, BubbleAction> settle = delegate(object form, BubbleAction act)
            {
                int extra = (int)Call(form, "S", (float)BubbleMenuForm.ExtraHDip(act));
                Set(form, "animating", false);
                Set(form, "openExtra", (double)extra);
                Set(form, "openTo", (double)extra);
            };

            using (var m = make())
            {
                Set(m, "openedAt", Environment.TickCount - 5000);
                float sc = scaleOf(m);
                Func<float, int> s = delegate(float d) { return (int)Math.Round(d * sc); };
                var rects = (Rectangle[])Get(m, "pillRects");
                openAt(m, rects[1]);
                Ok("点胶囊原地长开", (int)Get(m, "activeIndex") == 1, "activeIndex=" + Get(m, "activeIndex"));
                settle(m, BubbleAction.Theme);
                var item = (Rectangle)Call(m, "ItemRect", 1);
                var swatches = (System.Collections.Generic.List<ThemeDef>)Get(m, "swatches");
                int chipW = s(44);
                int gapX = ((item.Width - s(24)) - chipW * 4) / 3;
                var chip = new Point(item.Left + s(12) + 2 * (chipW + gapX) + chipW / 2, item.Top + s(50) + s(13));
                Call(m, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, chip.X, chip.Y, 0));
                Ok("点色卡立刻换主题",
                    pickedTheme == swatches[2].id && (string)Get(m, "selectedTheme") == swatches[2].id,
                    "点到 " + pickedTheme + " / " + swatches[2].id);
            }

            using (var m = make())
            {
                Set(m, "openedAt", Environment.TickCount - 5000);
                var rects = (Rectangle[])Get(m, "pillRects");
                openAt(m, rects[1]);
                settle(m, BubbleAction.Theme);
                var head2 = (Rectangle)Call(m, "ItemRect", 2);
                openAt(m, head2);
                Ok("切换时旧的收、新的同时长开",
                    (int)Get(m, "closingIndex") == 1 && (int)Get(m, "activeIndex") == 2
                    && (double)Get(m, "closeFrom") > 0 && (double)Get(m, "openTo") > 0,
                    "closing=" + Get(m, "closingIndex") + " active=" + Get(m, "activeIndex"));
            }

            using (var m = make())
            {
                Set(m, "openedAt", Environment.TickCount - 5000);
                var rects = (Rectangle[])Get(m, "pillRects");
                openAt(m, rects[3]);
                Ok("点置顶直接切换（不放大）",
                    pinTo == false && (bool)Get(m, "pinned") == false && (int)Get(m, "activeIndex") == -1,
                    "onPin=" + pinTo + " pinned=" + Get(m, "pinned"));
            }

            using (var m = make())
            {
                Set(m, "openedAt", Environment.TickCount - 5000);
                float sc = scaleOf(m);
                Func<float, int> s = delegate(float d) { return (int)Math.Round(d * sc); };
                var rects = (Rectangle[])Get(m, "pillRects");
                openAt(m, rects[2]);
                settle(m, BubbleAction.Clock);
                var item = (Rectangle)Call(m, "ItemRect", 2);
                var row = new Point(item.Left + s(12) + s(60), item.Top + s(50) + s(20));
                Call(m, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, row.X, row.Y, 0));
                Ok("点上班打卡触发时钟动作", clockTo == true, "clockTo=" + clockTo);
            }

            using (var m = make())
            {
                Set(m, "openedAt", Environment.TickCount - 5000);
                float sc = scaleOf(m);
                Func<float, int> s = delegate(float d) { return (int)Math.Round(d * sc); };
                var rects = (Rectangle[])Get(m, "pillRects");
                openAt(m, rects[0]);
                settle(m, BubbleAction.Schedule);
                var item = (Rectangle)Call(m, "ItemRect", 0);
                var chip = new Point(item.Left + s(12) + s(30), item.Top + s(142) + s(22));
                Call(m, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, chip.X, chip.Y, 0));
                Ok("点 +15 分钟用面板里的标题建日程",
                    addMin == 15 && addTitle == "临时日程" && addPlace == "",
                    "min=" + addMin + " title=" + addTitle + " place=" + addPlace);
            }

            using (var m = make())
            {
                Set(m, "openedAt", Environment.TickCount - 5000);
                float sc = scaleOf(m);
                Func<float, int> s = delegate(float d) { return (int)Math.Round(d * sc); };
                var rects = (Rectangle[])Get(m, "pillRects");
                openAt(m, rects[0]);
                settle(m, BubbleAction.Schedule);
                var item = (Rectangle)Call(m, "ItemRect", 0);
                var save = new Point(item.Left + s(60), item.Top + s(196) + s(17));
                Call(m, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, save.X, save.Y, 0));
                Ok("点保存日程提交标题/地点", addMin == 30 && addTitle == "临时日程", "min=" + addMin);
            }

            using (var m = make())
            {
                Set(m, "openedAt", Environment.TickCount - 5000);
                float sc = scaleOf(m);
                Func<float, int> s = delegate(float d) { return (int)Math.Round(d * sc); };
                var rects = (Rectangle[])Get(m, "pillRects");
                openAt(m, rects[0]);
                settle(m, BubbleAction.Schedule);
                var item = (Rectangle)Call(m, "ItemRect", 0);
                var detail = new Point(item.Left + s(20), item.Top + s(244));
                Call(m, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, detail.X, detail.Y, 0));
                Ok("「详细编辑」落到提醒页", settingsTab == 2, "tab=" + settingsTab);
            }
        }

        // ---- 5k. v3.7.0 六套整体界面主题（设置窗口 / 小纸条 / 胶囊菜单）----
        {
            // 设置窗口按 96 DPI 设计、运行时整体放大；断言按 DPI 换算回「DIP 设计尺寸」
            // （这台机器 system DPI = 150%，ClientSize 实际是 1035×960 px = 690×640 DIP）
            float dpiK;
            using (var gg = Graphics.FromHwnd(IntPtr.Zero)) dpiK = gg.DpiX / 96f;
            Func<int, int> dip = delegate(int d) { return (int)Math.Round(d * dpiK); };

            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.Normalize();
            using (var dlg = new SettingsForm(new SettingsStore(), s))
            {
                var tabs = (TabControl)Get(dlg, "tabs");
                Ok("设置窗口 690×640 DIP（不超过 640 DIP 高，150% 缩放也不出屏）",
                    Math.Abs(dlg.ClientSize.Width - dip(690)) <= 1 && Math.Abs(dlg.ClientSize.Height - dip(640)) <= 1,
                    dlg.ClientSize + "（期望 " + dip(690) + "×" + dip(640) + "，DPI×" + dpiK.ToString("0.##") + "）");
                Ok("左栏导航里还是 7 个页（表头被裁掉）", tabs.TabPages.Count == 7, tabs.TabPages.Count + " 页");

                var look = tabs.TabPages[3];
                string cardTitles = "";
                foreach (Control c in look.Controls) cardTitles += (cardTitles.Length == 0 ? "" : "/") + c.Text;
                Ok("外观页八张卡含四个独立的皮肤选择区",
                    look.Controls.Count == 8 && cardTitles == "皮肤风格/主题配色/绢本主题/亏贼主题/Gemini 流光/外观与提醒/配置备份/软件更新",
                    look.Controls.Count + " 张：" + cardTitles);

                int skinCardY = -1, themeCardY = -1, silkCardY = -1, lookCardY = -1, backupCardY = -1, themeCardH = -1, updateCardY = -1;
                foreach (Control c in look.Controls)
                {
                    if (c.Text == "皮肤风格") skinCardY = c.Top;
                    else if (c.Text == "主题配色") { themeCardY = c.Top; themeCardH = c.Height; }
                    else if (c.Text == "绢本主题") silkCardY = c.Top;
                    else if (c.Text == "外观与提醒") lookCardY = c.Top;
                    else if (c.Text == "配置备份") backupCardY = c.Top;
                    else if (c.Text == "软件更新") updateCardY = c.Top;
                }
                Ok("「皮肤风格」在 y=8；主题 / 绢本卡在 y=92；外观 y=354 / 备份 y=644",
                    Math.Abs(skinCardY - dip(8)) <= 1
                    && Math.Abs(themeCardY - dip(92)) <= 1 && Math.Abs(silkCardY - dip(92)) <= 1
                    && Math.Abs(themeCardH - dip(252)) <= 1
                    && Math.Abs(lookCardY - dip(354)) <= 1 && Math.Abs(backupCardY - dip(644)) <= 1,
                    "皮肤 y=" + skinCardY + " / 主题 y=" + themeCardY + " h=" + themeCardH + " / 绢本 y=" + silkCardY
                    + " / 外观 y=" + lookCardY + " / 备份 y=" + backupCardY + "（DPI×" + dpiK.ToString("0.##") + "）");
                Ok("「软件更新」卡在备份卡下面（y=764），自动更新开关可见",
                    Math.Abs(updateCardY - dip(764)) <= 1 && updateCardY > backupCardY,
                    "update y=" + updateCardY + " backup=" + backupCardY);

                Ok("没有「界面风格」：skinPicker / lblThemeLocked / SkinPicker 类型都不存在",
                    typeof(SettingsForm).GetField("skinPicker", F) == null
                    && typeof(SettingsForm).GetField("lblThemeLocked", F) == null
                    && typeof(SettingsForm).Assembly.GetType("WorkCountdown.SkinPicker") == null,
                    "skinPicker=" + typeof(SettingsForm).GetField("skinPicker", F)
                    + " 锁定提示=" + typeof(SettingsForm).GetField("lblThemeLocked", F)
                    + " 类型=" + typeof(SettingsForm).Assembly.GetType("WorkCountdown.SkinPicker"));

                var themePicker = (ThemePicker)Get(dlg, "picker");
                var draft = (Settings)Get(dlg, "s");
                Ok("主题色卡不再置灰（一直可点）", themePicker.Enabled, "enabled=" + themePicker.Enabled);

                // 点第 2 格：选中环立刻跟着走；点「保存」才写进草稿，调用者配置不动
                var chip2 = (Rectangle)Call(themePicker, "ChipRect", 1);
                Call(themePicker, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1,
                    chip2.Left + chip2.Width / 2, chip2.Top + chip2.Height / 2, 0));
                string wantTheme = Themes.All[1].id;
                Ok("点色卡 → 选中环跟着走、调用者配置保持不动",
                    s.ui.theme == "midnight" && themePicker.SelectedId == wantTheme,
                    "caller=" + s.ui.theme + " selected=" + themePicker.SelectedId);
                var themeSave = Call(dlg, "Save", false);
                Ok("点「保存」后草稿写的是色卡上选的主题（调用者 / 磁盘都不动）",
                    (bool)themeSave && draft.ui.theme == wantTheme && s.ui.theme == "midnight",
                    "save=" + themeSave + " draft=" + draft.ui.theme + " caller=" + s.ui.theme);

                string[] wantButtons = new string[] { "＋ 新建主题", "编辑", "导入主题…", "导出当前", "删除" };
                string[] wantFields = new string[] { "btnNewTheme", "btnEditTheme", "btnImportTheme", "btnExportTheme", "btnDeleteTheme" };
                bool buttonsOk = true;
                string buttonTrace = "";
                for (int i = 0; i < wantFields.Length; i++)
                {
                    var b = Get(dlg, wantFields[i]) as Button;
                    buttonTrace += (b == null ? "null" : b.Text) + (i == wantFields.Length - 1 ? "" : " / ");
                    if (b == null || b.Text != wantButtons[i] || b.Parent == null || !b.Parent.Text.StartsWith("主题配色")) buttonsOk = false;
                }
                Ok("主题卡底部有 5 个按钮：新建 / 编辑 / 导入 / 导出 / 删除", buttonsOk, buttonTrace);

                // 内置主题：编辑 / 删除置灰，新建 / 导入 / 导出可用
                themePicker.SelectedId = "midnight";
                Call(dlg, "UpdateThemeName");
                var btnNew = (Button)Get(dlg, "btnNewTheme");
                var btnEdit = (Button)Get(dlg, "btnEditTheme");
                var btnImport = (Button)Get(dlg, "btnImportTheme");
                var btnExport = (Button)Get(dlg, "btnExportTheme");
                var btnDelete = (Button)Get(dlg, "btnDeleteTheme");
                Ok("内置主题：编辑 / 删除置灰，新建 / 导入 / 导出可用",
                    !btnEdit.Enabled && !btnDelete.Enabled && btnNew.Enabled && btnImport.Enabled && btnExport.Enabled,
                    "edit=" + btnEdit.Enabled + " del=" + btnDelete.Enabled + " new=" + btnNew.Enabled
                    + " import=" + btnImport.Enabled + " export=" + btnExport.Enabled);

                // 主题文件入口：新建 → 导出 → 导入 → 删除回退（临时主题目录，不碰真实配置）
                string tmpRoot = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wc-check-theme-" + Guid.NewGuid().ToString("N"));
                System.IO.Directory.CreateDirectory(tmpRoot);
                ThemeFiles.Configure(tmpRoot);
                try
                {
                    var newTheme = ThemeFiles.Duplicate("检查主题", Themes.Get("midnight"));
                    string fileErr;
                    bool fileSaved = ThemeFiles.TrySave(newTheme, null, out fileErr);
                    Themes.Reload();
                    var newBack = Themes.Get(newTheme.id);
                    Ok("主题文件：新建写到主题目录、Reload 后进色卡（内置 39 + 1）",
                        fileSaved && Themes.IsUser(newTheme.id) && newBack.name == "检查主题"
                        && Themes.All.Length == Themes.BuiltIn.Length + 1,
                        "saved=" + fileSaved + " err=" + fileErr + " all=" + Themes.All.Length + "/" + Themes.BuiltIn.Length);

                    themePicker.SelectedId = newTheme.id;
                    Call(dlg, "UpdateThemeName");
                    Ok("用户主题：编辑 / 删除可用", btnEdit.Enabled && btnDelete.Enabled,
                        "edit=" + btnEdit.Enabled + " del=" + btnDelete.Enabled + " isUser=" + Themes.IsUser(newTheme.id));

                    string expPath = System.IO.Path.Combine(tmpRoot, "exported.theme.json");
                    bool expOk = ThemeFiles.TryExport(newBack, expPath, out fileErr);
                    ThemeDef importedTheme = null;
                    string impErr = "";
                    bool impOk = expOk && ThemeFiles.TryImport(expPath, out importedTheme, out impErr);
                    Themes.Reload();
                    bool roundtrip = impOk && importedTheme != null
                        && importedTheme.name == "检查主题"
                        && importedTheme.accent.ToArgb() == newBack.accent.ToArgb()
                        && importedTheme.bgTop.ToArgb() == newBack.bgTop.ToArgb()
                        && importedTheme.edge.ToArgb() == newBack.edge.ToArgb()
                        && importedTheme.id != newBack.id
                        && Themes.IsUser(importedTheme.id);
                    Ok("主题文件：导出 → 导入往返（颜色一致、id 自动避让）", roundtrip,
                        "export=" + expOk + " import=" + impOk + " err=" + fileErr + impErr
                        + " id=" + (importedTheme == null ? "-" : importedTheme.id + "/" + newBack.id));

                    draft.ui.theme = importedTheme.id;
                    bool delOk = ThemeFiles.TryDelete(Themes.Get(importedTheme.id), out fileErr);
                    Themes.Reload();
                    bool fellBack = draft.ui.theme == importedTheme.id;
                    if (fellBack) draft.ui.theme = Themes.FallbackId;     // 等价于设置页「删除」按钮的回退
                    Ok("主题文件：删除用户主题后回退到 midnight",
                        delOk && fellBack && Themes.Get(draft.ui.theme).id == "midnight" && !Themes.IsUser(importedTheme.id),
                        "del=" + delOk + " err=" + fileErr + " theme=" + draft.ui.theme + " all=" + Themes.All.Length);
                }
                finally
                {
                    try { System.IO.Directory.Delete(tmpRoot, true); } catch { }
                    IsolateThemes();
                }
            }

            // 小纸条 / 右键胶囊：皮肤字段删掉后只有默认画法，主题色仍跟着 ui.theme 走
            var card = new Rectangle(600, 200, 420, 282);
            var noteSet = new Settings();
            noteSet.lark.enabled = false;
            noteSet.calendarEnabled = false;
            noteSet.ui.theme = "midnight";
            noteSet.note.style = "drawer";
            noteSet.note.id = "48372";
            noteSet.Normalize();
            Ok("纸条 / 胶囊都没有皮肤字段（skin / skinDefault 已删）",
                typeof(NotePanelForm).GetField("skin", F) == null
                && typeof(NotePanelForm).GetField("skinDefault", F) == null
                && typeof(BubbleMenuForm).GetField("skin", F) == null
                && typeof(BubbleMenuForm).GetField("skinDefault", F) == null,
                "note=" + typeof(NotePanelForm).GetField("skin", F)
                + " bubble=" + typeof(BubbleMenuForm).GetField("skin", F));

            using (var p = new NotePanelForm(noteSet, Themes.Current(noteSet.ui), card, true, null, null, null, null, null))
            using (var bmp = RenderPanel(p))
            {
                var strip = new Rectangle(20, Math.Max(2, bmp.Height - 14), Math.Max(1, bmp.Width - 40), 10);
                Color avg = AverageColor(bmp, strip);
                int dist = Distance(avg, Themes.Get("midnight").bgBottom);
                Ok("默认主题下纸条面板底色 = 主题底色（无皮肤分支）", dist <= 40, fmt(avg) + " → " + dist);
            }

            var bubbleSet = new Settings();
            bubbleSet.lark.enabled = false;
            bubbleSet.calendarEnabled = false;
            bubbleSet.ui.theme = "midnight";
            bubbleSet.ui.alwaysOnTop = true;
            bubbleSet.Normalize();
            using (var m = new BubbleMenuForm(bubbleSet, Themes.Current(bubbleSet.ui), card, true, null, null, null, null, null))
            {
                Set(m, "openedAt", Environment.TickCount - 5000);
                var pills = (Rectangle[])Get(m, "pillRects");
                using (var bmp = RenderForm(m, m.Width, m.Height))
                {
                    int dist = Distance(AverageColor(bmp, pills[0]), Themes.Get("midnight").bgBottom);
                    Ok("胶囊菜单 6 颗、底色 = 主题底色（无皮肤分支）", pills.Length == 6 && dist <= 45,
                        pills.Length + " 颗 / 色差 " + dist);
                }
                m.CloseMenu();
            }
        }

        // ---- 5l. v5.4.0 绢本：设置窗口 / 右键胶囊 / 小纸条都按设计稿渲染 ----
        {
            float dpiK2;
            using (var gg = Graphics.FromHwnd(IntPtr.Zero)) dpiK2 = gg.DpiX / 96f;
            Func<int, int> dip2 = delegate(int d) { return (int)Math.Round(d * dpiK2); };

            var silkSet = new Settings();
            silkSet.lark.enabled = false;
            silkSet.calendarEnabled = false;
            silkSet.ui.silk = true;
            silkSet.ui.silkTheme = "zhusha";
            silkSet.Normalize();
            SilkTheme zs = SilkThemes.Get("zhusha");

            using (var dlg = new SettingsForm(new SettingsStore(), silkSet))
            {
                var tabs2 = (TabControl)Get(dlg, "tabs");
                tabs2.SelectedIndex = 3;
                Application.DoEvents();
                Ok("绢本设置窗口：暖纸底 / 纸墨字 / 主题主色强调 / 11 DIP 纸卡圆角",
                    Ui.Silk && Ui.WindowBg.ToArgb() == zs.paper.ToArgb() && Ui.Ink.ToArgb() == zs.paperInk.ToArgb()
                    && Ui.Accent.ToArgb() == zs.main.ToArgb() && Ui.RadiusCard == 11,
                    "silk=" + Ui.Silk + " bg=" + Ui.WindowBg + " ink=" + Ui.Ink + " accent=" + Ui.Accent);
                var head = (Control)Get(dlg, "head");
                Ok("绢本标题条横贯整窗（左边「班」印、右边页标题 + 印章）",
                    head.Left == 0 && head.Top == 0 && head.Width == dlg.ClientSize.Width
                    && Math.Abs(head.Height - dip2(52)) <= 1,
                    "head=" + head.Bounds + " client=" + dlg.ClientSize);
                var rail = (Control)Get(dlg, "rail");
                Ok("左栏从标题条下面开始（不再自己画品牌区）",
                    Math.Abs(rail.Top - dip2(52)) <= 1
                    && Math.Abs(rail.Height - (dlg.ClientSize.Height - dip2(52))) <= 1,
                    "rail=" + rail.Bounds);
                var card = (Control)Get(dlg, "cardSilk");
                Ok("「绢本主题」卡带右上角说明（七套内置 · 点一下立刻换），且皮肤单选在「绢本」",
                    card != null && ((CardPanel)card).RightHint == "七套内置 · 点一下立刻换"
                    && ((RadioButton)Get(dlg, "rbSkinSilk")).Checked,
                    card == null ? "没有 cardSilk" : "hint=" + ((CardPanel)card).RightHint + " silkChecked="
                        + ((RadioButton)Get(dlg, "rbSkinSilk")).Checked);
                var silkPicker2 = (SilkThemePicker)Get(dlg, "silkPicker");
                var tile0 = (Rectangle)Call(silkPicker2, "TileAt", 0);
                var tile3 = (Rectangle)Call(silkPicker2, "TileAt", 3);
                var tile6 = (Rectangle)Call(silkPicker2, "TileAt", 6);
                Ok("7 张绢样排成一行（同一 y、互不重叠、第 7 张不出界）",
                    tile0.Y == tile3.Y && tile3.Y == tile6.Y && tile0.Right <= tile3.Left
                    && tile6.Right <= silkPicker2.Width,
                    "0=" + tile0 + " 3=" + tile3 + " 6=" + tile6 + " w=" + silkPicker2.Width);
                var palette = (SilkPaletteBar)Get(dlg, "silkPalette");
                Ok("绢本卡下面有一排四色样张（跟着选中主题换）",
                    palette != null && palette.ThemeId == "zhusha", palette == null ? "没有 silkPalette" : palette.ThemeId);
            }

            // 2) 右键胶囊：主题列表换成 7 套绢样，点一张回调绢本主题 id
            var pickedSilk = "";
            var menuCard = new Rectangle(600, 200, 420, 282);
            using (var bm = new BubbleMenuForm(silkSet, null, menuCard, true, null, null, null, null, null,
                null, null, null, null, delegate(string id) { pickedSilk = id; }))
            {
                Set(bm, "openedAt", Environment.TickCount - 5000);
                Call(bm, "OpenItem", 1);
                int extra2 = (int)Call(bm, "S", (float)BubbleMenuForm.ExtraHDip(BubbleAction.Theme));
                Set(bm, "animating", false);
                Set(bm, "openExtra", (double)extra2);
                Set(bm, "openTo", (double)extra2);
                Set(bm, "openFrom", (double)extra2);
                Call(bm, "LayoutWindow");
                Call(bm, "BuildHits");
                var swClassic = (System.Collections.Generic.List<ThemeDef>)Get(bm, "swatches");
                var swSilk = (System.Collections.Generic.List<SilkTheme>)Get(bm, "silkSwatches");
                Ok("绢本右键菜单：主题列表换成 7 套绢样（不再列默认 39 套）",
                    swClassic.Count == 0 && swSilk.Count == SilkThemes.All.Length,
                    "classic=" + swClassic.Count + " silk=" + swSilk.Count);
                Ok("绢本右键菜单：选中环停在当前绢本主题（silk-zhusha）",
                    (string)Get(bm, "selectedTheme") == "silk-zhusha", "sel=" + Get(bm, "selectedTheme"));
                bool moreRow = false;
                foreach (var h in (System.Collections.IEnumerable)Get(bm, "hits"))
                    if ((string)h.GetType().GetField("key").GetValue(h) == "themesettings") moreRow = true;
                Ok("绢本右键菜单底部是「在设置里换主题」（没有新建主题）", moreRow, "themesettings=" + moreRow);
                Call(bm, "RunHit", "theme:1");
                Ok("点第 2 张绢样 → 回调绢本主题 id，选中环跟着走",
                    pickedSilk == SilkThemes.All[1].id
                    && (string)Get(bm, "selectedTheme") == "silk-" + SilkThemes.All[1].id,
                    "picked=" + pickedSilk + " sel=" + Get(bm, "selectedTheme"));
            }

            // 3) 小纸条：52 标题条 / 40 对话条 / 24 名字行 / 34 输入框，气泡贴底排，名字用色块区分
            var ns = new Settings();
            ns.lark.enabled = false;
            ns.calendarEnabled = false;
            ns.note.id = "48372";
            ns.note.nickname = "小明";
            ns.note.style = "drawer";
            ns.ui.silk = true;
            ns.ui.silkTheme = "qingjin";
            ns.note.AddContact("62015", "阿哲");
            var mineMsg = new NoteMessage("48372", "62015", "收到", 1731400000);
            var theirMsg = new NoteMessage("62015", "48372", "晚上的评审推迟到 8 点", 1731400060);
            ns.note.Append(theirMsg, true);
            ns.note.Append(mineMsg, false);
            using (var np = new NotePanelForm(ns, null, menuCard, true, null, null, null, null, null))
            {
                Call(np, "SelectContact", "62015", false);
                float nsc = (float)Get(np, "scale");
                Set(np, "heightAnimating", false);
                Set(np, "heightNow", (float)Math.Round(282f * nsc));
                Set(np, "heightTo", (float)Math.Round(282f * nsc));
                Call(np, "BuildHits");
                var contacts2 = (Rectangle)Call(np, "ContactsRect");
                var cap2 = (Rectangle)Call(np, "ContactRectAt", 0);
                var body2 = (Rectangle)Call(np, "BodyRect");
                var input2 = (Rectangle)Call(np, "InputRect");
                Ok("绢本纸条：标题条 52 / 对话条 40 / 名字行 24 → 正文从 116 起",
                    Math.Abs(contacts2.Y - dip2(52)) <= 1 && Math.Abs(contacts2.Height - dip2(40)) <= 1
                    && Math.Abs(body2.Y - dip2(116)) <= 1,
                    "contacts=" + contacts2 + " bodyY=" + body2.Y);
                Ok("绢本纸条：对话胶囊 26 高、在 40 条带里垂直居中（上下各 7）",
                    Math.Abs(cap2.Height - dip2(26)) <= 1 && Math.Abs(cap2.Y - (contacts2.Y + dip2(7))) <= 1,
                    "capsule=" + cap2 + " strip=" + contacts2);
                Ok("绢本纸条：输入框 34 高、左右 12、离底 10",
                    Math.Abs(input2.Height - dip2(34)) <= 1 && Math.Abs(input2.Left - dip2(12)) <= 1
                    && Math.Abs(((int)(float)Get(np, "heightNow") - input2.Bottom) - dip2(10)) <= 1,
                    "input=" + input2 + " heightNow=" + Get(np, "heightNow"));
                var dock2 = (Rectangle)Call(np, "EmojiDockRect");
                Ok("绢本纸条：气泡贴着表情条 / 输入框排（正文底边 = 表情条上边 - 6）",
                    Math.Abs(body2.Bottom - (dock2.Top - dip2(6))) <= 1
                    && (int)Call(np, "ChatBubblesBottomPx") == body2.Bottom,
                    "bodyBottom=" + body2.Bottom + " dockTop=" + dock2.Top + " inputTop=" + input2.Top);
                Ok("名字色块：我 = 本机昵称、对方 = 本机备注（对话码房间退回归属昵称 / ID）",
                    (string)Call(np, "ChipName", mineMsg, true) == "小明"
                    && (string)Call(np, "ChipName", theirMsg, false) == "阿哲",
                    "mine=" + Call(np, "ChipName", mineMsg, true) + " their=" + Call(np, "ChipName", theirMsg, false));
            }
        }

        // ---- 5m. v5.4.1 设置页布局体检：卡片里的控件不互相压、Label 文字不被裁 ----
        {
            float k3;
            using (var gg = Graphics.FromHwnd(IntPtr.Zero)) k3 = gg.DpiX / 96f;
            var audit = new Settings();
            audit.lark.enabled = false;
            audit.calendarEnabled = false;
            audit.Normalize();
            using (var dlg = new SettingsForm(new SettingsStore(), audit))
            {
                dlg.CreateControl();
                dlg.Show();
                var tabs3 = (TabControl)Get(dlg, "tabs");
                int overlaps = 0, clipped = 0;
                string overlapTrace = "", clipTrace = "";
                for (int pi = 0; pi < tabs3.TabPages.Count; pi++)
                {
                    tabs3.SelectedIndex = pi;
                    Application.DoEvents();
                    foreach (Control card in tabs3.TabPages[pi].Controls)
                    {
                        if (!card.Visible) continue;
                        var kids = new System.Collections.Generic.List<Control>();
                        foreach (Control c in card.Controls) if (c.Visible) kids.Add(c);
                        for (int a = 0; a < kids.Count; a++)
                        {
                            for (int b = a + 1; b < kids.Count; b++)
                            {
                                if (!Textual(kids[a]) && !Textual(kids[b])) continue;
                                var hit = Rectangle.Intersect(kids[a].Bounds, kids[b].Bounds);
                                if (hit.Width <= 1 || hit.Height <= 1) continue;
                                overlaps++;
                                if (overlapTrace.Length < 400)
                                    overlapTrace += "[" + tabs3.TabPages[pi].Text + "/" + card.Text + "] "
                                        + Name(kids[a]) + " <> " + Name(kids[b]) + " " + hit.Width + "x" + hit.Height + "; ";
                            }
                        }
                        foreach (Control c in kids)
                        {
                            var lb = c as Label;
                            if (lb == null || lb.Text.Length == 0 || lb.ClientSize.Width <= 1) continue;
                            int needH = TextRenderer.MeasureText(lb.Text, lb.Font,
                                new Size(Math.Max(1, lb.ClientSize.Width), 0),
                                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
                            if (needH <= lb.ClientSize.Height + 2) continue;
                            clipped++;
                            if (clipTrace.Length < 400)
                                clipTrace += "[" + tabs3.TabPages[pi].Text + "/" + card.Text + "] "
                                    + Short(lb.Text) + " 需要 " + needH + "px 只有 " + lb.ClientSize.Height + "px; ";
                        }
                    }
                }
                Ok("设置页七页里没有控件互相重叠（" + (int)Math.Round(k3 * 100) + "% DPI）", overlaps == 0,
                    overlaps == 0 ? "7 页 × 全部卡片通过" : overlaps + " 处：" + overlapTrace);
                Ok("设置页 Label 文字都装得下（没有被裁掉半行）", clipped == 0,
                    clipped == 0 ? "全部通过" : clipped + " 处：" + clipTrace);
                dlg.Close();
            }
        }

        // ---- 5n. v5.4.1 纸条文字垂直居中：画一行字，量墨迹中线是不是落在矩形 / 指定的中线上 ----
        {
            var t0 = typeof(NotePanelForm);
            var drawMid = t0.GetMethod("DrawTextMid", BindingFlags.NonPublic | BindingFlags.Static);
            var drawLine = t0.GetMethod("DrawText", BindingFlags.NonPublic | BindingFlags.Static);
            var testFonts = new Font[]
            {
                UiFont.Make(9f), UiFont.Make(12.5f),
                UiFont.MakeSerif(9.5f, FontStyle.Bold), UiFont.MakeNumber(15f, FontStyle.Bold)
            };
            string trace = "";
            bool allOk = true;
            foreach (var f in testFonts)
            {
                using (var bmp = new Bitmap(240, 120))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                    var rect = new Rectangle(10, 30, 120, 44);
                    drawMid.Invoke(null, new object[] { g, "阿哲", f, Color.Black, rect });
                    int top = -1, bot = -1;
                    for (int y = rect.Top; y < rect.Bottom; y++)
                    {
                        bool hit = false;
                        for (int x = rect.Left; x < rect.Right; x++)
                            if (bmp.GetPixel(x, y).R < 128) { hit = true; break; }
                        if (!hit) continue;
                        if (top < 0) top = y;
                        bot = y;
                    }
                    float offMid = (top + bot) / 2f - (rect.Top + rect.Height / 2f);

                    g.Clear(Color.White);
                    float centerY = 52f;
                    drawLine.Invoke(null, new object[] { g, "17:45", f, Color.Black, 10f, centerY });
                    top = -1; bot = -1;
                    for (int y = 0; y < bmp.Height; y++)
                    {
                        bool hit = false;
                        for (int x = 10; x < 200; x++)
                            if (bmp.GetPixel(x, y).R < 128) { hit = true; break; }
                        if (!hit) continue;
                        if (top < 0) top = y;
                        bot = y;
                    }
                    float offLine = (top + bot) / 2f - centerY;
                    trace += f.SizeInPoints.ToString("0.#") + "pt: 矩形 " + offMid.ToString("0.0")
                        + " / 中线 " + offLine.ToString("0.0") + "; ";
                    if (Math.Abs(offMid) > 3f || Math.Abs(offLine) > 3f) allOk = false;
                }
            }
            Ok("纸条单行文字垂直居中（墨迹中线 ±3px：名字块 / 正文 / 时间 / 输入框同一套算法）", allOk, trace);
        }

        // ---- 5o. v5.4.2 绢本勾选框 / 单选钮的真窗口渲染 = 离屏渲染（防「透明底贴错 → 文字重叠」回归）----
        {
            // 这条必须看真窗口：DrawToBitmap 会绕开 WinForms 的透明背景模拟，测不出贴错。
            var liveSet = new Settings();
            liveSet.lark.enabled = false;
            liveSet.calendarEnabled = false;
            liveSet.ui.silk = true;
            liveSet.ui.silkTheme = "zhusha";
            liveSet.Normalize();
            using (var dlg = new SettingsForm(new SettingsStore(), liveSet))
            {
                dlg.Show();
                Application.DoEvents();
                System.Threading.Thread.Sleep(250);
                Application.DoEvents();
                var days = (CheckBox[])Get(dlg, "cbDays");
                var clientRect = dlg.RectangleToScreen(dlg.ClientRectangle);
                int w = dlg.Width, h = dlg.Height;
                using (var live = new Bitmap(w, h))
                using (var off = new Bitmap(w, h))
                {
                    using (var g = Graphics.FromImage(live))
                    {
                        IntPtr hdc = g.GetHdc();
                        PrintWindow(dlg.Handle, hdc, 2);
                        g.ReleaseHdc(hdc);
                    }
                    dlg.DrawToBitmap(off, new Rectangle(0, 0, w, h));
                    // 工作日那一排勾选框：真窗口和离屏渲染必须长得一样（贴错底时这里会大面积不同）
                    var r0 = days[0].RectangleToScreen(days[0].ClientRectangle);
                    var r1 = days[days.Length - 1].RectangleToScreen(days[days.Length - 1].ClientRectangle);
                    int x0 = r0.Left - clientRect.Left, y0 = r0.Top - clientRect.Top;
                    int x1 = r1.Right - clientRect.Left, y1 = r1.Bottom - clientRect.Top;
                    x0 = Math.Max(0, x0); y0 = Math.Max(0, y0);
                    x1 = Math.Min(w, x1); y1 = Math.Min(h, y1);
                    int total = 0, diff = 0;
                    for (int y = y0; y < y1; y++)
                        for (int x = x0; x < x1; x++)
                        {
                            total++;
                            Color a = live.GetPixel(x, y), b = off.GetPixel(x, y);
                            if (Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) > 90) diff++;
                        }
                    double ratio = total == 0 ? 1 : diff / (double)total;
                    Ok("绢本勾选框真窗口渲染与离屏渲染一致（没有贴错底 / 文字重叠）", total > 0 && ratio < 0.03,
                        "差异 " + (ratio * 100).ToString("0.##") + "%（" + diff + "/" + total + " 像素，阈值 3%）");
                }
                dlg.Close();
            }
        }

        // ---- 15. 多份日历订阅 + 晚同步补提醒 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.ui.edge = "free";
            s.outlook.calendars.Add(new CalendarSource
            {
                id = "cal-a", name = "工作日历", source = "url",
                url = "https://example.com/work.ics", enabled = true, leadMinutes = 5
            });
            s.outlook.calendars.Add(new CalendarSource
            {
                id = "cal-b", name = "个人日历", source = "url",
                url = "https://example.com/me.ics", enabled = false, leadMinutes = 0
            });
            s.outlook.enabled = true;
            using (var dlg = new SettingsForm(new SettingsStore(), s))
            {
                var list = (CheckedListBox)Get(dlg, "lstCalendars");
                Ok("设置页能列出多份日历", list != null && list.Items.Count == 2 && list.CheckedItems.Count == 1,
                    list == null ? "没有列表" : (list.Items.Count + " 份 / 勾选 " + list.CheckedItems.Count));
                Ok("日历行显示名称和类型",
                    list != null && list.Items[0].ToString().Contains("工作日历") && list.Items[0].ToString().Contains("订阅"),
                    list == null ? "" : list.Items[0].ToString());
                var tabs = (TabControl)Get(dlg, "tabs");
                Ok("多日历后还是七个页签", tabs.TabPages.Count == 7, tabs.TabPages.Count + " 个");
            }
        }

        // 晚于开始时间才同步下来的 Outlook 日程，要补一次提醒（否则整场会都没提醒）
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.ui.edge = "free";
            s.ui.reducedMotion = true;
            s.ui.reminderEffect = "none";
            s.ui.reminderSpread = "card";
            s.SetStyleOf(Reminders.KindOutlook, new ReminderStyleDef("card", "circle", "theme"));
            s.Normalize();
            foreach (var f in s.schedules) { f.enabled = false; f.notify = false; }
            var ev = new ReminderEvent();
            ev.id = "ol:late-check";
            ev.source = "outlook";
            ev.title = "迟到的同步";
            ev.start = Reminders.FormatStart(DateTime.Now.AddMinutes(-5));
            ev.end = Reminders.FormatStart(DateTime.Now.AddMinutes(30));
            var cal = new CalendarSource
            {
                id = "cal-late", name = "工作日历", source = "url",
                url = "https://example.com/late.ics", enabled = true
            };
            cal.cached.Add(ev);
            s.outlook.calendars.Add(cal);
            s.outlook.enabled = true;
            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                Call(form, "AdvanceReminders", DateTime.Now);
                var shown = (ReminderEvent)Get(form, "remindEvent");
                Ok("同步晚于开始的日程会补提醒",
                    (bool)Get(form, "reminding") && shown != null && shown.title == "迟到的同步",
                    "reminding=" + Get(form, "reminding") + " event=" + (shown == null ? "null" : shown.title));
            }
        }

        // 同步模块接进窗口：刷新只读模块快照，令牌轮换由窗口作为状态拥有者落盘（AC5/AC6 冒烟）
        {
            var s = new Settings();
            s.lark.enabled = true;
            s.lark.chatId = "oc_check_sync";
            s.calendarEnabled = true;
            s.ui.edge = "free";
            s.outlook.refreshToken = OutlookGraph.Protect("rt-check");
            s.outlook.account = "check@example.com";
            s.outlook.calendars.Add(new CalendarSource
            {
                id = "cal-sync", name = "窗口日历", source = "graph", enabled = true
            });
            s.Normalize();

            var sched = new ManualSyncScheduler();
            var disp = new ImmediateSyncDispatcher();
            var att = new ControlledAttendanceReader();
            var cal = new ControlledCalendarReader();
            var engine = new SyncEngine(sched, disp, att, cal,
                delegate { return new DateTime(2026, 11, 16, 10, 0, 0); });
            att.Respond = delegate(AttendanceReadRequest r)
            {
                return SyncTestKit.Attendance(new DateTime(2026, 11, 16, 9, 0, 0));
            };
            cal.Respond = delegate(CalendarFetchRequest r)
            {
                var ok = SyncTestKit.CalendarOk(r.SourceId,
                    SyncTestKit.Ev("ol:window", "窗口同步的会", "2026-11-16 11:00", "outlook"));
                ok.RotatedRefreshToken = OutlookGraph.Protect("rt-rotated");
                ok.TokenAt = "2026-11-16 10:00";
                return ok;
            };
            using (var form = new WidgetForm(new SettingsStore(), s, engine))
            {
                Call(form, "RequestRefresh", true);
                sched.RunAll();
                var state = form.CurrentSync;
                Ok("窗口刷新走同步模块快照",
                    state.Attendance != null && state.Attendance.ok && !state.AttendanceFetching,
                    state.Attendance == null ? "null" : ("ok=" + state.Attendance.ok + " fetching=" + state.AttendanceFetching));

                Call(form, "RequestOutlook", true);
                sched.RunAll();
                state = form.CurrentSync;
                Ok("窗口日程刷新走模块快照",
                    state.OutlookEvents.Count == 1 && state.OutlookError == null && !state.OutlookFetching,
                    state.OutlookEvents.Count + " 条 / error=" + (state.OutlookError == null ? "无" : state.OutlookError));
                Ok("窗口作为状态拥有者写回每份日历缓存与轮换令牌",
                    s.outlook.calendars[0].cached.Count == 1
                    && OutlookGraph.Unprotect(s.outlook.refreshToken) == "rt-rotated"
                    && s.outlook.lastSync == "2026-11-16 10:00",
                    "cache=" + s.outlook.calendars[0].cached.Count
                    + " token=" + OutlookGraph.Unprotect(s.outlook.refreshToken)
                    + " lastSync=" + s.outlook.lastSync);
                Ok("手动同步提示与刷新 UI 冒烟", true, "考勤/Outlook 两次手动刷新均未异常");
            }
        }

        // 关闭窗口释放同步模块：在途 Outlook 结果不得写回配置（AC3）
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.ui.edge = "free";
            s.outlook.refreshToken = OutlookGraph.Protect("rt-close-check");
            s.outlook.calendars.Add(new CalendarSource
            {
                id = "cal-close", name = "关闭日历", source = "graph", enabled = true
            });
            s.Normalize();

            var sched = new ManualSyncScheduler();
            var cal = new ControlledCalendarReader();
            var engine = new SyncEngine(sched, new ImmediateSyncDispatcher(),
                new ControlledAttendanceReader(), cal,
                delegate { return new DateTime(2026, 11, 16, 10, 0, 0); });
            cal.Respond = delegate(CalendarFetchRequest r)
            {
                var ok = SyncTestKit.CalendarOk(r.SourceId,
                    SyncTestKit.Ev("ol:after-close", "关闭后才回来的会", "2026-11-16 11:00", "outlook"));
                ok.RotatedRefreshToken = OutlookGraph.Protect("rt-after-close");
                return ok;
            };
            using (var form = new WidgetForm(new SettingsStore(), s, engine))
            {
                Call(form, "RequestOutlook", true);
                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
                sched.RunAll();
                Ok("关闭窗口后在途同步不发布、不写配置",
                    form.CurrentSync.OutlookEvents.Count == 0
                    && s.outlook.calendars[0].cached.Count == 0
                    && OutlookGraph.Unprotect(s.outlook.refreshToken) == "rt-close-check",
                    "events=" + form.CurrentSync.OutlookEvents.Count
                    + " cache=" + s.outlook.calendars[0].cached.Count
                    + " token=" + OutlookGraph.Unprotect(s.outlook.refreshToken));
            }
        }

        // ---- 16. 工资页 + 工资面板：点击拉长、双击固定 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.salary.monthly = 21000m;
            s.salary.payday = 15;
            s.Normalize();
            using (var dlg = new SettingsForm(new SettingsStore(), s, 5))
            {
                var tabs = (TabControl)Get(dlg, "tabs");
                Ok("工资页就位、纸条是第 7 页", tabs.TabPages.Count == 7 && tabs.TabPages[5].Text == "工资" && tabs.TabPages[6].Text == "纸条",
                    tabs.TabPages.Count + " 页 / 第 6 页=" + tabs.TabPages[5].Text + " / 第 7 页=" + tabs.TabPages[6].Text);
                Ok("工资页能读写月薪和发薪日",
                    ((NumericUpDown)Get(dlg, "numSalary")).Value == 21000m
                    && ((NumericUpDown)Get(dlg, "numPayday")).Value == 15m,
                    Get(dlg, "numSalary") + " / " + Get(dlg, "numPayday"));
                Ok("工资页给出本月应出勤预览",
                    ((Label)Get(dlg, "lblSalaryPreview")).Text.Contains("本月应出勤")
                    && ((Label)Get(dlg, "lblSalaryPreview")).Text.Contains("日薪约"),
                    ((Label)Get(dlg, "lblSalaryPreview")).Text);
            }

            var seed = new CalendarSource
            {
                id = "cal-new", name = "新日历", source = "url", url = "https://example.com/a.ics",
                enabled = true, leadMinutes = 0
            };
            using (var dlg = new CalendarEditForm(seed, false, false))
            {
                ((TextBox)Get(dlg, "tbName")).Text = "项目日历";
                ((TextBox)Get(dlg, "tbAddress")).Text = "https://example.com/project.ics";
                ((NumericUpDown)Get(dlg, "numLead")).Value = 7m;
                Call(dlg, "Confirm");
                var result = dlg.Result;
                Ok("日历编辑弹窗能保存名称/地址/提前量",
                    result != null && result.id == "cal-new" && result.name == "项目日历"
                    && result.url == "https://example.com/project.ics" && result.leadMinutes == 7,
                    result == null ? "null" : result.name + " " + result.url + " " + result.leadMinutes);
            }

            var w = new Settings();
            w.lark.enabled = false;
            w.calendarEnabled = false;
            w.ui.edge = "free";
            w.ui.reducedMotion = false;
            w.ui.reminderEffect = "none";
            w.ui.autoCollapseSeconds = 0;
            w.salary.monthly = 21000m;
            w.salary.payday = 15;
            w.Normalize();
            foreach (var f in w.schedules) { f.enabled = false; f.notify = false; }
            using (var form = new WidgetForm(new SettingsStore(), w))
            {
                Set(form, "scale", 1.5f);
                form.MinimumSize = Size.Empty;
                form.Size = new Size(420, 282);
                Call(form, "Recompute");
                using (var bmp = new Bitmap(form.Width, form.Height))
                {
                    bmp.SetResolution(144, 144);
                    using (var g = Graphics.FromImage(bmp))
                        Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, form.Width, form.Height)));
                }
                var r = (Rectangle)Get(form, "rectSalary");
                Ok("右上角有工资按钮", r.Width > 0 && r.Right <= form.Width,
                    r.ToString());

                int baseH = form.Height;
                int closedH = (int)Call(form, "get_ExpandedH");
                Call(form, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1,
                    r.X + r.Width / 2, r.Y + r.Height / 2, 0));
                Ok("工资条使用全局展开时长", (int)Get(form, "salaryAnimDuration") == 780, Get(form, "salaryAnimDuration").ToString());
                Ok("点工资按钮开始拉长动画",
                    (bool)Get(form, "salaryOpen") && (bool)Get(form, "salaryAnimating"),
                    "open=" + Get(form, "salaryOpen") + " anim=" + Get(form, "salaryAnimating"));
                var reveal = new object[] { 0.0, 0.0, 0.0 };
                form.Height = closedH + (int)Math.Round(174 * CardExpansion.Progress(474));
                Call(form, "SalaryRowProgress", reveal);
                Ok("工资条慢段只显示标题，金额不会被下沿截断",
                    (double)reveal[0] > 0 && (double)reveal[1] == 0 && (double)reveal[2] == 0,
                    string.Join("/", reveal));
                form.Height = closedH + (int)Math.Round(174 * CardExpansion.Progress(540));
                Call(form, "SalaryRowProgress", reveal);
                Ok("工资条提速后显示金额，月收入等高度足够再出现",
                    (double)reveal[0] == 1 && (double)reveal[1] == 1 && (double)reveal[2] == 0,
                    string.Join("/", reveal));
                Call(form, "FinishSalaryAnimNow");
                Ok("动画结束后卡片变高",
                    (bool)Get(form, "salaryOpen") && form.Height > baseH + 100,
                    "高度 " + baseH + " -> " + form.Height);
                using (var bmp = new Bitmap(form.Width, form.Height))
                {
                    bmp.SetResolution(144, 144);
                    using (var g = Graphics.FromImage(bmp))
                        Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, form.Width, form.Height)));
                }
                Ok("工资面板能画出来且不再报错", form.Height > baseH, "高度 " + form.Height);

                Ok("工资按钮不再支持双击固定",
                    typeof(WidgetForm).GetField("salaryPinned", F | BindingFlags.DeclaredOnly) == null
                    && typeof(WidgetForm).GetMethod("ToggleSalaryPin", F | BindingFlags.DeclaredOnly) == null
                    && typeof(WidgetForm).GetMethod("SetSalaryPinned", F | BindingFlags.DeclaredOnly) == null
                    && typeof(WidgetForm).GetMethod("OnDoubleClick", F | BindingFlags.DeclaredOnly) == null
                    && typeof(UiSettings).GetProperty("salaryPinned") == null,
                    "固定字段 / 双击处理 / ui.salaryPinned 都应已移除");

                Call(form, "ToggleSalary");
                Ok("点一下开始收起动画",
                    (bool)Get(form, "salaryAnimating") && (bool)Get(form, "salaryOpen"),
                    "anim=" + Get(form, "salaryAnimating") + " open=" + Get(form, "salaryOpen"));
                Call(form, "FinishSalaryAnimNow");
                Ok("收起后高度回到关闭状态",
                    !(bool)Get(form, "salaryOpen") && form.Height == closedH,
                    "open=" + Get(form, "salaryOpen") + " 高度 " + form.Height + "/" + closedH);
                w.ui.reducedMotion = true;
                Call(form, "ToggleSalary");
                Ok("减少动态效果时工资条立即到位", !(bool)Get(form, "salaryAnimating")
                    && form.Height == (int)Get(form, "salaryAnimToH"), form.Height.ToString());
                Call(form, "SetCollapsed", true);
                Call(form, "FinishAnimNow");
                Call(form, "SetCollapsed", false);
                Ok("减少动态效果时主卡立即到位", !(bool)Get(form, "animating")
                    && !(bool)Get(form, "expandAnim") && form.Width == 420, form.Size.ToString());
            }
        }

        // ---- 17. 字体切换 + 主题预览不压字 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.ui.edge = "free";
            s.ui.numberFont = "Courier New";
            s.ui.textFont = "Microsoft YaHei UI";
            s.Normalize();
            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                var big = (Font)Get(form, "fontBig");
                var status = (Font)Get(form, "fontStatus");
                Ok("卡片数字字体跟着设置走", big.FontFamily.Name == "Courier New", big.FontFamily.Name);
                Ok("卡片中文字体跟着设置走", status.FontFamily.Name == "Microsoft YaHei UI", status.FontFamily.Name);
                s.ui.numberFont = "Consolas";
                form.ApplySettings();
                var big2 = (Font)Get(form, "fontBig");
                Ok("改字体后卡片即时重建", big2.FontFamily.Name == "Consolas", big2.FontFamily.Name);
            }
            UiFont.Configure("", "Consolas");

            using (var sw = new ColorWheelForm.PreviewSwatch())
            {
                sw.Size = new Size(234, 138);
                using (var bmp = new Bitmap(234, 138))
                {
                    bmp.SetResolution(144, 144);
                    using (var g = Graphics.FromImage(bmp))
                    {
                        var mi = typeof(ColorWheelForm.PreviewSwatch).GetMethod("OnPaint", F);
                        mi.Invoke(sw, new object[] { new PaintEventArgs(g, new Rectangle(0, 0, 234, 138)) });
                    }
                    int clipped = 0;
                    for (int y = 132; y <= 135; y++)
                        for (int x = 10; x < 224; x++)
                        {
                            Color c = bmp.GetPixel(x, y);
                            if (c.R + c.G + c.B > 320) clipped++;
                        }
                    Ok("主题预览底部没有压字", clipped == 0, clipped + " 个亮像素");
                }
            }
        }

        // ---- 18. 小纸条：卡片入口、A/C 面板、设置页 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.ui.edge = "free";
            s.Normalize();
            s.note.AddContact("62015", "阿哲");
            s.note.Append(new NoteMessage("62015", s.note.id, "晚上的评审推迟到 8 点", NoteRelay.Now() - 60), true);
            s.note.Append(new NoteMessage(s.note.id, "62015", "收到，我改完就过去", NoteRelay.Now() - 50), false);

            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                Set(form, "scale", 1.5f);
                form.MinimumSize = Size.Empty;
                form.Size = new Size(420, 282);
                Call(form, "Recompute");
                using (var bmp = new Bitmap(form.Width, form.Height))
                {
                    bmp.SetResolution(144, 144);
                    using (var g = Graphics.FromImage(bmp))
                        Call(form, "OnPaint", new PaintEventArgs(g, new Rectangle(0, 0, form.Width, form.Height)));
                }
                var noteRect = (Rectangle)Get(form, "rectNote");
                var salaryRect = (Rectangle)Get(form, "rectSalary");
                Ok("卡片右上角有小飞机入口（¥ 左边）",
                    noteRect.Width > 0 && noteRect.Right <= salaryRect.Left && noteRect.Right <= form.Width,
                    "note=" + noteRect + " salary=" + salaryRect);
                Ok("有未读时会记着未读数",
                    s.note.TotalUnread() > 0, "unread=" + s.note.TotalUnread());
                Set(form, "noteFlashAt", Environment.TickCount - 300);
                double pulse = (double)Call(form, "NoteDotAlpha");
                Set(form, "noteFlashAt", 0);
                Ok("收到纸条后「距离下班」前的小圆点会高亮闪烁", pulse > 0.5, "alpha=" + pulse.ToString("0.00"));
            }

            var drawer = new Settings();
            drawer.lark.enabled = false;
            drawer.calendarEnabled = false;
            drawer.note.style = "drawer";
            var card = new Rectangle(600, 200, 420, 282);
            using (var p = new NotePanelForm(drawer, Themes.Get("midnight"), card, true, null, null, null, null, null))
            {
                float dpiScale = (float)Get(p, "scale");
                int expDrawerW = (int)Math.Round(392f * dpiScale);
                int expCompactH = (int)Math.Round(124f * dpiScale);
                Ok("抽屉式未选对话时收成 392×124 DIP（不再空一大片）", p.Width == expDrawerW && p.Height == expCompactH,
                    p.Width + "x" + p.Height + "（期望 " + expDrawerW + "x" + expCompactH + "，dpi=" + dpiScale + "）");
                Call(p, "SelectContact", "62015", false);
                Ok("点开对话后长回 392×316 DIP（多一行表情条）",
                    Math.Abs((float)Get(p, "heightTo") - (float)Math.Round(316f * dpiScale)) <= 1,
                    "heightTo=" + Get(p, "heightTo") + " 期望 " + Math.Round(316f * dpiScale));
                Ok("面板贴着卡片一侧显示（左边没空间就开右边）",
                    (p.Right <= card.Left || p.Left >= card.Right) && p.Left >= 0,
                    "panel=" + p.Bounds + " card=" + card);
                Ok("默认在联系人列表状态", Get(p, "state").ToString() == "Chat", "state=" + Get(p, "state"));
                var msgFont = (Font)Get(p, "fMsg");
                var tinyFont = (Font)Get(p, "fTiny");
                Ok("聊天正文字号 ≥ 9pt、次要字 ≥ 7.5pt（150% 下可读）",
                    msgFont.Size >= 9f && tinyFont.Size >= 7.5f,
                    "msg=" + msgFont.Size + "pt tiny=" + tinyFont.Size + "pt");
            }

            // 面板尺寸只跟 DPI 走：卡片再窄（280 DIP）也不该把面板缩回去
            using (var p = new NotePanelForm(drawer, Themes.Get("midnight"), new Rectangle(600, 200, 280, 282), true,
                null, null, null, null, null))
            {
                float dpiScale = (float)Get(p, "scale");
                Ok("面板尺寸和卡片宽度无关（DIP 设计稿：宽 392、未选对话高 124）",
                    p.Width == (int)Math.Round(392f * dpiScale) && p.Height == (int)Math.Round(124f * dpiScale),
                    p.Width + "x" + p.Height);
            }

            // 面板里发送：选中联系人 → 写一句 → 回调拿到 id/文字，之后进历史态
            string sentTo = null, sentText = null;
            drawer.note.AddContact("62015", "阿哲");
            using (var p = new NotePanelForm(drawer, Themes.Get("midnight"), card, true,
                delegate(string to, string text) { sentTo = to; sentText = text; return true; },
                null, null, null, null))
            {
                Call(p, "SelectContact", "62015", false);
                Set(p, "composeText", "收到，我改完就过去");
                int stateAtBefore = (int)Get(p, "stateAt");
                Call(p, "SendCompose");
                Ok("面板发送把 id 和文字交给回调",
                    sentTo == "62015" && sentText == "收到，我改完就过去",
                    sentTo + " / " + sentText);
                Ok("发送后不再整块刷新：停在原来的聊天态、不重置逐行动画",
                    Get(p, "state").ToString() == "Chat" && (int)Get(p, "stateAt") == stateAtBefore,
                    "state=" + Get(p, "state") + " stateAt=" + Get(p, "stateAt") + "（发送前 " + stateAtBefore + "）");
                Ok("发送成功不再显示「已发出」",
                    string.IsNullOrEmpty((string)Get(p, "status")), "status=" + Get(p, "status"));
                Ok("发送后记下进入动画（旧消息上移 / 新消息进入）",
                    (int)Get(p, "sentAt") != 0, "sentAt=" + Get(p, "sentAt"));
            }

            // ---- v3.8.0：小纸条保留 16 条 + 历史页一屏 8 条、滚轮往上翻 ----
            {
                var hs = new Settings();
                hs.lark.enabled = false;
                hs.calendarEnabled = false;
                hs.note.id = "48372";
                hs.note.AddContact("62015", "阿哲");
                var hth = hs.note.Thread("62015");
                for (int i = 0; i < 20; i++)
                {
                    bool incM = i % 2 == 0;
                    hs.note.Append(new NoteMessage(incM ? "62015" : "48372", incM ? "48372" : "62015", "消息" + i, 1731400000 + i), incM);
                }
                Ok("每个对话最多保留 16 条（从最旧的丢）",
                    hth.messages.Count == 16 && hth.messages[0].text == "消息4" && hth.messages[15].text == "消息19",
                    hth.messages.Count + " 条 / 首条 " + hth.messages[0].text);
                Ok("历史页一屏固定 8 条", NoteSettings.HistoryRows == 8, "HistoryRows=" + NoteSettings.HistoryRows);

                using (var hp = new NotePanelForm(hs, Themes.Get("midnight"), card, true, null, null, null, null, null))
                {
                    var stateType = hp.GetType().GetNestedType("PanelState", BindingFlags.NonPublic);
                    Call(hp, "SelectContact", "62015", false);
                    Ok("刚进历史页先显示最新一屏（滚动 0）",
                        (int)Get(hp, "historyScroll") == 0, "scroll=" + Get(hp, "historyScroll"));
                    Ok("16 条 → 最多能往上翻 8 条（一屏 8）",
                        (int)Call(hp, "HistoryMaxScroll") == 8, "max=" + Call(hp, "HistoryMaxScroll"));
                    Ok("往上翻一条：滚动 +1", (bool)Call(hp, "ScrollHistory", 1) && (int)Get(hp, "historyScroll") == 1,
                        "scroll=" + Get(hp, "historyScroll"));
                    Call(hp, "ScrollHistory", -99);
                    Ok("往下翻到头夹到 0，且不重复触发", (int)Get(hp, "historyScroll") == 0 && !(bool)Call(hp, "ScrollHistory", -1),
                        "scroll=" + Get(hp, "historyScroll"));
                    Call(hp, "ScrollHistory", 99);
                    Ok("往上翻到头夹到 8，且不重复触发", (int)Get(hp, "historyScroll") == 8 && !(bool)Call(hp, "ScrollHistory", 1),
                        "scroll=" + Get(hp, "historyScroll"));
                    Call(hp, "SetState", Enum.Parse(stateType, "History"), true);
                    Ok("重新进历史页会回到最新一屏", (int)Get(hp, "historyScroll") == 0, "scroll=" + Get(hp, "historyScroll"));
                    // 历史页动画要跑 760ms（8 行错峰淡入最后一行 ~535ms 才完成）；聊天态仍是 420ms
                    Call(hp, "SetState", Enum.Parse(stateType, "History"), true);
                    Ok("历史页动画跑 760ms（最后一行能淡入完成）",
                        (int)Get(hp, "historySettleMs") == 760, "settle=" + Get(hp, "historySettleMs"));
                    Call(hp, "SetState", Enum.Parse(stateType, "Chat"), false);
                    Ok("聊天态动画仍是 420ms", (int)Get(hp, "historySettleMs") == 420,
                        "settle=" + Get(hp, "historySettleMs"));
                }
            }

            // ---- v3.8.1：群聊历史页 8 行不被输入框裁掉 + 未读左上角快闪 ----
            {
                var rs = new Settings();
                rs.lark.enabled = false;
                rs.calendarEnabled = false;
                rs.note.id = "48372";
                rs.note.AddConversation("MIKFU", "压测群");
                for (int i = 0; i < 16; i++)
                {
                    rs.note.Append(new NoteMessage((i % 2 == 0) ? "93183" : "10825", "MIKFU",
                        "群消息" + i, 1731400000 + i * 60, (i % 2 == 0) ? "阿哲" : "小满"), true);
                }
                using (var rp = new NotePanelForm(rs, Themes.Get("midnight"), card, true, null, null, null, null, null))
                {
                    var rt = rp.GetType().GetNestedType("PanelState", BindingFlags.NonPublic);
                    Call(rp, "SelectContact", "MIKFU", false);
                    float rdpi = (float)Get(rp, "scale");
                    Set(rp, "heightAnimating", false);
                    Set(rp, "heightNow", (float)Math.Round(316f * rdpi));
                    Set(rp, "heightTo", (float)Math.Round(316f * rdpi));
                    Call(rp, "BuildHits");
                    Ok("聊天态：群聊名字行 + 两条气泡也在输入框上方",
                        (int)Call(rp, "ChatBubblesBottomPx") <= (int)Call(rp, "BodyBottomPx"),
                        "bubblesBottom=" + Call(rp, "ChatBubblesBottomPx") + " bodyBottom=" + Call(rp, "BodyBottomPx"));
                    Call(rp, "SetState", Enum.Parse(rt, "History"), true);
                    Set(rp, "heightAnimating", false);
                    Set(rp, "heightNow", (float)Math.Round(510f * rdpi));
                    Set(rp, "heightTo", (float)Math.Round(510f * rdpi));
                    Call(rp, "BuildHits");
                    Ok("历史页：群聊 8 行最后一行没被输入框裁掉（v3.8.1 修）",
                        (int)Call(rp, "HistoryRowsBottomPx") <= (int)Call(rp, "BodyBottomPx"),
                        "rowsBottom=" + Call(rp, "HistoryRowsBottomPx") + " bodyBottom=" + Call(rp, "BodyBottomPx"));
                    var rbody = (Rectangle)Call(rp, "BodyRect");
                    int r16 = (int)Call(rp, "S", 16f);
                    Ok("群聊历史标题把名字/对话码并进第一行（不再单独占一行）",
                        (int)Call(rp, "HistoryRowsTopPx") == rbody.Y + r16,
                        "rowsTop=" + Call(rp, "HistoryRowsTopPx") + " bodyY+16=" + (rbody.Y + r16));
                }
                Ok("未读轻闪：5 秒间隔 / 420ms 两下 / 到达时 1.3s 两下",
                    WidgetForm.NoteBlinkIntervalMs == 5000 && WidgetForm.NoteBlinkSpanMs == 420
                    && WidgetForm.NoteArrivalMs == 1300
                    && WidgetForm.DotPulse(60, WidgetForm.NoteBlinkSpanMs) > 0.5
                    && WidgetForm.DotPulse(200, WidgetForm.NoteBlinkSpanMs) == 0
                    && WidgetForm.DotPulse(300, WidgetForm.NoteBlinkSpanMs) > 0.5
                    && WidgetForm.DotPulse(600, WidgetForm.NoteBlinkSpanMs) == 0,
                    "interval=" + WidgetForm.NoteBlinkIntervalMs + " span=" + WidgetForm.NoteBlinkSpanMs);
            }
            // 编辑窗样式：圆角；改备注编辑窗保持普通输入框样式（用户澄清：要放大/居中的是联系人名字，不是编辑窗）
            var edit = new Settings();
            edit.lark.enabled = false;
            edit.calendarEnabled = false;
            edit.note.style = "columns";
            edit.note.id = "48372";
            edit.note.AddContact("62015", "阿哲");
            edit.note.AddContact("11788", "小满");
            using (var p = new NotePanelForm(edit, Themes.Get("midnight"), card, true, null, null, null, null, null))
            {
                Call(p, "EditCompose");
                var ed = Get(p, "fieldEditor") as Form;
                Ok("聊天输入编辑窗是圆角（Region 已设，不再是直角矩形）",
                    ed != null && ed.Region != null, ed == null ? "没开" : "region=" + (ed.Region != null));
                bool shapeFits = false;
                if (ed != null && ed.Region != null)
                {
                    using (var gg = Graphics.FromHwnd(IntPtr.Zero))
                    {
                        var rb = ed.Region.GetBounds(gg);
                        shapeFits = Math.Abs(rb.Width - ed.ClientSize.Width) <= 1
                            && Math.Abs(rb.Height - ed.ClientSize.Height) <= 1;
                    }
                }
                Ok("编辑窗圆角 Region 和实际窗口一样大（底边描边不会被裁）", shapeFits,
                    ed == null ? "没开编辑窗" : "region/shapeFits=" + shapeFits + " client=" + ed.ClientSize);
                TextBox tb = FindTextBox(ed);
                Ok("聊天输入编辑窗字体跟面板正文同级（≥9pt）",
                    tb != null && tb.Font.Size >= 9f, tb == null ? "没找到 TextBox" : tb.Font.Size + "pt");
                Call(p, "CloseFieldEditor");

                Call(p, "EditRemark", "11788");
                var ed2 = Get(p, "fieldEditor") as Form;
                TextBox tb2 = FindTextBox(ed2);
                var fieldFont = (Font)Get(p, "fField");
                Ok("双击改备注：编辑窗是普通输入框样式（不放大、不居中）",
                    tb2 != null && tb2.TextAlign != HorizontalAlignment.Center
                    && Math.Abs(tb2.Font.Size - fieldFont.Size) <= 0.2f,
                    tb2 == null ? "没开编辑窗" : "align=" + tb2.TextAlign + " font=" + tb2.Font.Size + "pt / 普通输入 " + fieldFont.Size + "pt");
                var firstCapsule = (Rectangle)Call(p, "ContactRectAt", 0);
                Ok("改备注编辑窗和联系人名字一样大（没有变大）",
                    ed2 != null && Math.Abs(ed2.Width - firstCapsule.Width) <= 2 && Math.Abs(ed2.Height - firstCapsule.Height) <= 2,
                    ed2 == null ? "没开编辑窗" : "editor=" + ed2.Width + "x" + ed2.Height + " capsule=" + firstCapsule.Width + "x" + firstCapsule.Height);
                Call(p, "CloseFieldEditor");
            }

            // 改备注落盘：面板立刻改 + 回调交给 Widget；空备注 = 恢复显示 ID
            string renamedId = null, renamedText = null;
            using (var p = new NotePanelForm(edit, Themes.Get("midnight"), card, true, null, null, null, null, null,
                delegate(string id, string remark) { renamedId = id; renamedText = remark; }))
            {
                Call(p, "ApplyRemark", "11788", "  满哥  ");
                Ok("改备注：去掉首尾空格、面板立刻生效、回调交给 Widget",
                    edit.note.Contact("11788").remark == "满哥" && renamedId == "11788" && renamedText == "满哥",
                    "remark=" + edit.note.Contact("11788").remark + " cb=" + renamedId + "/" + renamedText);
                Call(p, "ApplyRemark", "11788", "一二三四五六七八九十");
                Ok("备注最多 8 个字（超了截断）",
                    edit.note.Contact("11788").remark.Length == NoteSettings.MaxRemark,
                    "len=" + edit.note.Contact("11788").remark.Length);
                Call(p, "ApplyRemark", "11788", "");
                Ok("备注清空后显示回 ID", edit.note.Contact("11788").Display() == "ID 11788",
                    "display=" + edit.note.Contact("11788").Display());
            }

            // 用户澄清的需求 4：联系人**名字本身**居中、字号大一号（不是双击后的编辑窗变大）
            var nameSet = new Settings();
            nameSet.lark.enabled = false;
            nameSet.calendarEnabled = false;
            nameSet.note.style = "drawer";
            nameSet.note.id = "48372";
            nameSet.note.AddContact("62015", "阿哲");
            nameSet.note.AddContact("11788", "小满");
            using (var p = new NotePanelForm(nameSet, Themes.Get("huang-liuli"), card, true, null, null, null, null, null))
            {
                float sc = (float)Get(p, "scale");
                var capsule = (Rectangle)Call(p, "ContactRectAt", 0);
                int left = -1, right = -1;
                using (var bmp = RenderPanel(p))
                {
                    int x0 = capsule.X + (int)Math.Round(4 * sc), x1 = Math.Min(bmp.Width, capsule.Right - (int)Math.Round(4 * sc));
                    int y0 = capsule.Y + (int)Math.Round(6 * sc), y1 = Math.Min(bmp.Height, capsule.Bottom - (int)Math.Round(6 * sc));
                    for (int x = Math.Max(0, x0); x < x1; x++)
                    {
                        int best = 0;
                        for (int y = Math.Max(0, y0); y < y1; y++) best = Math.Max(best, Brightness(bmp.GetPixel(x, y)));
                        if (best >= 120) { if (left < 0) left = x; right = x; }
                    }
                }
                Ok("联系人名字在胶囊里水平居中",
                    left >= 0 && Math.Abs((left + right) / 2.0 - (capsule.X + capsule.Width / 2.0)) <= Math.Max(4, (int)Math.Round(4 * sc)),
                    "text=" + left + ".." + right + " center=" + ((left + right) / 2.0) + " capsuleCenter=" + (capsule.X + capsule.Width / 2.0));
                var nameFont = (Font)Get(p, "fName");
                Ok("联系人名字字号比原来大一号（≥9.3pt）", nameFont.Size >= 9.3f, "name=" + nameFont.Size + "pt");
            }

            // 需求 5 / 6 的像素断言：聊天气泡文字垂直居中、整卡细边框（聊天页 + 添加页都要有）
            var pixSet = new Settings();
            pixSet.lark.enabled = false;
            pixSet.calendarEnabled = false;
            pixSet.note.style = "columns";
            pixSet.note.id = "48372";
            pixSet.note.AddContact("62015", "阿哲");
            pixSet.note.Append(new NoteMessage("62015", "48372", "测试", NoteRelay.Now()), true);
            pixSet.note.Append(new NoteMessage("48372", "62015", "再一条", NoteRelay.Now()), false);
            using (var p = new NotePanelForm(pixSet, Themes.Get("huang-liuli"), card, true, null, null, null, null, null))
            {
                float sc = (float)Get(p, "scale");
                Call(p, "SelectContact", "62015", false);
                // 刚点开对话就要立刻不透明：以前有 180ms 整体淡入，浅色主题下像盖了一层白雾
                using (var bmp = RenderPanel(p))
                {
                    var b = (Rectangle)Call(p, "BodyRect");
                    int maxB = 0;
                    for (int y = Math.Max(0, b.Y); y < Math.Min(bmp.Height, b.Bottom); y++)
                        for (int x = Math.Max(0, b.X); x < Math.Min(bmp.Width, b.Right); x++)
                            maxB = Math.Max(maxB, Brightness(bmp.GetPixel(x, y)));
                    Ok("刚点开对话时内容立刻不透明（没有整体淡入的白雾）", maxB >= 150, "maxBrightness=" + maxB);
                }
                Set(p, "stateAt", Environment.TickCount - 800);   // 跳过状态切换的 180ms 淡入，离屏渲染时才不透明
                // 双栏聊天头部的名字也要能双击改备注（和左栏联系人名字一致）
                bool headerHit = false;
                var bodyHead = (Rectangle)Call(p, "BodyRect");
                foreach (var h in (System.Collections.IEnumerable)Get(p, "hits"))
                {
                    var ht = h.GetType();
                    if (ht.GetField("kind").GetValue(h).ToString() != "Contact") continue;
                    var hr = (Rectangle)ht.GetField("rect").GetValue(h);
                    var hk = (string)ht.GetField("key").GetValue(h);
                    if (hk == "62015" && hr.Y < bodyHead.Y + (int)Call(p, "S", 22f) && hr.Bottom <= bodyHead.Y + (int)Call(p, "S", 22f))
                        headerHit = true;
                }
                Ok("双栏聊天头部的名字也能双击改备注（有命中区）", headerHit, "headerHit=" + headerHit);
                using (var bmp = RenderPanel(p))
                {
                    var edge = bmp.GetPixel(bmp.Width / 2, 1);
                    var inside = bmp.GetPixel(bmp.Width / 2, Math.Min(bmp.Height - 2, (int)Math.Round(6 * sc)));
                    Ok("整卡细边框在聊天页画出来了", Brightness(edge) - Brightness(inside) >= 25,
                        "edge=" + fmt(edge) + " inside=" + fmt(inside));

                    // 双栏聊天两条气泡现在贴着输入框（含表情条）底边排：按 DrawBody 的 bottom 对齐算第一条的 y
                    var body = (Rectangle)Call(p, "BodyRect");
                    int rowH = (int)Call(p, "S", 34f) + (int)Call(p, "S", 7f);
                    int bubbleTop = Math.Max(body.Y + (int)Call(p, "S", 22f), body.Bottom - 2 * rowH);
                    int bubbleH = (int)Call(p, "S", 34f);
                    int scanR = Math.Min(bmp.Width - 1, body.X + (int)Call(p, "S", 260f));
                    int top = -1, bottom = -1;
                    for (int y = Math.Max(1, bubbleTop); y < Math.Min(bmp.Height - 1, bubbleTop + bubbleH); y++)
                    {
                        int best = 0;
                        for (int x = body.X; x < scanR; x++) best = Math.Max(best, Brightness(bmp.GetPixel(x, y)));
                        if (best >= 120) { if (top < 0) top = y; bottom = y; }
                    }
                    bool centered = top >= 0 && Math.Abs((top + bottom) / 2.0 - (bubbleTop + bubbleH / 2.0)) <= Math.Max(3, (int)Math.Round(3 * sc));
                    Ok("双栏气泡里的文字垂直居中（不是贴在气泡上沿）", centered,
                        "text=" + top + ".." + bottom + " center=" + ((top + bottom) / 2.0) + " bubbleCenter=" + (bubbleTop + bubbleH / 2.0));
                }

                var stateType = typeof(NotePanelForm).GetNestedType("PanelState", BindingFlags.NonPublic);
                Call(p, "SetState", Enum.Parse(stateType, "Add"), false);
                Set(p, "heightNow", (float)Get(p, "heightTo"));
                using (var bmp = RenderPanel(p))
                {
                    var edge = bmp.GetPixel(bmp.Width / 2, 1);
                    var inside = bmp.GetPixel(bmp.Width / 2, Math.Min(bmp.Height - 2, (int)Math.Round(6 * sc)));
                    Ok("整卡细边框在「添加联系人」页也在（以前被整卡重填盖掉）",
                        Brightness(edge) - Brightness(inside) >= 25, "edge=" + fmt(edge) + " inside=" + fmt(inside));
                }
            }

            // 添加联系人：空 ID 点「查在线」/「添加为联系人」要给明确提示（3.3.0 之前点了完全没反应，
            // 而且编辑框是 ShowDialog 模态，打开后别的按钮全都点不动）
            using (var p = new NotePanelForm(drawer, Themes.Get("midnight"), card, true, null, null, null, null, null))
            {
                Call(p, "ProbeAdd");
                string st = (string)Get(p, "status");
                Ok("空对话码点「查在线」会提示填 5 位字符", st != null && st.Contains("5 位字符"), "status=" + st);
                Call(p, "ConfirmAdd");
                st = (string)Get(p, "status");
                bool opened = (bool)Get(p, "editingField");
                Call(p, "CloseFieldEditor");
                Ok("空对话码点「创建对话」会提示并直接打开输入框",
                    st != null && st.Contains("5 位字符") && opened, "status=" + st + " editor=" + opened);
            }

            // 空输入发消息也要有提示，不要报「没发出去：检查中继连接」
            using (var p = new NotePanelForm(drawer, Themes.Get("midnight"), card, true, null, null, null, null, null))
            {
                Set(p, "composeText", "");
                Call(p, "SendCompose");
                string st = (string)Get(p, "status");
                Ok("空输入点发送提示「写一句再发」", st != null && st.Contains("写一句"), "status=" + st);
            }

            drawer.note.AddContact("62015", "阿哲");
            drawer.note.AddConversation("项目组#1", "项目群");
            drawer.note.style = "columns";
            using (var p = new NotePanelForm(drawer, Themes.Get("midnight"), card, true, null, null, null, null, null))
            {
                float sc = (float)Get(p, "scale");
                Ok("双栏式面板 470×332 DIP（按 DPI 缩放）",
                    p.Width == (int)Math.Round(470f * sc) && p.Height == (int)Math.Round(332f * sc),
                    p.Width + "x" + p.Height + "（期望 " + (int)Math.Round(470f * sc) + "x" + (int)Math.Round(332f * sc) + "）");
            }

            using (var dlg = new SettingsForm(new SettingsStore(), drawer, 6))
            {
                var tabs = (TabControl)Get(dlg, "tabs");
                Ok("设置第 7 页是「纸条」", tabs.TabPages.Count == 7 && tabs.TabPages[6].Text == "纸条",
                    tabs.TabPages.Count + " 页 / 第 7 页=" + tabs.TabPages[6].Text);
                Ok("纸条页有样式 / ID / 中继 / 对话控件",
                    Get(dlg, "rbNoteDrawer") != null && Get(dlg, "rbNoteColumns") != null
                    && Get(dlg, "lblNoteId") != null && Get(dlg, "tbNoteRelay") != null
                    && Get(dlg, "lstNoteContacts") != null,
                    "drawer/columns/id/relay/contacts");
                Ok("默认公共中继是 broker.hivemq.com:1883",
                    ((TextBox)Get(dlg, "tbNoteRelay")).Text == "broker.hivemq.com"
                    && ((NumericUpDown)Get(dlg, "numNotePort")).Value == 1883,
                    ((TextBox)Get(dlg, "tbNoteRelay")).Text + ":" + ((NumericUpDown)Get(dlg, "numNotePort")).Value);
                var noteList = (ListBox)Get(dlg, "lstNoteContacts");
                Ok("纸条页能列出对话（大字报 + 个人 ID + 对话码都在）", noteList.Items.Count == 3,
                    noteList.Items.Count + " 条");
                bool bulletinRow = false, roomRow = false;
                foreach (var item in noteList.Items)
                {
                    if (item.ToString().Contains("公共房间")) bulletinRow = true;
                    if (item.ToString().Contains("对话码 " + "项目组#1")) roomRow = true;
                }
                Ok("大字报在设置页显示成「公共房间」", bulletinRow, bulletinRow ? "ok" : "没找到大字报行");
                Ok("对话码对话在设置页显示成「对话码 xxxxx」", roomRow, roomRow ? "ok" : "没找到对话码行");
            }

            // ---- 用户反馈 v3.5：① 固定班次工作日显示错（周五上班却显示休息）② 个人昵称 ----
            Ok("工作日界面顺序映射正确（周一→下标1 … 周日→下标0）",
                SettingsForm.WorkdayArrayIndex(0) == 1 && SettingsForm.WorkdayArrayIndex(4) == 5
                && SettingsForm.WorkdayArrayIndex(5) == 6 && SettingsForm.WorkdayArrayIndex(6) == 0,
                "周一=" + SettingsForm.WorkdayArrayIndex(0) + " 周五=" + SettingsForm.WorkdayArrayIndex(4)
                + " 周日=" + SettingsForm.WorkdayArrayIndex(6));

            var wd = new Settings();
            wd.lark.enabled = false;
            wd.calendarEnabled = false;
            wd.mode = "fixed";
            // 周日..周六：只有周一到周五上班（正确写法）
            wd.workdays = new bool[] { false, true, true, true, true, true, false };
            using (var dlg = new SettingsForm(new SettingsStore(), wd, 0))
            {
                var cbs = (CheckBox[])Get(dlg, "cbDays");
                bool uiOk = cbs[0].Checked && cbs[1].Checked && cbs[2].Checked && cbs[3].Checked && cbs[4].Checked
                    && !cbs[5].Checked && !cbs[6].Checked;
                Ok("设置页「工作日」按周一到周五正确勾选（修复前周五不勾、周六勾）", uiOk,
                    "周一..周日=" + cbs[0].Checked + cbs[1].Checked + cbs[2].Checked + cbs[3].Checked
                    + cbs[4].Checked + cbs[5].Checked + cbs[6].Checked);
                Call(dlg, "SetWorkdayPreset", 5);
                Ok("「周一~周五」快捷按钮能用",
                    cbs[0].Checked && cbs[4].Checked && !cbs[5].Checked && !cbs[6].Checked, "ok");
                for (int i = 0; i < 7; i++) cbs[i].Checked = i < 5;
                Call(dlg, "Save", false);
                var draft = (Settings)Get(dlg, "s");
                DateTime fri = DateTime.Today;
                while (fri.DayOfWeek != DayOfWeek.Friday) fri = fri.AddDays(1);
                Ok("勾周一到周五保存后周五是工作日（修复前周五会变成休息日）",
                    draft.workdays[1] && draft.workdays[5] && !draft.workdays[6] && !draft.workdays[0]
                    && Policy.Build(draft, fri).isWorkday,
                    "数组=" + draft.workdays[0] + draft.workdays[1] + draft.workdays[2] + draft.workdays[3]
                    + draft.workdays[4] + draft.workdays[5] + draft.workdays[6] + " / 周五isWorkday=" + Policy.Build(draft, fri).isWorkday);
                var stFri = StatusBuilder.Build(draft, null, fri.Date.AddHours(10), Themes.Get("midnight"));
                Ok("固定班次下周五 10:00 显示「工作中」、预计下班 18:00（不再显示休息日）",
                    stFri.headline != "休息日" && stFri.sub != null && stFri.sub.Contains("18:00"),
                    "headline=" + stFri.headline + " sub=" + stFri.sub);
            }

            // 个人昵称：设置页能填；对话显示「备注 > 对方昵称 > ID」；群聊气泡带昵称
            var nk = new Settings();
            nk.lark.enabled = false;
            nk.calendarEnabled = false;
            nk.note.nickname = "小明";
            nk.note.AddContact("93183", "");
            nk.note.Contact("93183").nick = "阿哲";
            using (var dlg = new SettingsForm(new SettingsStore(), nk, 6))
            {
                var tbNick = Get(dlg, "tbNoteNick") as TextBox;
                Ok("纸条设置页有「昵称」输入框并带出已有昵称", tbNick != null && tbNick.Text == "小明",
                    tbNick == null ? "没有 tbNoteNick" : "text=" + tbNick.Text);
                if (tbNick != null) tbNick.Text = "  老王  ";
                Call(dlg, "Save", false);
                var draft = (Settings)Get(dlg, "s");
                Ok("昵称保存时去首尾空白、最多 12 字（只改草稿）",
                    draft.note.nickname == "老王" && nk.note.nickname == "小明" && NoteSettings.MaxNick == 12,
                    "draft=" + draft.note.nickname + " caller=" + nk.note.nickname);
            }
            Ok("个人对话没备注时显示对方昵称（自动拿到的）",
                nk.note.Contact("93183").Display() == "阿哲", "display=" + nk.note.Contact("93183").Display());
            nk.note.Contact("93183").remark = "老哲";
            Ok("有本机备注时优先级更高（备注 > 昵称）",
                nk.note.Contact("93183").Display() == "老哲", "display=" + nk.note.Contact("93183").Display());

            // ---- 用户反馈 2026-11-13 ①添加对话 ②边框加粗 ③滚动 + 右键删除 ----

            // 需求 2：卡片边框稍微粗一点
            Ok("小纸条卡片边框加粗到 1.8 DIP（原来 1 DIP）", NotePanelForm.CardBorderDip >= 1.6f,
                NotePanelForm.CardBorderDip + " DIP");

            var bord = new Settings();
            bord.lark.enabled = false;
            bord.calendarEnabled = false;
            bord.note.style = "columns";
            bord.note.id = "48372";
            bord.note.AddContact("62015", "阿哲");
            using (var p = new NotePanelForm(bord, Themes.Get("huang-liuli"), card, true, null, null, null, null, null))
            {
                Call(p, "SelectContact", "62015", false);
                Set(p, "stateAt", Environment.TickCount - 800);
                float sc = (float)Get(p, "scale");
                using (var bmp = RenderPanel(p))
                {
                    int inside = Brightness(bmp.GetPixel(bmp.Width / 2, Math.Min(bmp.Height - 1, (int)Math.Round(18 * sc))));
                    int thick = 0;
                    for (int y = 0; y < Math.Min(10, bmp.Height); y++)
                    {
                        if (Math.Abs(Brightness(bmp.GetPixel(bmp.Width / 2, y)) - inside) >= 18) thick++;
                        else break;
                    }
                    Ok("边框像素厚度 ≥ 3 行（150% 下；原来 2 行）", thick >= 3, "thick=" + thick + "px inside=" + inside);
                }
            }

            // 需求 1：添加对话 —— 任意 5 位字符建「对话码」对话；5 位数字还是个人 1:1
            var conv = new Settings();
            conv.lark.enabled = false;
            conv.calendarEnabled = false;
            conv.note.style = "drawer";
            conv.note.id = "48372";
            string addedCode = null;
            string addedRemark = null;
            using (var p = new NotePanelForm(conv, Themes.Get("midnight"), card, true, null, null, null,
                delegate(string id, string remark) { addedCode = id; addedRemark = remark; return conv.note.AddConversation(id, remark); },
                null, null, null))
            {
                Call(p, "ConfirmAdd");
                string st = (string)Get(p, "status");
                bool opened = (bool)Get(p, "editingField");
                Call(p, "CloseFieldEditor");
                Ok("空对话码点「创建对话」会提示 5 位字符并打开输入框",
                    st != null && st.Contains("5 位字符") && opened, "status=" + st + " editor=" + opened);

                Set(p, "addId", "1234");
                Call(p, "ConfirmAdd");
                st = (string)Get(p, "status");
                Ok("4 位对话码建不了对话", st != null && st.Contains("5 位字符") && conv.note.contacts.Count == 0,
                    "status=" + st + " contacts=" + conv.note.contacts.Count);

                Set(p, "addId", "项目组#1");
                Set(p, "addRemark", "项目群");
                Call(p, "ConfirmAdd");
                Ok("输入任意 5 位字符就建出一个对话码对话",
                    addedCode == "项目组#1" && addedRemark == "项目群"
                    && conv.note.Contact("项目组#1") != null && conv.note.Contact("项目组#1").IsRoom,
                    "code=" + addedCode + " remark=" + addedRemark + " / "
                    + (conv.note.Contact("项目组#1") == null ? "没建成" : "isRoom=" + conv.note.Contact("项目组#1").IsRoom));
                Ok("建完直接进这个对话", Get(p, "state").ToString() == "Chat" && p.SelectedId == "项目组#1",
                    "state=" + Get(p, "state") + " selected=" + p.SelectedId);

                Set(p, "addId", "93183");
                Set(p, "addRemark", "");
                Call(p, "ConfirmAdd");
                Ok("5 位数字还是按个人 ID 建 1:1 对话",
                    conv.note.Contact("93183") != null && !conv.note.Contact("93183").IsRoom,
                    conv.note.Contact("93183") == null ? "没建成" : "isRoom=" + conv.note.Contact("93183").IsRoom);
            }

            // 对话码对话里保留每个人的 ID：气泡带发送者 ID、历史行左边显示 ID
            var roomSet = new Settings();
            roomSet.lark.enabled = false;
            roomSet.calendarEnabled = false;
            roomSet.note.style = "drawer";
            roomSet.note.id = "48372";
            roomSet.note.AddConversation("项目组#1", "项目群");
            roomSet.note.Append(new NoteMessage("93183", "项目组#1", "大家好", NoteRelay.Now()), true);
            using (var p = new NotePanelForm(roomSet, Themes.Get("midnight"), card, true, null, null, null, null, null))
            {
                Call(p, "SelectContact", "项目组#1", false);
                var inc3 = new NoteMessage("93183", "项目组#1", "大家好", NoteRelay.Now());
                string bubble = (string)Call(p, "BubbleText", inc3, true);
                Ok("对话码对话的气泡带发送者 ID（方便直接按 ID 建 1:1）",
                    bubble == "ID 93183：大家好", "bubble=" + bubble);
                Ok("对话码对话的历史行左边显示发送者 ID", (string)Call(p, "WhoLabel", inc3) == "ID 93183",
                    "who=" + Call(p, "WhoLabel", inc3));
                Ok("自己发的在对话码对话里还是显示「你」",
                    (string)Call(p, "WhoLabel", new NoteMessage("48372", "项目组#1", "收到", NoteRelay.Now())) == "你",
                    "ok");
            }

            // v3.5：群聊里发送者昵称直接展示（消息带昵称 → 昵称；没有 → 退回 ID）
            var nickSet = new Settings();
            nickSet.lark.enabled = false;
            nickSet.calendarEnabled = false;
            nickSet.note.style = "drawer";
            nickSet.note.id = "48372";
            nickSet.note.nickname = "我";
            nickSet.note.AddConversation("项目组#1", "项目群");
            var nickMsg = new NoteMessage("93183", "项目组#1", "大家好", NoteRelay.Now(), "阿哲");
            nickSet.note.Append(nickMsg, true);
            using (var p = new NotePanelForm(nickSet, Themes.Get("midnight"), card, true, null, null, null, null, null))
            {
                Call(p, "SelectContact", "项目组#1", false);
                Ok("群聊气泡直接显示发送者昵称（不用看 ID）",
                    (string)Call(p, "BubbleText", nickMsg, true) == "阿哲：大家好",
                    "bubble=" + Call(p, "BubbleText", nickMsg, true));
                Ok("群聊历史行左边显示发送者昵称", (string)Call(p, "WhoLabel", nickMsg) == "阿哲",
                    "who=" + Call(p, "WhoLabel", nickMsg));
                var noNick = new NoteMessage("11999", "项目组#1", "hi", NoteRelay.Now());
                Ok("没有昵称的消息退回显示发送者 ID",
                    (string)Call(p, "BubbleText", noNick, true) == "ID 11999：hi",
                    "bubble=" + Call(p, "BubbleText", noNick, true));
            }

            // v5.2.0：对话列表全部铺开（数量越多面板越高），不用滚轮选对话；右键仍能删除

            // 3 个联系人：只铺一排，一屏 4 个、面板高还是 124 DIP
            var few = new Settings();
            few.lark.enabled = false;
            few.calendarEnabled = false;
            few.note.style = "drawer";
            few.note.id = "48372";
            for (int i = 0; i < 3; i++) few.note.AddConversation((10000 + i * 1111).ToString(), "对话" + i);
            using (var p = new NotePanelForm(few, Themes.Get("midnight"), card, true, null, null, null, null, null))
            {
                float sc = (float)Get(p, "scale");
                var drawn3 = (System.Collections.IList)Get(p, "drawnContacts");
                var strip3 = (Rectangle)Call(p, "ContactsRect");
                Ok("抽屉式联系人 ≤ 4 个时只铺一排：一屏 4 个、面板高 124 DIP、对话条带 36 DIP",
                    p.VisibleContactCount == 4 && drawn3.Count == 3
                    && p.Height == (int)Math.Round(124f * sc)
                    && strip3.Height == (int)Math.Round(36f * sc),
                    "visible=" + p.VisibleContactCount + " drawn=" + drawn3.Count + " h=" + p.Height
                    + " strip=" + strip3.Height + "（期望 " + (int)Math.Round(124f * sc) + " / " + (int)Math.Round(36f * sc) + "）");
            }

            // 10 个联系人：全部铺开成 3 排（12 个位），面板跟着长高，不用滚轮；聊天页也保持铺开
            var many = new Settings();
            many.lark.enabled = false;
            many.calendarEnabled = false;
            many.note.style = "drawer";
            many.note.id = "48372";
            for (int i = 0; i < 10; i++) many.note.AddConversation((10000 + i * 1111).ToString(), "对话" + i);
            string deletedCb = null;
            using (var p = new NotePanelForm(many, Themes.Get("midnight"), card, true, null, null, null, null, null, null,
                delegate(string id) { deletedCb = id; }))
            {
                float sc = (float)Get(p, "scale");
                Func<int, int> sPx = delegate(int d) { return (int)Math.Round(d * sc); };
                var drawn = (System.Collections.IList)Get(p, "drawnContacts");
                var strip10 = (Rectangle)Call(p, "ContactsRect");
                Ok("抽屉式对话全部铺开：10 个对话铺 3 排、面板高 192 DIP、条带 104 DIP（一屏 12 个位）",
                    p.VisibleContactCount == 12 && drawn.Count == 10 && p.Height == sPx(192)
                    && strip10.Height == sPx(104),
                    "visible=" + p.VisibleContactCount + " drawn=" + drawn.Count + " h=" + p.Height
                    + " strip=" + strip10.Height + "（期望 " + sPx(192) + " / " + sPx(104) + "）");

                var c0 = (Rectangle)Call(p, "ContactRectAt", 0);
                var c1 = (Rectangle)Call(p, "ContactRectAt", 1);
                var c4 = (Rectangle)Call(p, "ContactRectAt", 4);
                var c7 = (Rectangle)Call(p, "ContactRectAt", 7);
                var c8 = (Rectangle)Call(p, "ContactRectAt", 8);
                Ok("多排仍按 4 列排：第 5 / 9 个回到第一列、纵向步进 34 DIP",
                    c4.Left == c0.Left && c4.Top - c0.Top == sPx(34)
                    && c1.Top == c0.Top && c1.Left > c0.Right
                    && c7.Left == c0.Left + 3 * (c1.Left - c0.Left) && c7.Top == c4.Top
                    && c8.Left == c0.Left && c8.Top == c4.Top + sPx(34),
                    "c0=" + c0 + " c4=" + c4 + " c7=" + c7 + " c8=" + c8);

                Call(p, "ScrollContacts", 5);
                Ok("对话全部铺开时不需要滚轮（滚动窗口起点保持 0、10 个全在列表里）",
                    p.ContactScroll == 0 && drawn.Count == 10
                    && ((NoteContact)drawn[0]).id == many.note.contacts[0].id,
                    "scroll=" + p.ContactScroll + " drawn=" + drawn.Count);

                // 聊天页也保持全部铺开：面板加高 (282 + 2×34 = 350，再加表情条 34 = 384 DIP)，不缩回一排
                Call(p, "SelectContact", many.note.contacts[1].id, false);
                Ok("进聊天页对话列表仍全部铺开（不再缩回一排），面板 384 DIP",
                    Get(p, "state").ToString() == "Chat" && p.VisibleContactCount == 12
                    && Math.Abs((float)Get(p, "heightTo") - sPx(384)) <= 1,
                    "state=" + Get(p, "state") + " visible=" + p.VisibleContactCount + " heightTo=" + Get(p, "heightTo"));

                string victim = many.note.contacts[0].id;
                Call(p, "SelectContact", victim, true);
                var capsule = (Rectangle)Call(p, "ContactRectAt", 0);
                Call(p, "OnMouseDown", new MouseEventArgs(MouseButtons.Right, 1,
                    capsule.X + capsule.Width / 2, capsule.Y + capsule.Height / 2, 0));
                bool hasDelete = false, hasContact = false;
                foreach (var h in (System.Collections.IEnumerable)Get(p, "hits"))
                {
                    var ht = h.GetType();
                    string kind = ht.GetField("kind").GetValue(h).ToString();
                    if (kind == "Delete") hasDelete = true;
                    if (kind == "Contact") hasContact = true;
                }
                Ok("右键对话后出现「删除」按钮命中区", hasDelete && p.DeleteId == victim && hasContact,
                    "delete=" + hasDelete + " contact=" + hasContact + " deleteId=" + p.DeleteId);
                var delRect = (Rectangle)Call(p, "DeleteButtonRect", capsule);
                Call(p, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1,
                    delRect.X + delRect.Width / 2, delRect.Y + delRect.Height / 2, 0));
                bool threadGone = true;
                foreach (var t in many.note.threads) if (t.contact == victim) threadGone = false;
                Ok("点「删除」真的删掉这个对话（联系人 + 本机线程一起去，并通知 Widget 落盘）",
                    many.note.Contact(victim) == null && threadGone && deletedCb == victim
                    && p.DeleteId == "" && many.note.contacts.Count == 9,
                    "contact=" + (many.note.Contact(victim) == null) + " threadGone=" + threadGone
                    + " cb=" + deletedCb + " contacts=" + many.note.contacts.Count + " deleteId=" + p.DeleteId);
            }

            var manyCols = new Settings();
            manyCols.lark.enabled = false;
            manyCols.calendarEnabled = false;
            manyCols.note.style = "columns";
            manyCols.note.id = "48372";
            for (int i = 0; i < 8; i++) manyCols.note.AddConversation((20000 + i * 1111).ToString(), "对话" + i);
            using (var p = new NotePanelForm(manyCols, Themes.Get("midnight"), card, true, null, null, null, null, null))
            {
                float sc = (float)Get(p, "scale");
                var drawn = (System.Collections.IList)Get(p, "drawnContacts");
                int vis = p.VisibleContactCount;
                Ok("双栏按对话数量长高：8 个对话全部铺开（面板 418 DIP、不再一屏 5 行 + 滚动）",
                    vis == 8 && drawn.Count == 8 && p.Height == (int)Math.Round(418f * sc),
                    "visible=" + vis + " total=" + manyCols.note.contacts.Count + " h=" + p.Height);
                Call(p, "ScrollContacts", 5);
                Ok("双栏全部铺开时不需要滚轮（滚动窗口起点保持 0）", p.ContactScroll == 0, "scroll=" + p.ContactScroll);
                bool addHit = false;
                var pill = (Rectangle)Call(p, "ColumnsAddRect");
                foreach (var h in (System.Collections.IEnumerable)Get(p, "hits"))
                {
                    var ht = h.GetType();
                    if (ht.GetField("kind").GetValue(h).ToString() != "AddContact") continue;
                    if ((Rectangle)ht.GetField("rect").GetValue(h) == pill) addHit = true;
                }
                Ok("双栏左栏底部「＋ 新建对话」胶囊能点（命中区和绘制位置一致）", addHit,
                    addHit ? "ok" : "没命中区 pill=" + pill);
            }

            // v3.6.0：卡片页「＋ 新建对话」左边多一颗「昵称」胶囊，双击改本机昵称
            var nick = new Settings();
            nick.lark.enabled = false;
            nick.calendarEnabled = false;
            nick.note.style = "drawer";
            nick.note.id = "48372";
            nick.note.nickname = "阿哲";
            nick.note.AddContact("62015", "小满");
            string nickCb = null;
            using (var p = new NotePanelForm(nick, Themes.Get("midnight"), card, true, null, null, null, null, null, null, null,
                delegate(string n) { nickCb = n; }))
            {
                float sc = (float)Get(p, "scale");
                Func<int, int> s2 = delegate(int d) { return (int)Math.Round(d * sc); };
                var nickRect = (Rectangle)Call(p, "NickRect");
                var header = (Rectangle)Call(p, "HeaderRect");
                var addRect = new Rectangle(header.Right - s2(96), header.Y + s2(2), s2(96), s2(28));
                Ok("昵称胶囊 96×28 DIP，在「＋ 新建对话」左边 8 DIP（不压住按钮）",
                    nickRect.Width == s2(96) && nickRect.Height == s2(28)
                    && nickRect.Right == addRect.Left - s2(8)
                    && Rectangle.Intersect(nickRect, addRect).IsEmpty,
                    "nick=" + nickRect + " add=" + addRect);
                bool nickHit = false;
                foreach (var h in (System.Collections.IEnumerable)Get(p, "hits"))
                {
                    var ht = h.GetType();
                    if (ht.GetField("kind").GetValue(h).ToString() != "Nickname") continue;
                    if ((Rectangle)ht.GetField("rect").GetValue(h) == nickRect) nickHit = true;
                }
                Ok("昵称胶囊有命中区（HitKind.Nickname）", nickHit, nickHit ? "ok" : "没命中区");
                int nx = nickRect.X + nickRect.Width / 2, ny = nickRect.Y + nickRect.Height / 2;
                Call(p, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, nx, ny, 0));
                string nickStatus = (string)Get(p, "status");
                Ok("单击昵称胶囊只提示「双击可以改」",
                    nickStatus != null && nickStatus.Contains("双击"), "status=" + nickStatus);
                Call(p, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, nx, ny, 0));
                bool nickEditing = (bool)Get(p, "editingField");
                var nickEditor = Get(p, "fieldEditor") as Form;
                TextBox nickTb = FindTextBox(nickEditor);
                Ok("双击昵称胶囊打开编辑窗（带出当前昵称，最多 12 字）",
                    nickEditing && nickEditor != null && nickTb != null && nickTb.Text == "阿哲"
                    && nickTb.MaxLength == NoteSettings.MaxNick,
                    nickEditor == null ? "没开编辑窗" : "editing=" + nickEditing + " text=" + (nickTb == null ? "-" : nickTb.Text));
                Call(p, "CloseFieldEditor");
                Call(p, "ApplyNickname", "  老王  ");
                Ok("改昵称去掉首尾空白、面板立刻生效、回调交给 Widget",
                    nick.note.nickname == "老王" && nickCb == "老王",
                    "nickname=" + nick.note.nickname + " cb=" + nickCb);
                Call(p, "ApplyNickname", "一二三四五六七八九十十一十二十三");
                Ok("改昵称最多 12 个字",
                    nick.note.nickname.Length == 12 && nick.note.nickname == "一二三四五六七八九十十一",
                    nick.note.nickname.Length + "/" + nick.note.nickname);
            }
        }

        // 配置应用：预览与提交分离 + 同一配置重复应用不关面板（工单 #5 UI 冒烟）
        // 表情连击 + 卡片外漫画气泡（v3.9）
        {
            var fx = new Settings();
            fx.lark.enabled = false;
            fx.calendarEnabled = false;
            fx.note.id = "48372";
            fx.note.AddContact("62015", "阿哲");
            fx.note.Append(new NoteMessage("48372", "62015", "普通消息", 1), false);
            fx.note.Append(new NoteMessage("62015", "48372", "漫画消息", 2, "", NoteMessage.KindComic, ""), true);
            using (var p = new NotePanelForm(fx, Themes.Get("midnight"), new Rectangle(600, 200, 420, 282), true,
                null, null, null, null, null))
            {
                Call(p, "SelectContact", "62015", false);
                Set(p, "heightNow", (float)Get(p, "heightTo"));
                Call(p, "BuildHits");
                var dock = (Rectangle)Call(p, "EmojiDockRect");
                var input = (Rectangle)Call(p, "InputRect");
                Ok("表情条在输入框上方、三个按钮都在面板里",
                    dock.Bottom <= input.Top && dock.Top >= 0 && dock.Right <= p.Width
                    && ((Rectangle)Call(p, "EmojiButtonRect", 0)).Right <= dock.Right
                    && ((Rectangle)Call(p, "EmojiButtonRect", 2)).Left > ((Rectangle)Call(p, "EmojiButtonRect", 1)).Right,
                    "dock=" + dock + " input=" + input);

                int emojiHits = 0;
                foreach (var h in (System.Collections.IEnumerable)Get(p, "hits"))
                {
                    var ht = h.GetType();
                    if (ht.GetField("kind").GetValue(h).ToString() == "Emoji") emojiHits++;
                }
                Ok("三个表情按钮都有命中区", emojiHits == 3, "hits=" + emojiHits);

                var comic = new NoteMessage("62015", "48372", "今晚吃火锅", 1, "", NoteMessage.KindComic, "");
                Ok("漫画消息在聊天里带「漫画」标签",
                    ((string)Call(p, "BubbleText", comic, false)).StartsWith("漫画 · "),
                    "bubble=" + Call(p, "BubbleText", comic, false));

                var normalInc = NoteRelay.DecodeMessage(NoteRelay.BuildMessageJson("62015", "48372", "旧消息", 1));
                var comicInc = NoteRelay.DecodeMessage(NoteRelay.BuildMessageJson("62015", "48372", "漫画", 1, "阿哲", NoteMessage.KindComic, ""));
                var emojiInc = NoteRelay.DecodeMessage(NoteRelay.BuildMessageJson("62015", "48372", "爱心", 1, "", NoteMessage.KindEmoji, "heart"));
                Ok("旧消息默认 text；comic / emoji 类型能往返",
                    normalInc != null && normalInc.kind == NoteMessage.KindText
                    && comicInc != null && comicInc.kind == NoteMessage.KindComic
                    && emojiInc != null && emojiInc.kind == NoteMessage.KindEmoji && emojiInc.emoji == "heart",
                    "normal=" + (normalInc == null ? "-" : normalInc.kind)
                    + " comic=" + (comicInc == null ? "-" : comicInc.kind)
                    + " emoji=" + (emojiInc == null ? "-" : emojiInc.emoji));

                Ok("三种表情的中文名 / 归一化",
                    NoteEmoji.Label("heart") == "爱心" && NoteEmoji.Label("bang") == "叹号"
                    && NoteEmoji.Label("coffee") == "咖啡" && NoteEmoji.Normalize("爱心") == "heart",
                    NoteEmoji.Label("heart") + "/" + NoteEmoji.Label("bang") + "/" + NoteEmoji.Label("coffee"));
            }

            // Shift+回车 = 漫画气泡（普通回车仍走普通发送）
            string comicSent = null;
            var shiftSet = new Settings();
            shiftSet.lark.enabled = false;
            shiftSet.calendarEnabled = false;
            shiftSet.note.id = "48372";
            shiftSet.note.AddContact("62015", "阿哲");
            shiftSet.note.Append(new NoteMessage("62015", "48372", "在吗", 1), true);
            using (var p = new NotePanelForm(shiftSet, Themes.Get("midnight"), new Rectangle(600, 200, 420, 282),
                true, null, null, null, null, null, null, null, null,
                delegate(string to, string text) { comicSent = text; return true; }, null))
            {
                Call(p, "SelectContact", "62015", false);
                var hs = typeof(NotePanelForm).GetNestedType("PanelState", BindingFlags.NonPublic);
                Call(p, "SetState", Enum.Parse(hs, "History"), true);
                Set(p, "heightAnimating", false);
                Set(p, "heightNow", (float)Get(p, "heightTo"));
                Set(p, "composeText", "漫画测试");
                Call(p, "EditCompose");
                var ed = Get(p, "fieldEditor") as Form;
                TextBox tb = FindTextBox(ed);
                if (tb != null)
                {
                    tb.Text = "漫画测试";
                    var onKey = typeof(TextBox).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (onKey != null)
                        onKey.Invoke(tb, new object[] { new KeyEventArgs(Keys.Shift | Keys.Enter) });
                }
                Ok("Shift+回车触发漫画发送（不是普通 onSend）", comicSent == "漫画测试", "comic=" + (comicSent ?? "-"));
                Call(p, "CloseFieldEditor");
            }

            var screen = new Rectangle(0, 0, 1920, 1080);
            var sizes = new Size[]
            {
                new Size(280, 90), new Size(300, 90), new Size(300, 90),
                new Size(280, 90), new Size(300, 90)
            };
            var normal = NoteBubbleForm.FittingKinds(new Rectangle(800, 400, 280, 188), sizes, screen, Rectangle.Empty);
            var top = NoteBubbleForm.FittingKinds(new Rectangle(800, 0, 280, 188), sizes, screen, Rectangle.Empty);
            var left = NoteBubbleForm.FittingKinds(new Rectangle(0, 400, 280, 188), sizes, screen, Rectangle.Empty);
            var panelAvoid = NoteBubbleForm.FittingKinds(new Rectangle(800, 400, 280, 188), sizes, screen,
                new Rectangle(360, 300, 400, 480));
            Ok("气泡三个主位置在普通位置都能放",
                normal.Contains("above") && normal.Contains("above-left") && normal.Contains("left"),
                "fit=" + string.Join(",", normal.ToArray()));
            Ok("卡片贴上缘时不选上方（翻到左侧/下方）",
                !top.Contains("above") && !top.Contains("above-left") && (top.Contains("left") || top.Contains("below") || top.Contains("right")),
                "fit=" + string.Join(",", top.ToArray()));
            Ok("卡片贴左缘时不选左侧（翻到上方）",
                !left.Contains("left") && !left.Contains("above-left") && left.Contains("above"),
                "fit=" + string.Join(",", left.ToArray()));
            Ok("避开左侧小纸条面板时不再往左上/左侧挂",
                !panelAvoid.Contains("above-left") && !panelAvoid.Contains("left") && panelAvoid.Contains("above"),
                "fit=" + string.Join(",", panelAvoid.ToArray()));

            // v3.9：连击的压暗 / A 让位、气泡的尺寸与挂法（按 design\emoji 的 HTML 规格）
            using (var w = new WidgetForm(new SettingsStore(), fx))
            {
                Set(w, "scale", 1.5f);
                w.MinimumSize = Size.Empty;
                w.Size = new Size(420, 282);
                Set(w, "collapsed", false);
                Call(w, "Recompute");
                Set(w, "noteComboFrom", "62015");
                Set(w, "noteComboEmoji", "heart");
                Set(w, "noteComboCount", 1);
                Set(w, "noteComboMode", 1);
                Call(w, "StartNoteCombo", "62015", "heart");
                Set(w, "noteComboMode", 1);
                Set(w, "noteComboCount", 7);
                Set(w, "noteComboLastHit", Environment.TickCount - 300);
                Ok("B 连击把正文压到 12%（压暗目标 = 1）",
                    (double)Call(w, "NoteComboDimTarget") > 0.99,
                    "dim=" + Call(w, "NoteComboDimTarget"));
                Set(w, "noteComboMode", 0);
                Ok("A 连击不压暗正文",
                    (double)Call(w, "NoteComboDimTarget") < 0.01,
                    "dim=" + Call(w, "NoteComboDimTarget"));
                Ok("A 连击给左上角内联表情让出 26 DIP",
                    (int)Call(w, "NoteInlineShiftPx") > 0
                    && (int)Call(w, "NoteInlineShiftPx") <= (int)Call(w, "S", 26f),
                    "shift=" + Call(w, "NoteInlineShiftPx"));
                Set(w, "noteComboMode", 1);
                Set(w, "noteComboCount", 1);
                Ok("单点不压暗（2 连起才有连击层）",
                    (double)Call(w, "NoteComboDimTarget") < 0.01,
                    "dim=" + Call(w, "NoteComboDimTarget"));
                Call(w, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }

            using (var b = new NoteBubbleForm(fx, Themes.Get("midnight"),
                delegate { return new Rectangle(800, 400, 280, 188); }, true,
                "今晚吃火锅！记得点毛肚，七点半楼下见。", "阿哲", "17:43"))
            {
                Set(b, "placement", "above");
                Call(b, "LayoutFor", new Rectangle(800, 400, 280, 188), Rectangle.Empty, false);
                Ok("3A-1 头顶泡：气泡宽 280 DIP、窗口只多出阴影血边",
                    b.Bounds.Width == (int)Call(b, "S", 280f) + 2 * (int)Call(b, "S", 22f)
                    && ((Rectangle)Get(b, "bubbleRect")).Width == (int)Call(b, "S", 280f),
                    "bounds=" + b.Bounds + " bubble=" + Get(b, "bubbleRect"));
                Ok("3A-1 窗口不压到卡片上（箭头尖落在卡片顶边）",
                    b.Bounds.Bottom == 400,
                    "bottom=" + b.Bounds.Bottom);
                Set(b, "placement", "above-left");
                Call(b, "LayoutFor", new Rectangle(800, 400, 280, 188), Rectangle.Empty, false);
                Ok("3A-2 左上挂：气泡宽 300 DIP、右缘贴卡片左缘",
                    ((Rectangle)Get(b, "bubbleRect")).Width == (int)Call(b, "S", 300f)
                    && Math.Abs(b.Bounds.Right - 800) <= 2,
                    "bounds=" + b.Bounds);
            }
        }

        {
            var smokeSettings = new Settings();
            smokeSettings.lark.enabled = false;
            smokeSettings.calendarEnabled = false;
            smokeSettings.ui.edge = "free";
            smokeSettings.note.id = "48372";
            smokeSettings.note.AddContact("62015", "阿哲");
            smokeSettings.Normalize();
            using (var smokeForm = new WidgetForm(new SettingsStore(), smokeSettings))
            {
                Call(smokeForm, "ToggleNotePanel");
                var openedPanel = Get(smokeForm, "notePanel") as NotePanelForm;
                Ok("小纸条面板能打开（冒烟前置）", openedPanel != null && !openedPanel.IsDisposed,
                    openedPanel == null ? "null" : "ok");

                smokeSettings.ui.opacity = 55;
                smokeForm.ApplySettings();
                var afterAppearance = Get(smokeForm, "notePanel") as NotePanelForm;
                Ok("外观变化只刷新面板、不关闭面板",
                    ReferenceEquals(openedPanel, afterAppearance) && afterAppearance != null && !afterAppearance.IsDisposed,
                    "same=" + ReferenceEquals(openedPanel, afterAppearance));

                smokeForm.ApplySettings();
                var afterRepeat = Get(smokeForm, "notePanel") as NotePanelForm;
                Ok("相同配置重复应用不关闭面板",
                    ReferenceEquals(openedPanel, afterRepeat) && afterRepeat != null && !afterRepeat.IsDisposed,
                    "same=" + ReferenceEquals(openedPanel, afterRepeat));
                if (afterRepeat != null) afterRepeat.Dispose();
            }
        }

        // 设置窗口的主题预览只改草稿；关闭 / 取消后回退，不污染调用者的配置
        {
            var previewSettings = new Settings();
            previewSettings.lark.enabled = false;
            previewSettings.calendarEnabled = false;
            previewSettings.ui.theme = "midnight";
            previewSettings.Normalize();
            string previewWant = "lv-kongque";
            using (var previewForm = new SettingsForm(new SettingsStore(), previewSettings))
            {
                var previewPicker = (ThemePicker)Get(previewForm, "picker");
                previewPicker.SelectedId = previewWant;
                Call(previewForm, "UpdateThemeName");
                var previewDraft = (Settings)Get(previewForm, "s");
                previewDraft.ui.theme = previewWant;
                Ok("设置窗预览只改草稿，调用者配置不变",
                    previewDraft.ui.theme == previewWant && previewSettings.ui.theme == "midnight"
                    && previewPicker.SelectedId == previewWant,
                    "draft=" + previewDraft.ui.theme + " caller=" + previewSettings.ui.theme
                    + " selected=" + previewPicker.SelectedId);
            }
            Ok("关闭设置窗后预览状态回退（调用者配置）",
                previewSettings.ui.theme == "midnight" && Themes.Current(previewSettings.ui).id == "midnight"
                && Themes.All.Length == Themes.BuiltIn.Length,
                "caller=" + previewSettings.ui.theme + " themes=" + Themes.All.Length + "/" + Themes.BuiltIn.Length);
        }

        // 配置保存反馈：后台保存失败只记日志、不弹窗（若弹窗，这条用例会被模态框卡住）
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wc-check-settings-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(dir);
            try
            {
                var storage = new ControlledSettingsStorage();
                storage.FailStage = "commit";
                var store = new SettingsStore(storage, dir, false);
                var s = new Settings();
                s.Normalize();
                using (var form = new WidgetForm(store, s))
                {
                    string previous = Environment.GetEnvironmentVariable("WC_NO_SAVE");
                    Environment.SetEnvironmentVariable("WC_NO_SAVE", "0");
                    SettingsSaveResult result;
                    try { result = form.SaveSettingsQuietly("轮询"); }
                    finally { Environment.SetEnvironmentVariable("WC_NO_SAVE", previous); }
                    bool logged = System.IO.File.Exists(store.LogPath)
                        && System.IO.File.ReadAllText(store.LogPath).Contains("轮询");
                    Ok("后台保存失败只记日志、不弹窗（否则本用例会被模态框卡住）",
                        result.IsFailed && logged && !System.IO.File.Exists(store.SettingsPath),
                        "failed=" + result.IsFailed + " logged=" + logged + " settings=" + System.IO.File.Exists(store.SettingsPath));
                }

                var formSettings = new Settings();
                formSettings.Normalize();
                formSettings.note.nickname = "原先";
                using (var dlg = new SettingsForm(store, formSettings))
                {
                    var formDraft = (Settings)Get(dlg, "s");
                    formDraft.note.nickname = "保留的编辑";
                    string previousNoSave = Environment.GetEnvironmentVariable("WC_NO_SAVE");
                    Environment.SetEnvironmentVariable("WC_NO_SAVE", "0");
                    SettingsSaveResult failedSave;
                    try { failedSave = dlg.PersistDraft(); }
                    finally { Environment.SetEnvironmentVariable("WC_NO_SAVE", previousNoSave); }
                    Ok("显式保存失败保留草稿编辑、不改调用者、不显示成功",
                        failedSave.IsFailed && formDraft.note.nickname == "保留的编辑"
                        && formSettings.note.nickname == "原先" && dlg.DialogResult != DialogResult.OK,
                        "failed=" + failedSave.IsFailed + " draft=" + formDraft.note.nickname
                        + " caller=" + formSettings.note.nickname + " dialog=" + dlg.DialogResult);
                }
            }
            finally
            {
                try { System.IO.Directory.Delete(dir, true); } catch { }
            }
        }

        // ---- 无飞书对话时右键上下班：直接记本地，卡片立刻反映，不弹错误框 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.lark.chatId = "";
            s.calendarEnabled = false;
            s.mode = "fixed";
            s.startTime = "00:00";
            s.endTime = "23:59";
            s.workdays = new bool[] { true, true, true, true, true, true, true };
            s.ui.edge = "free";
            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                Set(form, "snapshot", null);
                var menu = (ContextMenuStrip)Get(form, "menu");
                ToolStripMenuItem itemIn = null, itemOut = null;
                foreach (ToolStripItem item in menu.Items)
                {
                    var mi = item as ToolStripMenuItem;
                    if (mi == null) continue;
                    if (mi.Text.IndexOf("上班打卡", StringComparison.Ordinal) >= 0) itemIn = mi;
                    else if (mi.Text.IndexOf("下班打卡", StringComparison.Ordinal) >= 0) itemOut = mi;
                }
                Ok("无飞书对话时托盘菜单仍能点本地上班打卡",
                    itemIn != null && itemIn.Enabled && itemIn.Text == "记录本地上班打卡",
                    itemIn == null ? "没找到菜单项" : itemIn.Text + " enabled=" + itemIn.Enabled);
                if (itemIn != null) itemIn.PerformClick(); else Call(form, "SendClock", true);
                var live = (Settings)Get(form, "settings");
                string hm = live.clockInLocal.Length >= 16 ? live.clockInLocal.Substring(11, 5) : "";
                var st = (CardStatus)Get(form, "status");
                Ok("无飞书对话时点上班记到 clockInLocal",
                    live.clockInLocal.StartsWith(DateTime.Today.ToString("yyyy-MM-dd")) && hm.Length == 5,
                    live.clockInLocal);
                Ok("本地打卡后卡片写「今日 HH:mm 上班打卡（本地）」",
                    st != null && st.sub == "今日 " + hm + " 上班打卡（本地）",
                    st == null ? "status=null" : st.sub);

                if (itemOut != null) itemOut.PerformClick(); else Call(form, "SendClock", false);
                st = (CardStatus)Get(form, "status");
                Ok("无飞书对话时点下班记到 clockOutLocal",
                    live.clockOutLocal.StartsWith(DateTime.Today.ToString("yyyy-MM-dd")),
                    live.clockOutLocal);
                Ok("本地下班后卡片进入已下班", st != null && st.state.ToString() == "Done",
                    st == null ? "status=null" : st.state.ToString());
                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }
        }

        // ---- 固定日程循环：设置页选项 / 列表文案 / 引擎推进后卡片出现提醒 ----
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.calendarEnabled = false;
            s.mode = "fixed";
            s.startTime = "09:00";
            s.endTime = "18:00";
            s.workdays = new bool[] { true, true, true, true, true, true, true };
            s.NormalizeSchedules();
            var loop = FixedSchedule.Make("check-loop", "custom", "活动", "10:00", "", "theme");
            loop.repeat = "every30";
            s.schedules.Add(loop);

            using (var dlg = new SettingsForm(new SettingsStore(), s))
            {
                var draft = (Settings)Get(dlg, "s");
                var list = (ScheduleList)Get(dlg, "listSched");
                var cmb = (ComboBox)Get(dlg, "cmbRepeat");
                int idx = -1;
                for (int i = 0; i < draft.schedules.Count; i++) if (draft.schedules[i].id == "check-loop") idx = i;
                Call(dlg, "SelectSched", idx);
                Ok("自定义固定日程的重复下拉能选到三种循环",
                    cmb.Items.Count == 6 && cmb.SelectedItem.ToString() == "每 30 分钟（上班期间）",
                    "items=" + cmb.Items.Count + " selected=" + cmb.SelectedItem);
                Ok("列表行用 RepeatLabel 显示循环",
                    list.SubTextOf(idx).Contains("每 30 分钟（上班期间）"), list.SubTextOf(idx));
                Ok("循环模式下开始/结束/结束提醒禁用",
                    !((TextBox)Get(dlg, "tbSchedStart")).Enabled
                    && !((TextBox)Get(dlg, "tbSchedEnd")).Enabled
                    && !((CheckBox)Get(dlg, "cbSchedEndNotify")).Enabled,
                    "start=" + ((TextBox)Get(dlg, "tbSchedStart")).Enabled
                    + " end=" + ((TextBox)Get(dlg, "tbSchedEnd")).Enabled
                    + " endNotify=" + ((CheckBox)Get(dlg, "cbSchedEndNotify")).Enabled);

                cmb.SelectedIndex = 4;      // 每小时
                Call(dlg, "StoreSchedEditor");
                Ok("选每小时写回草稿", draft.schedules[idx].repeat == "hourly",
                    draft.schedules[idx].repeat);
                Ok("循环提示说明只在上班期间",
                    ((Label)Get(dlg, "lblSchedHint")).Text.IndexOf("上班期间", StringComparison.Ordinal) >= 0,
                    ((Label)Get(dlg, "lblSchedHint")).Text);

                Call(dlg, "SelectSched", 0);   // 内置午休
                Ok("内置午休不提供循环选项",
                    cmb.Items.Count == 3 && cmb.Items.IndexOf("每 30 分钟（上班期间）") < 0,
                    "items=" + cmb.Items.Count);
                Call(dlg, "SelectSched", idx);
                cmb.SelectedIndex = 0;         // 改回每天
                Ok("改回每天后开始/结束控件恢复",
                    ((TextBox)Get(dlg, "tbSchedStart")).Enabled && ((TextBox)Get(dlg, "tbSchedEnd")).Enabled,
                    "start=" + ((TextBox)Get(dlg, "tbSchedStart")).Enabled
                    + " end=" + ((TextBox)Get(dlg, "tbSchedEnd")).Enabled);
            }

            var eng = new Settings();
            eng.lark.enabled = false;
            eng.calendarEnabled = false;
            eng.mode = "fixed";
            eng.startTime = "09:00";
            eng.endTime = "18:00";
            eng.workdays = new bool[] { true, true, true, true, true, true, true };
            eng.ui.edge = "free";
            eng.ui.reducedMotion = true;
            eng.Normalize();
            foreach (var f in eng.schedules) if (!f.IsOffWork) { f.enabled = false; f.notify = false; }
            var uiLoop = FixedSchedule.Make("ui-loop", "custom", "活动", "10:00", "", "theme");
            uiLoop.repeat = "every30";
            eng.schedules.Add(uiLoop);
            using (var form = new WidgetForm(new SettingsStore(), eng))
            {
                Set(form, "status", null);
                Set(form, "reminding", false);
                DateTime at = DateTime.Today.AddHours(9).AddMinutes(30).AddSeconds(5);
                object moved = Call(form, "AdvanceReminders", at);
                var ev = (ReminderEvent)Get(form, "remindEvent");
                Ok("引擎推进后卡片出现循环提醒",
                    (bool)moved && ev != null && ev.title == "活动时间到" && ev.source == "break",
                    "moved=" + moved + " title=" + (ev == null ? "null" : ev.title));
                var schedOf = ev == null ? null : (FixedSchedule)Call(form, "FixedOf", ev);
                Ok("循环提醒沿用这条日程的配色",
                    schedOf != null && schedOf.styleId == "theme",
                    schedOf == null ? "找不到日程" : schedOf.styleId);

                Set(form, "reminding", false);
                object again = Call(form, "AdvanceReminders", at.AddSeconds(20));
                Ok("同一发生点不重复弹出", !(bool)again, "again=" + again);
                Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
            }
        }

        // v5.0.0 修复：两个参数的构造重载生产的窗口里，tick 回调曾把 ctor 的 sync 参数捕获成 null，
        // 跨天分支对着 null 调 ResetAttendance → 每天 00:00 弹一次「未将对象引用设置到对象的实例」。
        // 这里模拟跨天 tick（把 lastDay 拨回昨天），必须不抛异常。
        {
            var s = new Settings();
            s.lark.enabled = false;
            s.outlook.enabled = false;
            using (var form = new WidgetForm(new SettingsStore(), s))
            {
                Set(form, "lastDay", DateTime.Today.AddDays(-1));
                var tick = (Timer)Get(form, "tick");
                Exception boom = null;
                try { Call(tick, "OnTick", EventArgs.Empty); }
                catch (TargetInvocationException tie) { boom = tie.InnerException == null ? (Exception)tie : tie.InnerException; }
                catch (Exception ex) { boom = ex; }
                Ok("跨天 tick 不抛异常（生产构造路径的 sync 注入不能是 null）",
                    boom == null, boom == null ? "lastDay 从昨天跨到今天" : (boom.GetType().Name + ": " + boom.Message));
            }
        }

        // ---- 5j. 目标达成庆祝：注册表 / 时间轴 / 一天一次 / 六个版本都能画 ----
        {
            string[] ids = GoalVariants.Ids();
            Ok("目标达成动效 11 版都在（01/05/06/07/08/10/11/12/13/14/15）",
                string.Join("/", ids) == "01/05/06/07/08/10/11/12/13/14/15", string.Join("/", ids));
            Ok("未知动效 id 收敛到默认 05（null / 99 / 07）",
                GoalVariants.Normalize(null) == "05" && GoalVariants.Normalize("99") == "05"
                && GoalVariants.Normalize("07") == "07",
                GoalVariants.Normalize(null) + "/" + GoalVariants.Normalize("99") + "/" + GoalVariants.Normalize("07"));
            foreach (var one in ids)
                Ok("动效 " + one + " 有显示名与出框声明",
                    !string.IsNullOrEmpty(GoalVariants.NameOf(one)) && GoalVariants.Get(one) != null,
                    GoalVariants.NameOf(one));
            var s0 = new Settings();
            Ok("设置默认：目标动效 05、今天还没庆祝过",
                s0.ui.goalEffect == "05" && s0.ui.goalCelebratedDay == "",
                s0.ui.goalEffect + "|" + s0.ui.goalCelebratedDay);
            s0.ui.goalEffect = "nope";
            s0.Normalize();
            Ok("Normalize 把未知目标动效收回 05", s0.ui.goalEffect == "05", s0.ui.goalEffect);

            // 时间轴：入场 1.2s / 停留 6s / 退场 0.8s
            var gc = new GoalCelebration();
            gc.Start("05", false, 6000);
            double inMid = gc.InP(600), inEnd = gc.InP(1200);
            double outStart = gc.OutP(7200), outMid = gc.OutP(7600), outEnd = gc.OutP(8000);
            Ok("庆祝时间轴 入场 1.2s / 停留 6s / 退场 0.8s",
                Math.Abs(inMid - 0.5) < 0.001 && inEnd == 1 && outStart == 0
                && Math.Abs(outMid - 0.5) < 0.001 && outEnd == 1 && gc.Active,
                inMid.ToString("0.00") + "/" + inEnd + "/" + outStart + "/" + outMid + "/" + outEnd);
            GoalCelebration.FrozenMs = 7200;
            bool atHoldEnd = gc.Tick(DateTime.Now) && gc.Exiting;
            GoalCelebration.FrozenMs = 8000;
            bool atEnd = !gc.Tick(DateTime.Now) && !gc.Active;
            GoalCelebration.FrozenMs = -1;
            Ok("庆祝到点自动退场、放完自动结束", atHoldEnd && atEnd,
                "holdEnd=" + atHoldEnd + " end=" + atEnd);

            var realClock = new GoalCelebration();
            realClock.Start("05", false, 6000);
            Set(realClock, "startAt", DateTime.Now.AddSeconds(-2));
            realClock.BeginExit();
            Ok("庆祝退场保留已经走过的时间", realClock.ElapsedMs(DateTime.Now) >= 1900, "退场不回到零帧");

            // 静态帧：reducedMotion 时走 quiet 分支，到点直接结束，不做退场
            var gq = new GoalCelebration();
            gq.Start("05", true, 6000);
            GoalCelebration.FrozenMs = 5000;
            bool quietStill = gq.Tick(DateTime.Now) && gq.Quiet && gq.InP(0) == 1;
            GoalCelebration.FrozenMs = 7300;
            bool quietDone = !gq.Tick(DateTime.Now);
            GoalCelebration.FrozenMs = -1;
            Ok("reducedMotion 下只放静态帧（停留到位后直接结束、不做退场）", quietStill && quietDone,
                "still=" + quietStill + " done=" + quietDone);

            // 六个版本离屏各画一张：和「没有庆祝层」的同一帧比，卡面必须明显不一样
            var diffByVersion = new System.Collections.Generic.List<string>();
            var sumByVersion = new System.Collections.Generic.List<long>();
            foreach (var id in ids)
            {
                var cfg = new Settings();
                cfg.lark.enabled = false;
                cfg.calendarEnabled = false;
                cfg.ui.edge = "free";
                cfg.ui.theme = "midnight";
                cfg.ui.goalEffect = id;
                using (var form = new WidgetForm(new SettingsStore(), cfg))
                {
                    Set(form, "scale", 1.5f);
                    Set(form, "snapshot", new AttendanceSnapshot { ok = true, clockIn = DateTime.Today.AddHours(9) });
                    Set(form, "collapsed", false);
                    form.MinimumSize = Size.Empty;
                    form.Size = new Size(420, 282);
                    Call(form, "Recompute");
                    Set(form, "flowPhase", 0.5);
                    var goal = (GoalCelebration)Get(form, "goal");
                    using (var plain = RenderForm(form, 420, 282))
                    {
                        GoalCelebration.FrozenMs = 3200;
                        goal.Start(id, false, 6000);
                        using (var painted = RenderForm(form, 420, 282))
                        {
                            double diff = PixelDiff(plain, painted);
                            diffByVersion.Add(id + "=" + (diff * 100).ToString("0"));
                            sumByVersion.Add(BitmapSum(painted));
                            Ok("动效 " + id + " 在展开卡上真的画出了东西（差异像素 >25%）",
                                diff > 0.25, (diff * 100).ToString("0") + "% 像素不同");
                        }
                        goal.Stop();
                        GoalCelebration.FrozenMs = -1;
                    }
                    Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
                }
            }
            Ok("十一个版本互不相同（都画成同一张就说明没实现）",
                new System.Collections.Generic.HashSet<long>(sumByVersion).Count == sumByVersion.Count,
                string.Join(" ", diffByVersion.ToArray()));

            foreach(string printId in new string[]{"11","12","13","14","15"})
            {
                var effect=GoalVariants.Get(printId);
                var playback=new GoalCelebration();
                playback.Start(printId,false,3500);
                var scene=new GoalScene{W=224,H=68,scale=1,collapsed=true,In=1};
                playback.ApplyCast(scene);
                var first=scene.cast;
                playback.Replay();
                playback.ApplyCast(scene);
                Ok(printId+" 重播重新取样，沿用停留时长",first!=null && scene.cast!=first && scene.exitStart==4.7,printId);
                using(var bitmap=new Bitmap(224,68))
                using(var graphics=Graphics.FromImage(bitmap))
                {
                    scene.g=graphics;
                    Func<double,long> render=delegate(double seconds){
                        scene.t=seconds;graphics.Clear(Color.Transparent);effect.PaintInside(scene);return BitmapSum(bitmap);
                    };
                    long moving=render(.41);
                    Ok(printId+" 收起卡正常入场",moving!=0 && render(2.2)!=moving,printId);
                    scene.quiet=true;
                    long still=render(.12);
                    Ok(printId+" 减少动态效果保持定格",still!=0 && still==render(4.2),printId);
                }
            }

            // 收起卡 224×68 也要有布局（不整张缩小的前提是能画、不是空白）
            {
                var cfg = new Settings();
                cfg.lark.enabled = false;
                cfg.calendarEnabled = false;
                cfg.ui.edge = "free";
                cfg.ui.goalEffect = "05";
                using (var form = new WidgetForm(new SettingsStore(), cfg))
                {
                    Set(form, "scale", 1.5f);
                    Set(form, "snapshot", new AttendanceSnapshot { ok = true, clockIn = DateTime.Today.AddHours(9) });
                    Set(form, "collapsed", true);
                    form.MinimumSize = Size.Empty;
                    form.Size = new Size(336, 102);
                    Call(form, "Recompute");
                    var goal = (GoalCelebration)Get(form, "goal");
                    using (var plain = RenderForm(form, 336, 102))
                    {
                        GoalCelebration.FrozenMs = 3200;
                        goal.Start("05", false, 6000);
                        using (var painted = RenderForm(form, 336, 102))
                        {
                            double diff = PixelDiff(plain, painted);
                            Ok("收起卡 224×68 也能播（紧凑版不是空白）", diff > 0.25,
                                (diff * 100).ToString("0") + "% 像素不同");
                        }
                        goal.Stop();
                        GoalCelebration.FrozenMs = -1;
                    }
                    Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
                }
            }

            // 出框层：星屑的月牙/行星必须画到卡面矩形之外（否则就还是被窗口裁掉）
            {
                var variant = GoalVariants.Get("05");
                int w = 420, h = 282, pad = 210;
                var scene = new GoalScene();
                scene.scale = 1.5f;
                scene.W = w;
                scene.H = h;
                scene.t = 3.2;
                scene.In = 1;
                scene.Out = 0;
                scene.outside = true;
                using (var wide = new Bitmap(w + pad * 2, h + pad * 2))
                {
                    wide.SetResolution(144, 144);
                    using (var g = Graphics.FromImage(wide))
                    {
                        g.Clear(Color.Transparent);
                        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                        g.TranslateTransform(pad, pad);
                        scene.g = g;
                        variant.PaintOutside(scene);
                    }
                    int outside = 0;
                    for (int y = 0; y < wide.Height; y += 2)
                        for (int x = 0; x < wide.Width; x += 2)
                        {
                            if (x >= pad && x < pad + w && y >= pad && y < pad + h) continue;
                            if (wide.GetPixel(x, y).A > 24) outside++;
                        }
                    Ok("星屑的月牙/行星画在卡框外（出框层有内容）", outside > 200, outside + " 个卡外像素");
                }
            }

            // 触发：当天首次达标 → 开播并记下当天；同一天不再播；第二天可以再播
            {
                var cfg = new Settings();
                cfg.lark.enabled = false;
                cfg.calendarEnabled = false;
                cfg.ui.edge = "free";
                cfg.ui.goalEffect = "05";
                using (var form = new WidgetForm(new SettingsStore(), cfg))
                {
                    Set(form, "scale", 1.5f);
                    Set(form, "snapshot", new AttendanceSnapshot { ok = true, clockIn = DateTime.Today.AddHours(9) });
                    form.MinimumSize = Size.Empty;
                    form.Size = new Size(420, 282);
                    Call(form, "Recompute");
                    var goal = (GoalCelebration)Get(form, "goal");
                    var st = Get(form, "status");
                    st.GetType().GetProperty("progress").SetValue(st, 1.0, null);
                    Call(form, "MaybeQueueGoal", DateTime.Now);
                    bool first = goal.Active;
                    string day = cfg.ui.goalCelebratedDay;
                    Ok("当天首次达标 → 播一次并记下日期",
                        first && day == DateTime.Now.ToString("yyyy-MM-dd"), "播放=" + first + " 记录=" + day);
                    Call(form, "EndGoal", true);
                    Call(form, "MaybeQueueGoal", DateTime.Now);
                    bool again = goal.Active;
                    Ok("同一天不会再播第二次", !again, "再次播放=" + again);
                    Call(form, "MaybeQueueGoal", DateTime.Now.AddDays(1));
                    bool nextDay = goal.Active;
                    Ok("跨天后又能播（只按日期去重）", nextDay, "次日播放=" + nextDay);
                    Call(form, "EndGoal", true);

                    // 提醒占着卡面时先让路：普通提醒期间不开播
                    Set(form, "reminding", true);
                    Set(form, "remindEvent", new ReminderEvent { id = "x", source = "lark", title = "周会" });
                    cfg.ui.goalCelebratedDay = "";
                    Call(form, "MaybeQueueGoal", DateTime.Now);
                    bool blocked = !goal.Active && (bool)Get(form, "goalPending");
                    Set(form, "reminding", false);
                    Call(form, "TryStartGoal", DateTime.Now);
                    bool started = goal.Active;
                    Ok("普通提醒期间先排队、让开后再播", blocked && started,
                        "排队=" + blocked + " 让开后播=" + started);
                    Call(form, "EndGoal", true);
                    Call(form, "OnFormClosing", new FormClosingEventArgs(CloseReason.None, false));
                }
            }
        }

        CheckGeminiBloom();
        CheckKuizeiSkin();
        Console.WriteLine(fail == 0 ? ("ALL PASS  (" + pass + " checks)") : ("FAILED  " + fail + " of " + (pass + fail)));
        return fail == 0 ? 0 : 1;
    }

    static void CheckGeminiBloom()
    {
        double now = 0;
        var ui = new UiSettings { gemini=true, geminiDual=true, reducedMotion=false };
        if (SystemInformation.HighContrast)
        {
            Ok("高对比度下不播放 Gemini 扩散", !GeminiSkin.Animated(ui), "高对比度");
            return;
        }
        foreach (var size in new Size[] { new Size(280,188), new Size(280,304), new Size(392,124),
                                          new Size(392,316), new Size(470,546) })
        using (var painter = new GeminiPainter(delegate { return now; }))
        using (var bmp = new Bitmap(size.Width,size.Height))
        using (var g = Graphics.FromImage(bmp))
        using (var outline = Ui.RoundPath(new Rectangle(Point.Empty,size),18))
        {
            Action<double> draw = delegate(double at)
            {
                now=at;
                g.Clear(Color.Transparent);
                painter.Paint(g,outline,size,1,ui,false,1,false);
            };
            Func<int,int> energy = delegate(int x)
            {
                var c=bmp.GetPixel(x,size.Height/2);
                return c.R+c.G+c.B;
            };
            int center=size.Width/2;
            now=0;
            painter.Ignite();
            draw(.04);
            int before=energy(center);
            draw(1.19);
            int peak=energy(center);
            draw(2.8);
            int after=energy(center);
            Ok("Gemini 由边缘铺到中央再回落 "+size, peak>before+35 && peak>after+35 && !painter.Blooming,
                before+" / "+peak+" / "+after);
            if (size.Width>=392)
            {
                foreach (int direction in new int[]{1,-1})
                {
                    now=0;
                    painter.Ignite(direction);
                    draw(.29);
                    int left=energy(4),right=energy(size.Width-5);
                    Ok("纸条从邻接边起光 "+size+" 方向 "+direction, direction*(left-right)>30, left+"/"+right);
                }
            }
            ui.geminiLight=true;
            now=0;
            painter.Ignite();
            draw(1.19);
            int light=energy(center);
            draw(2.8);
            Ok("浅色铺光覆盖卡心 "+size, energy(center)>light+20, light+"/"+energy(center));
            ui.geminiLight=false;
        }
    }

    static void CheckKuizeiSkin()
    {
        var source = new Settings();
        source.Normalize();
        source.ui.theme = "ivory";
        using (var dialog = new SettingsForm(new SettingsStore(), source, 3))
        {
            var gemini = (RadioButton)Get(dialog, "rbSkinGemini");
            gemini.Checked = true;
            var gm = (Settings)Get(dialog, "s");
            var panel = (Control)Get(dialog, "cardGemini");
            foreach (Control control in panel.Controls)
                if (control is ComboBox)
                    ((ComboBox)control).SelectedIndex = control.AccessibleName == "Gemini 明暗" ? 1 : 0;
            Ok("Gemini 切换深浅和光色只影响草稿", GeminiSkin.On(gm.ui) && gm.ui.geminiLight &&
                !gm.ui.geminiDual && !source.ui.gemini && gm.ui.theme == "ivory", Themes.Current(gm.ui).id);
            gm.ui.reducedMotion = true;
            using (var painter = new GeminiPainter())
            using (var bitmap = new Bitmap(280,188))
            using (var g = Graphics.FromImage(bitmap))
            using (var outline = Ui.RoundPath(new Rectangle(0,0,280,188),18))
            {
                painter.Paint(g,outline,bitmap.Size,1,gm.ui,false,1,false);
                int edge=bitmap.GetPixel(140,186).R;
                int inside=bitmap.GetPixel(140,172).R;
                int center=bitmap.GetPixel(140,94).R;
                Ok("Gemini 静态单色光由底边向内衰减", edge<inside && inside<center, edge+"/"+inside+"/"+center);
                painter.Ignite();
                painter.Paint(g,outline,bitmap.Size,1,gm.ui,false,1,false);
                Ok("Gemini 减少动态时跳过工资扩散", bitmap.GetPixel(140,186).R==edge, edge.ToString());
            }
            var choose = (RadioButton)Get(dialog, "rbSkinKuizei");
            var themes = (ComboBox)Get(dialog, "kuizeiPicker");
            var draft = (Settings)Get(dialog, "s");
            choose.Checked = true;
            Ok("亏贼七套主题独立于原版、绢本和 Gemini", themes.Items.Count == 7 && draft.ui.kuizei && !draft.ui.silk && !draft.ui.gemini, themes.Items.Count.ToString());
            for (int i = 0; i < KuizeiSkin.All.Length; i++)
            {
                themes.SelectedIndex = i;
                var theme = Themes.Current(draft.ui);
                Ok("设置选择并保存 " + theme.name, theme.id == KuizeiSkin.All[i].id &&
                    draft.Clone().ui.kuizeiTheme == theme.id && draft.ui.theme == "ivory", theme.id);
                using (var bitmap = new Bitmap(160,160))
                using (var g = Graphics.FromImage(bitmap))
                {
                    int previous = -1;
                    bool stronger = true;
                    int[] sectors = new int[8];
                    foreach (double progress in new double[]{0,.1,.5,1})
                    {
                        int ink=0;
                        for(int frame=0;frame<4;frame++)
                        {
                            g.Clear(Color.Transparent);
                            KuizeiSkin.Spray(g,theme,80,80,1,true,frame*.47,progress,1,true);
                            for(int y=0;y<160;y++)
                                for(int x=0;x<160;x++)
                                {
                                    int dx=x-80,dy=y-80;
                                    int alpha=bitmap.GetPixel(x,y).A;
                                    ink+=alpha;
                                    if(progress==1 && dx*dx+dy*dy>225)
                                    {
                                        int sector=(int)((Math.Atan2(dy,dx)+Math.PI)*4/Math.PI)%8;
                                        sectors[sector]+=alpha;
                                    }
                                }
                        }
                        stronger &= ink>previous && (progress>0 || ink==0);
                        previous=ink;
                    }
                    Ok(theme.name+" 的粒子随进度增强",stronger,previous.ToString());
                    Array.Sort(sectors);
                    Ok(theme.name+" 全向扩散且疏密不同",sectors[0]>0 && sectors[7]>sectors[0]*1.2,sectors[0]+"/"+sectors[7]);
                }
            }
            draft.ui.kuizeiAccents["pop"] = 0x2171be;
            var restored = draft.Clone();
            var tinted = Themes.Current(restored.ui);
            Ok("强调色随配置保存且内置色板不被改写", tinted.accent.ToArgb() == Color.FromArgb(33,113,190).ToArgb()
                && tinted.accent != KuizeiSkin.All[6].accent, tinted.accent.ToString());
            restored.ui.reducedMotion = true;
            Ok("亏贼静态模式停止粒子时钟", !KuizeiSkin.Animated(restored.ui) && KuizeiSkin.Time(restored.ui)==0, restored.ui.kuizeiTheme);
            restored.ui.kuizeiTheme = "missing";
            restored.Normalize();
            Ok("未知亏贼主题回退到潮线蓝晒", restored.ui.kuizeiTheme=="tide",restored.ui.kuizeiTheme);
            ((RadioButton)Get(dialog,"rbSkinSilk")).Checked = true;
            bool silk = draft.ui.silk && !draft.ui.kuizei;
            ((RadioButton)Get(dialog,"rbSkinClassic")).Checked = true;
            Ok("切回原版恢复原主题，取消时源设置不变",silk && Themes.Current(draft.ui).id=="ivory"
                && !source.ui.kuizei && source.ui.theme=="ivory",draft.ui.theme);
        }
    }

    /// <summary>每个卡片里的控件必须完整落在卡片内，避免新版挪位置后出现越界/压边。</summary>
    static void LayoutCheck(Control page, string pageName)
    {
        foreach (Control card in page.Controls)
        {
            if (!(card is CardPanel)) continue;
            foreach (Control child in card.Controls)
            {
                var b = child.Bounds;
                var inner = new Rectangle(2, 2, card.Width - 4, card.Height - 4);
                if (!inner.Contains(b))
                    Ok(pageName + " / " + card.Text + " / " + (child.Text.Length > 12 ? child.Text.Substring(0, 12) : child.Text),
                        false, "越界 " + b + " 卡片 " + card.Width + "x" + card.Height);
            }
        }
        Ok(pageName + " 布局", true, page.Controls.Count + " 个卡片内控件均未越界");
    }
}
