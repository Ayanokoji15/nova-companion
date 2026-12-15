using System.Windows;
using System.Windows.Controls;
using NAudio.Wave;
namespace NovaCompanion;
public partial class MainWindow {
    private WaveInEvent? testCapture;
    private readonly System.Windows.Threading.DispatcherTimer testTimer=new(){Interval=TimeSpan.FromMilliseconds(100)};
    private int testPeak;
    private long testStarted;
    private sealed record AudioDevice(int Number,string Name){public override string ToString()=>Name;}
    private string AudioPreferencePath=>System.IO.Path.Combine(System.IO.Path.GetDirectoryName(PreferencesPath)!,"microphone.txt");
    private string? savedMic;
    private void InitAudioDevices(){
        try{if(System.IO.File.Exists(AudioPreferencePath))savedMic=System.IO.File.ReadAllText(AudioPreferencePath);}catch{}
        testTimer.Tick+=(_,_)=>{AudioLevel.Value=System.Threading.Interlocked.Exchange(ref testPeak,0)*100.0/32768;if(Environment.TickCount64-testStarted>=15000)StopMicTest();};
        RefreshAudioDevices(this,new RoutedEventArgs());
    }
    private void RefreshAudioDevices(object sender,RoutedEventArgs e){
        if(listening||busy||testCapture!=null||conversationInput!=null||localWakeCapture!=null)return;
        var previous=(AudioInput.SelectedItem as AudioDevice)?.Name??savedMic;
        AudioInput.Items.Clear();
        AudioInput.Items.Add(new AudioDevice(-1,T("Dispositivo padrão do Windows")));
        try{for(int i=0;i<WaveInEvent.DeviceCount;i++){var cap=WaveInEvent.GetCapabilities(i);AudioInput.Items.Add(new AudioDevice(i,cap.ProductName+" ["+(i+1)+"]"));}}catch{}
        AudioInput.SelectedItem=AudioInput.Items.Cast<AudioDevice>().FirstOrDefault(x=>x.Name==previous)??AudioInput.Items[0];
        AudioInfo.Text=AudioInput.Items.Count>1?T("Selecione e teste seu microfone."):T("Nenhum microfone encontrado.");
    }
    private int SelectedMicrophone=>(AudioInput.SelectedItem as AudioDevice)?.Number??-1;
    private void SaveAudioDevice(){try{System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(AudioPreferencePath)!);NovaPreferenceFile.WriteAllText(AudioPreferencePath,(AudioInput.SelectedItem as AudioDevice)?.Name??"");}catch{}}
    private void MeasureAudio(byte[] buffer,int count){
        int peak=0;for(int i=0;i+1<count;i+=2)peak=Math.Max(peak,Math.Abs((int)BitConverter.ToInt16(buffer,i)));
        int old;do{old=System.Threading.Volatile.Read(ref testPeak);if(old>=peak)break;}while(System.Threading.Interlocked.CompareExchange(ref testPeak,peak,old)!=old);
    }
    private void TestMicrophone(object sender,RoutedEventArgs e){StopLocalWake();
        if(testCapture!=null){StopMicTest();return;}
        if(busy||listening)return;
        try{
            conversation=false;StopVoice(sender,e);
            testCapture=new WaveInEvent{DeviceNumber=SelectedMicrophone,WaveFormat=new WaveFormat(16000,16,1),BufferMilliseconds=100};
            testCapture.DataAvailable+=(_,ev)=>MeasureAudio(ev.Buffer,ev.BytesRecorded);
            testCapture.RecordingStopped+=(_,ev)=>Dispatcher.BeginInvoke(new Action(()=>{if(testCapture!=null){StopMicTest();if(ev.Exception!=null)AudioInfo.Text=T("Não foi possível acessar o microfone.");}}));
            testCapture.StartRecording();testStarted=Environment.TickCount64;testPeak=0;testTimer.Start();MicTestButton.Content=T("Parar teste");AudioInput.IsEnabled=false;RefreshMicButton.IsEnabled=false;AudioInfo.Text=T("Fale agora. O teste é local, sem envio de áudio.");
        }catch{StopMicTest();AudioInfo.Text=T("Não foi possível acessar o microfone.");}
    }
    private void StopMicTest(){testTimer.Stop();var capture=testCapture;testCapture=null;try{capture?.StopRecording();}catch{}try{capture?.Dispose();}catch{}AudioLevel.Value=0;AudioInput.IsEnabled=true;RefreshMicButton.IsEnabled=true;MicTestButton.Content=T("Testar microfone");AudioInfo.Text=T("Teste encerrado.");}
    private void AudioSettings(object sender,RoutedEventArgs e){try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:sound"){UseShellExecute=true});}catch{AudioInfo.Text="Abra Configurações do Windows > Sistema > Som.";}}
}