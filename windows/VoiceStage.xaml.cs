using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace NovaCompanion;
// Tela dedicada da conversa por voz. Só interface: o MainWindow informa estado/nível e recebe os cliques.
public partial class VoiceStage : UserControl
{
    public event Action? BackRequested,MuteRequested,InterruptRequested,EndRequested,AudioExpandedRequested,FloatRequested,AvatarRequested,AvatarRetryRequested;
    public event Action<ComboBox,object?>? DevicePicked;
    public Border AvatarHost=>StageAvatarHost;
    private int presentation=1;
    private bool modelShown,mutedNow,avatarRetry;
    private string avatarStatus="Carregando modelo 3D...";
    private Func<string,string> translate=value=>value;
    public void Localize(Func<string,string> lookup){
        translate=lookup;
        StageTitle.Text=translate("Conversa por voz");BackButton.Content=translate("← Voltar ao chat");
        FloatButton.Content=translate("Avatar flutuante");InterruptButton.Content=translate("Interromper");
        EndButton.Content=translate("Encerrar conversa");AudioExpander.Header=translate("Áudio e voz");
        MicLabel.Text=translate("Microfone");OutLabel.Text=translate("Saída de áudio");
        VoiceLabel.Text=translate("Voz");LangLabel.Text=translate("Idioma");
        LanguageNotice.Text=translate("Trocar o idioma encerra a conversa atual para reconfigurar o reconhecimento.");
        SetMuteAvailable(MuteButton.IsEnabled,mutedNow);RefreshPresentation();
    }
    public void SetPresentation(int mode)
    {
        presentation=Math.Clamp(mode,0,2);
        RefreshPresentation();
    }
    public void ShowAvatar(bool visible){modelShown=visible;RefreshPresentation();}
    public void SetAvatarStatus(string message,bool retry){avatarStatus=message;avatarRetry=retry;RefreshPresentation();}
    private void AvatarRetryClick(object sender,RoutedEventArgs e)=>AvatarRetryRequested?.Invoke();
    private void RefreshPresentation()
    {
        bool vrm=presentation==1&&modelShown;
        StageAvatarHost.Visibility=vrm?Visibility.Visible:Visibility.Collapsed;
        Portrait.Visibility=presentation==0?Visibility.Visible:Visibility.Collapsed;
        Orb.Visibility=presentation==2||presentation==1&&!vrm?Visibility.Visible:Visibility.Collapsed;
        AvatarRetryButton.Visibility=presentation==1&&avatarRetry?Visibility.Visible:Visibility.Collapsed;
        AvatarRetryButton.Content=translate("Tentar novamente");
        AvatarButton.Content=translate(presentation switch{1=>"Visual: 3D",2=>"Visual: esfera",_=>"Visual: retrato"});
        VisualStatus.Text=translate(presentation switch{1=>avatarStatus,2=>"Esfera",_=>"Retrato 2D • NOVA"});
    }
    internal static Image CreatePortrait()=>new Image
    {
        Source=new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/NovaPortrait.jpg",UriKind.Absolute)),
        Stretch=System.Windows.Media.Stretch.Uniform,
        RenderTransformOrigin=new Point(.5,.5),
        RenderTransform=new System.Windows.Media.ScaleTransform(1,1)
    };
    private void FloatClick(object sender,RoutedEventArgs e)=>FloatRequested?.Invoke();
    private void AvatarClick(object sender,RoutedEventArgs e)=>AvatarRequested?.Invoke();
    private bool filling;
    public VoiceStage(){InitializeComponent();}
    public void SetState(VoiceOrbState state,string heading,string hint)
    {
        Orb.State=state;
        if(Heading.Text!=heading)Heading.Text=heading;
        if(Hint.Text!=hint)Hint.Text=hint;
    }
    public void SetLevel(double level,bool animate=true)
    {
        Orb.Level=level;
        double scale=animate&&SystemParameters.ClientAreaAnimation?1+Math.Clamp(level,0,1)*.025:1;
        PortraitScale.ScaleX=scale;PortraitScale.ScaleY=scale;
    }
    public void SetMuteAvailable(bool available,bool muted)
    {
        mutedNow=muted;MuteButton.IsEnabled=available;
        MuteButton.Content=translate(muted?"Ativar microfone":"Silenciar microfone");
        System.Windows.Automation.AutomationProperties.SetName(MuteButton,translate(muted?"Ativar microfone":"Silenciar microfone"));
        MuteButton.ToolTip=available?"Ctrl+M • "+translate("Silenciar microfone"):translate("Conversa por voz");
    }
    public void ClearTranscript(){Transcript.Children.Clear();}
    public void AddLine(string who,string text,bool isUser)
    {
        if(string.IsNullOrWhiteSpace(text))return;
        var block=new TextBlock{Margin=new Thickness(0,0,0,8),TextWrapping=TextWrapping.Wrap};
        block.Inlines.Add(new System.Windows.Documents.Run(who+"  "){FontWeight=FontWeights.SemiBold,FontSize=12});
        block.Inlines.Add(new System.Windows.Documents.Run(text.Length>600?text[..600]+"…":text));
        block.SetResourceReference(TextBlock.ForegroundProperty,isUser?"Nova.Fg.Secondary":"Nova.Fg.Primary");
        bool followLatest=TranscriptScroll.ScrollableHeight-TranscriptScroll.VerticalOffset<=1;
        Transcript.Children.Add(block);
        while(Transcript.Children.Count>40)Transcript.Children.RemoveAt(0);
        if(followLatest)TranscriptScroll.ScrollToEnd();
    }
    // Espelha as listas já existentes (microfone, saída, voz, idioma) para trocar sem sair da conversa.
    public void FillPicker(ComboBox target,IEnumerable<object> items,object? selected)
    {
        filling=true;
        try
        {
            target.Items.Clear();ComboBoxItem? pick=null;
            foreach(var item in items)
            {
                var label=item is ComboBoxItem cbi?cbi.Content?.ToString():item.ToString();
                var entry=new ComboBoxItem{Content=label??"",Tag=item};target.Items.Add(entry);
                if(ReferenceEquals(item,selected)||Equals(item,selected))pick=entry;
            }
            target.SelectedItem=pick; // Never display a device that is not actually selected.
        }
        finally{filling=false;}
    }
    public ComboBox Mic=>MicPick;public ComboBox Out=>OutPick;public ComboBox Voice=>VoicePick;public ComboBox Lang=>LangPick;
    private void PickChanged(object sender,SelectionChangedEventArgs e)
    {
        if(filling||sender is not ComboBox{SelectedItem:ComboBoxItem item}box)return;
        DevicePicked?.Invoke(box,item.Tag);
    }
    private void AudioExpanded(object sender,RoutedEventArgs e)=>AudioExpandedRequested?.Invoke();
    private void BackClick(object sender,RoutedEventArgs e)=>BackRequested?.Invoke();
    private void MuteClick(object sender,RoutedEventArgs e)=>MuteRequested?.Invoke();
    private void InterruptClick(object sender,RoutedEventArgs e)=>InterruptRequested?.Invoke();
    private void EndClick(object sender,RoutedEventArgs e)=>EndRequested?.Invoke();
    private void StageKey(object sender,KeyEventArgs e)
    {
        if(e.Key==Key.Escape){e.Handled=true;BackRequested?.Invoke();}
        else if(e.Key==Key.M&&Keyboard.Modifiers==ModifierKeys.Control){e.Handled=true;if(MuteButton.IsEnabled)MuteRequested?.Invoke();}
    }
}
