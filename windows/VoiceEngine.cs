using System.Windows;
using System.Speech.Synthesis;
using System.Globalization;
using System.Diagnostics;
using System.Text;
using NAudio.Wave;
namespace NovaCompanion;
public partial class MainWindow {
    private CancellationTokenSource? voiceJob;
    private string? lastSpokenRikoText;
    private WaveOut? voiceOutput;
    private bool proactiveSpeaking;
    private long voiceEnded;
    private long voiceGeneration;
    private string VoicePack=>System.IO.Path.Combine(AppContext.BaseDirectory,"voice-pack");
    private sealed record OutputDevice(int Number,string Name){public override string ToString()=>Name;}
    private bool RikoVoiceOnly=>System.IO.File.Exists(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(PreferencesPath)!,"riko-voice-only.txt"));
    private void InitVoiceEngine(){
        RefreshOutputs(this,new RoutedEventArgs());
        LoadVoiceOptions();
        CheckVoicePack(this,new RoutedEventArgs());
        if(!RikoVoiceOnly)return;
        VoiceEngineChoice.SelectedIndex=3;
        foreach(var item in VoiceEngineChoice.Items.OfType<System.Windows.Controls.ComboBoxItem>().Take(3))item.Visibility=Visibility.Collapsed;
        VoiceEngineChoice.IsEnabled=false;
        WindowsVoiceLabel.Visibility=Visibility.Collapsed;
        VoiceChoice.Visibility=Visibility.Collapsed;
        ConfigureVoxtralButton.Visibility=Visibility.Collapsed;
    }
    private void RefreshOutputs(object sender,RoutedEventArgs e){
        if(awaitingSpeech)return;
        var old=(AudioOutput.SelectedItem as OutputDevice)?.Name;
        AudioOutput.Items.Clear();AudioOutput.Items.Add(new OutputDevice(-1,"Padrão do Windows"));
        try{for(int i=0;i<WaveOut.DeviceCount;i++)AudioOutput.Items.Add(new OutputDevice(i,WaveOut.GetCapabilities(i).ProductName+" ["+(i+1)+"]"));}catch{}
        AudioOutput.SelectedItem=AudioOutput.Items.Cast<OutputDevice>().FirstOrDefault(x=>x.Name==old)??AudioOutput.Items[0];
    }
    private string VoiceOptionsPath=>System.IO.Path.Combine(System.IO.Path.GetDirectoryName(PreferencesPath)!,"voice-v077.json");
    private sealed record VoiceOptions(int Engine,string? Output,int Style,int Silence);
    private void LoadVoiceOptions(){try{if(!System.IO.File.Exists(VoiceOptionsPath))return;var p=System.Text.Json.JsonSerializer.Deserialize<VoiceOptions>(System.IO.File.ReadAllText(VoiceOptionsPath));if(p==null)return;VoiceEngineChoice.SelectedIndex=Math.Clamp(p.Engine,0,3);VoiceStyle.SelectedIndex=Math.Clamp(p.Style,0,2);VoiceSilence.SelectedIndex=Math.Clamp(p.Silence,0,2);AudioOutput.SelectedItem=AudioOutput.Items.Cast<OutputDevice>().FirstOrDefault(x=>x.Name==p.Output)??AudioOutput.Items[0];}catch{}}
    private void SaveVoiceOptions(){try{System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(VoiceOptionsPath)!);NovaPreferenceFile.WriteAllText(VoiceOptionsPath,System.Text.Json.JsonSerializer.Serialize(new VoiceOptions(RikoVoiceOnly?3:VoiceEngineChoice.SelectedIndex,(AudioOutput.SelectedItem as OutputDevice)?.Name,VoiceStyle.SelectedIndex,VoiceSilence.SelectedIndex)));}catch{}}
    private void StopVoiceEngine(){
        voiceGeneration++;StopVoiceInterrupt();voiceJob?.Cancel();voiceJob=null;try{voiceOutput?.Stop();}catch{}
        awaitingSpeech=false;activePrompt=null;proactiveSpeaking=false;voiceEnded=Environment.TickCount64;
        Mouth.Visibility=Visibility.Collapsed;
        CloseAvatarMouth();
    }
    private void InterruptVoice(object sender,RoutedEventArgs e){StopVoiceEngine();Status.Text="Fala interrompida";if(conversation)resumeTimer.Start();}
    private async Task SpeakVoice(string text,bool proactive=false,bool force=false,bool test=false,TimeSpan? duration=null){
        if(closed||(!force&&Voice.IsChecked!=true))return;
        text=SpokenText(NovaInteractionRules.CleanSpeechFormatting(NovaInteractionRules.StripProviderHeaders(text,AiProviders.Select(p=>p.Name))));if(duration==null&&(conversation||localFreeTalk)&&text.Length>650)text=text[..650]+"…";if(text.Length>1800)text=text[..1800]+"…";if(string.IsNullOrWhiteSpace(text)){if(conversation)resumeTimer.Start();return;}
        StopVoiceEngine();var generation=voiceGeneration;using var cts=new CancellationTokenSource(TimeSpan.FromMinutes(3));voiceJob=cts;
        awaitingSpeech=true;proactiveSpeaking=proactive;Status.Text=AssistantName+" • preparando voz";
        var culture=SpeechLanguage;var neural=VoiceEngineChoice.SelectedIndex==1;var voxtral=VoiceEngineChoice.SelectedIndex==2;var fish=RikoVoiceOnly||VoiceEngineChoice.SelectedIndex==3;var selected=VoiceChoice.SelectedItem as string;
        var rate=(int)VoiceRate.Value;var volume=(float)(VoiceVolume.Value/100);var output=(AudioOutput.SelectedItem as OutputDevice)?.Number??-1;
        var style=VoiceStyle.SelectedIndex;var pack=VoicePack;
        try{
            _=StartVoiceInterrupt();if(cts.IsCancellationRequested||generation!=voiceGeneration||closed)return;
            byte[] wav;
            if(fish){
                var key=FishVoiceKey();
                if(Online.IsChecked!=true||string.IsNullOrWhiteSpace(key)){
                    Status.Text="Riko via Fish Audio precisa do modo online e de uma chave nas configurações de voz.";
                    if(test)MessageBox.Show(this,Status.Text,"NOVA • Fish Audio");
                    return;
                }
                if(!AuthorizeFishVoice())return;
                wav=await GenerateFishSpeech(text,key,cts.Token);
            }else if(voxtral){
                if(!VoxtralAvailable){Status.Text="Voxtral precisa de internet e chave Mistral.";if(test)MessageBox.Show(this,"Ative a conexão online e configure uma chave Mistral válida, ou selecione Piper para voz offline.","NOVA • teste de voz",MessageBoxButton.OK,MessageBoxImage.Information);return;}
                if(!AuthorizeVoxtral("Enviar texto da resposta à Mistral para sintetizar voz",this)||!ReserveVoxtralRequest()){Status.Text="Voz Voxtral não autorizada ou limite atingido.";if(test)MessageBox.Show(this,"Envio não autorizado ou limite de chamadas atingido.","NOVA • teste de voz");return;}
                wav=await GenerateVoxtralSpeech(text,cts.Token);
            }else if(neural&&culture.StartsWith("pt",StringComparison.OrdinalIgnoreCase)){
                try{await PlayPiper(text,pack,rate,style,output,volume,generation,cts.Token);return;}
                catch(OperationCanceledException){throw;}
                catch(PartialVoiceException){if(!closed&&generation==voiceGeneration){Add("Sistema","A fala neural foi interrompida por uma falha de áudio. A resposta está no chat.");if(test)MessageBox.Show(this,"Piper iniciou a fala, mas houve falha na reprodução. Confira a saída de áudio.","NOVA • teste de voz");}return;}
                catch{if(!NovaVoiceRules.AllowPiperFallback(test,closed,cts.IsCancellationRequested)){if(closed||cts.IsCancellationRequested)return;MessageBox.Show(this,"Piper falhou. Extraia todo o ZIP para uma pasta permanente, confirme o pacote de voz e a saída de áudio. Nenhum fallback foi usado neste teste.","NOVA • teste de voz");return;}Status.Text="Voz neural indisponível; usando Windows.";wav=await Task.Run(()=>SystemVoiceWave(text,culture,selected,rate,style),cts.Token);}
            }else{
                if(neural){if(test){MessageBox.Show(this,"O pacote Piper incluído é português. Selecione Português na conversa ou use outra voz para este idioma.","NOVA • teste de voz");return;}Add("Sistema","O pacote neural inicial é português; usando voz do Windows para este idioma.");}
                wav=await Task.Run(()=>SystemVoiceWave(text,culture,selected,rate,style),cts.Token);
            }
            if(closed||cts.IsCancellationRequested||generation!=voiceGeneration)return;
            bool firstClip=true;
            do{
                cts.Token.ThrowIfCancellationRequested();
                using var stream=new System.IO.MemoryStream(wav,false);
                using WaveStream reader=fish?new Mp3FileReader(stream):new WaveFileReader(stream);
                using var player=new WaveOut{DeviceNumber=output,BufferMilliseconds=50,NumberOfBuffers=2};
                var finished=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                player.PlaybackStopped+=(_,e)=>{if(e.Exception!=null)finished.TrySetException(e.Exception);else finished.TrySetResult(true);};
                player.Init(new AvatarMeterProvider(reader,level=>SetAvatarAudio(level,generation)));
                player.Volume=volume;
                voiceOutput=player;
                using var registration=cts.Token.Register(()=>finished.TrySetCanceled(cts.Token));
                try{
                    player.Play();
                    if(firstClip){
                        if(fish&&!test&&!proactive)lastSpokenRikoText=text;
                        if(duration is TimeSpan requested)cts.CancelAfter(requested);
                        Status.Text=AssistantName+" • falando";
                        firstClip=false;
                    }
                    await finished.Task;
                }finally{
                    try{player.Stop();}catch{}
                    if(ReferenceEquals(voiceOutput,player))voiceOutput=null;
                }
            }while(duration.HasValue&&generation==voiceGeneration&&!closed);
        }catch(OperationCanceledException){}
        catch(Exception ex){if(!closed&&generation==voiceGeneration){Add("Sistema","Voz ou saída de áudio indisponível. A resposta continua no chat.");if(test){var reason=ex is System.Net.Http.HttpRequestException h&&h.StatusCode.HasValue?"HTTP "+(int)h.StatusCode.Value+" — confira a chave e os limites de "+(fish?"Fish Audio.":"Mistral."): "Confira o motor selecionado, a conexão, a voz instalada e a saída de áudio.";MessageBox.Show(this,reason,"NOVA • falha no teste de voz",MessageBoxButton.OK,MessageBoxImage.Warning);}}}
        finally{if(generation==voiceGeneration){StopVoiceInterrupt();voiceJob=null;awaitingSpeech=false;proactiveSpeaking=false;voiceEnded=Environment.TickCount64;Mouth.Visibility=Visibility.Collapsed;CloseAvatarMouth();if(!closed){UpdateConnectionStatus();if(conversation)resumeTimer.Start();}}}
    }
    private static byte[] SystemVoiceWave(string text,string culture,string? preferred,int rate,int style){
        using var synth=new SpeechSynthesizer();using var stream=new System.IO.MemoryStream();
        var lang=CultureInfo.GetCultureInfo(culture).TwoLetterISOLanguageName;
        var choices=synth.GetInstalledVoices().Where(v=>v.Enabled&&v.VoiceInfo.Culture.TwoLetterISOLanguageName==lang).ToList();
        var voice=choices.FirstOrDefault(v=>v.VoiceInfo.Name==preferred)??choices.FirstOrDefault()??throw new InvalidOperationException("Sem voz instalada");
        synth.SelectVoice(voice.VoiceInfo.Name);synth.Rate=Math.Clamp(rate+(style==1?-1:style==2?1:0),-10,10);synth.Volume=100;synth.SetOutputToWaveStream(stream);synth.Speak(text);synth.SetOutputToNull();return stream.ToArray();
    }
    private sealed class PartialVoiceException:Exception{}
    private async Task PlayPiper(string text,string pack,int rate,int style,int output,float volume,long generation,CancellationToken token){
        var exe=System.IO.Path.Combine(pack,"piper","piper.exe");var model=System.IO.Path.Combine(pack,"pt_BR-faber-medium.onnx");
        if(!System.IO.File.Exists(exe)||!System.IO.File.Exists(model)||!System.IO.File.Exists(model+".json"))throw new System.IO.FileNotFoundException();
        using var config=System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(model+".json"));
        int sampleRate=config.RootElement.GetProperty("audio").GetProperty("sample_rate").GetInt32();
        if(sampleRate<8000||sampleRate>48000)throw new InvalidOperationException("Formato inválido");
        var psi=new ProcessStartInfo(exe){WorkingDirectory=System.IO.Path.GetDirectoryName(exe)!,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardInputEncoding=new UTF8Encoding(false)};
        foreach(var arg in new[]{"--model",model,"--output_raw","--length_scale",Math.Clamp(1.0-rate*.075+(style==1?.12:style==2?-.10:0),.6,1.6).ToString(CultureInfo.InvariantCulture),"--sentence_silence",style==1?"0.35":style==2?"0.12":"0.2"})psi.ArgumentList.Add(arg);
        using var process=Process.Start(psi)??throw new InvalidOperationException();
        using var reg=token.Register(()=>{try{if(!process.HasExited)process.Kill(true);}catch{}});
        var errors=process.StandardError.ReadToEndAsync();
        var provider=new BufferedWaveProvider(new WaveFormat(sampleRate,16,1),TimeSpan.FromSeconds(4)){ReadFully=true};
        using var player=new WaveOut{DeviceNumber=output,BufferMilliseconds=50,NumberOfBuffers=2};
        bool started=false;var clock=Stopwatch.StartNew();
        try{
            player.Init(new AvatarMeterProvider(provider,level=>SetAvatarAudio(level,generation)));player.Volume=volume;
            await process.StandardInput.WriteLineAsync(text.Replace("\r"," ").Replace("\n"," "));process.StandardInput.Close();
            var bytes=new byte[8194];int carry=0;
            void StartPlayback(){
                if(started)return;token.ThrowIfCancellationRequested();if(closed||generation!=voiceGeneration)throw new OperationCanceledException();
                voiceOutput=player;player.Play();started=true;Status.Text=AssistantName+" • falando";
                VoiceLatency.Text="Primeiro áudio em "+clock.ElapsedMilliseconds+" ms (motor neural, sem tempo da IA).";
            }
            while(true){
                int n=await process.StandardOutput.BaseStream.ReadAsync(bytes.AsMemory(carry,8192),token);
                if(n==0)break;
                n+=carry;int aligned=n&~1;
                while(provider.BufferLength-provider.BufferedBytes<aligned){
                    token.ThrowIfCancellationRequested();if(started&&player.PlaybackState!=PlaybackState.Playing)throw new PartialVoiceException();
                    await Task.Delay(20,token);
                }
                if(aligned>0)provider.AddSamples(bytes,0,aligned);
                carry=n-aligned;if(carry>0)bytes[0]=bytes[aligned];
                if(!started&&provider.BufferedDuration.TotalMilliseconds>=150)StartPlayback();
            }
            await process.WaitForExitAsync(token);await errors;
            if(process.ExitCode!=0||(!started&&provider.BufferedBytes==0))throw new InvalidOperationException("Piper sem áudio");
            if(!started)StartPlayback();
            while(provider.BufferedBytes>0){token.ThrowIfCancellationRequested();if(player.PlaybackState!=PlaybackState.Playing)throw new PartialVoiceException();await Task.Delay(40,token);}
            await Task.Delay(200,token);
        }catch(OperationCanceledException){throw;}
        catch when(started){throw new PartialVoiceException();}
        finally{try{player.Stop();}catch{}if(ReferenceEquals(voiceOutput,player))voiceOutput=null;try{if(!process.HasExited)process.Kill(true);}catch{}provider.ClearBuffer();}
    }
    private void CheckVoicePack(object sender,RoutedEventArgs e){
        var model=System.IO.Path.Combine(VoicePack,"pt_BR-faber-medium.onnx");
        var neural=System.IO.File.Exists(System.IO.Path.Combine(VoicePack,"piper","piper.exe"))&&System.IO.File.Exists(model)&&System.IO.File.Exists(model+".json");
        var wakeRoot=System.IO.Path.Combine(VoicePack,"vosk-model-small-pt-0.3");
        var wake=HasLocalRecognition;
        if(neural&&!RikoVoiceOnly&&!System.IO.File.Exists(VoiceOptionsPath))VoiceEngineChoice.SelectedIndex=1;
        VoicePackStatus.Text="Piper: "+(neural?"arquivos encontrados":"ausente")+" • Vosk: "+(wake?"modelo encontrado":"ausente")+". "+(neural&&wake?"Teste a voz para confirmar.":"Baixe o artefato Windows COMPLETO e extraia todo o ZIP.")+"\nPasta verificada: "+VoicePack;
    }
    private async void TestUnifiedVoice(object sender,RoutedEventArgs e){
        if(busy||listening)return;
        var lang=CultureInfo.GetCultureInfo(SpeechLanguage).TwoLetterISOLanguageName;
        await SpeakVoice(lang switch{"pt"=>"Olá! Sou "+AssistantName+". Esta é uma demonstração da minha voz.","en"=>"Hello! This is my voice.","zh"=>"你好，这是我的声音。","es"=>"Hola, esta es mi voz.","ja"=>"こんにちは、私の声です。","ko"=>"안녕하세요. 제 목소리입니다.","fr"=>"Bonjour ! Voici ma voix.","de"=>"Hallo! Das ist meine Stimme.","ru"=>"Привет! Это мой голос.","it"=>"Ciao! Questa è la mia voce.",_=>AssistantName},force:true,test:true);
    }
}