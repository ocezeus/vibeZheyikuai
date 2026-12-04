using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WorkCountdown
{
    internal abstract class GoalPrint : IGoalVariant
    {
        public abstract string id { get; }
        public abstract string name { get; }
        public virtual bool hasOutside { get { return true; } }
        protected abstract void Draw(Plate a);
        public void PaintInside(GoalScene s) { Paint(s,false); }
        public void PaintOutside(GoalScene s) { Paint(s,true); }
        private void Paint(GoalScene s,bool outside)
        {
            if(s.W<=0 || s.H<=0) return;
            var state=s.g.Save();
            try
            {
                if(outside) s.g.SetClip(new RectangleF(0,0,s.W,s.H),CombineMode.Exclude);
                s.g.TranslateTransform(s.CX,s.CY);
                s.g.ScaleTransform(s.scale,s.scale);
                using(var a=new Plate(s,outside)) { Draw(a); if(!s.quiet) a.Dust(id); }
            }
            finally { s.g.Restore(state); }
        }

        protected sealed class Plate : IDisposable
        {
            public readonly Graphics G;
            public readonly float W,H,L,T;
            public readonly bool Small,Outside;
            public readonly double Time,Open,Exit;
            public readonly GoalScene Scene;
            private readonly SolidBrush ink=new SolidBrush(Color.Black);
            private readonly Pen pen=new Pen(Color.Black);
            private readonly double fade;
            public Plate(GoalScene s,bool outside)
            {
                Scene=s;G=s.g;Outside=outside;Small=s.collapsed;W=s.W/s.scale;H=s.H/s.scale;L=-W/2;T=-H/2;
                Time=s.quiet?3:s.t; Open=s.quiet?1:GoalScene.Smooth(s.In);Exit=s.quiet?0:GoalScene.Smooth(s.Out);
                fade=s.quiet?1:GoalScene.Smooth(Time/.26)*(1-GoalScene.Smooth((s.Out-.625)/.375));
            }
            public void Dispose(){ink.Dispose();pen.Dispose();}
            private Color Tint(int rgb,double alpha){return Color.FromArgb((int)(255*GoalScene.Clamp01(fade*alpha)),Color.FromArgb(rgb));}
            public void Box(double x,double y,double w,double h,int rgb,double alpha=1)
            {if(w<=0||h<=0)return;ink.Color=Tint(rgb,alpha);G.FillRectangle(ink,(float)x,(float)y,(float)w,(float)h);}
            public void Dot(double x,double y,double rx,double ry,int rgb,double alpha=1)
            {ink.Color=Tint(rgb,alpha);G.FillEllipse(ink,(float)(x-rx),(float)(y-ry),(float)(2*rx),(float)(2*ry));}
            public void Line(double x,double y,double x2,double y2,int rgb,double width=1,double alpha=1)
            {pen.Color=Tint(rgb,alpha);pen.Width=(float)width;G.DrawLine(pen,(float)x,(float)y,(float)x2,(float)y2);}
            public void Fill(GraphicsPath path,int rgb){ink.Color=Tint(rgb,1);G.FillPath(ink,path);}
            public void Polygon(PointF[] points,int rgb,double alpha=1){ink.Color=Tint(rgb,alpha);G.FillPolygon(ink,points);}
            public void Label(string str,double x,double y,float size,int color,bool serif=false,bool centered=false)
            {
                using(var path=new GraphicsPath())
                {
                    var font=serif?Scene.Serif(12):Scene.Sans(12);
                    path.AddString(str,font.FontFamily,(int)FontStyle.Regular,size,PointF.Empty,StringFormat.GenericTypographic);
                    var bounds=path.GetBounds();var save=G.Save();
                    G.TranslateTransform((float)x-bounds.X-(centered?bounds.Width/2:0),(float)y-bounds.Y-bounds.Height/2);
                    Fill(path,color);G.Restore(save);
                }
            }
            public void Hero(int rgb)
            {
                using(var path=new GraphicsPath()){
                    var font=Scene.Serif(20,FontStyle.Bold);
                    path.AddString("目标达成",font.FontFamily,(int)FontStyle.Bold,100,PointF.Empty,StringFormat.GenericTypographic);
                    var r=path.GetBounds();float zoom=Math.Min((W-16)/r.Width,(H-(Small?17:41))/r.Height);
                    var state=G.Save();G.TranslateTransform(0,Small?0:-4);G.ScaleTransform(zoom,zoom);
                    G.TranslateTransform(-r.X-r.Width/2,-r.Y-r.Height/2);Fill(path,rgb);G.Restore(state);
                }
            }
            public void Dust(string id)
            {
                var cast=Scene.cast;if(cast==null)return;
                for(int i=0;i<cast.Length;i++){
                    var b=cast[i];double life=(.65+b.Lift*.85)/b.Speed,start;
                    bool last=i%3==0,tear=i%2!=0;
                    if(id=="12")start=.23+i%4*.18+b.Offset*.28+(last?Scene.exitStart-.22:0);
                    else if(id=="15")start=tear?Scene.exitStart-.05+b.Offset*.4:.15+b.Offset*1.4;
                    else start=b.Offset*1.7+Math.Floor((Time-b.Offset*1.7)/(1.8+life))*(1.8+life);
                    double age=(Time-start)/life;if(start<0||age<0||age>=1)continue;
                    double alpha=Math.Sin(Math.PI*age)*(.46+.43*b.Width),r=.65+b.Width*1.3,x,y;
                    switch(id){
                        case "11":
                            x=L+b.Spread*W;double u=x/44+start*.52;
                            y=H*(.09+(1-Open+Exit)*.28+Math.Sin(u)*.095+Math.Sin(u*1.9)*.046);
                            Dot(x+age*(5+13*b.Twist),y-Math.Sin(age*Math.PI)*(H*.12+22*b.Lift),r*1.25,r*.74,0xfff0cc,alpha);break;
                        case "12":
                            double bw=(W-42)/4;x=L+12+i%4*(bw+6)+(b.Side<0?2:bw-3)+b.Side*age*(8+23*b.Spread);
                            y=(Small?4:0)-18*Math.Sin(age*Math.PI)*b.Lift+age*age*16;
                            Line(x-2*b.Side,y+1,x,y,0xf4c37a,r*.75,alpha);break;
                        case "13":
                            x=W*.25+b.Side*((Small?24:38)*Open+age*(7+25*b.Spread))+Exit*48+Math.Sin(age*5+b.Twist)*age*7;
                            y=T-(Small?20:22)-Exit*36+age*(12+24*b.Lift);
                            Dot(x,y,r,r*.62,i%4==0?0xe0ebe1:0x84b5d0,alpha);break;
                        case "14":
                            double z=(b.Spread+age*.22)%1;y=T+z*H;x=b.Side*W*.37*(1-z)+(b.Lift-.5)*(6+42*z)+Math.Sin(age*4+b.Twist)*3;
                            if(Math.Abs(x)<=W*.49*Open*(1-Exit)&&Math.Abs(y)>(Small?20:29))Dot(x,y,r,r,0xffdc94,alpha);break;
                        case "15":
                            x=(b.Spread-.5)*W*.73+age*b.Side*(5+20*b.Lift);
                            y=tear?H/2+12+age*(16+19*b.Lift):T+12-11*Math.Sin(age*Math.PI)+age*8;
                            double angle=b.Twist+age*4*b.Side;
                            Line(x,y,x+r*(tear?3:1.6)*Math.Cos(angle),y+r*(tear?3:1.6)*Math.Sin(angle),0xf8efd7,.8,alpha);break;
                    }
                }
            }
        }
        internal struct Fleck
        {
            public double Offset,Spread,Lift,Width,Twist,Speed; public int Side;
            private static readonly Random random=new Random();
            internal static Fleck[] Cast()
            {
                var result=new Fleck[84];lock(random)for(int i=0;i<result.Length;i++)
                    result[i]=new Fleck{Offset=random.NextDouble(),Spread=random.NextDouble(),Lift=random.NextDouble(),
                        Width=random.NextDouble(),Twist=random.NextDouble()*Math.PI*2,Speed=.68+random.NextDouble()*.65,Side=random.Next(2)==0?-1:1};
                return result;
            }
        }
    }
    internal sealed class GoalWoodcut : GoalPrint
    {
        public override string id{get{return "11";}} public override string name{get{return "汐版日出";}}
        protected override void Draw(Plate a)
        {
            if(!a.Outside){
                a.Box(a.L,a.T,a.W,a.H,0xf2e4bf);
                a.Dot(a.W*.25,a.H*.09-(a.H*.32+6)*a.Open+a.Exit*a.H*.3,a.Small?16:28,a.Small?16:28,0xbc4934);
                int[] colors={0x719189,0x315d61,0x193e4a};
                for(int j=0;j<3;j++){
                    int n=(int)Math.Ceiling(a.W/3)+1;var wave=new PointF[n+2];
                    for(int k=0;k<n;k++){
                        float x=a.L+k*3;double u=x/(44.0-j*7)+a.Time*(.52+j*.24);
                        wave[k]=new PointF(x,(float)(a.H*(.09+j*.11+(1-a.Open+a.Exit)*.28+Math.Sin(u)*.095+Math.Sin(u*1.9)*.046)));
                    }
                    wave[n]=new PointF(-a.L,-a.T);wave[n+1]=new PointF(a.L,-a.T);a.Polygon(wave,colors[j]);
                    for(int k=1;k<n;k++)for(int z=1;z<=3;z++)a.Line(wave[k-1].X,wave[k-1].Y+3*z,wave[k].X,wave[k].Y+3*z,0xecdab5,.7,.65);
                }
                a.Label("目标达成",a.L+15,a.T+(a.Small?20:38),a.Small?21:32,0x273d39,true);
                if(!a.Small)a.Label("今日工时已满",a.L+17,a.T+65,11,0x545b4d);
            }
            for(int i=0;i<5;i++){double x=a.W*.05+i*10+a.Time*1.5,y=a.T-4-i%3*7-Math.Sin(i+a.Time)*2;
                a.Line(x-3,y-1,x,y+1,0x3b4b45);a.Line(x,y+1,x+4,y-2,0x3b4b45);}
        }
    }
    internal sealed class GoalTerminal : GoalPrint
    {
        public override string id{get{return "12";}} public override string name{get{return "午夜翻牌";}}
        protected override void Draw(Plate a)
        {
            if(a.Outside)return;
            a.Box(a.L,a.T,a.W,a.H,0x222923);a.Box(a.L+5,a.T+5,a.W-10,a.H-10,0x30362d);
            a.Label("日 结 站   /   SHIFT CONTROL",a.L+13,a.T+(a.Small?9:20),a.Small?8:10,0xcfb779);
            float bw=(a.W-42)/4,bh=a.Small?34:63,top=a.Small?-13:-32;
            for(int i=0;i<4;i++){
                float x=a.L+12+i*(bw+6);double v=GoalScene.Clamp01(a.Time*1.9-i*.32),cycle=(1-v)*3;
                a.Box(x,top,bw,bh,0x141917);a.Box(x+2,top+2,bw-4,bh/2-2,0x484b3e);
                var state=a.G.Save();a.G.TranslateTransform(x+bw/2,top+bh/2);a.G.ScaleTransform(1,(float)(.21+.79*Math.Abs(Math.Cos(cycle*Math.PI))));
                a.Label((v==1?"目标达成"[i]:"日时工分"[((int)cycle+i)%4]).ToString(),0,0,a.Small?23:37,0xf0d58a,false,true);a.G.Restore(state);
                a.Box(x,top+bh/2,bw,1.5,0x151915);a.Box(x+2,top+bh/2-2,2,4,0x8d8c71);a.Box(x+bw-4,top+bh/2-2,2,4,0x8d8c71);
                a.Box(x,top,bw,bh*GoalScene.Smooth(a.Exit*1.5-i*.12),0x171d19);
            }
            for(int j=0;j<13;j++)a.Dot(a.L+15+j*5,-a.T-(a.Small?6:17),1.45,1.45,a.Time>1.1+j*.055?0xf8ba58:0x596453);
        }
    }
    internal sealed class GoalCyanotype : GoalPrint
    {
        public override string id{get{return "13";}} public override string name{get{return "蓝晒羽化";}}
        protected override void Draw(Plate a)
        {
            if(!a.Outside){
                a.Box(a.L,a.T,a.W,a.H,0x133c60);
                for(int i=1;i<450;i++)a.Box(a.L+(i*.61803398875%1)*a.W,a.T+(i*i*.41421356237%1)*a.H,1.1,.8,0xa2d0ee,.18);
                for(int i=0;i<a.W/10;i++)a.Line(a.L+8+i*10,-a.T-5,a.L+8+i*10,-a.T-(i%5==0?12:8),0x80acc3,.7);
                a.Hero(0xe2f5ec);if(!a.Small)a.Label("今日工时标本",a.L+14,-a.T-23,10,0xa8d2df);
            }
            var state=a.G.Save();a.G.TranslateTransform((float)(a.W*.25+a.Exit*48),(float)(a.T-(a.Small?15:9)+(1-a.Open)*10-a.Exit*36+Math.Sin(a.Time*1.5)*2));
            a.G.RotateTransform((float)(-13+a.Exit*20));float wing=(float)((a.Small?.64:.92)*(.22+.78*a.Open));a.G.ScaleTransform((float)(wing*(.86+.14*Math.Cos(a.Time*3.1))),wing);
            for(int side=-1;side<=1;side+=2){
                var mirror=a.G.Save();a.G.ScaleTransform(side,1);
                using(var path=new GraphicsPath()){
                    path.AddBezier(0,2,12,-20,36,-35,56,-33);path.AddBezier(56,-33,51,-10,33,2,10,8);
                    path.AddBezier(10,8,31,2,37,11,32,22);path.AddBezier(32,22,15,30,6,17,0,6);path.CloseFigure();a.Fill(path,0xa3c9d6);}
                for(int j=0;j<8;j++){double x=12+j*5.2,y=-6-j*3;a.Line(1,4,x*.51,-j,0x356685);a.Line(x*.51,-j,x,y,0x356685);a.Dot(x-2,y+3,1.3,1,0xe4eee3);}
                for(int j=0;j<5;j++)a.Line(2,5,10+j*4,19+Math.Sin(j)*4,0x53829b,.9);a.G.Restore(mirror);
            }
            a.Dot(0,5,2,11,0xe3e3bf);a.Line(0,-5,-7,-14,0x57768a);a.Line(0,-5,7,-14,0x57768a);a.G.Restore(state);
        }
    }
    internal sealed class GoalVelvet : GoalPrint
    {
        public override string id{get{return "14";}} public override string name{get{return "金绒谢幕";}}
        public override bool hasOutside{get{return false;}}
        protected override void Draw(Plate a)
        {
            a.Box(a.L,a.T,a.W,a.H,0x25131c);
            for(int n=-1;n<=1;n+=2)a.Polygon(new[]{new PointF(n*a.W*.37f,a.T),new PointF(n*a.W*.02f+27,-a.T),new PointF(n*a.W*.02f-33,-a.T)},0xfbd38b,.19);
            a.Hero(0xf9dc9a);if(!a.Small){a.Line(-36,39,36,39,0xa68a57);a.Label("今 日 谢 幕",0,54,11,0xdbb984,true,true);}
            float edge=(float)(a.W*.52*a.Open*(1-a.Exit));
            for(int side=-1;side<=1;side+=2){
                var state=a.G.Save();a.G.ScaleTransform(side,1);
                using(var curtain=new GraphicsPath()){
                    curtain.AddLine(-a.L,a.T,edge-1,a.T);curtain.AddBezier(edge-1,a.T,edge+9,a.H*.02f,edge+28,a.H*.13f,edge+6,-a.T);
                    curtain.AddLine(edge+6,-a.T,-a.L,-a.T);curtain.CloseFigure();a.G.SetClip(curtain,CombineMode.Intersect);
                    a.Box(0,a.T,-a.L,a.H,0x781f34);
                    for(int k=0;k<18;k++){double x=k*11-a.Open*7;int c=k%2==0?0x53172b:0x9c3745;a.Line(x,a.T,x+8,a.H*.08,c,5);a.Line(x+8,a.H*.08,x+3,-a.T,c,5);}
                }a.G.Restore(state);
            }
        }
    }
    internal sealed class GoalReceipt : GoalPrint
    {
        public override string id{get{return "15";}} public override string name{get{return "工时收据";}}
        protected override void Draw(Plate a)
        {
            float pw=a.W*.73f,top=a.T+12,len=(float)((a.H+18)*GoalScene.Smooth(a.Time/1.6));
            if(!a.Outside){a.Box(a.L,a.T,a.W,a.H,0x28483a);a.Box(a.L+6,a.T+6,a.W-12,a.H-12,0x365944);a.Box(-pw/2-6,top-3,pw+12,7,0x15271f);}
            if(len<=0)return;
            var state=a.G.Save();a.G.TranslateTransform(0,(float)(top+a.Exit*28));a.G.RotateTransform((float)(a.Exit*4.6));
            using(var paper=new GraphicsPath()){
                var points=new PointF[33];points[0]=new PointF(-pw/2,0);points[1]=new PointF(pw/2,0);
                for(int j=0;j<=30;j++)points[j+2]=new PointF(pw/2-j*pw/30,len-j%2*2);
                paper.AddPolygon(points);a.G.SetClip(paper,CombineMode.Intersect);a.Fill(paper,0xf3eddb);
                a.G.TranslateTransform(0,len-a.H-18);float x=-pw/2+11;
                a.Label("工时结算单",x,a.Small?11:21,a.Small?10:14,0x39463a);a.Line(x,a.Small?20:34,-x,a.Small?20:34,0xa5a894);
                a.Label("目标达成",x,a.Small?34:56,a.Small?20:27,0x253d30);
                if(!a.Small){a.Label("工时状态          达标",x,85,12,0x415144);a.Label("目标进度           100%",x,105,12,0x415144);}
                for(int j=0;j<38;j++)a.Box(x+j*2.3,a.H-(a.Small?12:6),j%3==0?1.8:.8,a.Small?8:15,0x374a3b);
                double stamp=GoalScene.Smooth((a.Time-1.55)/.25);if(stamp>0){
                    a.G.TranslateTransform(pw*.28f,a.Small?48:112);a.G.RotateTransform(-10);float z=(float)(1+(1-stamp)*.7);a.G.ScaleTransform(z,z);
                    a.Line(-19,-10,19,-10,0x3b7555,2,stamp);a.Line(19,-10,19,10,0x3b7555,2,stamp);
                    a.Line(19,10,-19,10,0x3b7555,2,stamp);a.Line(-19,10,-19,-10,0x3b7555,2,stamp);a.Label("已结清",0,0,11,0x3b7555,false,true);}
            }a.G.Restore(state);
        }
    }
}

