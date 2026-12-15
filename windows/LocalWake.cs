using System.Windows;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Globalization;
using NAudio.Wave;
namespace NovaCompanion;
public partial class MainWindow {
    private ConversationListener? conversationInput;
    private WaveInEvent? localWakeCapture;
    private Vosk.Model? localModel;
    private Vosk.VoskRecognizer? localRecognizer;
    private readonly object localLock=new();
    private readonly System.Windows.Threading.DispatcherTimer localGateTimer=new(){Interval=TimeSpan.FromMilliseconds(80)};
    private int localMode,previousLocalMode;
    private bool localLoading,localAwake,localFreeTalk,localDictation;
    private long localDeadline;
    private int localGeneration,localPending;
    private void InitLocalWake(){localGateTimer.Tick+=(_,_)=>UpdateLocalGate();}
    private void UpdateLocalGate(){
        if(conversationInput!=null){conversationInput.Pause(voiceMicMuted||testCapture!=null);return;}
        if(localWakeCapture==null)return;
        int mode=localDictation?(testCapture!=null||closed?0:1):voiceMicMuted||listening||testCapture!=null?0:awaitingSpeech?(HeadsetInterrupt.IsChecked==true?2:0):busy||Environment.TickCount64-voiceEnded<650?0:1;
        if(localFreeTalk&&mode==1&&System.Threading.Volatile.Read(ref localMode)!=1)Status.Text="Conversa local • ouvindo";
        System.Threading.Volatile.Write(ref localMode,mode);
        if(localAwake&&Environment.TickCount64>localDeadline){localAwake=false;LocalWakeStatus.Text=localFreeTalk?"Conversa local • ouvindo":"Escuta local • aguardando "+AssistantName;}
    }
    private async void StartLocalWake(object sender,RoutedEventArgs e){if(localDictation){Status.Text="Finalize o ditado primeiro.";return;}await StartLocalWakeCore(false);}
    private async Task StartLocalWakeCore(bool freeTalk,bool authorized=false,bool dictation=false){
        if(localWakeCapture!=null||conversationInput!=null){StopLocalWake();if(!freeTalk)return;}
        if(localLoading||closed||busy||listening||conversation||testCapture!=null)return;
        var path=System.IO.Path.Combine(VoicePack,"vosk-model-small-pt-0.3");
        if(!HasLocalRecognition){LocalWakeStatus.Text="Pacote de voz ausente. Extraia o pacote opcional ao lado do EXE.";Status.Text="Pacote Vosk ausente";ShowSettings(this,new RoutedEventArgs());SettingsTabs.SelectedItem=MicrophoneTab;return;}
        if(!HasVoskNativeLibrary()){LocalWakeStatus.Text="Biblioteca do Vosk ausente neste pacote. Baixe a vers\u00e3o COMPLETA atualizada e extraia o ZIP inteiro.";Status.Text="Biblioteca Vosk ausente";ShowSettings(this,new RoutedEventArgs());SettingsTabs.SelectedItem=MicrophoneTab;return;}
        if(!SpeechLanguage.StartsWith("pt",StringComparison.OrdinalIgnoreCase)){LocalWakeStatus.Text="Reconhecimento local inicial disponível em português.";return;}
        if(!authorized&&MessageBox.Show(freeTalk?"Iniciar conversa contínua local? O Vosk não envia áudio à internet. O texto reconhecido pode ser encaminhado à IA escolhida. O microfone volta a ouvir após a resposta; use Parar voz para encerrar.":"Ativar escuta local contínua do microfone? O reconhecimento Vosk não envia áudio à internet. Apenas comandos reconhecidos podem ser encaminhados à IA se ela estiver ativada. Pare pela opção Encerrar voz ou Desativar escuta local.","Nova • escuta local",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        if(freeTalk)Voice.IsChecked=true;
        localDictation=dictation;localLoading=true;if(dictation){Mic.Content="Finalizar ditado";Status.Text="Carregando ditado local...";}UpdateVoiceSessionUi();int generation=++localGeneration;LocalWakeStatus.Text="Carregando modelo local...";
        try{
            if(freeTalk){
                int microphone=SelectedMicrophone;
                var input=await Task.Run(()=>new ConversationListener(path,microphone));
                if(closed||generation!=localGeneration||busy||listening||testCapture!=null){input.Dispose();return;}
                conversationInput=input;
                localFreeTalk=true;
                void Dispatch(Action action)=>Dispatcher.InvokeAsync(()=>{if(!closed&&conversationInput==input)action();});
                input.Audio+=MeasureVoiceFrame;
                input.Interrupt+=()=>Dispatch(()=>{if(awaitingSpeech||busy)InterruptVoiceTurn(this,new RoutedEventArgs());});
                input.Phrase+=text=>Dispatch(()=>{
                    if(voiceMicMuted)return;
                    if(text is "encerrar voz" or "parar conversa"){EndConversation(this,new RoutedEventArgs());return;}
                    if(busy){Status.Text="Aguarde o fim da consulta ou diga pare.";return;}
                    discardAudio=false;
                    Submit(text);
                });
                input.Disconnected+=()=>Dispatch(()=>{StopLocalWake();Status.Text="Microfone desconectado.";});
                input.Start();
                localGateTimer.Start();
                Status.Text="Conversa local • ouvindo";
                return;
            }
            var model=await Task.Run(()=>new Vosk.Model(path));
            if(closed||generation!=localGeneration||busy||listening||conversation||testCapture!=null){model.Dispose();if(!closed&&generation==localGeneration)LocalWakeStatus.Text="O microfone ficou ocupado. Tente novamente.";return;}
            localFreeTalk=freeTalk;localModel=model;localRecognizer=new Vosk.VoskRecognizer(model,16000f);localStopRecognizer=new Vosk.VoskRecognizer(model,16000f,StopGrammar);localAwake=false;previousLocalMode=0;localPending=0;
            var capture=new WaveInEvent{DeviceNumber=SelectedMicrophone,WaveFormat=new WaveFormat(16000,16,1),BufferMilliseconds=100};localWakeCapture=capture;
            capture.DataAvailable+=(_,ev)=>{
                string? result=null;int mode=System.Threading.Volatile.Read(ref localMode);
                if(mode==1)MeasureVoiceFrame(ev.Buffer,ev.BytesRecorded);
                try{
                    lock(localLock){
                        if(!ReferenceEquals(localWakeCapture,capture)||localRecognizer==null)return;
                        if(mode!=previousLocalMode){localRecognizer.Reset();localStopRecognizer?.Reset();previousLocalMode=mode;}
                        if(mode==0||System.Threading.Volatile.Read(ref localPending)!=0)return;
                        if(mode==2){if(localStopRecognizer!=null){var stop=ReadStopWord(localStopRecognizer,ev.Buffer,ev.BytesRecorded);if(IsStopWord(stop)){result=stop;localStopRecognizer.Reset();System.Threading.Interlocked.Exchange(ref localPending,1);}}}
                        else if(localRecognizer.AcceptWaveform(ev.Buffer,ev.BytesRecorded)){
                            using var doc=JsonDocument.Parse(localRecognizer.Result());
                            result=doc.RootElement.GetProperty("text").GetString();
                            if(!string.IsNullOrWhiteSpace(result))System.Threading.Interlocked.Exchange(ref localPending,1);
                        }
                    }
                    if(!string.IsNullOrWhiteSpace(result))Dispatcher.BeginInvoke(new Action(()=>{try{if(generation==localGeneration)HandleLocalSpeech(result,mode);}finally{if(generation==localGeneration)System.Threading.Interlocked.Exchange(ref localPending,0);}}));
                }catch{Dispatcher.BeginInvoke(new Action(()=>{if(generation==localGeneration){bool wasDictation=localDictation;StopLocalWake();LocalWakeStatus.Text="Falha no reconhecimento local.";if(wasDictation)Status.Text="Falha no ditado local. Confira o pacote Vosk.";}}));}
            };
            capture.RecordingStopped+=(_,ev)=>Dispatcher.BeginInvoke(new Action(()=>{if(ReferenceEquals(localWakeCapture,capture)){StopLocalWake();LocalWakeStatus.Text="Microfone local interrompido.";}}));
            capture.StartRecording();if(dictation){listening=true;Status.Text="Ditando • clique em Finalizar ditado para parar";LocalWakeStatus.Text="Ditado local (sem envio à IA)";UpdateLocalGate();localGateTimer.Start();return;}if(freeTalk)Status.Text="Conversa local • ouvindo";LocalWakeButton.Content="Desativar escuta local";LocalWakeStatus.Text=freeTalk?"Conversa local • ouvindo":"Escuta local • aguardando "+AssistantName;LocalWakeIndicator.Visibility=Visibility.Visible;UpdateLocalGate();localGateTimer.Start();
        }catch{if(generation==localGeneration){StopLocalWake();if(!closed){LocalWakeStatus.Text="Não foi possível iniciar Vosk. Verifique pacote, DLLs e microfone.";if(dictation)Status.Text="Não foi possível iniciar o ditado local. Confira pacote e microfone.";}}}
        finally{if(generation==localGeneration){localLoading=false;if(dictation&&localWakeCapture==null)StopLocalWake();UpdateVoiceSessionUi();}}
    }
    private static string NormalizeWake(string text)=>string.Concat(text.Normalize(System.Text.NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)).ToLowerInvariant().Trim();
    private void HandleLocalSpeech(string result,int mode){
        if(closed||localWakeCapture==null)return;
        if(mode==0||mode!=System.Threading.Volatile.Read(ref localMode))return;
        if(localDictation){AppendDictation(result);return;}if(voiceMicMuted||listening)return;
        var normalized=NormalizeWake(result);
        if(mode==2){if(awaitingSpeech&&HeadsetInterrupt.IsChecked==true&&IsStopWord(normalized)){InterruptVoice(this,new RoutedEventArgs());localAwake=true;localDeadline=Environment.TickCount64+15000;LocalWakeStatus.Text="Escuta local • pode falar";}return;}
        if(busy||awaitingSpeech||Environment.TickCount64-voiceEnded<650)return;
        var name=NormalizeWake(AssistantName);
        if(!localAwake&&!localFreeTalk){
            var match=Regex.Match(normalized,@"^(?:ei\s+|ola\s+)?"+Regex.Escape(name)+@"(?:\s+|$)");
            if(!match.Success)return;
            // Vosk emits unpunctuated text. Keep the original text for the command when possible.
            result=string.Join(" ",result.Split(' ',StringSplitOptions.RemoveEmptyEntries).Skip(match.Value.Split(' ',StringSplitOptions.RemoveEmptyEntries).Length));
            if(string.IsNullOrWhiteSpace(result)){localAwake=true;localDeadline=Environment.TickCount64+20000;LocalWakeStatus.Text="Escuta local • pode falar";Add(AssistantName,"Sim, pode falar.");_=SpeakVoice("Sim, pode falar.");return;}
        }
        localAwake=false;LocalWakeStatus.Text=localFreeTalk?"Conversa local • ouvindo":"Escuta local • aguardando "+AssistantName;
        if(NormalizeWake(result).TrimEnd('.','!','?') is "encerrar voz" or "parar conversa"){EndConversation(this,new RoutedEventArgs());return;}
        discardAudio=false;Submit(result);
    }
    private void FinishLocalDictation(){
        if(!localDictation)return;string? tail=null;
        try{lock(localLock){if(localRecognizer!=null){using var doc=JsonDocument.Parse(localRecognizer.FinalResult());tail=doc.RootElement.GetProperty("text").GetString();}}}catch{}
        StopLocalWake();if(!string.IsNullOrWhiteSpace(tail))AppendDictation(tail);Status.Text="Ditado finalizado. Revise e envie quando quiser.";
    }
    private void StopLocalWake(){
        if(localDictation){localDictation=false;listening=false;if(Mic!=null)Mic.Content=T("Microfone");}
        var active=conversationInput;
        conversationInput=null;
        active?.Dispose();
        localGeneration++;localLoading=false;localFreeTalk=false;localGateTimer.Stop();System.Threading.Volatile.Write(ref localMode,0);localAwake=false;
        WaveInEvent? capture;lock(localLock){capture=localWakeCapture;localWakeCapture=null;try{localRecognizer?.Dispose();}catch{}localRecognizer=null;try{localStopRecognizer?.Dispose();}catch{}localStopRecognizer=null;try{localModel?.Dispose();}catch{}localModel=null;}
        try{capture?.StopRecording();}catch{}try{capture?.Dispose();}catch{}
        if(LocalWakeButton!=null)LocalWakeButton.Content="Iniciar escuta local";
        if(LocalWakeStatus!=null)LocalWakeStatus.Text="Escuta local desativada.";
        if(LocalWakeIndicator!=null)LocalWakeIndicator.Visibility=Visibility.Collapsed;UpdateVoiceSessionUi();
    }
}