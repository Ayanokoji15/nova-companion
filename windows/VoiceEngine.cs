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
    private void InitVoiceEngine(){RefreshOutputs(this,new RoutedEventArgs());LoadVoiceOptions();CheckVoicePack(this,new RoutedEventArgs());}
    private void RefreshOutputs(object sender,RoutedEventArgs e){
        if(awaitingSpeech)return;
        var old=(AudioOutput.SelectedItem as OutputDevice)?.Name;
        AudioOutput.Items.Clear();AudioOutput.Items.Add(new OutputDevice(-1,"Padrão do Windows"));
        try{for(int i=0;i<WaveOut.DeviceCount;i++)AudioOutput.Items.Add(new OutputDevice(i,WaveOut.GetCapabilities(i).ProductName+" ["+(i+1)+"]"));}catch{}
        AudioOutput.SelectedItem=AudioOutput.Items.Cast<OutputDevice>().FirstOrDefault(x=>x.Name==old)??AudioOutput.Items[0];
    }
    private string VoiceOptionsPath=>System.IO.Path.Combine(System.IO.Path.GetDirectoryName(PreferencesPath)!,"voice-v077.json");
    private sealed record VoiceOptions(int Engine,string? Output,int Style,int Silence);
    private void LoadVoiceOptions(){try{if(!System.IO.File.Exists(VoiceOptionsPath))return;var p=System.Text.Json.JsonSerializer.Deserialize<VoiceOptions>(System.IO.File.ReadAllText(VoiceOptionsPath));if(p==null)return;VoiceEngineChoice.SelectedIndex=Math.Clamp(p.Engine,0,2);VoiceStyle.SelectedIndex=Math.Clamp(p.Style,0,2);VoiceSilence.SelectedIndex=Math.Clamp(p.Silence,0,2);AudioOutput.SelectedItem=AudioOutput.Items.Cast<OutputDevice>().FirstOrDefault(x=>x.Name==p.Output)??AudioOutput.Items[0];}catch{}}
    private void SaveVoiceOptions(){try{System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(VoiceOptionsPath)!);NovaPreferenceFile.WriteAllText(VoiceOptionsPath,System.Text.Json.JsonSerializer.Serialize(new VoiceOptions(VoiceEngineChoice.SelectedIndex,(AudioOutput.SelectedItem as OutputDevice)?.Name,VoiceStyle.SelectedIndex,VoiceSilence.SelectedIndex)));}catch{}}
    private void StopVoiceEngine(){
        voiceGeneration++;conversationInput?.EndPlayback();StopVoiceInterrupt();voiceJob?.Cancel();voiceJob=null;try{voiceOutput?.Stop();}catch{}
        awaitingSpeech=false;activePrompt=null;proactiveSpeaking=false;voiceEnded=Environment.TickCount64;
        Mouth.Visibility=Visibility.Collapsed;
    }
    private void InterruptVoice(object sender,RoutedEventArgs e){StopVoiceEngine();Status.Text="Fala interrompida";if(conversation)resumeTimer.Start();}
    private async Task SpeakVoice(string text,bool proactive=false,bool force=false,bool test=false){
        if(closed||(!force&&Voice.IsChecked!=true))return;
        text=ConversationCore.Speech(text);if((conversation||localFreeTalk)&&text.Length>650)text=text[..650]+"…";if(text.Length>1800)text=text[..1800]+"…";if(string.IsNullOrWhiteSpace(text)){if(conversation)resumeTimer.Start();return;}
        StopVoiceEngine();var generation=voiceGeneration;using var cts=new CancellationTokenSource(TimeSpan.FromMinutes(3));voiceJob=cts;
        conversationInput?.BeginPlayback(text);
        awaitingSpeech=true;proactiveSpeaking=proactive;Status.Text=AssistantName+" • preparando voz";
        var culture=SpeechLanguage;var neural=VoiceEngineChoice.SelectedIndex==1;var voxtral=VoiceEngineChoice.SelectedIndex==2;var selected=VoiceChoice.SelectedItem as string;
        var rate=(int)VoiceRate.Value;var volume=(float)(VoiceVolume.Value/100);var output=(AudioOutput.SelectedItem as OutputDevice)?.Number??-1;
        var style=VoiceStyle.SelectedIndex;var pack=VoicePack;
        try{
            _=StartVoiceInterrupt();if(cts.IsCancellationRequested||generation!=voiceGeneration||closed)return;
            byte[] wav;
            if(voxtral){
                if(!VoxtralAvailable){Status.Text="Voxtral precisa de internet e chave Mistral.";if(test)MessageBox.Show(this,"Ative a conexão online e configure uma chave Mistral válida, ou selecione Piper para voz offline.","NOVA • teste de voz",MessageBoxButton.OK,MessageBoxImage.Information);return;}
                if(!AuthorizeVoxtral("Enviar texto da resposta à Mistral para sintetizar voz",this)||!ReserveVoxtralRequest()){Status.Text="Voz Voxtral não autorizada ou limite atingido.";if(test)MessageBox.Show(this,"Envio não autorizado ou limite de chamadas atingido.","NOVA • teste de voz");return;}
                wav=await GenerateVoxtralSpeech(text,cts.Token);
            }else if(neural&&culture.StartsWith("pt",StringComparison.OrdinalIgnoreCase)){
                try{await PiperPlayback.PlayAsync(text,pack,rate,style,output,volume,
                    level=>SetAvatarAudio(level,generation),(player,elapsed)=>{
                        voiceOutput=player;
                        Status.Text=AssistantName+" • falando";
                        VoiceLatency.Text="Primeiro áudio em "+elapsed+" ms (motor neural, sem tempo da IA).";
                    },cts.Token);return;}
                catch(OperationCanceledException){throw;}
                catch(PartialVoiceException){if(!closed&&generation==voiceGeneration){Add("Sistema","A fala neural foi interrompida por uma falha de áudio. A resposta está no chat.");if(test)MessageBox.Show(this,"Piper iniciou a fala, mas houve falha na reprodução. Confira a saída de áudio.","NOVA • teste de voz");}return;}
                catch{if(!NovaVoiceRules.AllowPiperFallback(test,closed,cts.IsCancellationRequested)){if(closed||cts.IsCancellationRequested)return;MessageBox.Show(this,"Piper falhou. Extraia todo o ZIP para uma pasta permanente, confirme o pacote de voz e a saída de áudio. Nenhum fallback foi usado neste teste.","NOVA • teste de voz");return;}Status.Text="Voz neural indisponível; usando Windows.";wav=await Task.Run(()=>SystemVoiceWave(text,culture,selected,rate,style),cts.Token);}
            }else{
                if(neural){if(test){MessageBox.Show(this,"O pacote Piper incluído é português. Selecione Português na conversa ou use outra voz para este idioma.","NOVA • teste de voz");return;}Add("Sistema","O pacote neural inicial é português; usando voz do Windows para este idioma.");}
                wav=await Task.Run(()=>SystemVoiceWave(text,culture,selected,rate,style),cts.Token);
            }
            if(closed||cts.IsCancellationRequested||generation!=voiceGeneration)return;
            using var stream=new System.IO.MemoryStream(wav,false);using var reader=new WaveFileReader(stream);using var player=new WaveOutEvent{DeviceNumber=output,DesiredLatency=100};
            var finished=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            player.PlaybackStopped+=(_,e)=>{if(e.Exception!=null)finished.TrySetException(e.Exception);else finished.TrySetResult(true);};
            player.Init(new AvatarMeterProvider(reader,level=>SetAvatarAudio(level,generation)));player.Volume=volume;voiceOutput=player;Status.Text=AssistantName+" • falando";player.Play();
            using var registration=cts.Token.Register(()=>finished.TrySetCanceled(cts.Token));
            try{await finished.Task;}finally{try{player.Stop();}catch{}if(ReferenceEquals(voiceOutput,player))voiceOutput=null;}
        }catch(OperationCanceledException){}
        catch(Exception ex){if(!closed&&generation==voiceGeneration){Add("Sistema","Voz ou saída de áudio indisponível. A resposta continua no chat.");if(test){var reason=ex is System.Net.Http.HttpRequestException h&&h.StatusCode.HasValue?"HTTP "+(int)h.StatusCode.Value+" — confira a chave, o plano e os limites da Mistral.": "Confira o motor selecionado, a conexão, a voz instalada e a saída de áudio.";MessageBox.Show(this,reason,"NOVA • falha no teste de voz",MessageBoxButton.OK,MessageBoxImage.Warning);}}}
        finally{if(generation==voiceGeneration){conversationInput?.EndPlayback();StopVoiceInterrupt();voiceOutput=null;voiceJob=null;awaitingSpeech=false;proactiveSpeaking=false;voiceEnded=Environment.TickCount64;Mouth.Visibility=Visibility.Collapsed;if(!closed){UpdateConnectionStatus();if(conversation)resumeTimer.Start();}}}
    }
    private static byte[] SystemVoiceWave(string text,string culture,string? preferred,int rate,int style){
        using var synth=new SpeechSynthesizer();using var stream=new System.IO.MemoryStream();
        var lang=CultureInfo.GetCultureInfo(culture).TwoLetterISOLanguageName;
        var choices=synth.GetInstalledVoices().Where(v=>v.Enabled&&v.VoiceInfo.Culture.TwoLetterISOLanguageName==lang).ToList();
        var voice=choices.FirstOrDefault(v=>v.VoiceInfo.Name==preferred)??choices.FirstOrDefault()??throw new InvalidOperationException("Sem voz instalada");
        synth.SelectVoice(voice.VoiceInfo.Name);synth.Rate=Math.Clamp(rate+(style==1?-1:style==2?1:0),-10,10);synth.Volume=100;synth.SetOutputToWaveStream(stream);synth.Speak(text);synth.SetOutputToNull();return stream.ToArray();
    }
    private void CheckVoicePack(object sender,RoutedEventArgs e){
        var model=System.IO.Path.Combine(VoicePack,"pt_BR-faber-medium.onnx");
        var neural=System.IO.File.Exists(System.IO.Path.Combine(VoicePack,"piper","piper.exe"))&&System.IO.File.Exists(model)&&System.IO.File.Exists(model+".json");
        var wakeRoot=System.IO.Path.Combine(VoicePack,"vosk-model-small-pt-0.3");
        var wake=HasLocalRecognition;
        if(neural&&!System.IO.File.Exists(VoiceOptionsPath))VoiceEngineChoice.SelectedIndex=1;
        VoicePackStatus.Text="Piper: "+(neural?"arquivos encontrados":"ausente")+" • Vosk: "+(wake?"modelo encontrado":"ausente")+". "+(neural&&wake?"Teste a voz para confirmar.":"Baixe o artefato Windows COMPLETO e extraia todo o ZIP.")+"\nPasta verificada: "+VoicePack;
    }
    private async void TestUnifiedVoice(object sender,RoutedEventArgs e){
        if(busy||listening)return;
        var lang=CultureInfo.GetCultureInfo(SpeechLanguage).TwoLetterISOLanguageName;
        await SpeakVoice(lang switch{"pt"=>"Olá! Sou "+AssistantName+". Esta é uma demonstração da minha voz.","en"=>"Hello! This is my voice.","zh"=>"你好，这是我的声音。","es"=>"Hola, esta es mi voz.","ja"=>"こんにちは、私の声です。","ko"=>"안녕하세요. 제 목소리입니다.","fr"=>"Bonjour ! Voici ma voix.","de"=>"Hallo! Das ist meine Stimme.","ru"=>"Привет! Это мой голос.","it"=>"Ciao! Questa è la mia voce.",_=>AssistantName},force:true,test:true);
    }
}