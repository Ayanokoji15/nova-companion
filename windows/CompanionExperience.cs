using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Text.Json;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private readonly DispatcherTimer avatarTimer=new(){Interval=TimeSpan.FromMilliseconds(50)};
    private readonly DispatcherTimer companionTimer=new(){Interval=TimeSpan.FromSeconds(30)};
    private Window? floatingCompanion;
    private CompanionAvatar? floatingAvatar;
    private Border? floatingFallback;
    private TextBlock? floatingState;
    private Image? floatingPortrait;
    private double avatarLevel,avatarSmooth;
    private long avatarLevelAt;
    private DateTimeOffset lastInteraction=DateTimeOffset.UtcNow,lastSpontaneous=DateTimeOffset.MinValue;
    private int spontaneousCount;
    private bool experienceReady;
    private record ExperiencePrefs(int Palette,bool Motion,bool Floating);
    private static string ExperiencePath=>IO.Path.Combine(IO.Path.GetDirectoryName(PreferencesPath)!,"experience-v099.json");
    private void InitExperience(){
        try{if(IO.File.Exists(ExperiencePath)){var p=JsonSerializer.Deserialize<ExperiencePrefs>(IO.File.ReadAllText(ExperiencePath));if(p!=null){AvatarPalette.SelectedIndex=Math.Clamp(p.Palette,0,3);AvatarMotion.IsChecked=p.Motion;FloatingAvatarEnabled.IsChecked=p.Floating;}}}catch{}
        experienceReady=true;InitAvatar3D();
        avatarTimer.Tick+=(_,_)=>UpdateAvatar();
        companionTimer.Tick+=(_,_)=>CompanionIdleTick();
        avatarTimer.Start();companionTimer.Start();
        Loaded+=(_,_)=>{if(FloatingAvatarEnabled.IsChecked==true)OpenFloatingAvatar();};
    }
    private void SaveExperience(){
        if(!experienceReady)return;
        try{IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(ExperiencePath)!);IO.File.WriteAllText(ExperiencePath,JsonSerializer.Serialize(new ExperiencePrefs(AvatarPalette.SelectedIndex,AvatarMotion.IsChecked==true,FloatingAvatarEnabled.IsChecked==true)));}catch{}
    }
    private void SetAvatarAudio(double level,long generation){if(System.Threading.Volatile.Read(ref voiceGeneration)!=generation)return;System.Threading.Volatile.Write(ref avatarLevel,level);System.Threading.Interlocked.Exchange(ref avatarLevelAt,Environment.TickCount64);}
    private void UpdateAvatar(){
        double raw=Environment.TickCount64-System.Threading.Interlocked.Read(ref avatarLevelAt)<250?System.Threading.Volatile.Read(ref avatarLevel):0;
        avatarSmooth=avatarSmooth*.4+raw*.6;
        string state=awaitingSpeech?"speaking":busy?"thinking":!voiceMicMuted&&(listening||localFreeTalk&&System.Threading.Volatile.Read(ref localMode)==1||localAwake)?"listening":DateTimeOffset.UtcNow-lastInteraction<TimeSpan.FromSeconds(6)?"happy":"idle";
        string label=state switch{"speaking"=>"Falando","listening"=>"Ouvindo","thinking"=>"Pensando","happy"=>"Disponível",_=>"Em espera"};
        void Update(CompanionAvatar a){a.Palette=AvatarPalette.SelectedIndex;a.Motion=AvatarMotion.IsChecked==true;a.Mood=state;a.Level=avatarSmooth;a.Phase=Environment.TickCount64/1000d;a.InvalidateVisual();}
        UpdateAvatar3D(state);
        if(floatingPortrait?.RenderTransform is ScaleTransform transform){double scale=AvatarMotion.IsChecked==true?1+Math.Clamp(avatarSmooth*3.5,0,1)*.025:1;transform.ScaleX=scale;transform.ScaleY=scale;}
        if(floatingState!=null)floatingState.Text=AssistantName+" • "+label;
    }
    private void AvatarSettingsChanged(object sender,RoutedEventArgs e){if(!experienceReady)return;SaveExperience();UpdateAvatar();}
    private void FloatingAvatarChanged(object sender,RoutedEventArgs e){if(!experienceReady)return;if(FloatingAvatarEnabled.IsChecked==true)OpenFloatingAvatar();else floatingCompanion?.Close();SaveExperience();}
    private void OpenFloatingAvatar(){
        if(closed||floatingCompanion!=null)return;
        var panel=new StackPanel{Margin=new Thickness(0)};panel.SetResourceReference(Panel.BackgroundProperty,"Nova.Bg.Sidebar");
        floating3DHost=new Border{Width=232,Height=300,Visibility=Visibility.Collapsed};floating3DHost.SetResourceReference(Border.BackgroundProperty,"Nova.Bg.Surface");
        floatingPortrait=VoiceStage.CreatePortrait();floatingFallback=new Border{Height=300,Child=floatingPortrait,ClipToBounds=true};floatingFallback.SetResourceReference(Border.BackgroundProperty,"Nova.Bg.Surface");
        floatingState=new TextBlock{Text=AssistantName,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(4)};floatingState.SetResourceReference(TextBlock.ForegroundProperty,"Nova.Fg.Primary");
        var buttons=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Center};
        var open=new Button{Content="Chat",Margin=new Thickness(4),Padding=new Thickness(10,4,10,4)};
        open.Click+=(_,_)=>{Show();WindowState=WindowState.Normal;Activate();ShowChat(this,new RoutedEventArgs());if(conversation||localFreeTalk){voiceStageDismissed=false;floatingCompanion?.Close();}};
        var stop=new Button{Content="Parar",Margin=new Thickness(4),Padding=new Thickness(10,4,10,4)};
        stop.Click+=(_,_)=>InterruptVoice(this,new RoutedEventArgs());
        var close=new Button{Content="×",Margin=new Thickness(4),Padding=new Thickness(10,4,10,4)};
        close.Click+=(_,_)=>floatingCompanion?.Close();
        buttons.Children.Add(open);buttons.Children.Add(stop);buttons.Children.Add(close);
        var drag=new TextBlock{Text="NOVA  •  arraste aqui",Padding=new Thickness(8),TextAlignment=TextAlignment.Center};drag.SetResourceReference(TextBlock.ForegroundProperty,"Nova.Fg.Accent");drag.SetResourceReference(TextBlock.BackgroundProperty,"Nova.Bg.Surface");panel.Children.Add(drag);panel.Children.Add(floatingFallback);panel.Children.Add(floating3DHost);panel.Children.Add(floatingState);panel.Children.Add(buttons);
        var w=new Window{Title="Nova Companion • Avatar",Width=250,Height=400,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Topmost=true,ShowInTaskbar=false,Content=panel,Left=SystemParameters.WorkArea.Right-265,Top=SystemParameters.WorkArea.Bottom-415};
        w.SetResourceReference(Window.BackgroundProperty,"Nova.Bg.Sidebar");drag.MouseLeftButtonDown+=(_,e)=>{if(e.ButtonState==MouseButtonState.Pressed)try{w.DragMove();}catch{}};
        w.Closed+=(_,_)=>{StopAvatar3D();floatingCompanion=null;floatingAvatar=null;floatingState=null;floatingPortrait=null;floating3DHost=null;floatingFallback=null;if(!closed){FloatingAvatarEnabled.IsChecked=false;SaveExperience();RefreshAvatar3D();}};
        floatingCompanion=w;w.Show();RefreshAvatar3D();
    }
    private void SpontaneousChanged(object sender,RoutedEventArgs e){
        if(!experienceReady||SpontaneousEnabled.IsChecked!=true)return;
        if(MessageBox.Show("Permitir até três mensagens locais espontâneas nesta sessão, após pelo menos 15 minutos sem interação? Não usa IA online, captura de tela ou microfone. Você pode desativar a qualquer momento.","Nova Companion",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes){SpontaneousEnabled.IsChecked=false;return;}
        lastInteraction=DateTimeOffset.UtcNow;
    }
    private void CompanionIdleTick(){
        if(closed||jarvisStopped||SpontaneousEnabled.IsChecked!=true||busy||listening||awaitingSpeech||conversation||localWakeCapture!=null||spontaneousCount>=3)return;
        var now=DateTimeOffset.UtcNow;if(now-lastInteraction<TimeSpan.FromMinutes(15)||now-lastSpontaneous<TimeSpan.FromMinutes(30))return;
        string[] prompts={"Se quiser conversar ou precisar de ajuda, estou disponível.","Quer continuar algum projeto ou estudar alguma coisa?","Posso ajudar com uma tarefa quando você quiser."};
        var text=prompts[spontaneousCount++];lastSpontaneous=now;Add(AssistantName,text);
        if(SpontaneousVoice.IsChecked==true&&Voice.IsChecked==true)_=SpeakVoice(text);
    }
    private void CloseExperience(){CloseAvatar3D();avatarTimer.Stop();companionTimer.Stop();SaveExperience();floatingCompanion?.Close();}
}