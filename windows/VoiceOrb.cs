using System.Windows;
using System.Windows.Media;
namespace NovaCompanion;
public enum VoiceOrbState { Idle, Listening, Thinking, Speaking, Muted }
// Esfera da Nova: só desenho. Recebe estado e intensidade (0..1) de quem a usa; não captura nem toca áudio.
// A coroa de barras mostra a INTENSIDADE do áudio em tempo real (não é um espectro de frequências).
public sealed class VoiceOrb : FrameworkElement
{
    private const int Bars=56;
    private readonly double[] bars=new double[Bars];
    private double smooth,phase;
    private long last;
    private bool attached;
    public VoiceOrbState State{get;set;}=VoiceOrbState.Idle;
    public double Level{get;set;}
    public VoiceOrb()
    {
        IsHitTestVisible=false;
        IsVisibleChanged+=(_,_)=>Sync();
        Loaded+=(_,_)=>Sync();
        Unloaded+=(_,_)=>Detach();
    }
    private void Sync(){if(IsVisible&&IsLoaded)Attach();else Detach();}
    private void Attach(){if(attached)return;attached=true;last=Environment.TickCount64;CompositionTarget.Rendering+=Tick;}
    private void Detach(){if(!attached)return;attached=false;CompositionTarget.Rendering-=Tick;}
    private void Tick(object? sender,EventArgs e)
    {
        var now=Environment.TickCount64;var dt=Math.Clamp((now-last)/1000.0,0,0.1);last=now;
        var reduce=!SystemParameters.ClientAreaAnimation; // respeita "mostrar animações" do Windows
        var active=State is VoiceOrbState.Listening or VoiceOrbState.Speaking;
        var target=active?Math.Clamp(Level,0,1):0;
        smooth+=(target-smooth)*Math.Min(1,dt*(target>smooth?18:6));
        if(!reduce)phase+=dt*(State==VoiceOrbState.Thinking?2.4:State==VoiceOrbState.Speaking?1.7:0.9);
        for(int i=0;i<Bars;i++)
        {
            var noise=reduce?0.6:0.5+0.5*Math.Sin(phase*3+i*0.7)*Math.Sin(phase*1.7+i*1.9);
            bars[i]=smooth*(0.35+0.65*noise);
        }
        InvalidateVisual();
    }
    private Color Res(string key,Color fallback)=>TryFindResource(key) is SolidColorBrush b?b.Color:fallback;
    private static Color Alpha(Color c,double a)=>Color.FromArgb((byte)Math.Clamp(a*255,0,255),c.R,c.G,c.B);
    private static Color Mix(Color a,Color b,double t)=>Color.FromRgb((byte)(a.R+(b.R-a.R)*t),(byte)(a.G+(b.G-a.G)*t),(byte)(a.B+(b.B-a.B)*t));
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        double w=ActualWidth,h=ActualHeight;var outer=Math.Min(w,h)/2;if(outer<20)return;
        var c=new Point(w/2,h/2);
        var accent=Res("Nova.Accent",Color.FromRgb(0x62,0x52,0xAC));
        var soft=Res("Nova.Fg.Accent",Color.FromRgb(0xB8,0xA6,0xFF));
        var gray=Res("Nova.Fg.Subtle",Color.FromRgb(0x88,0x88,0x88));
        var baseColor=State switch{VoiceOrbState.Muted=>gray,VoiceOrbState.Speaking=>soft,_=>accent};
        var light=Mix(baseColor,Color.FromRgb(255,255,255),State==VoiceOrbState.Speaking?0.25:0.45);
        var dark=Mix(baseColor,Color.FromRgb(0,0,0),0.62);
        var breathe=SystemParameters.ClientAreaAnimation?0.025*Math.Sin(phase*1.3):0;
        var r=outer*0.50*(1+0.10*smooth+breathe);
        // halo
        var halo=new RadialGradientBrush(Alpha(baseColor,State==VoiceOrbState.Muted?0.18:0.38+0.3*smooth),Alpha(baseColor,0));
        dc.DrawEllipse(halo,null,c,r*2.0,r*2.0);
        // coroa de intensidade
        var pen=new Pen(new SolidColorBrush(Alpha(light,State==VoiceOrbState.Muted?0.25:0.75)),Math.Max(1.5,outer*0.017)){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        var inner=r*1.16;
        for(int i=0;i<Bars;i++)
        {
            var a=i*Math.PI*2/Bars-Math.PI/2;var len=outer*0.02+outer*0.30*bars[i];
            dc.DrawLine(pen,new Point(c.X+Math.Cos(a)*inner,c.Y+Math.Sin(a)*inner),new Point(c.X+Math.Cos(a)*(inner+len),c.Y+Math.Sin(a)*(inner+len)));
        }
        // pensando: pontos em órbita
        if(State==VoiceOrbState.Thinking)
        {
            for(int i=0;i<8;i++)
            {
                var a=phase*1.4+i*Math.PI/4;var fade=0.25+0.75*((i+1)/8.0);
                dc.DrawEllipse(new SolidColorBrush(Alpha(light,fade)),null,new Point(c.X+Math.Cos(a)*r*1.34,c.Y+Math.Sin(a)*r*1.34),outer*0.022,outer*0.022);
            }
        }
        // núcleo
        var core=new RadialGradientBrush{GradientOrigin=new Point(0.35,0.28),Center=new Point(0.5,0.5),RadiusX=0.62,RadiusY=0.62};
        core.GradientStops.Add(new GradientStop(light,0));
        core.GradientStops.Add(new GradientStop(baseColor,0.55));
        core.GradientStops.Add(new GradientStop(dark,1));
        dc.DrawEllipse(core,new Pen(new SolidColorBrush(Alpha(light,0.35)),1),c,r,r);
    }
}
