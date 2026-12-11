using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
namespace NovaCompanion;
// Liga a tela de voz (VoiceStage) ao estado que o MainWindow já mantém. Só leitura de estado + chamadas aos handlers existentes.
public partial class MainWindow
{
    private readonly DispatcherTimer voiceStageTimer=new(){Interval=TimeSpan.FromMilliseconds(80)};
    private bool voiceStageWasActive,voiceStageDismissed,voiceMicMuted;
    private int voiceStagePresentation=1; // portrait (0), VRM (1), orb (2)
    private bool voiceStageInitialized;
    private void VoiceStageStart(object? sender,EventArgs e)
    {
        if(voiceStageInitialized)return;voiceStageInitialized=true;
        var s=VoiceStageView;
        s.BackRequested+=()=>voiceStageDismissed=true;
        s.Localize(T);s.SetPresentation(voiceStagePresentation);
        s.FloatRequested+=()=>{
            FloatingAvatarEnabled.IsChecked=true;OpenFloatingAvatar();
            if(floatingCompanion!=null){voiceStageDismissed=true;WindowState=WindowState.Minimized;}
        };
        s.AvatarRequested+=()=>SelectVoicePresentation((voiceStagePresentation+1)%3);
        s.AvatarRetryRequested+=()=>RetryAvatar3D(this,new RoutedEventArgs());
        s.EndRequested+=()=>EndConversation(this,new RoutedEventArgs());
        s.InterruptRequested+=()=>InterruptVoiceTurn(this,new RoutedEventArgs());
        s.MuteRequested+=ToggleVoiceStageMute;
        s.AudioExpandedRequested+=FillVoiceStagePickers;
        s.DevicePicked+=(box,tag)=>
        {
            if(tag==null)return;
            if(ReferenceEquals(box,s.Mic))AudioInput.SelectedItem=tag;
            else if(ReferenceEquals(box,s.Out))AudioOutput.SelectedItem=tag;
            else if(ReferenceEquals(box,s.Voice))VoiceChoice.SelectedItem=tag;
            else if(ReferenceEquals(box,s.Lang)){
                if(Equals(LanguageChoice.SelectedItem,tag))return;
                if((conversation||localFreeTalk)&&MessageBox.Show(this,T("Trocar o idioma encerra a conversa atual para reconfigurar o reconhecimento."),"NOVA",MessageBoxButton.YesNo,MessageBoxImage.Information)!=MessageBoxResult.Yes){FillVoiceStagePickers();return;}
                LanguageChoice.SelectedItem=tag;
            }
        };
        voiceStageTimer.Tick+=VoiceStageTick;
        voiceStageTimer.Start();
    }
    private void SelectVoicePresentation(int mode){
        if(mode==1&&Avatar3DEnabled.IsChecked!=true){
            Avatar3DEnabled.IsChecked=true; // Avatar3DChanged applies and saves the presentation.
            return;
        }
        voiceStagePresentation=Math.Clamp(mode,0,2);
        if(voiceStagePresentation==1)avatarFailed=false;
        VoiceStageView.SetPresentation(voiceStagePresentation);
        RefreshAvatar3D();RefreshFloatingVisual();SaveAvatar3DSettings();
    }
    private void ToggleVoiceStageMute(){
        if(!conversation&&!localFreeTalk)return;
        voiceMicMuted=!voiceMicMuted;
        if(voiceMicMuted){
            resumeTimer.Stop();StopVoiceInterrupt();System.Threading.Interlocked.Exchange(ref voiceLevel,0);
            if(conversation){
                discardAudio=true;audioGeneration++;realtimeTurn?.Cancel();transcriptionCancel?.Cancel();
                if(recorder!=null)StopRecording();
            }
            Status.Text="Microfone silenciado";
        }else if(conversation){
            // A pending RecordingStopped callback owns cleanup; resume waits for it.
            resumeTimer.Start();
        }
        UpdateLocalGate();UpdateVoiceSessionUi();
    }
    private void ReopenVoiceStage(object sender,RoutedEventArgs e)=>voiceStageDismissed=false;
    private void FillVoiceStagePickers()
    {
        var s=VoiceStageView;
        s.FillPicker(s.Mic,AudioInput.Items.Cast<object>(),AudioInput.SelectedItem);
        s.FillPicker(s.Out,AudioOutput.Items.Cast<object>(),AudioOutput.SelectedItem);
        s.FillPicker(s.Voice,VoiceChoice.Items.Cast<object>(),VoiceChoice.SelectedItem);
        s.FillPicker(s.Lang,LanguageChoice.Items.Cast<object>(),LanguageChoice.SelectedItem);
    }
    private bool VoiceStageActive=>conversation||localFreeTalk||(localLoading&&!localDictation);
    private void EnsureVoiceStageSession(){
        if(voiceStageWasActive)return;
        voiceStageWasActive=true;voiceStageDismissed=false;
        VoiceStageView.ClearTranscript();FillVoiceStagePickers();
    }
    private void RecordVoiceStageMessage(string name,string text){
        if(!voiceStageInitialized||!VoiceStageActive||name=="Sistema")return;
        EnsureVoiceStageSession();VoiceStageView.AddLine(name,text,name=="Você");
    }
    private void VoiceStageTick(object? sender,EventArgs e)
    {
        if(closed)return;
        var s=VoiceStageView;
        bool active=VoiceStageActive;
        if(!active)
        {
            if(voiceStageWasActive){voiceMicMuted=false;s.ClearTranscript();}
            voiceStageWasActive=false;voiceStageDismissed=false;
            if(s.Visibility!=Visibility.Collapsed){s.Visibility=Visibility.Collapsed;RefreshAvatar3D();}
            return;
        }
        EnsureVoiceStageSession();
        bool show=!voiceStageDismissed&&ChatPage.Visibility==Visibility.Visible&&CodePage.Visibility!=Visibility.Visible;
        var target=show?Visibility.Visible:Visibility.Collapsed;
        if(s.Visibility!=target){s.Visibility=target;if(show)s.Focus();RefreshAvatar3D();}
        if(!show)return;
        // estado
        bool micOn=listening||localFreeTalk&&System.Threading.Volatile.Read(ref localMode)==1;
        var name=AssistantName;
        VoiceOrbState state;string heading,hint="";
        if(localLoading){state=VoiceOrbState.Idle;heading=T("Preparando reconhecimento...");hint=T("Aguarde um instante.");}
        else if(awaitingSpeech){state=VoiceOrbState.Speaking;heading=name+" "+T("está falando");hint=T("Toque em Interromper para falar agora.");}
        else if(busy){state=VoiceOrbState.Thinking;heading=name+" "+T("está pensando");}
        else if(voiceMicMuted){state=VoiceOrbState.Muted;heading=T("Microfone silenciado");hint=T("Ative o microfone para continuar.");}
        else if(micOn){state=VoiceOrbState.Listening;heading=name+" "+T("está ouvindo");var partial=realtimeTurn?.Partial;hint=string.IsNullOrWhiteSpace(partial)?T("Fale naturalmente."):partial.Length>280?"…"+partial[^280..]:partial;}
        else{state=VoiceOrbState.Idle;heading=T("Preparando próximo turno");}
        s.SetState(state,heading,hint);
        s.SetMuteAvailable(localFreeTalk||conversation,voiceMicMuted);
        // intensidade: microfone (já medida pelo app, 0–100) ou saída (RMS da fala da Nova)
        double level=0;
        if(state==VoiceOrbState.Listening)level=Math.Clamp(VoiceMicLevel.Value/100.0,0,1);
        else if(state==VoiceOrbState.Speaking&&Environment.TickCount64-System.Threading.Interlocked.Read(ref avatarLevelAt)<250)level=Math.Clamp(System.Threading.Volatile.Read(ref avatarLevel)*3.5,0,1);
        s.SetLevel(level,AvatarMotion.IsChecked==true);
    }
}
