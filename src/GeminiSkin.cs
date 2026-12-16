using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WorkCountdown
{
    internal sealed class GeminiPreview : Control
    {
        readonly UiSettings ui;
        readonly Timer timer = new Timer();
        readonly GeminiPainter mini = new GeminiPainter(), panel = new GeminiPainter();
        bool quiet;
        public bool Quiet { set { quiet=value; UpdateTimer(); Invalidate(); } }

        internal GeminiPreview(UiSettings ui)
        {
            this.ui=ui;
            quiet=ui.reducedMotion;
            DoubleBuffered=true;
            timer.Interval=33;
            timer.Tick+=delegate { UpdateTimer(); Invalidate(); };
        }
        void UpdateTimer() { timer.Enabled=Visible && IsHandleCreated && !quiet && !SystemInformation.HighContrast; }
        internal void RefreshLight() { panel.Ignite(.88,0); Invalidate(); }
        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateTimer();
            if (Visible) { mini.Ignite(.88,0); RefreshLight(); }
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UpdateTimer(); }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { timer.Dispose(); mini.Dispose(); panel.Dispose(); }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.Clear(GeminiSkin.Ink(ui.geminiLight ? 0xeef1f8 : 0x07080d));
            var theme=GeminiSkin.Resolve(ui,ui.geminiLight);
            float k=Math.Min(Width/594f,Height/208f);
            if (k<.1f) return;
            for (int i=0;i<2;i++)
            {
                bool small=i==0;
                var r=new Rectangle(0,0,(int)((small?224:280)*k),(int)((small?68:176)*k));
                int pad=(int)((small?36:298)*k);
                var saved=g.Save();
                g.TranslateTransform(pad,(Height-r.Height)/2);
                using (var path=Ui.RoundPath(r,(int)((small?14:18)*k)))
                using (var ink=new SolidBrush(theme.textMain))
                using (var sub=new SolidBrush(theme.textMuted))
                using (var track=new SolidBrush(theme.track))
                using (var label=new Font(Font.FontFamily,14*k,GraphicsUnit.Pixel))
                using (var digits=new Font(FontFamily.GenericMonospace,(small?23:32)*k,FontStyle.Bold,GraphicsUnit.Pixel))
                {
                    (small?mini:panel).Paint(g,path,r.Size,k,ui,small,1,false,quiet);
                    if (small) mini.PaintOutside(g,0);
                    g.FillEllipse(ink,16*k,16*k,6*k,6*k);
                    g.DrawString("距离下班",label,sub,26*k,9*k);
                    g.DrawString("02:36:18",digits,ink,12*k,(small?27:36)*k);
                    float y=(small?58:88)*k;
                    g.FillRectangle(track,16*k,y,r.Width-32*k,4*k);
                    using (var bar=new LinearGradientBrush(r,theme.accent,ui.geminiDual?GeminiSkin.Ink(ui.geminiB):theme.accent,0f))
                        g.FillRectangle(bar,16*k,y,(r.Width-32*k)*.71f,4*k);
                    if (!small) g.DrawString("今日进度   71%         18:00 下班",label,sub,14*k,110*k);
                }
                g.Restore(saved);
            }
        }
    }

    internal static class GeminiSkin
    {
        internal const int Blue = 0x548dff, Violet = 0xcf64ff;
        internal static bool On(UiSettings ui) { return ui != null && ui.gemini && !ui.silk && !ui.kuizei; }
        internal static bool Animated(UiSettings ui) { return On(ui) && !ui.reducedMotion && !SystemInformation.HighContrast; }
        internal static Color Ink(int rgb) { return Color.FromArgb(rgb | unchecked((int)0xff000000)); }

        internal static void DrawIcon(Graphics g, string kind, Rectangle rect, Color color)
        {
            // 与样机共用 24 单位网格，20 DIP 图形置于原有的 24 DIP 点击区。
            var state=g.Save();
            float k=rect.Width/28.8f;
            g.TranslateTransform(rect.X+rect.Width/2f,rect.Y+rect.Height/2f);
            g.ScaleTransform(k,k);
            g.TranslateTransform(-12,-12);
            using (var p=new Pen(color,2))
            {
                p.StartCap=p.EndCap=LineCap.Round;
                p.LineJoin=LineJoin.Round;
                switch (kind)
                {
                    case "plane":
                        g.DrawPolygon(p,new PointF[]{ new PointF(3,10), new PointF(21,3), new PointF(14,21), new PointF(10,14) });
                        g.DrawLine(p,10,14,21,3);
                        break;
                    case "salary":
                        g.DrawLines(p,new Point[]{ new Point(5,4),new Point(12,12),new Point(19,4) });
                        g.DrawLine(p,12,12,12,21);
                        g.DrawLine(p,6,12,18,12);
                        g.DrawLine(p,6,16,18,16);
                        break;
                    case "gear":
                        var points=new PointF[24];
                        for (int i=0;i<24;i++)
                        {
                            double angle=(i/4)*Math.PI/3 + (i%4-1.5)*.35;
                            double radius=(i%4==1 || i%4==2) ? 10 : 7.8;
                            points[i]=new PointF(12+(float)(radius*Math.Sin(angle)),12-(float)(radius*Math.Cos(angle)));
                        }
                        g.DrawPolygon(p,points);
                        g.DrawEllipse(p,8.5f,8.5f,7,7);
                        break;
                    case "refresh":
                        g.DrawArc(p,4,4,16,16,-15,-315);
                        g.DrawLines(p,new Point[]{ new Point(20,4),new Point(20,10),new Point(14,10) });
                        break;
                    case "chevron":
                        g.DrawLines(p,new Point[]{ new Point(9,5),new Point(16,12),new Point(9,19) });
                        break;
                }
            }
            g.Restore(state);
        }

        internal static ThemeDef Resolve(UiSettings ui, bool light)
        {
            var t = Themes.FromColors(light ? "gemini-light" : "gemini-dark", light ? "浅色" : "深色",
                light ? "#fbfcff" : "#15151b", "#" + ui.geminiA.ToString("X6"));
            t.bgTop = t.bgBottom = Ink(light ? 0xfbfcff : 0x15151b);
            // 极浅或极深的自选光色也要能看清文字与操作图标。
            var ink = light ? Color.Black : Color.White;
            double y = t.accent.GetBrightness();
            t.accent = t.success = Themes.Mix(t.accent, ink, Math.Max(.12, light ? y - .42 : .58 - y));
            t.textDim = Themes.Mix(t.bgTop, ink, light ? .68 : .79);
            t.track = Themes.Mix(t.bgTop, ink, .14);
            return t;
        }
    }

    // 见 design/toolbox-light.html。每个像素仅缓存轮廓弧长与法向距离。
    // 每帧只更新沿边的光截面，再将截面映射到 PArgb 位图。
    internal sealed class GeminiPainter : IDisposable
    {
        const int Segments = 512, Depth = 112, Levels = 96;
        const double Tau = 2 * Math.PI;
        static readonly float[] near = new float[Levels * Depth], fog = new float[Levels * Depth],
            outside = new float[Levels * Depth], core = new float[Levels * Depth];
        static readonly double[] stops = { -1, -.84, -.61, -.4, -.24, -.13, -.04, .095, .29, .50, .76, 1 };
        static readonly int[] colors = { 0x5c89ff, 0x947bff, 0xed71d2, 0xff5c74, 0xff993d, 0xffd230,
            0x95e542, 0x1edc91, 0x1bcdde, 0x3b97ff, 0x4888ff, 0x6bafff };
        int[] strip;
        int[] pixels, map;
        Bitmap image;
        bool mini;
        double start = KuizeiSkin.ClockSeconds;
        double push = .88;
        int side;
        float lastScale;
        int margin;
        static double Clamp(double x) { return Math.Max(0, Math.Min(1, x)); }
        static double Smooth(double x) { x = Clamp(x); return x*x*(3-2*x); }
        static double Surge(double x) { x = Clamp(x); return x*x*x*(10+x*(-15+6*x)); }
        static double Slope(double x) { x = Clamp(x); return 30*x*x*(1-x)*(1-x); }
        static double Gauss(double x) { return Math.Exp(-x*x); }
        static double Wrap(double x) { return x-2*Math.Floor((x+1)/2); }
        internal static double Arrival(double s)
        {
            // 只有左上 1/4 圆周额外分配 580ms，进入、离开时均与直段同速。
            return (5.42*s+1.16*Smooth((s*(236+14*Math.PI)-20)/(7*Math.PI)))/6;
        }

        static GeminiPainter()
        {
            for (int i=0; i<Levels; i++)
            for (int j=0; j<Depth; j++)
            {
                double w=i/(Levels-1.0), u=j/(Depth-1.0), d=155*u*u;
                double n=d/(5.4+10.4*w), f=d/(16+55*w);
                int k=i*Depth+j;
                // 桌面版工资与纸条的末行更靠近底边，在正文区压低光强。
                double guard=1-.37*Smooth((d-3)/14);
                near[k]=(float)(guard*(.68*Math.Exp(-Math.Pow(n,1.45))+.32*Math.Exp(-n*.54)));
                fog[k]=(float)(guard*Math.Exp(-Math.Pow(f,1.78)));
                // 外光用有符号距离，负半轴是卡面内侧反射。
                d=(u-.5)*2;
                d*=Math.Abs(d);
                double flare=Gauss(d/(.013+.147*w)), bright=Gauss(d/(.004+.076*w));
                outside[k]=(float)(d<0 ? (.135*Gauss(d/.28)+.046*Gauss(d/.52))*w :
                    (.42-.245*w)*bright+.265*flare+.25*Gauss(d/(.043+.29*w))+.175*w*Gauss(d/(.15+.39*w)));
                core[k]=(float)(d<0 ? .054*Gauss(d/.058)*w : .32*bright+.032*flare);
            }
        }

        internal void Ignite(double seconds, int fromSide)
        {
            start=KuizeiSkin.ClockSeconds;
            push=seconds;
            side=fromSide;
        }

        void Geometry(Size size, float scale, bool compact)
        {
            int pad=compact ? (int)Math.Ceiling(34*scale) : 0;
            int w=size.Width+2*pad, h=size.Height+2*pad;
            if (image!=null && image.Width==w && image.Height==h && mini==compact && scale==lastScale) return;
            Dispose();
            if (strip==null) strip=new int[Segments * Depth];
            lastScale=scale;
            margin=pad;
            mini=compact;
            image=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
            pixels=new int[w*h];
            map=new int[w*h];
            double feather=4*(1-1/Math.Sqrt(2))*Math.Min(18,Math.Min(w,h)*.5/scale);
            for (int j=0;j<(h+1)/2;j++)
            for (int i=0;i<(w+1)/2;i++)
            {
                double x=(i+.5)/scale, y=(j+.5)/scale;
                int top=j*w, bottom=(h-1-j)*w;
                if (compact)
                {
                    double ax=(w*.5-i-.5)/scale, ay=(h*.5-j-.5)/scale;
                    double dx=ax-98, dy=ay-20, half=236+14*Math.PI;
                    bool corner=dx>0 && dy>0;
                    double d=(corner ? Math.Sqrt(dx*dx+dy*dy) : Math.Max(dx,dy))-14;
                    double arc=corner ? 98+14*Math.Atan2(dx,dy) : dx<=0 ? ax : half*.5-ay;
                    int k=(int)(Clamp(arc*2/half)*(Segments/4-1));
                    int bin=(int)Math.Round((.5+.5*Math.Sign(d)*Math.Sqrt(Clamp(Math.Abs(d)/34)))*(Depth-1));
                    map[top+i]=(Segments/4-1-k)*Depth+bin;
                    map[top+w-1-i]=(Segments/4+k)*Depth+bin;
                    map[bottom+i]=(3*Segments/4+k)*Depth+bin;
                    map[bottom+w-1-i]=(3*Segments/4-1-k)*Depth+bin;
                }
                else
                {
                    double a=Math.Max(0,feather-Math.Abs(x-y));
                    double d=Math.Min(x,y)-a*a/(4*feather);
                    double rx=1-(2*i+1.0)/w, ry=1-(2*j+1.0)/h;
                    d+=(155-d)*Smooth(1-Math.Sqrt(rx*rx+ry*ry)/.59);
                    double arc=rx>ry ? w+h*(1-ry/rx) : w*rx/(ry==0?1:ry);
                    int k=Math.Min(Segments/4-1,(int)(Segments*.25*arc/(w+h)));
                    int bin=(int)Math.Round(Math.Sqrt(Clamp(d/155))*(Depth-1));
                    map[top+i]=(Segments-1-k)*Depth+bin;
                    map[top+w-1-i]=k*Depth+bin;
                    map[bottom+i]=(Segments/2+k)*Depth+bin;
                    map[bottom+w-1-i]=(Segments/2-1-k)*Depth+bin;
                }
            }
        }

        static int Pack(int a, double r, double g, double b)
        {
            return a<<24 | Math.Min(a,(int)(r+.5))<<16 | Math.Min(a,(int)(g+.5))<<8 | Math.Min(a,(int)(b+.5));
        }

        void Edge(double time, bool light)
        {
            double p=Clamp(time/1.65), center=-.06+(time-1.65)/3-.105*(1-p)*(1-p);
            double span=.17+.395*Smooth(p);
            for (int i=0;i<Segments;i++)
            {
                double v=Wrap(Arrival((i+.5)*2/Segments)-center)/span;
                double f=Clamp(1-Math.Abs(v));
                if (f==0) { Array.Clear(strip,i*Depth,Depth); continue; }
                double gain=(.82+.18*Smooth(2*p))*Smooth(f/.14)*(.83+.17*Smooth(f/.74));
                double w=Math.Pow(Smooth(f/1.08),.81);
                double hue=.72+Smooth(p)*(Math.Max(-1,v-.038)-.72);
                int k=1;
                while (k<stops.Length-1 && stops[k]<hue) k++;
                Color c=Themes.Mix(GeminiSkin.Ink(colors[k-1]),GeminiSkin.Ink(colors[k]),Clamp((hue-stops[k-1])/(stops[k]-stops[k-1])));
                int key=(int)Math.Round(w*(Levels-1))*Depth;
                for (int j=0;j<Depth;j++)
                {
                    double body=gain*outside[key+j], shine=gain*core[key+j]*(1-.81*w);
                    int alpha=(int)(255*Clamp(body+shine));
                    double white=light ? 0 : 161*shine;
                    if (light) body=(body*.95+shine);
                    strip[i*Depth+j]=Pack(alpha,c.R*body*(light?.82:1)+white,c.G*body*(light?.84:1)+white,c.B*body+white);
                }
            }
        }

        void Wash(UiSettings ui, double time, double age, double opacity, bool paper)
        {
            double w=image.Width/lastScale, h=image.Height/lastScale;
            double t=time/12+(paper?.36:0), a=t*Tau;
            double head=t+.038*Math.Sin(2*a)+.01*Math.Sin(3*a+.74)+.004*Math.Sin(5*a-.6);
            double lean=Math.Sin(2*a+.4)+.32*Math.Sin(3*a), chroma=.12*Math.Sin(2*a-.6);
            double u=Clamp(age/push);
            double q=.30*Smooth(u)+.41*Surge(u/.48)+.29*Surge((u-.38)/.62);
            double speed=1.8*u*(1-u)+.41/.48*Slope(u/.48)+.29/.62*Slope((u-.38)/.62);
            double fade=push==.78 ? .46 : .48;
            double power=(.32+.68*Smooth(age/.16))*(1-Smooth((age-push)/fade));
            bool light=ui.geminiLight;
            var bg=GeminiSkin.Ink(light?0xfbfcff:0x15151b);
            Color ca=GeminiSkin.Ink(ui.geminiA), cb=GeminiSkin.Ink(ui.geminiB);
            int alpha=(int)Math.Round(255*Clamp(opacity));
            for (int i=0;i<Segments;i++)
            {
                double s=(i+.5)/Segments, along=(s-.5)*2*(w+h);
                double rise=(Math.Abs(along)-w*.5)/h;
                double lower=1-Smooth((rise+.18)/.66), corner=Gauss(rise/.215);
                double pool=.5+.5*Math.Cos(Tau*(s-head)), flicker=.5+.5*Math.Sin(Tau*(s*3-t*2));
                double drift=Math.Sin(Tau*(s+.5)-a*2+.35);
                double rim=.022+.69*lower+.14*corner+.15*Math.Pow(pool,6)+.056*flicker*flicker
                    +.12*Math.Tanh(along/(.18*w))*lean*corner+.065*drift*lower;
                double haze=.014+.063*lower+.037*corner+.035*pool*pool*pool;
                double reach=.12+.14*lower+.13*corner+.07*drift;
                double breadth=.16+.23*lower+.17*corner+.1*drift;
                if (power>0)
                {
                    double path=side==0 ? Clamp(rise+.22) : Math.Abs(Wrap(2*(s-(side>0?.75:.25))));
                    double swell=.5+.5*Math.Cos(Tau*(s*2-.71*q+(paper?.57:push==.78?.28:0)));
                    double opening=power*(1-Smooth(side==0 ? path/(.28+.64*q) : (path-.93*q)/.4));
                    rim+=opening*(.11+.085*speed+.075*swell);
                    haze+=opening*(.076+.043*speed+.086*swell);
                    reach+=opening*(.1+.42*q+.13*swell);
                    breadth+=opening*(.065+.045*speed+.055*swell);
                }
                int edge=(int)Math.Round(Clamp(breadth)*(Levels-1))*Depth;
                int mist=(int)Math.Round(Clamp(reach)*(Levels-1))*Depth;
                double m=ui.geminiDual ? Smooth(.5+.5*Math.Sin(Tau*(s-.5+chroma))) : 0;
                double lift=m*(1-m)*.36;
                double r=ca.R+(cb.R-ca.R)*m+Math.Abs(ca.R-cb.R)*lift;
                double g=ca.G+(cb.G-ca.G)*m+Math.Abs(ca.G-cb.G)*lift;
                double b=ca.B+(cb.B-ca.B)*m+Math.Abs(ca.B-cb.B)*lift;
                double dr=(255-r)*.28, dg=(255-g)*.28+.18*Math.Max(0,b-Math.Max(r,g));
                double db=(255-b)*.28+.22*Math.Max(0,r-Math.Max(g,b));
                for (int j=0;j<Depth;j++)
                {
                    double v=rim*near[edge+j]+haze*fog[mist+j];
                    if (v>.72) v=.72+.36*(1-Math.Exp(-((v-.72)/.36)));
                    double shine=light?0:v*v;
                    if (light) v*=.62;
                    strip[i*Depth+j]=Pack(alpha,(bg.R+(r+dr*shine-bg.R)*v)*opacity,
                        (bg.G+(g+dg*shine-bg.G)*v)*opacity,(bg.B+(b+db*shine-bg.B)*v)*opacity);
                }
            }
        }

        internal void Paint(Graphics g, GraphicsPath outline, Size size, float scale, UiSettings ui,
            bool compact, double opacity, bool paper, bool quiet)
        {
            Geometry(size,scale,compact);
            double now=KuizeiSkin.ClockSeconds;
            bool still=quiet || !GeminiSkin.Animated(ui);
            if (compact) Edge(still?2.4:now-start,ui.geminiLight);
            else Wash(ui,still?2.4:now,still?10:now-start,opacity,paper);
            for (int i=0;i<pixels.Length;i++) pixels[i]=strip[map[i]];
            var data=image.LockBits(new Rectangle(Point.Empty,image.Size),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
            try { Marshal.Copy(pixels,0,data.Scan0,pixels.Length); }
            finally { image.UnlockBits(data); }
            if (compact)
            {
                using (var fill=new SolidBrush(GeminiSkin.Ink(ui.geminiLight?0xffffff:0x0e1016))) g.FillPath(fill,outline);
                using (var pen=new Pen(Color.FromArgb(42,ui.geminiLight?Color.Black:Color.White),scale)) g.DrawPath(pen,outline);
            }
            using (var brush=new TextureBrush(image,WrapMode.Clamp))
            {
                brush.TranslateTransform(-margin,-margin);
                g.FillPath(brush,outline);
            }
        }

        // 小卡外晕和内反光共用一帧，避免跨窗体的色相错位。
        internal void PaintOutside(Graphics g, int pad)
        {
            if (mini && image!=null) g.DrawImageUnscaled(image,pad-margin,pad-margin);
        }

        public void Dispose()
        {
            if (image!=null) image.Dispose();
            image=null;
            pixels=map=null;
        }
    }
}
