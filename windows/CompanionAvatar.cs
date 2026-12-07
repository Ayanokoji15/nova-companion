using System.Windows;
using System.Windows.Media;
using NAudio.Wave;
namespace NovaCompanion;
public sealed class CompanionAvatar : FrameworkElement {
    public string Mood="idle";
    public int Palette;
    public double Level;
    public bool Motion=true;
    public double Phase;
    protected override void OnRender(DrawingContext dc){
        base.OnRender(dc);
        double scale=Math.Min(ActualWidth/180,ActualHeight/220);if(scale<=0)return;
        dc.PushTransform(new TranslateTransform((ActualWidth-180*scale)/2,(ActualHeight-220*scale)/2));
        dc.PushTransform(new ScaleTransform(scale,scale));
        Brush B(string s)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));
        void E(string c,double x,double y,double w,double h)=>dc.DrawEllipse(B(c),null,new Point(x,y),w,h);
        void P(string c,string data)=>dc.DrawGeometry(B(c),null,Geometry.Parse(data));
        void L(string c,string data,double w=2)=>dc.DrawGeometry(null,new Pen(B(c),w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},Geometry.Parse(data));
        var hair=new[]{"#8872D8","#55AAB7","#D58A9B","#8792A7"}[Math.Clamp(Palette,0,3)];
        var light=new[]{"#B8A6FF","#9BE9E7","#FFBEC9","#DDE4F7"}[Math.Clamp(Palette,0,3)];
        E("#20283A",90,111,83,91);E(Mood=="speaking"?"#7861BD":Mood=="listening"?"#428E86":"#34415D",90,111,78,86);
        double dy=Motion?Math.Sin(Phase*2)*1.7:0;
        dc.PushTransform(new TranslateTransform(0,dy));
        P("#28253F","M24,217 Q29,162 66,151 L114,151 Q152,165 156,217 Z");
        P(hair,"M32,129 Q7,52 45,19 Q90,-5 136,20 Q170,53 146,149 L126,161 L53,161 Z");
        E("#EAC6C4",90,94,48,58);
        P(hair,"M35,82 Q17,40 50,19 Q98,-1 140,32 Q153,51 147,76 Q114,70 92,42 Q70,75 35,82 Z");
        L(light,"M41,53 Q62,20 94,23",4);
        bool blink=Motion&&Phase%4.4>4.22;
        double h=blink?1.2:Mood=="thinking"?4.4:7;
        foreach(double x in new[]{68d,112d}){E("#403449",x,88,11,h);if(!blink){E(light,x,89,5,h*.7);E("#242134",x,89,3,h*.65);E("#FFFFFF",x-2,86,1.7,1.7);}}
        L("#6B4F6F",Mood=="thinking"?"M56,75 Q68,70 79,76 M101,75 Q112,67 124,73":"M56,75 Q68,70 79,74 M101,74 Q112,70 124,75");
        E("#DFA3AA",55,108,8,3);E("#DFA3AA",125,108,8,3);
        if(Mood=="speaking"&&Level>.018){double opening=Math.Clamp(Level*38,1.4,10);E("#8F5069",90,122,8,opening);if(opening>5)E("#D994A6",90,125,4,2);}
        else L("#A45F79",Mood=="happy"?"M78,119 Q90,132 102,119":Mood=="thinking"?"M84,124 Q90,121 96,124":"M80,120 Q90,126 100,120");
        P(light,"M65,151 L90,180 L115,151 L125,164 L90,203 L55,164 Z");
        E(light,90,194,4,4);
        dc.Pop();dc.Pop();dc.Pop();
    }
}
internal sealed class AvatarMeterProvider : IWaveProvider {
    private readonly IWaveProvider source;private readonly Action<double> level;
    public AvatarMeterProvider(IWaveProvider source,Action<double> level){this.source=source;this.level=level;}
    public WaveFormat WaveFormat=>source.WaveFormat;
    public int Read(byte[] buffer,int offset,int count)=>Read(buffer.AsSpan(offset,count));
    public int Read(Span<byte> buffer){
        int n=source.Read(buffer);
        double sum=0;
        int samples=0;
        if(WaveFormat.BitsPerSample==16&&WaveFormat.Encoding==WaveFormatEncoding.Pcm){
            for(int i=0;i+1<n;i+=2){
                short value=System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(buffer[i..]);
                double sample=value/32768d;
                sum+=sample*sample;
                samples++;
            }
        }
        level(samples>0?Math.Sqrt(sum/samples):0);
        return n;
    }
}
