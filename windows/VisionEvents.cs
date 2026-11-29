using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Media;
namespace NovaCompanion;
public partial class MainWindow {
    private byte[]? previousSample;
    private string? previousApp;
    private readonly Queue<string> visionEvents=new();
    private DateTimeOffset lastVisualEvent=DateTimeOffset.MinValue;
    private static byte[] SampleFrame(BitmapSource frame){
        var scaled=new TransformedBitmap(frame,new ScaleTransform(64.0/frame.PixelWidth,36.0/frame.PixelHeight));
        var gray=new FormatConvertedBitmap(scaled,PixelFormats.Gray8,null,0);
        int stride=gray.PixelWidth;var data=new byte[stride*gray.PixelHeight];gray.CopyPixels(data,stride,0);return data;
    }
    private void TrackVisionEvent(BitmapSource frame){
        if(!liveVision||DetectChanges.IsChecked!=true)return;
        var sample=SampleFrame(frame);
        var app=GetAppContext().Length>0?currentApp?.Name:null;
        double difference=0;
        if(previousSample!=null&&previousSample.Length==sample.Length){
            int changed=0;for(int i=0;i<sample.Length;i++)if(Math.Abs(sample[i]-previousSample[i])>=24)changed++;
            difference=100.0*changed/sample.Length;
        }
        if(previousSample!=null)Array.Clear(previousSample);
        previousSample=sample;
        ChangeMeter.Value=difference;ChangeLabel.Text="Pixels alterados (amostra): "+difference.ToString("F0")+"%";
        if(app!=null&&app!=previousApp)RecordVisionEvent("Aplicativo identificado: "+app);
        else if(difference>=ChangeThreshold.Value&&DateTimeOffset.UtcNow-lastVisualEvent>TimeSpan.FromSeconds(10)){
            lastVisualEvent=DateTimeOffset.UtcNow;RecordVisionEvent("Mudança visual significativa ("+difference.ToString("F0")+"% da amostra).");
        }
        previousApp=app;
    }
    private void RecordVisionEvent(string description){
        visionEvents.Enqueue(DateTime.Now.ToString("HH:mm:ss")+" • "+description);
        while(visionEvents.Count>12)visionEvents.Dequeue();
        EventLog.Text=string.Join("\n",visionEvents.Reverse());
        if(visionImage!=null)_=CommentOnEvent(visionImage,description);
    }
    private void ResetVisionEvents(){
        if(previousSample!=null)Array.Clear(previousSample);previousSample=null;previousApp=null;
        visionEvents.Clear();lastVisualEvent=DateTimeOffset.MinValue;
        ChangeMeter.Value=0;ChangeLabel.Text="Aguardando capturas.";EventLog.Text="Nenhum acontecimento registrado.";
    }
    private void ChangeDetectionToggle(object sender,RoutedEventArgs e){if(ChangeMeter!=null&&EventLog!=null&&ChangeLabel!=null)ResetVisionEvents();}
    private void ClearVisionEvents(object sender,RoutedEventArgs e)=>ResetVisionEvents();
}