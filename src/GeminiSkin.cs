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
        internal void RefreshLight() { panel.Ignite(); Invalidate(); }
        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateTimer();
            if (Visible) { mini.Ignite(); RefreshLight(); }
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
                    (small?mini:panel).Paint(g,path,r.Size,k,ui,small,1,quiet);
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

    // 小卡按轮廓弧长绘制流光，展开态按距离计算内晕。
    internal sealed class GeminiPainter : IDisposable
    {
        const int Segments = 512, Depth = 112, Levels = 96;
        const double Tau = 2 * Math.PI;
        static readonly float[] outside = new float[Levels * Depth], core = new float[Levels * Depth];
        static readonly double[] stops = { -1, -.84, -.61, -.4, -.24, -.13, -.04, .095, .29, .50, .76, 1 };
        static readonly int[] colors = { 0x5c89ff, 0x947bff, 0xed71d2, 0xff5c74, 0xff993d, 0xffd230,
            0x95e542, 0x1edc91, 0x1bcdde, 0x3b97ff, 0x4888ff, 0x6bafff };
        int[] strip;
        int[] pixels, map;
        Bitmap image;
        Size sampleSize;
        internal const int OpenMs = 780;
        internal const double BloomDuration = 2.69;
        readonly Func<double> clock;
        double start;
        internal GeminiPainter() : this(delegate { return KuizeiSkin.ClockSeconds; }) { }
        internal GeminiPainter(Func<double> clock)
        {
            this.clock=clock;
            start=clock();
        }
        int side;
        float lastScale;
        int margin;
        static double Clamp(double x) { return Math.Max(0, Math.Min(1, x)); }
        static double Smooth(double x) { x = Clamp(x); return x*x*(3-2*x); }
        static double Surge(double x) { x = Clamp(x); return x*x*x*(10+x*(-15+6*x)); }
        static double Gauss(double x) { return Math.Exp(-x*x); }
        static double Wrap(double x) { return x-2*Math.Floor((x+1)/2); }
        internal static double Arrival(double s)
        {
            // 只有左上 1/4 圆周额外分配 580ms，进入、离开时均与直段同速。
            return (5.42*s+1.16*Smooth((s*(236+14*Math.PI)-20)/(7*Math.PI)))/6;
        }

        static GeminiPainter()
        {
            for (int i=0;i<gaussian.Length;i++) gaussian[i]=Math.Exp(-i/512.0);
            for (int i=0; i<Levels; i++)
            for (int j=0; j<Depth; j++)
            {
                double w=i/(Levels-1.0), u=j/(Depth-1.0);
                int k=i*Depth+j;
                double d=(u-.5)*2;
                d*=Math.Abs(d);
                double flare=Gauss(d/(.013+.147*w)), bright=Gauss(d/(.004+.076*w));
                outside[k]=(float)(d<0 ? (.135*Gauss(d/.28)+.046*Gauss(d/.52))*w :
                    (.42-.245*w)*bright+.265*flare+.25*Gauss(d/(.043+.29*w))+.175*w*Gauss(d/(.15+.39*w)));
                core[k]=(float)(d<0 ? .054*Gauss(d/.058)*w : .32*bright+.032*flare);
            }
        }

        // 小卡仍沿真实弧长走。大卡按当前尺寸采样，扩散时不把小卡纹理拉伸。
        // 限制内光采样量，文字和进度条始终按显示器 DPI 绘制。
        void Geometry(Size size, float scale, bool compact)
        {
            int pad=compact ? (int)Math.Ceiling(34*scale) : 0;
            double density=compact ? 1 : Math.Min(1, Math.Min(1.12/scale,
                Math.Sqrt(85000.0/(size.Width*size.Height))));
            int w=Math.Max(1,(int)Math.Round(size.Width*density))+2*pad;
            int h=Math.Max(1,(int)Math.Round(size.Height*density))+2*pad;
            if (sampleSize.Width==w && sampleSize.Height==h && (image!=null)==compact && scale==lastScale) return;
            if (image!=null) image.Dispose();
            lastScale=scale;
            margin=pad;
            sampleSize=new Size(w,h);
            image=compact ? new Bitmap(w,h,PixelFormat.Format32bppPArgb) : null;
            if (pixels==null || pixels.Length<w*h) pixels=new int[Math.Max(85000,w*h)];
            if (!compact)
            {
                if (columns==null || columns.Length<w) columns=new Column[Math.Max(512,w)];
                return;
            }
            if (strip==null) strip=new int[Segments * Depth];
            if (map==null || map.Length<w*h) map=new int[w*h];
            for (int j=0;j<(h+1)/2;j++)
            for (int i=0;i<(w+1)/2;i++)
            {
                int top=j*w, bottom=(h-1-j)*w;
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

        struct Column
        {
            public double edge, strength, broad, rim, hot, front, red, green, blue;
        }
        Column[] columns;
        static readonly double[] gaussian = new double[4097];
        static double Bell(double x)
        {
            double k=512*x*x;
            return k>=4096 ? 0 : gaussian[(int)k];
        }

        // design/gemini-bloom.html 烘亮、推进和回落共用一条时间轴。
        // 由两段错峰加速驱动光的深度，光强与宽度各有自己的起伏。
        internal static double Travel(double age)
        {
            double u=Clamp(age/1.22);
            return .27*Smooth(u)+.39*Surge(u/.49)+.34*Surge((u-.37)/.63);
        }

        internal static double Expand(double u)
        {
            return .72*Surge(u*1.37)+.28*Smooth(u);
        }

        internal void Ignite(int fromSide=0)
        {
            start=clock();
            side=fromSide;
        }

        internal void Settle()
        {
            start=clock()-BloomDuration;
            side=0;
        }

        internal bool Blooming { get { return clock()-start<BloomDuration; } }

        static double Power(double age)
        {
            return Smooth(age/.5)*(1-Smooth((age-1.27)/1.42))*(.91+.09*Math.Sin(11*(age+.88)));
        }

        // 使用现有的穿透式背光窗，只在铺光时向外散射，静止后完全收回。
        internal void PaintBloomOutside(Graphics g, GraphicsPath path, Rectangle bounds, float scale, UiSettings ui)
        {
            double power=Power(clock()-start);
            if (power<=0 || !GeminiSkin.Animated(ui)) return;
            Color left=GeminiSkin.Ink(ui.geminiA);
            Color right=ui.geminiDual ? GeminiSkin.Ink(ui.geminiB) : left;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.SetClip(path,CombineMode.Exclude);
            // 笔画会伸出卡片，渐变必须覆盖整个外晕，避免 GDI+ 在左右边重复平铺。
            bounds.Inflate((int)Math.Ceiling(16*scale),0);
            for (int i=10;i>=1;i--)
            {
                int alpha=(int)Math.Round(power*(ui.geminiLight?12:20)*Bell(i/6.5));
                if (alpha==0) continue;
                using (var brush=new LinearGradientBrush(bounds,Color.FromArgb(alpha,left),Color.FromArgb(alpha,right),0f))
                using (var pen=new Pen(brush,i*scale*3)) g.DrawPath(pen,path);
            }
        }

        void Wash(UiSettings ui, Size size, double age, double opacity)
        {
            double w=size.Width/(double)lastScale, h=size.Height/(double)lastScale;
            int width=sampleSize.Width, height=sampleSize.Height;
            bool light=ui.geminiLight;
            double travel=Travel(age);
            // 退回常驻内光后放慢色彩漂移，避免持续闪动。
            double t=.88+Math.Min(age,BloomDuration)+.28*Math.Max(0,age-BloomDuration);
            double power=Power(age);
            double rise=travel*power;
            // 大面板按比例延长漫光的射程，避免工资条和历史记录只亮最下方一行。
            double reach=Math.Max(1,h/188), span=Math.Max(1,w/280);
            double a=t*Tau/5.6, drift=.5+.5*Math.Sin(a+.5);
            Color ca=GeminiSkin.Ink(ui.geminiA), cb=ui.geminiDual ? GeminiSkin.Ink(ui.geminiB) : ca;
            int alpha=(int)Math.Round(255*Clamp(opacity));
            double radius=Math.Min(18,Math.Min(w,h)*.5);
            double sweep=side==0 ? 0 : 1-Smooth((age-1.22)/.64);
            for (int i=0;i<width;i++)
            {
                double u=(i+.5)/width;
                double wave=Math.Sin(5.8*u-2.7*t)+.37*Math.Sin(10*u+4*t);
                double m=Smooth((u+.13*Math.Sin(t*1.9)+.055*wave-.02)/.96);
                double lift=.6*m*(1-m);
                // 右侧纸条从左边起光，反向停靠时沿水平轴镜像。
                double distance=side>0 ? u : 1-u;
                columns[i]=new Column {
                    edge=w*Math.Min(u,1-u),
                    strength=.81+.16*Math.Cos(t*3.8+u*5.4)+.10*wave,
                    broad=1/(16+6*drift+9*u+reach*rise*(106+30*wave+32*Math.Abs(2*u-1))),
                    rim=1/(3+3*drift+4+rise*(12+5*wave)),
                    hot=Bell((u-(.07+.86*travel))/.22),
                    front=1-sweep*Smooth((distance-.92*travel)/.36),
                    red=ca.R+(cb.R-ca.R)*m+Math.Abs(ca.R-cb.R)*lift,
                    green=ca.G+(cb.G-ca.G)*m+Math.Abs(ca.G-cb.G)*lift,
                    blue=ca.B+(cb.B-ca.B)*m+Math.Abs(ca.B-cb.B)*lift
                };
            }

            for (int j=0;j<height;j++)
            {
                double v=(j+.5)/height, bottom=h*(1-v), edgeY=h*Math.Min(v,1-v);
                double pulse=.76+.23*Math.Sin(5*v-3*t);
                double flank=1/(6+9*pulse+span*rise*(41+18*pulse));
                double sidePower=(.1+.9*Smooth((v-.63+.64*travel)/.66))*(.13+.4*power)*pulse;
                double crown=Bell(h*v/(4+rise*41))*(.022+.13*rise);
                double lower=Smooth(v), broadTail=.12*rise*Bell(bottom/(148*reach));
                double bend=(.5-v)*.12*Math.Sin(a*1.9+v*3);
                double dr=bend*(cb.R-ca.R), dg=bend*(cb.G-ca.G), db=bend*(cb.B-ca.B);
                for (int i=0;i<width;i++)
                {
                    Column c=columns[i];
                    double x=c.edge, d=Math.Min(x,edgeY);
                    double coverage=1;
                    if (x<radius && edgeY<radius)
                    {
                        double dx=radius-x, dy=radius-edgeY;
                        double distance=radius-Math.Sqrt(dx*dx+dy*dy);
                        coverage=Clamp(.5+distance*width/w);
                        d=Math.Max(0,distance);
                    }
                    // 平滑合并相邻两边，避免内光在圆角对角线上出现折线。
                    double softness=Math.Min(62,21+.68*d);
                    double overlap=Math.Max(0,softness-Math.Abs(x-edgeY));
                    double depth=Math.Min(x,edgeY)-overlap*overlap/(4*softness);
                    double broad=Bell(bottom*c.broad)*(.13+.46*power+.13*c.hot*power)*c.strength;
                    double flankLight=Bell(x*flank)*sidePower;
                    double spread=broad+flankLight-broad*flankLight+broadTail;
                    double rim=Bell(depth*c.rim)*(.058+.64*lower+.055*power)*c.strength;
                    double reflection=Bell(depth/(5+8*power))*(.06+.30*c.hot*power);
                    double white=Bell(d/1.5)*(.22+.23*power)*(.35+.65*c.strength);
                    double shine=.13*Bell(d/.72)+Bell(d/(1.9+1.5*power))*(.15+.37*power)*(.65+.35*c.strength);
                    // 桌面末行紧贴底边，保持亮芯，适当压低字下的漫光。
                    double protect=.55+.45*Bell(d/10);
                    double body=(protect*(spread+crown)+(.50+.50*Bell(d/11))*(rim+reflection)+white)*c.front;
                    double value=body<.68 ? body : .68+.35*(body-.68)/(body-.33);
                    double r=c.red+dr, g=c.green+dg, b=c.blue+db;
                    if (light)
                    {
                        double tint=Clamp(value*.74+shine*.37*c.front);
                        r=250+(.82*r-250)*tint;
                        g=252+(.86*g-252)*tint;
                        b=255+(b-255)*tint;
                    }
                    else
                    {
                        double glow=Clamp(value*value*value*.24+shine*.48*c.front);
                        r=(15+r*value)*(1-glow)+255*glow;
                        g=(17+g*value)*(1-glow)+255*glow;
                        b=(23+b*value)*(1-glow)+255*glow;
                    }
                    double aPixel=opacity*coverage;
                    pixels[j*width+i]=Pack((int)(alpha*coverage+.5),r*aPixel,g*aPixel,b*aPixel);
                }
            }
        }

        static void Upload(Bitmap bitmap, int[] buffer)
        {
            var data=bitmap.LockBits(new Rectangle(Point.Empty,bitmap.Size),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
            try { Marshal.Copy(buffer,0,data.Scan0,bitmap.Width*bitmap.Height); }
            finally { bitmap.UnlockBits(data); }
        }

        // GDI+ 缩放大纹理开销很高。用 8 位定点权重分两遍插值预乘色，再原尺寸贴图。
        // 每个通道的加权和至多 255*256，不会进位到相邻的 16 位通道。
        static int Blend(int a, int b, int u)
        {
            const int mask=0x00ff00ff;
            int v=256-u;
            int rb=((a&mask)*v+(b&mask)*u)>>8;
            int ag=((a>>8&mask)*v+(b>>8&mask)*u);
            return (rb&mask)|(ag&~mask);
        }

        Bitmap surface;
        int[] rows, raster, horizontal;
        void PaintExpanded(Graphics g, Size size)
        {
            int w=size.Width, h=size.Height, cols=sampleSize.Width, lines=sampleSize.Height;
            if (surface==null || surface.Size!=size)
            {
                if (surface!=null) surface.Dispose();
                surface=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
                if (raster==null || raster.Length<w*h) raster=new int[w*(h+96)];
                if (horizontal==null || horizontal.Length<w) horizontal=new int[w+128];
            }
            if (rows==null || rows.Length<w*lines) rows=new int[w*(lines+96)];
            for (int i=0;i<w;i++) horizontal[i]=Math.Max(0,Math.Min((cols-1)*256,(2*i+1)*128*cols/w-128));
            for (int y=0;y<lines;y++)
            {
                int offset=y*cols;
                for (int x=0;x<w;x++)
                {
                    int p=horizontal[x], index=offset+(p>>8);
                    rows[y*w+x]=Blend(pixels[index],pixels[Math.Min(index+1,offset+cols-1)],p&255);
                }
            }
            for (int y=0;y<h;y++)
            {
                int p=Math.Max(0,Math.Min((lines-1)*256,(2*y+1)*128*lines/h-128));
                int first=(p>>8)*w, second=Math.Min((lines-1)*w,first+w);
                for (int x=0;x<w;x++) raster[y*w+x]=Blend(rows[first+x],rows[second+x],p&255);
            }
            Upload(surface,raster);
            g.DrawImageUnscaled(surface,0,0);
        }

        internal void Paint(Graphics g, GraphicsPath outline, Size size, float scale, UiSettings ui,
            bool compact, double opacity, bool quiet)
        {
            Geometry(size,scale,compact);
            bool still=quiet || !GeminiSkin.Animated(ui);
            double age=Math.Max(0,clock()-start);
            if (!compact)
            {
                Wash(ui,size,still?3.02:age,opacity);
                PaintExpanded(g,size);
                return;
            }
            Edge(still?2.4:age,ui.geminiLight);
            int count=image.Width*image.Height;
            for (int i=0;i<count;i++) pixels[i]=strip[map[i]];
            Upload(image,pixels);
            using (var fill=new SolidBrush(GeminiSkin.Ink(ui.geminiLight?0xffffff:0x0e1016))) g.FillPath(fill,outline);
            using (var pen=new Pen(Color.FromArgb(42,ui.geminiLight?Color.Black:Color.White),scale)) g.DrawPath(pen,outline);
            using (var brush=new TextureBrush(image,WrapMode.Clamp))
            {
                brush.TranslateTransform(-margin,-margin);
                g.FillPath(brush,outline);
            }
        }

        // 小卡外晕和内反光共用一帧，避免跨窗体的色相错位。
        internal void PaintOutside(Graphics g, int pad)
        {
            if (image!=null) g.DrawImageUnscaled(image,pad-margin,pad-margin);
        }

        public void Dispose()
        {
            if (image!=null) image.Dispose();
            image=null;
            sampleSize=Size.Empty;
            if (surface!=null) surface.Dispose();
            surface=null;
            horizontal=rows=raster=null;
            pixels=map=strip=null;
            columns=null;
        }
    }
}
