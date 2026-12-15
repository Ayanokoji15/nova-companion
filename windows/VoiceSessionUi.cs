using System.Windows;
using System.Windows.Controls;
using System.Threading;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private int voiceLevel;
    private bool resumeVoiceAfterCancel;
    private readonly System.Windows.Threading.DispatcherTimer voiceUiTimer=new(){Interval=TimeSpan.FromMilliseconds(100)};
    private bool HasLocalRecognition{
        get{
            var path=IO.Path.Combine(VoicePack,"vosk-model-small-pt-0.3");
            return IO.File.Exists(IO.Path.Combine(path,"final.mdl"))||IO.File.Exists(IO.Path.Combine(path,"am","final.mdl"));
        }
    }
    internal static bool HasVoskNativeLibrary(){try{if(!System.Runtime.InteropServices.NativeLibrary.TryLoad("libvosk",typeof(Vosk.Model).Assembly,null,out var handle))return false;System.Runtime.InteropServices.NativeLibrary.Free(handle);return true;}catch{return false;}}
    private void InitVoiceSessionUi(){
        voiceUiTimer.Tick+=(_,_)=>{
            if(closed)return;
            var listeningNow=listening||conversationInput!=null&&!voiceMicMuted&&!awaitingSpeech&&!busy;
            VoiceMicLevel.Value=listeningNow&&!voiceMicMuted?Interlocked.Exchange(ref voiceLevel,0):0;
            if(realtimeTurn is { } live&&!voiceMicMuted&&listeningNow&&!live.Failed)Status.Text=string.IsNullOrWhiteSpace(live.Partial)?live.Stage:"Voxtral • "+live.Partial;
            VoiceSessionHeading.Text=voiceMicMuted?T("Microfone silenciado"):localLoading?T("Preparando reconhecimento..."):awaitingSpeech?AssistantName+" "+T("está falando"):busy?AssistantName+" "+T("está pensando"):listeningNow?AssistantName+" "+T("está ouvindo"):T("Preparando próximo turno");
        };
    }
    private void MeasureVoiceFrame(byte[] data,int count){
        double sum=0;int n=count/2;
        for(int i=0;i+1<count;i+=2){double sample=BitConverter.ToInt16(data,i);sum+=sample*sample;}
        if(n>0)Interlocked.Exchange(ref voiceLevel,(int)Math.Min(100,Math.Sqrt(sum/n)/150));
    }
    private int ChooseVoiceMode(bool local,bool online){
        var w=new Window{Owner=this,Title="Conversar com a Nova",Width=580,Height=650,MinHeight=360,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,Foreground=Foreground};
        var panel=new StackPanel{Margin=new Thickness(20)};
        panel.Children.Add(new TextBlock{Text="Como quer conversar?",FontSize=24,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,12)});
        TextBlock Note(string text)=>new(){Text=text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,10)};
        int mode=-1;
        var offline=new Button{Content=local?"Português • reconhecimento local":!SpeechLanguage.StartsWith("pt",StringComparison.OrdinalIgnoreCase)?"Reconhecimento local • disponível em português":"Reconhecimento local • modelo ou biblioteca ausente",IsEnabled=local,Padding=new Thickness(10)};
        offline.Click+=(_,_)=>{mode=0;w.DialogResult=true;};
        panel.Children.Add(offline);panel.Children.Add(Note("Ao selecionar esta opção, você autoriza a escuta contínua local até pressionar Parar voz. Fale para interromper ou diga pare. O áudio fica no computador; o texto pode ser enviado à IA escolhida. Não exige chave Groq."));
        var cloud=new Button{Content=online?"Reconhecimento online • Whisper":"Reconhecimento online • chave Groq ausente",IsEnabled=online,Padding=new Thickness(10)};
        cloud.Click+=(_,_)=>{
            if(MessageBox.Show(w,"Autorizar envio de áudio de cada turno à Groq para transcrição? A conversa termina quando você pressionar Parar voz.","Nova • áudio online",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            mode=1;w.DialogResult=true;
        };
        panel.Children.Add(cloud);panel.Children.Add(Note("Opção multilíngue. Requer internet e cota da API Groq."));
        var mistral=new Button{Content="Voxtral 3 • reconhecimento online",IsEnabled=VoxtralAvailable,Padding=new Thickness(10)};
        mistral.Click+=(_,_)=>{if(!AuthorizeVoxtral("Enviar áudio de cada turno à Mistral para transcrição",w))return;mode=2;w.DialogResult=true;};
        panel.Children.Add(mistral);panel.Children.Add(Note("Alternativa por turno. Requer chave Mistral e pode gerar cobrança."));
        var live=new Button{Content="Voxtral 3 Realtime • transcrição ao vivo",Padding=new Thickness(10)};
        live.Click+=(_,_)=>{if(!VoxtralAvailable){MessageBox.Show(w,"Ative conexão online e salve uma chave Mistral válida nas configurações de voz. Sem chave o Realtime não funciona.","NOVA • Voxtral Realtime");return;}if(voxtralCalls>=VoxtralRules.MaxCalls){MessageBox.Show(w,"Limite de chamadas desta sessão atingido.","NOVA • Voxtral Realtime");return;}if(!AuthorizeVoxtralRealtime(w))return;mode=3;w.DialogResult=true;};
        panel.Children.Add(live);panel.Children.Add(Note("Transmite áudio enquanto você fala. A Nova responde ao fim do turno. "+(VoxtralAvailable?"Chave configurada; acesso ao modelo ainda precisa ser confirmado.":"Requer conexão online e chave Mistral.")));
        var neural=IO.File.Exists(IO.Path.Combine(VoicePack,"piper","piper.exe"))&&IO.File.Exists(IO.Path.Combine(VoicePack,"pt_BR-faber-medium.onnx"));
        if(neural&&SpeechLanguage.StartsWith("pt",StringComparison.OrdinalIgnoreCase)){
            var prefer=new CheckBox{Content="Usar voz neural Piper",IsChecked=true,Foreground=Foreground,Margin=new Thickness(0,6,0,0)};panel.Children.Add(prefer);
            w.Closed+=(_,_)=>{if(mode>=0&&VoiceEngineChoice.SelectedIndex!=2)VoiceEngineChoice.SelectedIndex=prefer.IsChecked==true?1:0;};
        }
        w.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        return w.ShowDialog()==true?mode:-1;
    }
    private void InterruptVoiceTurn(object sender,RoutedEventArgs e){
        if(!conversation&&!localFreeTalk)return;
        if(busy){webCancelGeneration++;CancelAiTransport();CancelAccountRequests();CancelPublicSearch();if(transcriptionCancel!=null&&conversation)resumeVoiceAfterCancel=true;transcriptionCancel?.Cancel();visionCancel?.Cancel();Status.Text="Interrompendo resposta...";}
        StopVoiceEngine();if(conversation)resumeTimer.Start();UpdateLocalGate();
    }
    private void OpenVoiceSettings(object sender,RoutedEventArgs e){EndConversation(sender,e);ShowSettings(sender,e);SettingsTabs.SelectedItem=MicrophoneTab;}
}
