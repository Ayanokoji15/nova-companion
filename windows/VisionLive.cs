using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Drawing=System.Drawing;
using Forms=System.Windows.Forms;
namespace NovaCompanion;
public partial class MainWindow {
    private readonly DispatcherTimer liveTimer=new(){Interval=TimeSpan.FromSeconds(3)};
    private bool liveVision;
    private bool liveCapturing;
    private int liveGeneration;
    private string? liveDevice;
    private DateTimeOffset liveFrameTime;
    private void InitLiveVision(){liveTimer.Tick+=async (_,_)=>{UpdateAppContext();await UpdateLiveFrame();};}
    private async void StartLiveVision(object sender,RoutedEventArgs e){
        if(liveVision||visionBusy||closed)return;
        if(VisionMonitor.SelectedItem is not MonitorChoice monitor){VisionState.Text="Selecione um monitor.";return;}
        if(MessageBox.Show("Iniciar captura periódica deste monitor? A prévia permanece no dispositivo, sem envio automático à internet. A captura continua enquanto a Nova estiver minimizada. Você pode parar pelo botão Parar visão.","Nova Vision • compartilhamento local",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        EraseVision();ResetVisionEvents();ResetProactiveSession();ResetVisualMemory();
        liveGeneration++;liveDevice=monitor.Device;liveVision=true;
        LiveIndicator.Visibility=Visibility.Visible;LiveStop.IsEnabled=true;LiveStart.IsEnabled=false;VisionMonitor.IsEnabled=false;VisionCapture.IsEnabled=false;
        liveTimer.Interval=TimeSpan.FromSeconds(LiveInterval.SelectedIndex switch{0=>1,2=>5,3=>10,_=>3});
        LiveInterval.IsEnabled=false;VisionQuality.IsEnabled=false;
        VisionState.Text="Visão ativa • prévia local, sem envio automático.";
        liveTimer.Start();UpdateAppContext();await UpdateLiveFrame();
    }
    private async Task UpdateLiveFrame(){
        if(!liveVision||closed||liveCapturing||visionBusy||liveDevice==null)return;
        liveCapturing=true;int generation=liveGeneration;string device=liveDevice;
        byte[]? frame=null;
        try{
            int maxSide=VisionQuality.SelectedIndex switch{0=>800,2=>1600,_=>1280};
            frame=await Task.Run(()=>CaptureLiveFrame(device,maxSide));
            if(closed||!liveVision||generation!=liveGeneration)return;
            using var stream=new System.IO.MemoryStream(frame,false);
            var preview=new BitmapImage();preview.BeginInit();preview.CacheOption=BitmapCacheOption.OnLoad;preview.StreamSource=stream;preview.EndInit();preview.Freeze();
            EraseVision();visionImage=frame;frame=null;if(VisionPage.IsVisible&&WindowState!=WindowState.Minimized)VisionPreview.Source=preview;TrackVisionEvent(preview);liveFrameTime=DateTimeOffset.Now;
            VisionState.Text="Visão ativa • última captura "+liveFrameTime.ToString("HH:mm:ss")+" • somente local";
        }catch{if(!closed&&liveVision&&generation==liveGeneration){StopLiveVisionCore();VisionState.Text="Captura interrompida: monitor indisponível ou erro de captura.";}}
        finally{if(frame!=null)Array.Clear(frame);liveCapturing=false;}
    }
    private static byte[] CaptureLiveFrame(string device,int maxSide=1280){
        var screen=Forms.Screen.AllScreens.FirstOrDefault(x=>x.DeviceName==device)??throw new InvalidOperationException("Monitor indisponível");
        var bounds=screen.Bounds;
        using var full=new Drawing.Bitmap(bounds.Width,bounds.Height,Drawing.Imaging.PixelFormat.Format24bppRgb);
        using(var g=Drawing.Graphics.FromImage(full))g.CopyFromScreen(bounds.Location,Drawing.Point.Empty,bounds.Size);
        var scale=Math.Min(1.0,(double)maxSide/Math.Max(bounds.Width,bounds.Height));
        using var resized=new Drawing.Bitmap(full,Math.Max(1,(int)(bounds.Width*scale)),Math.Max(1,(int)(bounds.Height*scale)));
        using var stream=new System.IO.MemoryStream();resized.Save(stream,Drawing.Imaging.ImageFormat.Png);return stream.ToArray();
    }
    private void StopLiveVision(object sender,RoutedEventArgs e){StopLiveVisionCore();VisionState.Text="Compartilhamento encerrado. Captura descartada.";}
    private void StopLiveVisionCore(){
        StopProactive();chatVisionAllowed=false;VisionChatPermission.IsChecked=false;liveGeneration++;liveVision=false;ResetAppContext();ResetVisionEvents();VisualMemory.IsChecked=false;ResetVisualMemory();liveTimer.Stop();liveDevice=null;visionCancel?.Cancel();EraseVision();
        LiveIndicator.Visibility=Visibility.Collapsed;LiveStop.IsEnabled=false;LiveStart.IsEnabled=true;VisionMonitor.IsEnabled=true;LiveInterval.IsEnabled=true;VisionQuality.IsEnabled=true;VisionCapture.IsEnabled=!visionBusy;
    }
}