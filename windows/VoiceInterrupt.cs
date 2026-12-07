using System.Windows;
using System.Text.Json;
using NAudio.Wave;
using NAudio.CoreAudioApi;
namespace NovaCompanion;
public partial class MainWindow {
    private const string StopGrammar="[\"pare\",\"para\",\"pare de falar\",\"para de falar\",\"silêncio\",\"silencio\",\"nova pare\",\"[unk]\"]";
    private Vosk.VoskRecognizer? localStopRecognizer;
    private WaveInEvent? interruptCapture;
    private WasapiRecorder? echoCanceledInterruptCapture;
    private bool interruptWithHeadphones;
    private Vosk.Model? interruptModel;
    private Vosk.VoskRecognizer? interruptRecognizer;
    private readonly object interruptLock=new();
    private int interruptGeneration;
    private static bool IsStopWord(string text)=>NovaVoiceRules.IsStopWord(text);
    private static string ReadStopWord(Vosk.VoskRecognizer recognizer,byte[] bytes,int count){
        if(!recognizer.AcceptWaveform(bytes,count))return ""; // Do not interrupt on an unstable partial hypothesis.
        using var doc=JsonDocument.Parse(recognizer.Result());
        return doc.RootElement.TryGetProperty("text",out var value)?value.GetString()??"":"";
    }
    private async Task StartVoiceInterrupt(){
        if(closed||voiceMicMuted||HeadsetInterrupt.IsChecked!=true||listening||testCapture!=null||interruptCapture!=null||echoCanceledInterruptCapture!=null)return;
        if(!SpeechLanguage.StartsWith("pt",StringComparison.OrdinalIgnoreCase))return;
        if(interruptWithHeadphones&&localWakeCapture!=null)return;
        if(!interruptWithHeadphones&&(!OperatingSystem.IsWindowsVersionAtLeast(10,0,22621)||SelectedMicrophone!=-1||(AudioOutput.SelectedItem as OutputDevice)?.Number!=-1)){
            VoiceInterruptStatus.Text="Para cancelar eco, use Windows 11 e os dispositivos padrão. Use o botão Interromper nesta configuração.";
            return;
        }
        string path=System.IO.Path.Combine(VoicePack,"vosk-model-small-pt-0.3");
        if(!HasLocalRecognition||!HasVoskNativeLibrary()){VoiceInterruptStatus.Text="Modelo ou biblioteca Vosk ausente. Use o botão Interromper.";return;}
        int generation=++interruptGeneration;VoiceInterruptStatus.Text="Preparando reconhecimento de interrupção...";
        try{
            var model=await Task.Run(()=>new Vosk.Model(path));
            if(closed||voiceMicMuted||generation!=interruptGeneration||!awaitingSpeech||HeadsetInterrupt.IsChecked!=true||listening){model.Dispose();return;}
            interruptModel=model;interruptRecognizer=new Vosk.VoskRecognizer(model,16000f,StopGrammar);
            if(interruptWithHeadphones){
                var capture=new WaveInEvent{DeviceNumber=SelectedMicrophone,WaveFormat=new WaveFormat(16000,16,1),BufferMilliseconds=80};
                interruptCapture=capture;
                capture.DataAvailable+=(_,ev)=>ProcessInterruptAudio(ev.Buffer,ev.BytesRecorded,generation);
                capture.RecordingStopped+=(_,_)=>PostInterruptCaptureStopped(generation);
                capture.StartRecording();
            }else{
                using var endpoints=new MMDeviceEnumerator();
                using var microphone=endpoints.GetDefaultAudioEndpoint(DataFlow.Capture,Role.Console);
                using var speakers=endpoints.GetDefaultAudioEndpoint(DataFlow.Render,Role.Console);
                var capture=new WasapiRecorderBuilder()
                    .WithDevice(microphone)
                    .WithFormat(new WaveFormat(16000,16,1))
                    .WithEchoCancellationReferenceEndpoint(speakers)
                    .Build();
                echoCanceledInterruptCapture=capture;
                capture.DataAvailable+=(buffer,_,_,_)=>{
                    if(buffer.IsEmpty)return;
                    var pcm=buffer.ToArray();
                    ProcessInterruptAudio(pcm,pcm.Length,generation);
                };
                capture.RecordingStopped+=(_,_)=>PostInterruptCaptureStopped(generation);
                capture.StartRecording();
            }
            VoiceInterruptStatus.Text=interruptWithHeadphones?"Escuta de interrupção ativa • use fones.":"Escuta de interrupção com cancelamento de eco • diga pare.";
        }catch{
            if(generation==interruptGeneration){
                var message=interruptWithHeadphones?"Não foi possível iniciar o microfone de interrupção.":"Cancelamento de eco indisponível neste dispositivo. Use o botão Interromper ou reative a opção com fones.";
                StopVoiceInterrupt();
                VoiceInterruptStatus.Text=message;
            }
        }
    }
    private void ProcessInterruptAudio(byte[] pcm,int length,int generation){
        try{
            bool stop;
            lock(interruptLock){
                if(generation!=System.Threading.Volatile.Read(ref interruptGeneration)||interruptRecognizer==null)return;
                stop=IsStopWord(ReadStopWord(interruptRecognizer,pcm,length));
                if(stop)interruptRecognizer.Reset();
            }
            if(stop)Dispatcher.BeginInvoke(new Action(()=>{
                if(!closed&&generation==interruptGeneration&&awaitingSpeech&&HeadsetInterrupt.IsChecked==true)InterruptVoice(this,new RoutedEventArgs());
            }));
        }catch{PostInterruptCaptureStopped(generation);}
    }
    private void PostInterruptCaptureStopped(int generation)=>Dispatcher.BeginInvoke(new Action(()=>{
        if(generation!=interruptGeneration)return;
        StopVoiceInterrupt();
        VoiceInterruptStatus.Text="Escuta de interrupção encerrada. Use o botão Interromper.";
    }));
    private void StopVoiceInterrupt(){
        System.Threading.Interlocked.Increment(ref interruptGeneration);
        var aec=echoCanceledInterruptCapture;
        echoCanceledInterruptCapture=null;
        WaveInEvent? capture;lock(interruptLock){capture=interruptCapture;interruptCapture=null;try{interruptRecognizer?.Dispose();}catch{}interruptRecognizer=null;try{interruptModel?.Dispose();}catch{}interruptModel=null;}
        try{capture?.StopRecording();}catch{}try{capture?.Dispose();}catch{}
        try{aec?.StopRecording();}catch{}
        try{aec?.Dispose();}catch{}
    }
    private void HeadsetInterruptChanged(object sender,RoutedEventArgs e){
        if(HeadsetInterrupt==null)return;
        if(HeadsetInterrupt.IsChecked==true){
            var mode=MessageBox.Show(
                "Ativar reconhecimento local durante a reprodução? Sim usa cancelamento de eco do Windows com os dispositivos padrão. Não ativa o modo para quem está usando fones. Cancelar mantém a escuta durante a reprodução desativada. O áudio do comando fica no computador.",
                "Nova • interrupção por voz",MessageBoxButton.YesNoCancel,MessageBoxImage.Question,MessageBoxResult.Cancel);
            if(mode==MessageBoxResult.Cancel){HeadsetInterrupt.IsChecked=false;return;}
            interruptWithHeadphones=mode==MessageBoxResult.No;
            UpdateLocalGate();
            if(awaitingSpeech)_=StartVoiceInterrupt();
        }else{StopVoiceInterrupt();UpdateLocalGate();}
    }
}