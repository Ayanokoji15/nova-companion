using System.Windows;
using System.Speech.Synthesis;
using System.Globalization;
using System.Diagnostics;
using System.Text;
using NAudio.Wave;
namespace NovaCompanion;
public partial class MainWindow {
    private CancellationTokenSource? voiceJob;
    private WaveOutEvent? voiceOutput;
    private bool proactiveSpeaking;
    private long voiceEnded;
    private long voiceGeneration;
    private string VoicePack=>System.IO.Path.Combine(AppContext.BaseDirectory,"voice-pack");
    private sealed record OutputDevice(int Number,string Name){public override string ToString()=>Name;}
    private void InitVoiceEngine(){RefreshOutputs(this,new RoutedEventArgs());LoadVoiceOptions();}
    private void RefreshOutputs(object sender,RoutedEventArgs e){
        if(awaitingSpeech)return;
        var old=(AudioOutput.SelectedItem as OutputDevice)?.Name;
        AudioOutput.Items.Clear();AudioOutput.Items.Add(new OutputDevice(-1,"Padrão do Windows"));
        try{for(int i=0;i<WaveOut.DeviceCount;i++)AudioOutput.Items.Add(new OutputDevice(i,WaveOut.GetCapabilities(i).ProductName+" ["+(i+1)+"]"));}catch{}
        AudioOutput.SelectedItem=AudioOutput.Items.Cast<OutputDevice>().FirstOrDefault(x=>x.Name==old)??AudioOutput.Items[0];
    }
    private string VoiceOptionsPath=>System.IO.Path.Combine(System.IO.Path.GetDirectoryName(PreferencesPath)!,"voice-v077.json");
    private sealed record VoiceOptions(int Engine,string? Output,int Style,int Silence);
    private void LoadVoiceOptions(){try{if(!System.IO.File.Exists(VoiceOptionsPath))return;var p=System.Text.Json.JsonSerializer.Deserialize<VoiceOptions>(System.IO.File.ReadAllText(VoiceOptionsPath));if(p==null)return;VoiceEngineChoice.SelectedIndex=Math.Clamp(p.Engine,0,1);VoiceStyle.SelectedIndex=Math.Clamp(p.Style,0,2);VoiceSilence.SelectedIndex=Math.Clamp(p.Silence,0,2);AudioOutput.SelectedItem=AudioOutput.Items.Cast<OutputDevice>().FirstOrDefault(x=>x.Name==p.Output)??AudioOutput.Items[0];}catch{}}
    private void SaveVoiceOptions(){try{System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(VoiceOptionsPath)!);System.IO.File.WriteAllText(VoiceOptionsPath,System.Text.Json.JsonSerializer.Serialize(new VoiceOptions(VoiceEngineChoice.SelectedIndex,(AudioOutput.SelectedItem as OutputDevice)?.Name,VoiceStyle.SelectedIndex,VoiceSilence.SelectedIndex)));}catch{}}
    private void StopVoiceEngine(){
        voiceGeneration++;voiceJob?.Cancel();voiceJob=null;try{voiceOutput?.Stop();}catch{}
        awaitingSpeech=false;activePrompt=null;proactiveSpeaking=false;voiceEnded=Environment.TickCount64;
        mouthTimer.Stop();Mouth.Visibility=Visibility.Collapsed;
    }
    private void InterruptVoice(object sender,RoutedEventArgs e){StopVoiceEngine();Status.Text="Fala interrompida";if(conversation)resumeTimer.Start();}
    private async Task SpeakVoice(string text,bool proactive=false){
        if(closed||Voice.IsChecked!=true)return;
        text=SpokenText(text);if(string.IsNullOrWhiteSpace(text)){if(conversation)resumeTimer.Start();return;}
        StopVoiceEngine();var generation=voiceGeneration;using var cts=new CancellationTokenSource(TimeSpan.FromMinutes(3));voiceJob=cts;
        awaitingSpeech=true;proactiveSpeaking=proactive;Status.Text=AssistantName+" • preparando voz";
        var culture=SpeechLanguage;var neural=VoiceEngineChoice.SelectedIndex==1;var selected=VoiceChoice.SelectedItem as string;
        var rate=(int)VoiceRate.Value;var volume=(float)(VoiceVolume.Value/100);var output=(AudioOutput.SelectedItem as OutputDevice)?.Number??-1;
        var style=VoiceStyle.SelectedIndex;var pack=VoicePack;
        try{
            byte[] wav;
            if(neural&&culture.StartsWith("pt",StringComparison.OrdinalIgnoreCase)){
                try{wav=await PiperWave(text,pack,rate,style,cts.Token);}
                catch(OperationCanceledException){throw;}
                catch{if(closed||cts.IsCancellationRequested)return;Add("Sistema","Voz neural indisponível. Usando voz local do Windows.");wav=await Task.Run(()=>SystemVoiceWave(text,culture,selected,rate,style),cts.Token);}
            }else{
                if(neural)Add("Sistema","O pacote neural inicial é português; usando voz do Windows para este idioma.");
                wav=await Task.Run(()=>SystemVoiceWave(text,culture,selected,rate,style),cts.Token);
            }
            if(closed||cts.IsCancellationRequested||generation!=voiceGeneration)return;
            using var stream=new System.IO.MemoryStream(wav,false);using var reader=new WaveFileReader(stream);using var player=new WaveOutEvent{DeviceNumber=output,DesiredLatency=100,Volume=volume};
            var finished=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            player.PlaybackStopped+=(_,e)=>{if(e.Exception!=null)finished.TrySetException(e.Exception);else finished.TrySetResult(true);};
            player.Init(reader);voiceOutput=player;Status.Text=AssistantName+" • falando";mouthTimer.Start();player.Play();
            using var registration=cts.Token.Register(()=>finished.TrySetCanceled(cts.Token));
            try{await finished.Task;}finally{try{player.Stop();}catch{}if(ReferenceEquals(voiceOutput,player))voiceOutput=null;}
        }catch(OperationCanceledException){}
        catch{if(!closed&&generation==voiceGeneration)Add("Sistema","Voz ou saída de áudio indisponível. A resposta continua no chat.");}
        finally{if(generation==voiceGeneration){voiceJob=null;awaitingSpeech=false;proactiveSpeaking=false;voiceEnded=Environment.TickCount64;mouthTimer.Stop();Mouth.Visibility=Visibility.Collapsed;if(!closed){Status.Text=Online.IsChecked==true?"Online":"Offline • pronta";if(conversation)resumeTimer.Start();}}}
    }
    private static byte[] SystemVoiceWave(string text,string culture,string? preferred,int rate,int style){
        using var synth=new SpeechSynthesizer();using var stream=new System.IO.MemoryStream();
        var lang=CultureInfo.GetCultureInfo(culture).TwoLetterISOLanguageName;
        var choices=synth.GetInstalledVoices().Where(v=>v.Enabled&&v.VoiceInfo.Culture.TwoLetterISOLanguageName==lang).ToList();
        var voice=choices.FirstOrDefault(v=>v.VoiceInfo.Name==preferred)??choices.FirstOrDefault()??throw new InvalidOperationException("Sem voz instalada");
        synth.SelectVoice(voice.VoiceInfo.Name);synth.Rate=Math.Clamp(rate+(style==1?-1:style==2?1:0),-10,10);synth.Volume=100;synth.SetOutputToWaveStream(stream);synth.Speak(text);return stream.ToArray();
    }
    private static async Task<byte[]> PiperWave(string text,string pack,int rate,int style,CancellationToken token){
        var exe=System.IO.Path.Combine(pack,"piper","piper.exe");var model=System.IO.Path.Combine(pack,"pt_BR-faber-medium.onnx");
        if(!System.IO.File.Exists(exe)||!System.IO.File.Exists(model)||!System.IO.File.Exists(model+".json"))throw new System.IO.FileNotFoundException();
        var output=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"nova-voice-"+Guid.NewGuid().ToString("N")+".wav");
        try{
            var psi=new ProcessStartInfo(exe){WorkingDirectory=System.IO.Path.GetDirectoryName(exe)!,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true,StandardInputEncoding=new UTF8Encoding(false)};
            foreach(var arg in new[]{"--model",model,"--output_file",output,"--length_scale",Math.Clamp(1.0-rate*.075+(style==1?.12:style==2?-.10:0),.6,1.6).ToString(CultureInfo.InvariantCulture),"--sentence_silence",style==1?"0.35":style==2?"0.12":"0.2"})psi.ArgumentList.Add(arg);
            using var process=Process.Start(psi)??throw new InvalidOperationException();
            using var reg=token.Register(()=>{try{if(!process.HasExited)process.Kill(true);}catch{}});
            var stderr=process.StandardError.ReadToEndAsync();await process.StandardInput.WriteLineAsync(text.Replace("\r"," ").Replace("\n"," "));process.StandardInput.Close();await process.WaitForExitAsync(token);await stderr;
            if(process.ExitCode!=0||!System.IO.File.Exists(output))throw new InvalidOperationException("Piper falhou");
            return await System.IO.File.ReadAllBytesAsync(output,token);
        }finally{try{System.IO.File.Delete(output);}catch{}}
    }
    private async void TestUnifiedVoice(object sender,RoutedEventArgs e){
        if(busy||listening)return;
        var lang=CultureInfo.GetCultureInfo(SpeechLanguage).TwoLetterISOLanguageName;
        await SpeakVoice(lang switch{"pt"=>"Olá! Sou "+AssistantName+". Esta é uma demonstração da minha voz.","en"=>"Hello! This is my voice.","zh"=>"你好，这是我的声音。","es"=>"Hola, esta es mi voz.","ja"=>"こんにちは、私の声です。","ko"=>"안녕하세요. 제 목소리입니다.",_=>AssistantName});
    }
}