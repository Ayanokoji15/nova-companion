using System.Windows;
using System.Windows.Input;
using System.Speech.Synthesis;
using System.Speech.Recognition;
using System.Windows.Documents;
using System.Security.Cryptography;
using System.Text;
using System.Diagnostics;
using System.Globalization;
namespace NovaCompanion;
public partial class MainWindow : Window
{
    private SpeechSynthesizer? speech;
    private bool busy;
    private SpeechRecognitionEngine? recognizer;
    private bool listening;
    private NAudio.Wave.WaveInEvent? recorder;
    private System.IO.MemoryStream? audioStream;
    private NAudio.Wave.WaveFileWriter? audioWriter;
    private readonly System.Windows.Threading.DispatcherTimer recordTimer=new(){Interval=TimeSpan.FromSeconds(120)};
    private string audioKey="";
    private bool voxtralSession,voxtralCapture,voxtralRealtimeSession;
    private VoxtralRealtimeTurn? realtimeTurn;
    private string audioLanguage="auto";
    private bool discardAudio;
    private bool conversation;
    private bool wakePending;
    private string wakeWord="Nova";
    private bool awaitingSpeech;
    private System.Speech.Synthesis.Prompt? activePrompt;
    private readonly System.Windows.Threading.DispatcherTimer resumeTimer=new(){Interval=TimeSpan.FromMilliseconds(450)};
    private bool heardSpeech;
    private int consecutiveVoiceFrames;
    private double noiseFloor=90;
    private CancellationTokenSource? transcriptionCancel;
    private int audioGeneration;
    private long lastSound;
    private long startedAt;
    private bool finishing;
    private readonly System.Windows.Threading.DispatcherTimer silenceTimer=new(){Interval=TimeSpan.FromMilliseconds(80)};
    private void EndConversation(object sender,RoutedEventArgs e){voxtralSession=false;voxtralRealtimeSession=false;realtimeTurn?.Cancel();voiceMicMuted=false;resumeVoiceAfterCancel=false;bool voiceActive=conversation||localFreeTalk||localLoading;if(voiceActive&&busy){webCancelGeneration++;CancelAiTransport();CancelAccountRequests();CancelPublicSearch();}audioGeneration++;transcriptionCancel?.Cancel();StopLocalWake();StopVoiceEngine();visionCancel?.Cancel();conversation=false;wakePending=false;awaitingSpeech=false;activePrompt=null;resumeTimer.Stop();discardAudio=true;if(recorder!=null)StopRecording();else if(listening)try{recognizer?.RecognizeAsyncCancel();}catch{}StopVoice(sender,e);Status.Text="Conversa por voz encerrada";UpdateVoiceSessionUi();}
    private void ResumeConversation(){resumeTimer.Stop();if(!conversation||closed||HandsFree.IsChecked!=true||Online.IsChecked!=true||CloudSpeech.IsChecked!=true){conversation=false;UpdateVoiceSessionUi();return;}if(voiceMicMuted)return;if(busy||listening||awaitingSpeech||recorder!=null){resumeTimer.Start();return;}StartWhisper(true);}
    private async void BeginContinuous(object sender,RoutedEventArgs e){
        if(conversation||localFreeTalk||localLoading){EndConversation(sender,e);return;}
        if(busy||listening||localDictation||closed)return;
        bool local=HasLocalRecognition&&SpeechLanguage.StartsWith("pt",StringComparison.OrdinalIgnoreCase)&&HasVoskNativeLibrary();
        bool online=Online.IsChecked==true&&!string.IsNullOrWhiteSpace(ApiKey.Password);
        if(!local&&!online&&!VoxtralAvailable){MessageBox.Show(this,"Use o pacote Windows COMPLETO com Vosk para conversar em português sem chave, ou conecte uma chave Groq para reconhecimento online.","Nova • preparar voz",MessageBoxButton.OK,MessageBoxImage.Information);ShowSettings(sender,e);SettingsTabs.SelectedItem=MicrophoneTab;return;}
        var mode=ChooseVoiceMode(local,online);
        if(mode==0){await StartLocalWakeCore(true,true);return;}
        if(mode!=1&&mode!=2&&mode!=3)return;
        voxtralSession=mode is 2 or 3;voxtralRealtimeSession=mode==3;
        HandsFree.IsChecked=true;CloudSpeech.IsChecked=true;AutoSendVoice.IsChecked=true;Voice.IsChecked=true;conversation=true;wakePending=false;UpdateVoiceSessionUi();StartWhisper(true);
    }
    private void UpdateVoiceSessionUi(){
        if(VoiceSessionButton==null||VoiceSessionPanel==null)return;
        bool active=conversation||localFreeTalk||(localLoading&&!localDictation);
        VoiceSessionButton.Content=active?"Parar voz":"Conversar por voz";
        VoiceSessionPanel.Visibility=active?Visibility.Visible:Visibility.Collapsed;
        if(active)voiceUiTimer.Start();else{voiceUiTimer.Stop();if(VoiceMicLevel!=null)VoiceMicLevel.Value=0;}
    }

