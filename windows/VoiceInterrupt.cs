using System.Windows;
using System.Text.Json;
using NAudio.Wave;
namespace NovaCompanion;
public partial class MainWindow {
    private const string StopGrammar="[\"pare\",\"para\",\"pare de falar\",\"para de falar\",\"silêncio\",\"silencio\",\"nova pare\",\"[unk]\"]";
    private Vosk.VoskRecognizer? localStopRecognizer;
    private WaveInEvent? interruptCapture;
    private Vosk.Model? interruptModel;
    private Vosk.VoskRecognizer? interruptRecognizer;
    private readonly object interruptLock=new();
    private int interruptGeneration;
    private long pendingStop;
    private static bool IsStopWord(string text)=>NovaVoiceRules.IsStopWord(text);
    private static string ReadStopWord(Vosk.VoskRecognizer recognizer,byte[] bytes,int count){
        if(!recognizer.AcceptWaveform(bytes,count))return ""; // Do not interrupt on an unstable partial hypothesis.
        using var doc=JsonDocument.Parse(recognizer.Result());
        return doc.RootElement.TryGetProperty("text",out var value)?value.GetString()??"":"";
    }
    private async Task StartVoiceInterrupt(){
        if(closed||voiceMicMuted||HeadsetInterrupt.IsChecked!=true||localWakeCapture!=null||listening||testCapture!=null||interruptCapture!=null)return;
        if(!SpeechLanguage.StartsWith("pt",StringComparison.OrdinalIgnoreCase))return;
        string path=System.IO.Path.Combine(VoicePack,"vosk-model-small-pt-0.3");
        if(!HasLocalRecognition||!HasVoskNativeLibrary()){VoiceInterruptStatus.Text="Modelo ou biblioteca Vosk ausente. Use o botão Interromper.";return;}
        int generation=++interruptGeneration;VoiceInterruptStatus.Text="Preparando reconhecimento de interrupção...";
        try{
            var model=await Task.Run(()=>new Vosk.Model(path));
            if(closed||voiceMicMuted||generation!=interruptGeneration||!awaitingSpeech||HeadsetInterrupt.IsChecked!=true||localWakeCapture!=null||listening){model.Dispose();return;}
            interruptModel=model;interruptRecognizer=new Vosk.VoskRecognizer(model,16000f,StopGrammar);
            var capture=new WaveInEvent{DeviceNumber=SelectedMicrophone,WaveFormat=new WaveFormat(16000,16,1),BufferMilliseconds=80};interruptCapture=capture;
            capture.DataAvailable+=(_,ev)=>{
                try{
                    bool stop=false;bool confirmed=false;
                    lock(interruptLock){
                        if(!ReferenceEquals(interruptCapture,capture)||interruptRecognizer==null)return;
                        stop=IsStopWord(ReadStopWord(interruptRecognizer,ev.Buffer,ev.BytesRecorded));
                        if(stop){
                            long now=Environment.TickCount64;long pending=System.Threading.Volatile.Read(ref pendingStop);
                            confirmed=NovaVoiceRules.StopConfirmed(pending!=0,now-pending);
                            System.Threading.Volatile.Write(ref pendingStop,confirmed?0:now);
                            interruptRecognizer.Reset();
                        }
                    }
                    if(stop)Dispatcher.BeginInvoke(new Action(()=>{
                        if(closed||generation!=interruptGeneration||!awaitingSpeech||HeadsetInterrupt.IsChecked!=true)return;
                        if(confirmed)InterruptVoice(this,new RoutedEventArgs());
                        else VoiceInterruptStatus.Text="Reconheci \"pare\". Diga de novo para confirmar (evita que o eco da fala da Nova acione a interrup\u00e7\u00e3o).";
                    }));
                }catch{Dispatcher.BeginInvoke(new Action(()=>{if(generation==interruptGeneration)StopVoiceInterrupt();}));}
            };
            capture.RecordingStopped+=(_,_)=>Dispatcher.BeginInvoke(new Action(()=>{if(ReferenceEquals(interruptCapture,capture))StopVoiceInterrupt();}));
            capture.StartRecording();VoiceInterruptStatus.Text="Escuta de interrupção ativa • diga pare.";
        }catch{if(generation==interruptGeneration){StopVoiceInterrupt();VoiceInterruptStatus.Text="Não foi possível iniciar o microfone de interrupção.";}}
    }
    private void StopVoiceInterrupt(){
        interruptGeneration++;
        WaveInEvent? capture;lock(interruptLock){capture=interruptCapture;interruptCapture=null;System.Threading.Volatile.Write(ref pendingStop,0);try{interruptRecognizer?.Dispose();}catch{}interruptRecognizer=null;try{interruptModel?.Dispose();}catch{}interruptModel=null;}
        try{capture?.StopRecording();}catch{}try{capture?.Dispose();}catch{}
    }
    private void HeadsetInterruptChanged(object sender,RoutedEventArgs e){
        if(HeadsetInterrupt==null)return;
        if(HeadsetInterrupt.IsChecked==true){
            if(MessageBox.Show("Permitir escuta local da palavra pare durante a reprodução? Use fones para evitar que a própria assistente acione o comando. Nenhum áudio de interrupção será enviado à internet.","Nova • interrupção",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes){HeadsetInterrupt.IsChecked=false;return;}
            if(awaitingSpeech)_=StartVoiceInterrupt();
        }else{StopVoiceInterrupt();UpdateLocalGate();}
    }
}