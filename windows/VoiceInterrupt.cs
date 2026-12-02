using System.Windows;
using System.Text.Json;
using NAudio.Wave;
namespace NovaCompanion;
public partial class MainWindow {
    private const string StopGrammar="[\"pare\",\"pare de falar\",\"silêncio\",\"silencio\",\"[unk]\"]";
    private Vosk.VoskRecognizer? localStopRecognizer;
    private WaveInEvent? interruptCapture;
    private Vosk.Model? interruptModel;
    private Vosk.VoskRecognizer? interruptRecognizer;
    private readonly object interruptLock=new();
    private int interruptGeneration;
    private static bool IsStopWord(string text)=>NormalizeWake(text).TrimEnd('.','!','?') is "pare" or "para" or "pare de falar" or "para de falar" or "silencio" or "nova pare";
    private static string ReadStopWord(Vosk.VoskRecognizer recognizer,byte[] bytes,int count){
        bool done=recognizer.AcceptWaveform(bytes,count);
        using var doc=JsonDocument.Parse(done?recognizer.Result():recognizer.PartialResult());
        return doc.RootElement.TryGetProperty(done?"text":"partial",out var value)?value.GetString()??"":"";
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
            interruptModel=model;interruptRecognizer=new Vosk.VoskRecognizer(model,16000f);
            var capture=new WaveInEvent{DeviceNumber=SelectedMicrophone,WaveFormat=new WaveFormat(16000,16,1),BufferMilliseconds=80};interruptCapture=capture;
            capture.DataAvailable+=(_,ev)=>{
                try{
                    bool stop=false;
                    lock(interruptLock){if(!ReferenceEquals(interruptCapture,capture)||interruptRecognizer==null)return;stop=IsStopWord(ReadStopWord(interruptRecognizer,ev.Buffer,ev.BytesRecorded));if(stop)interruptRecognizer.Reset();}
                    if(stop)Dispatcher.BeginInvoke(new Action(()=>{if(!closed&&generation==interruptGeneration&&awaitingSpeech&&HeadsetInterrupt.IsChecked==true)InterruptVoice(this,new RoutedEventArgs());}));
                }catch{Dispatcher.BeginInvoke(new Action(()=>{if(generation==interruptGeneration)StopVoiceInterrupt();}));}
            };
            capture.RecordingStopped+=(_,_)=>Dispatcher.BeginInvoke(new Action(()=>{if(ReferenceEquals(interruptCapture,capture))StopVoiceInterrupt();}));
            capture.StartRecording();VoiceInterruptStatus.Text="Escuta de interrupção ativa • diga pare.";
        }catch{if(generation==interruptGeneration){StopVoiceInterrupt();VoiceInterruptStatus.Text="Não foi possível iniciar o microfone de interrupção.";}}
    }
    private void StopVoiceInterrupt(){
        interruptGeneration++;
        WaveInEvent? capture;lock(interruptLock){capture=interruptCapture;interruptCapture=null;try{interruptRecognizer?.Dispose();}catch{}interruptRecognizer=null;try{interruptModel?.Dispose();}catch{}interruptModel=null;}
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