    private void StartWhisper(bool resume=false){if(voiceMicMuted&&conversation)return;StopLocalWake();StopVoiceEngine();
        if(testCapture!=null)StopMicTest();
        if(!resume){voxtralSession=false;voxtralRealtimeSession=false;}
        if(Online.IsChecked!=true||(voxtralSession?!VoxtralAvailable:string.IsNullOrWhiteSpace(ApiKey.Password))){conversation=false;UpdateVoiceSessionUi();MessageBox.Show("Ative a IA online e configure a chave do serviço de transcrição escolhido.");return;}
        if(!resume){if(MessageBox.Show("Gravar até 120 segundos e enviar áudio à Groq apenas para transcrever? O texto ficará no campo de mensagem e não será enviado à IA automaticamente.","NOVA • autorização de ditado",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;conversation=false;wakePending=false;}
        voxtralCapture=voxtralSession;audioKey=voxtralCapture?VoxtralConfig().Key:ApiKey.Password.Trim();audioLanguage=LanguageCode;discardAudio=false;finishing=false;heardSpeech=false;consecutiveVoiceFrames=0;noiseFloor=90;startedAt=lastSound=Environment.TickCount64;audioGeneration++;
        try{
            activePrompt=null;awaitingSpeech=false;speech?.SpeakAsyncCancelAll();
            if(voxtralRealtimeSession){
                if(!voxtralRealtimeApproved||!ReserveVoxtralRequest()){conversation=false;Status.Text="Voxtral Realtime não autorizado ou limite atingido.";UpdateVoiceSessionUi();return;}
                realtimeTurn=new VoxtralRealtimeTurn(audioKey,audioLanguage);
            }
            var liveTurn=realtimeTurn;
            audioStream=new System.IO.MemoryStream();
            var capture=new NAudio.Wave.WaveInEvent{DeviceNumber=SelectedMicrophone,WaveFormat=new NAudio.Wave.WaveFormat(16000,16,1),BufferMilliseconds=100};recorder=capture;
            audioWriter=new NAudio.Wave.WaveFileWriter(new NAudio.Utils.IgnoreDisposeStream(audioStream),recorder.WaveFormat);
            recorder.DataAvailable+=(_,ev)=>{
                if(!ReferenceEquals(recorder,capture)||voiceMicMuted||discardAudio)return;
                if(liveTurn?.Failed==true){Dispatcher.BeginInvoke(new Action(()=>{if(ReferenceEquals(realtimeTurn,liveTurn)&&!finishing)StopRecording();}));return;}
                try{audioWriter?.Write(ev.Buffer,0,ev.BytesRecorded);liveTurn?.Append(ev.Buffer,ev.BytesRecorded);}catch{return;}
                double energy=0;int count=ev.BytesRecorded/2;
                for(int i=0;i+1<ev.BytesRecorded;i+=2){double sample=BitConverter.ToInt16(ev.Buffer,i);energy+=sample*sample;}
                if(count==0)return;double rms=Math.Sqrt(energy/count);System.Threading.Interlocked.Exchange(ref voiceLevel,(int)Math.Min(100,rms/150));
                bool speechStarted=System.Threading.Volatile.Read(ref heardSpeech);
                bool voiced=NovaVoiceRules.IsVoicedFrame(rms,noiseFloor,speechStarted);
                if(!voiced){noiseFloor=noiseFloor*.95+rms*.05;consecutiveVoiceFrames=0;}
                else if(speechStarted||++consecutiveVoiceFrames>=2){
                    System.Threading.Interlocked.Exchange(ref lastSound,Environment.TickCount64);
                    System.Threading.Volatile.Write(ref heardSpeech,true);
                }
            };
            capture.RecordingStopped+=(_,ev)=>Dispatcher.BeginInvoke(new Action(async ()=>{if(ReferenceEquals(recorder,capture))await FinishWhisper(ev.Exception);}));
            recorder.StartRecording();listening=true;Mic.Content=T("Finalizar");Status.Text=wakePending?"Aguardando nome: "+wakeWord:conversation?"Conversa contínua • ouvindo":"Ouvindo • até 120 segundos";recordTimer.Start();silenceTimer.Start();UpdateVoiceSessionUi();
        }catch{conversation=false;discardAudio=true;CleanupAudio();Status.Text="Não consegui acessar o microfone. Confira as permissões do Windows.";UpdateVoiceSessionUi();}
    }
    private void StopRecording(){if(finishing)return;finishing=true;silenceTimer.Stop();recordTimer.Stop();try{recorder?.StopRecording();}catch{discardAudio=true;conversation=false;wakePending=false;CleanupAudio();Status.Text="Falha ao encerrar a gravação. Inicie uma nova conversa por voz.";UpdateVoiceSessionUi();}}
    private void CleanupAudio(){realtimeTurn?.Dispose();realtimeTurn=null;silenceTimer.Stop();recordTimer.Stop();try{audioWriter?.Dispose();}catch{}audioWriter=null;try{recorder?.Dispose();}catch{}recorder=null;audioStream?.Dispose();audioStream=null;audioKey="";listening=false;Mic.Content=T("Microfone");}
    private async Task FinishWhisper(Exception? error){
        if(recorder==null)return;
        recordTimer.Stop();byte[] bytes=Array.Empty<byte>();var key=audioKey;var lang=audioLanguage;bool voxtral=voxtralCapture;using var liveTurn=realtimeTurn;realtimeTurn=null;var cancel=discardAudio||closed||error!=null;
        try{audioWriter?.Dispose();audioWriter=null;if(audioStream!=null)bytes=audioStream.ToArray();}catch{cancel=true;}
        CleanupAudio();if(closed){Array.Clear(bytes);return;}if(liveTurn?.Failed==true&&!discardAudio){Array.Clear(bytes);if(CanResumeVoiceLocally()){await ResumeVoiceLocally("O Voxtral Realtime perdeu a conexão.");return;}conversation=false;wakePending=false;Status.Text="Voxtral Realtime: "+(string.IsNullOrWhiteSpace(liveTurn.Failure)?"Conexão interrompida ou tempo limite.":liveTurn.Failure);MessageBox.Show(this,Status.Text,"NOVA • Voxtral Realtime",MessageBoxButton.OK,MessageBoxImage.Warning);UpdateVoiceSessionUi();return;}if(conversation&&cancel&&discardAudio){Array.Clear(bytes);if(!voiceMicMuted)resumeTimer.Start();else Status.Text="Microfone silenciado";UpdateVoiceSessionUi();return;}if(cancel||bytes.Length<3200||!heardSpeech){Array.Clear(bytes);conversation=false;wakePending=false;Status.Text="Gravação cancelada ou sem fala";UpdateVoiceSessionUi();return;}
        if(Online.IsChecked!=true||CloudSpeech.IsChecked!=true){Array.Clear(bytes);conversation=false;Status.Text="Envio de áudio cancelado";UpdateVoiceSessionUi();return;}
        busy=true;bool submitted=false;int generation=audioGeneration;using var transcribe=new CancellationTokenSource(TimeSpan.FromSeconds(45));transcriptionCancel=transcribe;Status.Text="Transcrevendo sua fala...";
        try{
            string? result;
            if(liveTurn!=null){result=(await liveTurn.Complete(transcribe.Token)).Trim();}
            else{
            if(voxtral&&!ReserveVoxtralRequest()){Status.Text="Limite de chamadas Voxtral atingido.";return;}
            using var req=new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Post,voxtral?VoxtralRules.TranscriptionEndpoint:"https://api.groq.com/openai/v1/audio/transcriptions");
            req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",key);
            using var form=new System.Net.Http.MultipartFormDataContent();
            var file=new System.Net.Http.ByteArrayContent(bytes);file.Headers.ContentType=new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
            form.Add(file,"file","nova.wav");form.Add(new System.Net.Http.StringContent(voxtral?VoxtralRules.TranscriptionModel:"whisper-large-v3-turbo"),"model");if(!voxtral)form.Add(new System.Net.Http.StringContent("json"),"response_format");
            if(lang!="auto")form.Add(new System.Net.Http.StringContent(lang.Split('-')[0]),"language");
            req.Content=form;using var res=await (voxtral?voxtralHttp:http).SendAsync(req,transcribe.Token);if(closed||generation!=audioGeneration)return;
            if(voxtral&&!res.IsSuccessStatusCode&&CanResumeVoiceLocally()){
                submitted=true;
                await ResumeVoiceLocally($"O Voxtral retornou HTTP {(int)res.StatusCode}.");
                return;
            }
            if((int)res.StatusCode==429){Status.Text="Limite da API atingido • use texto ou modo local";return;}
            if(!res.IsSuccessStatusCode){Status.Text=(voxtral?"Voxtral":"Whisper")+" indisponível • HTTP "+(int)res.StatusCode;return;}
            using var json=System.Text.Json.JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            result=json.RootElement.GetProperty("text").GetString()?.Trim();
            }
            if(closed||discardAudio||generation!=audioGeneration)return;
            if(string.IsNullOrWhiteSpace(result)){Status.Text="Não entendi a fala. Pode repetir?";if(conversation){busy=false;submitted=true;resumeTimer.Start();}return;}
            if(conversation&&(NormalizeWake(result).TrimEnd('.','!','?') is "encerrar voz" or "parar conversa")){EndConversation(this,new RoutedEventArgs());return;}
            if(wakePending){
                var match=System.Text.RegularExpressions.Regex.Match(result,@"^\s*(?:ei[ ,]+|olá[ ,]+)?"+System.Text.RegularExpressions.Regex.Escape(wakeWord)+@"(?=$|[\s,.!?;:])",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if(!match.Success){busy=false;submitted=true;resumeTimer.Start();return;}
                wakePending=false;
                var remainder=result[match.Length..].Trim(' ','.',',','!','?',':',';');
                if(remainder.Length==0){
                    Add("Nova","Sim, pode falar.");busy=false;submitted=true;
                    try{if(Voice.IsChecked==true)_=SpeakVoice("Sim, pode falar.");else resumeTimer.Start();}
                    catch{awaitingSpeech=false;activePrompt=null;resumeTimer.Start();}return;
                }
                result=remainder;
            }
            if(conversation){busy=false;submitted=true;Submit(result);}else{AppendDictation(result);Status.Text="Ditado inserido. Revise e envie quando quiser.";}
        }catch(OperationCanceledException){
            if(!closed&&generation==audioGeneration)Status.Text="Transcrição cancelada ou tempo limite.";
        }catch{
            if(liveTurn!=null&&generation==audioGeneration&&CanResumeVoiceLocally()){
                submitted=true;
                await ResumeVoiceLocally("O Voxtral Realtime perdeu a conexão.");
            }else if(!closed){Status.Text=liveTurn!=null?"Voxtral Realtime: "+(string.IsNullOrWhiteSpace(liveTurn.Failure)?"Falha na transcrição.":liveTurn.Failure):"Falha na transcrição • use o modo local ou texto";if(liveTurn!=null)MessageBox.Show(this,Status.Text,"NOVA • Voxtral Realtime",MessageBoxButton.OK,MessageBoxImage.Warning);}}finally{if(ReferenceEquals(transcriptionCancel,transcribe))transcriptionCancel=null;if(!submitted){busy=false;if(conversation&&!closed&&(voiceMicMuted||generation!=audioGeneration&&discardAudio)){if(!voiceMicMuted)resumeTimer.Start();}else if(resumeVoiceAfterCancel&&generation==audioGeneration&&conversation&&!closed){resumeVoiceAfterCancel=false;resumeTimer.Start();}else conversation=false;}resumeVoiceAfterCancel=false;if(!closed)UpdateVoiceSessionUi();Array.Clear(bytes);}
    }
    private bool CanResumeVoiceLocally()=>!closed&&conversation&&!discardAudio&&!voiceMicMuted&&
        SpeechLanguage.StartsWith("pt",StringComparison.OrdinalIgnoreCase)&&HasLocalRecognition&&HasVoskNativeLibrary();

    private async Task ResumeVoiceLocally(string reason){
        busy=false;
        conversation=false;
        wakePending=false;
        voxtralSession=false;
        voxtralRealtimeSession=false;
        resumeTimer.Stop();
        Add("Sistema",reason+" A conversa vai continuar com reconhecimento local. Repita a última frase.");
        await StartLocalWakeCore(true,true);
    }

    private static readonly string PreferencesPath=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NovaCompanion","settings-v051.json");
    private record Preferences(int Personality,int Language,int Effort,bool Voice,double Rate,double Volume,bool Topmost,string? VoiceName);
    private void LoadPreferences(){try{if(!System.IO.File.Exists(PreferencesPath))return;var p=System.Text.Json.JsonSerializer.Deserialize<Preferences>(System.IO.File.ReadAllText(PreferencesPath));if(p==null)return;Personality.SelectedIndex=Math.Clamp(p.Personality,0,Personality.Items.Count-1);LanguageChoice.SelectedIndex=Math.Clamp(p.Language,0,LanguageChoice.Items.Count-1);Intelligence.SelectedIndex=Math.Clamp(p.Effort,0,Intelligence.Items.Count-1);Voice.IsChecked=p.Voice;VoiceRate.Value=p.Rate;VoiceVolume.Value=p.Volume;FloatMode.IsChecked=p.Topmost;if(p.VoiceName!=null&&VoiceChoice.Items.Contains(p.VoiceName))VoiceChoice.SelectedItem=p.VoiceName;}catch{}}
    private void SavePreferences(){try{System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PreferencesPath)!);var p=new Preferences(Personality.SelectedIndex,LanguageChoice.SelectedIndex,Intelligence.SelectedIndex,Voice.IsChecked==true,VoiceRate.Value,VoiceVolume.Value,Topmost,VoiceChoice.SelectedItem as string);NovaPreferenceFile.WriteAllText(PreferencesPath,System.Text.Json.JsonSerializer.Serialize(p));}catch{}}
    private static readonly string KeyPath=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NovaCompanion","groq.dpapi");
    private bool closed;
    private record Message(string role,string content);
    private readonly List<Message> messages = new();
    private static readonly string HistoryPath=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NovaCompanion","history-v03.json");
    private static readonly System.Net.Http.HttpClient http = new(new System.Net.Http.HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(90),MaxResponseContentBufferSize=4_000_000};
    public MainWindow()
    {
        InitializeComponent();
        resumeTimer.Tick+=(_,_)=>ResumeConversation();
        recordTimer.Tick+=(_,_)=>StopRecording();silenceTimer.Tick+=(_,_)=>{var now=Environment.TickCount64;if(System.Threading.Volatile.Read(ref heardSpeech)&&now-System.Threading.Interlocked.Read(ref lastSound)>(VoiceSilence.SelectedIndex==0?1000:VoiceSilence.SelectedIndex==1?1600:2500) )StopRecording();else if(!System.Threading.Volatile.Read(ref heardSpeech)&&now-startedAt>60000&&conversation){discardAudio=true;conversation=false;StopRecording();}};
        try { speech = new SpeechSynthesizer();foreach(var v in speech.GetInstalledVoices().Where(v=>v.Enabled))VoiceChoice.Items.Add(v.VoiceInfo.Name);VoiceChoice.SelectedItem=speech.Voice.Name;speech.SpeakCompleted+=(_,ev)=>Dispatcher.BeginInvoke(new Action(()=>{if(closed||!ReferenceEquals(ev.Prompt,activePrompt))return;activePrompt=null;awaitingSpeech=false;Mouth.Visibility=Visibility.Collapsed;UpdateConnectionStatus();if(conversation)resumeTimer.Start();})); } catch { }
        try{if(System.IO.File.Exists(KeyPath)){var bytes=NovaProtectedStorage.Read(KeyPath,NovaSecurityRules.CredentialLimit);try{ApiKey.Password=Encoding.UTF8.GetString(bytes);}finally{Array.Clear(bytes);}}}catch{Status.Text="Chave salva indisponível";}
        LoadPreferences();LoadName();LoadUiLanguage();InitAudioDevices();InitVoiceSessionUi();InitVision();InitVoiceEngine();InitLocalWake();InitJarvis();LoadConnectionPreferences();InitMultiAi();LoadAutomationPreferences();InitCompanion();InitExperience();
        ResetChatWelcome();
        InitChatSessions();InitNovaRoutines();
    }
    private void Add(string name,string text){
        if(ChatWelcome!=null){ChatWelcome.Visibility=Visibility.Collapsed;Chat.Visibility=Visibility.Visible;}
        var user=name=="Você";var p=new Paragraph{Margin=user?new Thickness(54,0,0,18):new Thickness(0,0,30,18),Padding=new Thickness(16,12,16,12),LineHeight=23};p.SetResourceReference(Block.BackgroundProperty,user?"Nova.Bg.Raised":"Nova.Bg.App");var who=new Run(name){FontSize=12,FontWeight=FontWeights.SemiBold};who.SetResourceReference(TextElement.ForegroundProperty,user?"Nova.Fg.Primary":"Nova.Fg.Muted");p.Inlines.Add(who);p.Inlines.Add(new LineBreak());
        AddReadableText(p,text,name!="Você");if(!user)lastNovaReply=text;
        Chat.Document.Blocks.Add(p);Chat.ScrollToEnd();RecordVoiceStageMessage(name,text);
    }
    private void StoreKey(object sender,RoutedEventArgs e){try{if(string.IsNullOrWhiteSpace(ApiKey.Password))return;System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(KeyPath)!);NovaProtectedStorage.Write(KeyPath,Encoding.UTF8.GetBytes(ApiKey.Password.Trim()));onlineLastFailed=false;chatBlockedUntil=DateTimeOffset.MinValue;UpdateConnectionStatus();}catch{Status.Text="Não foi possível guardar a chave";}RefreshSmartStatus();}
    private void ForgetKey(object sender,RoutedEventArgs e){ApiKey.Clear();try{System.IO.File.Delete(KeyPath);onlineLastFailed=false;UpdateConnectionStatus();}catch{Status.Text="Não foi possível excluir a chave salva";}RefreshSmartStatus();}
    private void FloatChanged(object sender,RoutedEventArgs e){Topmost=FloatMode?.IsChecked==true;}
    private string LanguageCode => (LanguageChoice.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Tag?.ToString()??"pt-BR";
    private string SpeechLanguage => LanguageCode=="auto"?CultureInfo.CurrentUICulture.Name:LanguageCode;
    private string Effort => (Intelligence.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Tag?.ToString()??"medium";
    private async void Listen(object sender,RoutedEventArgs e){
        if(localDictation){FinishLocalDictation();return;}
        if(conversation||localFreeTalk||localLoading){MessageBox.Show(this,"Encerre a conversa por voz antes de iniciar o ditado.","NOVA • ditado");return;}
        if(busy)return;
        if(recorder!=null){StopRecording();return;}
        StopLocalWake();StopVoiceEngine();if(testCapture!=null)StopMicTest();
        if(!listening&&HasLocalRecognition&&SpeechLanguage.StartsWith("pt",StringComparison.OrdinalIgnoreCase)){if(!HasVoskNativeLibrary()){Status.Text="Biblioteca Vosk indisponível. Confira o pacote completo ou use outro modo de ditado.";ShowSettings(this,new RoutedEventArgs());SettingsTabs.SelectedItem=MicrophoneTab;return;}await StartLocalWakeCore(false,true,true);return;}
        if(!listening&&CloudSpeech.IsChecked==true&&Online.IsChecked==true&&!string.IsNullOrWhiteSpace(ApiKey.Password)){StartWhisper();return;}
        try{
            if(listening){recognizer?.RecognizeAsyncStop();return;}
            if(SelectedMicrophone!=-1){MessageBox.Show(this,"O ditado nativo do Windows utiliza somente o dispositivo padrão do sistema. Selecione Dispositivo padrão do Windows nas configurações de áudio do NOVA (ou utilize Vosk/Whisper). Nenhum microfone foi aberto.","NOVA • ditado do Windows",MessageBoxButton.OK,MessageBoxImage.Information);return;}
            if(recognizer!=null&&recognizer.RecognizerInfo.Culture.TwoLetterISOLanguageName!=CultureInfo.GetCultureInfo(SpeechLanguage).TwoLetterISOLanguageName){recognizer.Dispose();recognizer=null;} if(recognizer==null){var culture=CultureInfo.GetCultureInfo(SpeechLanguage);var info=SpeechRecognitionEngine.InstalledRecognizers().FirstOrDefault(x=>x.Culture.Name==culture.Name)??SpeechRecognitionEngine.InstalledRecognizers().FirstOrDefault(x=>x.Culture.TwoLetterISOLanguageName==culture.TwoLetterISOLanguageName);if(info==null){ShowDictationHelp();return;}
            recognizer=new SpeechRecognitionEngine(info);recognizer.LoadGrammar(new DictationGrammar());recognizer.SetInputToDefaultAudioDevice();
            recognizer.SpeechRecognized+=(_,ev)=>Dispatcher.BeginInvoke(new Action(()=>{if(!closed&&listening&&ev.Result.Confidence>=0.45)AppendDictation(ev.Result.Text);}));
            recognizer.RecognizeCompleted+=(_,_)=>Dispatcher.BeginInvoke(new Action(()=>{listening=false;Mic.Content="Microfone";if(!closed)Status.Text="Revise a transcrição e envie";}));}
            speech?.SpeakAsyncCancelAll();listening=true;Mic.Content=T("Parar");Status.Text="Ouvindo • microfone padrão do Windows";recognizer.RecognizeAsync(RecognizeMode.Single);
        }catch{listening=false;Mic.Content="Microfone";ShowDictationHelp();}
    }
    private void AppendDictation(string text){if(closed||string.IsNullOrWhiteSpace(text))return;Input.Text+=(Input.Text.Length>0&&!char.IsWhiteSpace(Input.Text[^1])?" ":"")+text.Trim();Input.CaretIndex=Input.Text.Length;Input.Focus();}
    private void ShowDictationHelp(){Status.Text="Microfone local indisponível";ShowChat(this,new RoutedEventArgs());Input.Focus();MessageBox.Show("O Windows não oferece reconhecimento local para "+SpeechLanguage+". Para ditar, selecione o campo de mensagem e pressione Windows + H. O ditado do Windows pode usar internet. Para instalar idiomas, acesse Configurações > Voz > Idiomas do Windows.","Nova • ajuda de voz",MessageBoxButton.OK,MessageBoxImage.Information);Input.Focus();}
    private void SpeechSettings(object sender,RoutedEventArgs e){try{Process.Start(new ProcessStartInfo("ms-settings:regionlanguage"){UseShellExecute=true});}catch{MessageBox.Show("Abra Configurações do Windows > Hora e idioma > Idioma e região.");}}
    private void StopVoice(object sender,RoutedEventArgs e){StopVoiceEngine();try{speech?.SpeakAsyncCancelAll();}catch{}Mouth.Visibility=Visibility.Collapsed;}
    private void HelpClick(object sender,RoutedEventArgs e){
        ShowChat(sender,e);
        Add(AssistantName,"Você pode conversar comigo, traduzir textos e pesquisar informações. Para começar, use os exemplos acima ou escreva uma pergunta.\n\nProgramar: abra Nova Code e escolha uma pasta de projeto.\nVer minha tela: escolha um monitor e autorize a captura.\nAções no computador: confira cada ação antes de permitir.\nConfigurações > Inteligência: conecte uma IA uma vez. O modo automático tenta alternativas gratuitas.\n\nComandos locais: hora, data, calc 2+3, ajuda. Para voltar ao chat, use Ctrl+1.");
    }
    private void PrefillExample(object sender,RoutedEventArgs e){
        if(busy)return;ShowChat(sender,e);if(sender is System.Windows.Controls.Button button){Input.Text=button.Tag?.ToString()??"";Input.CaretIndex=Input.Text.Length;Input.Focus();}
    }
    private void TranslateClick(object sender,RoutedEventArgs e){Input.Text="Traduza para [idioma]: ";Input.Focus();Input.CaretIndex=Input.Text.Length;}
    private async void TestVoice(object sender,RoutedEventArgs e){if(closed)return;if(busy||conversation||listening||awaitingSpeech){MessageBox.Show(this,"Encerre a conversa por voz ou aguarde a resposta atual antes de testar.","NOVA • teste de voz");return;}try{var culture=CultureInfo.GetCultureInfo(SpeechLanguage);await SpeakVoice(culture.TwoLetterISOLanguageName switch{"pt"=>"Olá! Sou a Nova.","en"=>"Hello! I am Nova.","ko"=>"안녕하세요! 저는 노바입니다.","zh"=>"你好！我是 Nova。","es"=>"¡Hola! Soy Nova.","ja"=>"こんにちは、ノヴァです。","fr"=>"Bonjour ! Je suis Nova.","de"=>"Hallo! Ich bin Nova.","ru"=>"Привет! Я Нова.","it"=>"Ciao! Sono Nova.",_=>"Nova"},force:true,test:true);}catch{MessageBox.Show(this,"Não foi possível iniciar o teste de voz. Confira o idioma e a saída de áudio.","NOVA • teste de voz");}}
    private async void TestConnection(object sender,RoutedEventArgs e){if(busy)return;if(Online.IsChecked!=true||string.IsNullOrWhiteSpace(ApiKey.Password)){MessageBox.Show("Ative a IA online e informe sua chave Groq.");return;}busy=true;Status.Text="Testando conexão...";try{using var req=new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Get,"https://api.groq.com/openai/v1/models");req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",ApiKey.Password.Trim());using var response=await http.SendAsync(req);if(closed)return;if(response.IsSuccessStatusCode){using var doc=System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());var available=doc.RootElement.GetProperty("data").EnumerateArray().Any(x=>x.GetProperty("id").GetString()==(AiIndex==1?"openai/gpt-oss-120b":"openai/gpt-oss-20b"));Status.Text=available?"Chave válida • modelo disponível":"Chave válida • modelo indisponível";}else Status.Text=(int)response.StatusCode switch{401=>"Chave inválida",403=>"Acesso negado",429=>"Limite da API atingido",_=>"Erro de conexão: "+(int)response.StatusCode};}catch{if(!closed)Status.Text="Não foi possível conectar";}finally{busy=false;}}
    private void SaveMemory()=>SnapshotChatSession();
    private void ClearMemory(object sender,RoutedEventArgs e)=>ClearAllChatSessions();
    private void Send(object sender,RoutedEventArgs e){discardAudio=false;Submit();}
    private void InputKey(object sender,KeyEventArgs e){if(e.Key==Key.Enter&&Keyboard.Modifiers!=ModifierKeys.Shift){e.Handled=true;discardAudio=false;Submit();}}
    private async void Submit(string? voiceText=null){
        bool spoken=voiceText!=null;var text=(voiceText??Input.Text).Trim();if(text.Length==0)return;if(busy&&WebIntentRules.IsCancel(text)){CancelChatTurn(this,new RoutedEventArgs());if(!spoken)Input.Clear();return;}if(busy||listening||localDictation)return;lastInteraction=DateTimeOffset.UtcNow;
        if((RikoVoiceOnly||VoiceEngineChoice.SelectedIndex==3)&&Voice.IsChecked==true&&
            (spoken||chatAttachment==null)&&NovaVoiceRules.ReplayDuration(text) is TimeSpan duration){
            if(!spoken)Input.Clear();
            Add("Você",text);
            var previous=lastSpokenRikoText??messages.LastOrDefault(message=>message.role=="assistant")?.content;
            if(string.IsNullOrWhiteSpace(previous)){
                Add("Sistema","Envie algo para a Riko falar primeiro.");
                if(conversation)resumeTimer.Start();
                return;
            }
            Add("Sistema","Repetindo a última fala por "+duration.ToString("g",System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))+". Use Interromper para parar.");
            await SpeakVoice(previous,duration:duration);
            return;
        }
        if(NovaInteractionRules.TryProvider(text,out var target)){var reply=SelectProviderByRequest(target,false);if(reply!=null){if(!spoken)Input.Clear();Add("Você",text);Add(AssistantName,reply);messages.Add(new("user",text));messages.Add(new("assistant",reply));SaveMemory();if(Voice.IsChecked==true)_=SpeakVoice(reply);return;}}
        if(!spoken&&chatAttachment!=null){await SubmitAttachedTurn(text);return;}
        var appCommand=NovaInteractionRules.NormalizeAppOpen(text);var actionText=appCommand??text;var companionRequest=IsCompanionCommand(text);var search=appCommand!=null||companionRequest||IsVisualQuestion(text)?null:WebIntentRules.Search(text);var website=appCommand!=null||companionRequest||search!=null?null:WebsiteIntent(text);var webCommand=website!=null||search!=null;var jarvisRequest=!webCommand&&IsJarvisRequest(actionText);StopVoiceEngine();busy=true;int turnGeneration=webCancelGeneration;int contextCount=messages.Count;SetChatPending(true);if(!spoken)Input.Clear();Add("Você",text);if(!companionRequest&&!jarvisRequest&&!webCommand&&!IsVisualMemoryQuestion(text)&&!IsVisualQuestion(text)&&!IsAppQuestion(text))messages.Add(new("user",text));
        try{
            var memoryQuestion=IsVisualMemoryQuestion(text);var appQuestion=IsAppQuestion(text);var visual=!memoryQuestion&&!appQuestion&&IsVisualQuestion(text);var weather=WeatherPlace(text);var navigation=companionRequest||webCommand?null:NavigateCommand(text);var answer=companionRequest?CompanionCommand(text):website!=null?OpenWebsiteConfirmed(website):search!=null?await HandleWebSearch(search,WebIntentRules.BrowserSearch(text)):navigation??(jarvisRequest?await RunJarvisCommand(actionText):memoryQuestion?AnswerVisualMemory():appQuestion?AnswerAppQuestion():visual?await AskVisionFromChat(text):weather!=null?await WeatherAnswer(weather):IsDollarQuery(text)?await DollarQuote():LocalDialogue(text)??Respond(CleanCommand(actionText)));if(closed)return;
            if(answer.StartsWith("Comando não reconhecido")&&CanUseSelectedChat){
                Status.Text="Consultando IA...";
                try{if(AiIndex<2&&!SmartFallback&&!System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable()){answer="Sem conexão. Posso executar comandos locais; digite ajuda.";Status.Text="Offline • sem conexão";}else if(AiIndex<2&&!SmartFallback&&chatBlockedUntil>DateTimeOffset.UtcNow){answer=ChatFailure();Status.Text="Offline • limite da API atingido";}else{chatError="";answer=await AskMultiAi();if(closed)return;onlineLastFailed=false;UpdateConnectionStatus();}}
                catch(Exception){conversation=false;onlineLastFailed=true;Status.Text=chatBlockedUntil>DateTimeOffset.UtcNow?"Offline • limite da API atingido":"Offline • IA indisponível";if(string.IsNullOrEmpty(chatError))chatError="Falha de rede ou resposta inválida da IA.";answer=ChatFailure();}
            }else if(weather!=null||search!=null)Status.Text="Pesquisa pública • consulta direta";else if(visual)Status.Text="Nova Vision • resposta";else if(!IsDollarQuery(text))UpdateConnectionStatus();
            if(closed)return;if(turnGeneration!=webCancelGeneration){if(messages.Count>contextCount)messages.RemoveRange(contextCount,messages.Count-contextCount);Add(AssistantName,"Consulta interrompida.");return;}Add(AssistantName,answer);if(!companionRequest&&!jarvisRequest&&!webCommand&&!visual&&!memoryQuestion&&!appQuestion)messages.Add(new("assistant",answer));if(messages.Count>100)messages.RemoveRange(0,messages.Count-100);SaveMemory();
            if(Voice.IsChecked==true&&!discardAudio&&!jarvisRequest)_=SpeakVoice(answer);
        }catch(Exception){if(!closed){Add(AssistantName,"Não consegui concluir esse comando. Nenhuma nova ação será tentada automaticamente.");UpdateConnectionStatus();}}finally{busy=false;SetChatPending(false);if(!closed)SaveMemory();if(conversation&&!awaitingSpeech&&!closed)resumeTimer.Start();}
    }
    private async Task<string> AskOnline(string key){
        using var req=new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Post,"https://api.groq.com/openai/v1/chat/completions");
        req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",key.Trim());
        req.Content=System.Net.Http.Json.JsonContent.Create(new {model="openai/gpt-oss-120b",messages=new[]{new Message("system","Você é Nova. Estilo: "+(Personality.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content+". Idioma: "+(LanguageCode=="auto"?"responda no idioma da mensagem mais recente":LanguageCode)+". Em conversas por voz, seja natural, use frases curtas, faça perguntas relevantes quando apropriado, evite listas longas. Adapte a extensão à solicitação, confira cálculos e código, admita incertezas e nunca invente acesso à internet ou ações. Data e horário local do dispositivo: "+DateTimeOffset.Now.ToString("O")+". O aplicativo hospedeiro possui ações locais autorizadas: calculadora, bloco de notas, documentos e downloads, além de consulta PTAX. Não afirme que executou uma ação sem confirmação do aplicativo. Pesquisa geral na web ainda não disponível.")}.Concat(messages.TakeLast(30)).ToArray(),max_completion_tokens=Effort=="high"?8192:Effort=="low"?2048:4096,reasoning_effort=Effort,include_reasoning=false});
        using var response=await http.SendAsync(req);if((int)response.StatusCode==429)throw new InvalidOperationException("Cota ou limite atingido");response.EnsureSuccessStatusCode();
        using var json=System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var choice=json.RootElement.GetProperty("choices")[0];var answer=choice.GetProperty("message").GetProperty("content").GetString();if(string.IsNullOrWhiteSpace(answer))throw new InvalidOperationException("Resposta vazia");return choice.TryGetProperty("finish_reason",out var finish)&&finish.GetString()=="length"?answer+"\n[Resposta interrompida pelo limite de tokens.]":answer;
    }
    private void ShowChat(object sender,RoutedEventArgs e){HideCodePage();VisionPage.Visibility=Visibility.Collapsed;ActionsPage.Visibility=Visibility.Collapsed;SettingsPage.Visibility=Visibility.Collapsed;ChatPage.Visibility=Visibility.Visible;RestoreChatSidebar();}
    private void ShowSettings(object sender,RoutedEventArgs e){HideCodePage();VisionPage.Visibility=Visibility.Collapsed;ActionsPage.Visibility=Visibility.Collapsed;ChatPage.Visibility=Visibility.Collapsed;SettingsPage.Visibility=Visibility.Visible;RestoreChatSidebar();}
    private void ShowActions(object sender,RoutedEventArgs e){HideCodePage();VisionPage.Visibility=Visibility.Collapsed;ChatPage.Visibility=Visibility.Collapsed;SettingsPage.Visibility=Visibility.Collapsed;ActionsPage.Visibility=Visibility.Visible;RestoreChatSidebar();}
    private void QuickAction(object sender,RoutedEventArgs e){if(busy)return;ShowChat(sender,e);Input.Text=(sender as System.Windows.Controls.Button)?.Tag?.ToString()??"";Submit();}
    private static bool IsDollarQuery(string text){
        var t=text.ToLowerInvariant();
        return System.Text.RegularExpressions.Regex.IsMatch(t,@"\b(d[oó]lar|usd)\b")&&System.Text.RegularExpressions.Regex.IsMatch(t,@"\b(valor|cota[cç][aã]o|quanto|pre[cç]o|ptax)\b")&&!System.Text.RegularExpressions.Regex.IsMatch(t,@"\b(amanh[aã]|previs[aã]o|futuro|ontem|hist[oó]rico)\b")&&!System.Text.RegularExpressions.Regex.IsMatch(t,@"\d");
    }
    private async Task<string> DollarQuote(){
        if(Online.IsChecked!=true)return "Ative a IA online para permitir a consulta de dados públicos do Banco Central.";
        Status.Text="Consultando Banco Central...";
        try{
            var today=DateTime.UtcNow.AddHours(-3).Date;
            var from=today.AddDays(-10).ToString("MM-dd-yyyy",CultureInfo.InvariantCulture);
            var to=today.ToString("MM-dd-yyyy",CultureInfo.InvariantCulture);
            var url="https://olinda.bcb.gov.br/olinda/servico/PTAX/versao/v1/odata/CotacaoDolarPeriodo(dataInicial=@dataInicial,dataFinalCotacao=@dataFinalCotacao)?@dataInicial=%27"+from+"%27&@dataFinalCotacao=%27"+to+"%27&$orderby=dataHoraCotacao%20desc&$top=1&$format=json";
            using var cts=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(15));
            using var res=await http.GetAsync(url,cts.Token);res.EnsureSuccessStatusCode();
            using var doc=System.Text.Json.JsonDocument.Parse(await res.Content.ReadAsStringAsync(cts.Token));
            var values=doc.RootElement.GetProperty("value");if(values.GetArrayLength()==0)throw new InvalidOperationException();
            var v=values[0];var rate=v.GetProperty("cotacaoVenda").GetDecimal();var date=v.GetProperty("dataHoraCotacao").GetString();
            Status.Text="Online • Banco Central";
            return "Última cotação oficial PTAX disponível (venda): US$ 1 = R$ "+rate.ToString("F4",CultureInfo.GetCultureInfo("pt-BR"))+". Data do boletim: "+date+". Fonte: Banco Central do Brasil (PTAX). Não é uma cotação de mercado em tempo real. https://dadosabertos.bcb.gov.br/dataset/dolar-americano-usd-todos-os-boletins-diarios";
        }catch{Status.Text="Consulta indisponível";return "Não consegui consultar a PTAX agora. Não vou estimar uma cotação sem dados.";}
    }
    private static string NormalizeAction(string cmd){
        // Only normalize explicit, single requests; all existing permission checks remain.
        if(System.Text.RegularExpressions.Regex.IsMatch(cmd,@"\b(n[aã]o|nunca|sem|como|por que|porque|exemplo|c[oó]digo|script|depois|se|quando)\b"))return cmd;
        var m=System.Text.RegularExpressions.Regex.Match(cmd,@"^(?:(?:de todo jeito|nova|por favor)[, ]+)*(?:(?:voc[eê] )?(?:pode|consegue|poderia|conseguiria) )?(?:abrir|abra|abre)\s+(?:(?:a|o|os|as|meus|minhas|a pasta)\s+)?(calculadora|bloco de notas|documentos|downloads)(?:\s+(?:pra mim|para mim|por favor))*$");
        return m.Success?"abrir "+m.Groups[1].Value:cmd;
    }
    private string Respond(string text)
    {
        var cmd=text.Trim().ToLowerInvariant().TrimEnd('?','!','.');
        cmd=NormalizeAction(cmd);
        if(cmd is "oi" or "ola" or "olá" or "bom dia" or "boa noite" or "boa tarde" or "hello" or "hi" or "hola" or "你好" or "您好" or "안녕하세요" or "こんにちは" or "bonjour" or "hallo" or "привет" or "ciao")return NovaInteractionRules.Greeting(LanguageCode=="auto"?cmd switch{"hello" or "hi"=>"en","hola"=>"es","你好" or "您好"=>"zh","안녕하세요"=>"ko","こんにちは"=>"ja","bonjour"=>"fr","hallo"=>"de","привет"=>"ru","ciao"=>"it",_=>"pt"}:LanguageCode);
        if(cmd is "tudo bem" or "como vai")return "Estou pronta para ajudar! E você?";
        if(cmd=="ajuda")return "Nova JARVIS: abra o menu lateral para autorizar ações, escolher pasta e janela. Comandos: monitorar computador, listar arquivos, criar pasta projeto, abrir site https://www.wikipedia.org, executar tarefa: abrir calculadora; monitorar computador. Comandos básicos: qual é seu nome, mudar seu nome para Jarvis, temperatura em cidade, estado, hora, data, calc 2+3, abrir calculadora, abrir bloco de notas, abrir documentos, abrir downloads, informações do sistema.";
        if(cmd is "hora" or "que horas são" or "que hora é" or "qual é a hora" or "horário")return "Agora são "+DateTime.Now.ToString("HH:mm");
        if(cmd is "data" or "que dia é hoje" or "que dia é esse" or "qual é a data" or "que dia é")return "Hoje é "+DateTime.Now.ToString("dd/MM/yyyy");
        if(cmd.StartsWith("calc "))return Calculate(cmd[5..]);
        if(cmd=="informações do sistema")return $"Windows: {Environment.OSVersion.Version}; arquitetura: {System.Runtime.InteropServices.RuntimeInformation.OSArchitecture}; processadores lógicos: {Environment.ProcessorCount}.";
        var target=cmd switch{"abrir calculadora" or "abra a calculadora"=>"calc.exe","abrir bloco de notas" or "abra o bloco de notas"=>"notepad.exe","abrir documentos" or "abra documentos"=>Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"abrir downloads" or "abra downloads"=>System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"),_=>null};
        if(target!=null){if(jarvisStopped)return "Ações bloqueadas pela parada de emergência. Reautorize em Nova JARVIS.";if(AllowActions.IsChecked!=true){if(MessageBox.Show("Permitir que a Nova abra aplicativos e pastas da lista segura nesta sessão? Cada abertura ainda exigirá confirmação.","Nova • permissões",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return "Permissão recusada. Nenhum aplicativo foi aberto.";AllowActions.IsChecked=true;}if(MessageBox.Show("Autorizar: "+cmd+"?","Nova • ação local",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return "Ação cancelada.";try{Process.Start(new ProcessStartInfo(target){UseShellExecute=true});return "Ação executada.";}catch{return "Não consegui abrir o aplicativo ou pasta.";}}
        return "Comando não reconhecido no modo offline. Digite ajuda.";
    }
    private static string Calculate(string s)
    {
        var m=System.Text.RegularExpressions.Regex.Match(s,@"^\s*(-?\d+(?:[.,]\d+)?)\s*([+\-*/])\s*(-?\d+(?:[.,]\d+)?)\s*$");
        if(!m.Success)return "Use dois números e um operador, por exemplo calc 5*3.";
        if(!double.TryParse(m.Groups[1].Value.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out var a)||!double.TryParse(m.Groups[3].Value.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out var b))return "Número inválido.";
        if(m.Groups[2].Value=="/"&&b==0)return "Não é possível dividir por zero.";
        double r=m.Groups[2].Value switch {"+"=>a+b,"-"=>a-b,"*"=>a*b,_=>a/b};return double.IsFinite(r)?r.ToString(CultureInfo.GetCultureInfo("pt-BR")):"Resultado fora do limite.";
    }
    protected override void OnClosed(EventArgs e){if(!busy)SaveMemory();closed=true;CloseNovaRoutines();voiceStageTimer.Stop();voiceUiTimer.Stop();transcriptionCancel?.Cancel();CancelAiTransport();RemoveAttachmentCore();StopOfflineRuntime();CancelPublicSearch();CancelAccountRequests();CloseExperience();CloseJarvis();StopLocalWake();StopVoiceEngine();SaveVoiceOptions();CloseVision();SaveName();SaveCompanion();SaveAutomationPreferences();SaveConnectionPreferences();SavePreferences();SaveUiLanguage();SaveAudioDevice();StopMicTest();closed=true;conversation=false;resumeTimer.Stop();discardAudio=true;CleanupAudio();recognizer?.Dispose();speech?.Dispose();base.OnClosed(e);}
}