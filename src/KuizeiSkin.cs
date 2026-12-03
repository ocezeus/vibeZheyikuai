using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WorkCountdown
{
    internal sealed class KuizeiPreview : Control
    {
        private readonly UiSettings ui;
        private readonly Timer timer = new Timer();
        private bool quiet;
        public bool Quiet
        {
            set { quiet = value; UpdateTimer(); Invalidate(); }
        }

        public KuizeiPreview(UiSettings ui)
        {
            this.ui = ui;
            quiet = ui.reducedMotion;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            timer.Interval = 33;
            timer.Tick += delegate { if (SystemInformation.HighContrast) UpdateTimer(); Invalidate(); };
        }

        private void UpdateTimer() { timer.Enabled = Visible && IsHandleCreated && !quiet && !SystemInformation.HighContrast; }
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); UpdateTimer(); }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UpdateTimer(); }
        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;
            float k=g.DpiX/96f;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.Clear(Ui.CardBg);
            var theme=KuizeiSkin.Resolve(ui,ui.kuizeiTheme);
            var r=new Rectangle(0,0,(int)(224*k),(int)(68*k));
            bool moving=!quiet && !SystemInformation.HighContrast;
            double time=moving ? KuizeiSkin.ClockSeconds : 0;
            using (var path=Ui.RoundPath(r,(int)(14*k)))
            using (var bg=new LinearGradientBrush(r,theme.bgTop,theme.bgBottom,90f))
            using (var ink=new SolidBrush(theme.textMain))
            using (var dot=new SolidBrush(theme.accent))
            using (var sub=UiFont.Make(9f))
            using (var number=new Font(FontFamily.GenericMonospace,16,FontStyle.Bold))
            {
                g.FillPath(bg,path);
                KuizeiSkin.Material(g,path,r,theme,k,time,1);
                g.FillEllipse(dot,14*k,15*k,5*k,5*k);
                g.DrawString("距离下班",sub,ink,23*k,8*k);
                g.DrawString("下班 18:00",sub,ink,146*k,8*k);
                g.DrawString("03:27:52",number,ink,12*k,27*k);
                using (var track = new SolidBrush(theme.track)) g.FillRectangle(track,14*k,59*k,196*k,3*k);
                var state=g.Save();

                KuizeiSkin.Spray(g,theme,134*k,60.5f*k,k,true,time*(.48+1.12*120/196.0),120/196.0,1,moving);
                g.Restore(state);
                g.FillRectangle(dot,14*k,59*k,120*k,3*k);
                ink.Color=Ui.Muted;
                g.DrawString(KuizeiSkin.Effects[KuizeiSkin.Index(theme.id)],sub,ink,0,82*k);
            }
        }
    }

    internal static class KuizeiSkin
    {
        public const string DefaultId = "tide";
        public static readonly ThemeDef[] All = {
            Make("tide", "潮线蓝晒", "#164249", "#0E323B", "#8BE5D2"),
            Make("paper", "朱印花笺", "#FBF0DC", "#F1E0C3", "#9C382D"),
            Make("amber", "琥珀显像", "#373023", "#211E18", "#FFC46A"),
            Make("glass", "玫瑰花窗", "#422448", "#241632", "#FFD779"),
            Make("chrome", "水银折面", "#4F626A", "#26343F", "#89DBE6"),
            Make("film", "雨巷银幕", "#26272A", "#161719", "#E7D1AB"),
            Make("pop", "剪影游乐场", "#FFE59C", "#FFF0C6", "#E84F38")
        };
        public static readonly string[] Effects = { "潮光与四散的水沫", "花瓣、朱砂与纸面柔光", "扫描线、波形与电火花",
            "彩色光束与玻璃碎片", "镜面光带与银珠", "逆光雨丝与胶片颗粒", "撞色几何与旋转纸屑" };
        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static readonly Color[] Prism = { Color.FromArgb(250,127,161), Color.FromArgb(104,222,225), Color.FromArgb(162,148,251) };
        private static readonly Color[] Confetti = { Color.FromArgb(46,65,148), Color.FromArgb(238,153,22), Color.FromArgb(46,114,88) };
        private struct Seed
        {
            public double Phase, Side, Reach, Lift, Spin;
        }
        private static readonly double[] Jets = { .32, 1.83, 2.54, 4.21, 5.72 };
        private static readonly Seed[] Seeds = MakeSeeds();

        private static ThemeDef Make(string id, string name, string top, string bottom, string accent)
        {
            ThemeDef theme = Themes.FromColors(id, name, top, accent);
            theme.bgTop = Themes.Hex(top);
            theme.bgBottom = Themes.Hex(bottom);
            return theme;
        }

        private static Seed[] MakeSeeds()
        {
            var r = new Random(39417);
            var particles = new Seed[112];
            for (int i = 0; i < particles.Length; i++)
                particles[i] = new Seed { Phase = r.NextDouble(), Side = r.NextDouble(), Reach = r.NextDouble(),
                    Lift = r.NextDouble(), Spin = r.NextDouble() };
            return particles;
        }

        public static int Index(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].id == id) return i;
            return 0;
        }

        public static ThemeDef Resolve(UiSettings ui, string id)
        {
            var t = All[Index(id)];
            int rgb;
            if (ui.kuizeiAccents == null || !ui.kuizeiAccents.TryGetValue(t.id, out rgb) || rgb < 0 || rgb > 0xffffff)
                return t;
            var result = t.Clone();
            result.accent = Color.FromArgb(255, Color.FromArgb(rgb));
            return result;
        }

        public static bool On(UiSettings ui) { return ui != null && ui.kuizei && !ui.silk; }
        public static bool Animated(UiSettings ui) { return On(ui) && !ui.reducedMotion && !SystemInformation.HighContrast; }
        internal static double ClockSeconds { get { return Clock.Elapsed.TotalSeconds; } }
        public static double Time(UiSettings ui) { return Animated(ui) ? Clock.Elapsed.TotalSeconds : 0; }

        // All drawing is in logical pixels, clipped to the host's existing rounded outline.
        public static void Material(Graphics g, GraphicsPath clip, Rectangle bounds, ThemeDef theme,
            float scale, double time, double opacity)
        {
            var state = g.Save();
            try
            {
                g.SetClip(clip, CombineMode.Intersect);
                g.TranslateTransform(bounds.X, bounds.Y);
                g.ScaleTransform(scale, scale);
                float w = bounds.Width / scale, h = bounds.Height / scale;
                using (var pen = new Pen(theme.accent))
                using (var brush = new SolidBrush(theme.accent))
                {
                    for (int i = 0; i < 24; i++)
                    {
                        Seed p = Seeds[i];
                        float x = (float)((p.Phase * w + time * (2 + 5*p.Spin)) % w);
                        float y = (float)((p.Lift*h + time * (1+p.Reach*2)) % h);
                        pen.Color = Color.FromArgb((int)(opacity*(19+19*p.Spin)), theme.accent);
                        brush.Color = Color.FromArgb((int)(opacity*(32+42*p.Lift)), theme.accent);
                        switch (theme.id)
                        {
                            case "tide":
                            case "amber":
                                if (i < 6)
                                {
                                    var wave = new PointF[33];
                                    for (int j=0; j<wave.Length; j++)
                                    {
                                        float u=j/32f;
                                        double phase = theme.id=="tide" ? u*6 + time*.4 + i*.22 : u*16 + time*1.2-i*.20;
                                        wave[j]=new PointF(u*w,(float)(h*.74+Math.Sin(phase)*Math.Min(13,h*.13)+i*1.2));
                                    }
                                    g.DrawLines(pen,wave);
                                }
                                if (theme.id=="amber" && i==0) g.DrawLine(pen,0,(float)(time*22%h),w,(float)(time*22%h));
                                g.FillEllipse(brush,x,y,1.7f,1.7f);
                                break;
                            case "glass":
                                if (i < 9)
                                {
                                    x=(float)(w*i/8+Math.Sin(time*.24+i)*5);
                                    brush.Color=Color.FromArgb((int)(opacity*21), i%4==0?theme.accent:Prism[(i-1)%3]);
                                    g.FillPolygon(brush,new PointF[]{new PointF(x,0),new PointF(x+w*.12f,0),new PointF(x,h),new PointF(x-w*.10f,h)});
                                }
                                break;
                            case "chrome":
                                if (i < 9)
                                {
                                    x=(float)(w*(.65+.31*Math.Sin(time*.32+i*.11)))+(i-4)*3;
                                    g.DrawBezier(pen,x+32,0,x-30,h*.3f,x-20,h*.72f,x+13,h);
                                }
                                g.FillEllipse(brush,x,y,2,2);
                                break;
                            case "film":
                                y=(float)((p.Lift*h+time*(23+15*p.Reach))%h);
                                g.DrawLine(pen,x,y,x-2,y+7); break;
                            case "paper":
                            case "pop":
                                Shape(g,pen,brush,theme,i,x,y,1.5f,(float)(p.Phase*6+time*.38),opacity*.28);
                                break;
                        }
                    }
                }
            }
            finally { g.Restore(state); }
        }

        public static void Spray(Graphics g, ThemeDef theme, float x, float y, float scale,
            bool compact, double time, double progress, double opacity, bool animate)
        {
            if (progress <= 0 || opacity <= 0) return;
            progress=Math.Min(1,progress);
            var state=g.Save();
            try
            {
                g.TranslateTransform(x,y);
                g.ScaleTransform(scale,scale);
                using (var pen=new Pen(theme.accent))
                using (var brush=new SolidBrush(theme.accent))
                {
                    for (int i=4;i>=1;i--)
                    {
                        float radius=(float)(i*(animate ? .75+4.75*progress : .5+1.25*progress));
                        brush.Color=Color.FromArgb((int)(opacity*(i==1?115:19)),theme.accent);
                        g.FillEllipse(brush,-radius,-radius,radius*2,radius*2);
                    }
                    if (!animate) return;
                    double beat=(time/1.7)%1;
                    int count=(int)Math.Round(5+107*Math.Pow(progress,1.25));
                    double span=(compact?.84:1)*(.28+.93*progress);
                    double curl=theme.id=="chrome"?1.18:theme.id=="paper"?.88:theme.id=="pop"?.35:
                        theme.id=="tide"?.28:theme.id=="film"?.12:0;
                    for(int i=0;i<count;i++)
                    {
                        Seed p=Seeds[i];
                        bool plume=i%5==4;
                        double age=plume?(beat-p.Phase*.12)/.88:(time*(.78+.55*p.Spin)+p.Phase)%1;
                        if(age<0 || age>=1) continue;
                        int turn=p.Spin>.5?1:-1;
                        double angle=i%3==0?2*Math.PI*p.Side:
                            Jets[i%5]+.32*Math.Sin(time*.39+i%5)+(p.Side-.5)*.74;
                        angle+=turn*curl*age;
                        double radius=span*(14+46*p.Reach)*(plume?1.12:1)*(1-Math.Pow(1-age,1.35));
                        float size=(float)((.62+.55*progress)*(.7+p.Reach*1.75)*(1-age*.35));
                        float dx=(float)(radius*Math.Cos(angle)), dy=(float)(radius*Math.Sin(angle));
                        double fade=opacity*(.4+.6*progress)*Math.Min(1,age*18+.18)*(1-age*age);
                        if(i%4==0 && (theme.id=="amber" || theme.id=="glass" || theme.id=="pop"))
                        {
                            pen.Width=.8f;
                            pen.Color=Color.FromArgb((int)(fade*156),theme.accent);
                            if(theme.id=="glass") g.DrawLine(pen,dx*.55f,dy*.55f,dx,dy);
                            else g.DrawLines(pen,new PointF[]{new PointF(dx*.48f,dy*.48f),
                                new PointF(dx*.69f-2*(float)Math.Sin(angle),dy*.69f+2*(float)Math.Cos(angle)),
                                new PointF(dx*.8f,dy*.8f),new PointF(dx,dy)});
                        }
                        double rotation=angle;
                        if(theme.id=="paper" || theme.id=="pop" || theme.id=="glass")
                            rotation+=p.Phase*2*Math.PI+turn*age*4;
                        Shape(g,pen,brush,theme,i,dx,dy,size,(float)rotation,fade);
                    }
                }
            }
            finally { g.Restore(state); }
        }

        private static void Shape(Graphics g, Pen pen, SolidBrush brush, ThemeDef theme, int i, float x,float y,
            float size,float angle,double alpha)
        {
            Color color=theme.accent;
            if(i%4!=0 && theme.id=="glass") color=Prism[i%3];
            if(i%4!=0 && theme.id=="pop") color=Confetti[i%3];
            int a=(int)(alpha*230);
            brush.Color=Color.FromArgb(a,color); pen.Color=brush.Color;
            float u=(float)Math.Cos(angle)*size,v=(float)Math.Sin(angle)*size;
            switch(theme.id)
            {
                case "pop":
                    if(i%3==2){g.FillEllipse(brush,x-size,y-size,2*size,2*size);return;}
                    if(i%3==1){pen.Width=size;g.DrawLine(pen,x-u,y-v,x+u,y+v);return;}
                    goto case "glass";
                case "glass":
                    var shard=new PointF[]{new PointF(x-1.6f*u,y-1.6f*v),new PointF(x+u-v,y+v+u),new PointF(x+v,y-u)};
                    g.FillPolygon(brush,shard);
                    pen.Color=Color.FromArgb(a/2,Color.White);pen.Width=.5f;g.DrawLine(pen,shard[0],shard[1]);break;
                case "paper":
                    pen.Width=size*1.4f;pen.StartCap=pen.EndCap=LineCap.Round;g.DrawLine(pen,x-u,y-v,x+u,y+v);break;
                case "chrome":
                    g.FillEllipse(brush,x-size,y-size,2*size,2*size);
                    pen.Color=Color.FromArgb(a,Color.White);pen.Width=.85f;g.DrawArc(pen,x-size,y-size,2*size,2*size,195,110);break;
                default:
                    float tail=theme.id=="amber"?4:2;
                    pen.Width=Math.Max(.7f,size*.7f);
                    g.DrawLine(pen,x-u*tail,y-v*tail,x,y);
                    g.FillEllipse(brush,x-size*.5f,y-size*.5f,size,size);break;
            }
        }
    }
}
