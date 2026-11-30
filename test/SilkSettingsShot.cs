using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using WorkCountdown;

// 绢本设置窗口出图：外观页（朱砂 / 青金）+ 考勤页（朱砂），看暖纸 / 金线 / 宋体标题是不是都跟上了。
class SilkSettingsShot
{
    static BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Static;
    static object Get(object o, string n) { return o.GetType().GetField(n, F).GetValue(o); }

    [STAThread]
    static void Main()
    {
        Environment.SetEnvironmentVariable("WC_NO_SAVE", "1");
        Application.EnableVisualStyles();
        string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "visual");
        Directory.CreateDirectory(dir);

        Shot(dir, "zhusha", 3, "silk-settings.png");
        Shot(dir, "qingjin", 3, "silk-settings-qingjin.png");
        Shot(dir, "zhusha", 0, "silk-settings-attendance.png");
        Shot(dir, "kongque", 2, "silk-settings-reminders.png");
        Shot(dir, null, 3, "silk-settings-classic.png");
        Toggle(dir);
        Console.WriteLine("ok");
    }

    /// <summary>在打开的设置窗里来回切「原版 / 绢本」：验证整窗实时换皮、控件不丢。</summary>
    static void Toggle(string dir)
    {
        var store = new SettingsStore();
        var s = store.Load().Settings;
        s.ui.silk = false;
        s.Normalize();
        using (var dlg = new SettingsForm(store, s, 3))
        {
            dlg.CreateControl();
            dlg.Show();
            var tabs = (TabControl)Get(dlg, "tabs");
            tabs.SelectedIndex = 3;
            Application.DoEvents();
            var silkRadio = (RadioButton)Get(dlg, "rbSkinSilk");
            silkRadio.Checked = true;
            Application.DoEvents();
            System.Threading.Thread.Sleep(150);
            Application.DoEvents();
            Save(dlg, Path.Combine(dir, "silk-settings-toggled.png"));
            var classicRadio = (RadioButton)Get(dlg, "rbSkinClassic");
            classicRadio.Checked = true;
            Application.DoEvents();
            System.Threading.Thread.Sleep(150);
            Application.DoEvents();
            Save(dlg, Path.Combine(dir, "silk-settings-toggled-back.png"));
            dlg.Close();
        }
    }

    static void Save(Form dlg, string path)
    {
        using (var bmp = new Bitmap(dlg.Width, dlg.Height))
        {
            dlg.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            bmp.Save(path);
        }
    }

    static void Shot(string dir, string theme, int tab, string file)
    {
        var store = new SettingsStore();
        var s = store.Load().Settings;
        s.ui.silk = theme != null;
        if (theme != null) s.ui.silkTheme = theme;
        s.Normalize();

        using (var dlg = new SettingsForm(store, s, tab))
        {
            dlg.CreateControl();
            dlg.Show();
            var tabs = (TabControl)Get(dlg, "tabs");
            tabs.SelectedIndex = tab;
            Application.DoEvents();
            System.Threading.Thread.Sleep(200);
            Application.DoEvents();
            using (var bmp = new Bitmap(dlg.Width, dlg.Height))
            {
                dlg.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                bmp.Save(Path.Combine(dir, file));
            }
            dlg.Close();
        }
    }
}
