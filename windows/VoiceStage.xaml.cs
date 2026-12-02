using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace NovaCompanion;
// Tela dedicada da conversa por voz. Só interface: o MainWindow informa estado/nível e recebe os cliques.
public partial class VoiceStage : UserControl
{
    public event Action? BackRequested,MuteRequested,InterruptRequested,EndRequested,AudioExpandedRequested,FloatRequested,AvatarRequested;
    public event Action<ComboBox,object?>? DevicePicked;
    public Border AvatarHost=>StageAvatarHost;
    public void ShowAvatar(bool visible){StageAvatarHost.Visibility=visible?Visibility.Visible:Visibility.Collapsed;Orb.Visibility=visible?Visibility.Collapsed:Visibility.Visible;}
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
    public void SetLevel(double level)=>Orb.Level=level;
    public void SetMuteAvailable(bool available,bool muted)
    {
        MuteButton.IsEnabled=available;
        MuteButton.Content=muted?"Ativar microfone":"Silenciar microfone";
        System.Windows.Automation.AutomationProperties.SetName(MuteButton,muted?"Ativar microfone":"Silenciar microfone");
        MuteButton.ToolTip=available?"Ctrl+M • descarta áudio pendente":"Inicie uma conversa por voz.";
    }
    public void ClearTranscript(){Transcript.Children.Clear();}
    public void AddLine(string who,string text,bool isUser)
    {
        if(string.IsNullOrWhiteSpace(text))return;
        var block=new TextBlock{Margin=new Thickness(0,0,0,8),TextWrapping=TextWrapping.Wrap};
        block.Inlines.Add(new System.Windows.Documents.Run(who+"  "){FontWeight=FontWeights.SemiBold,FontSize=12});
        block.Inlines.Add(new System.Windows.Documents.Run(text.Length>600?text[..600]+"…":text));
        block.SetResourceReference(TextBlock.ForegroundProperty,isUser?"Nova.Fg.Secondary":"Nova.Fg.Primary");
        Transcript.Children.Add(block);
        while(Transcript.Children.Count>40)Transcript.Children.RemoveAt(0);
        TranscriptScroll.ScrollToEnd();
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
            target.SelectedItem=pick??(target.Items.Count>0?target.Items[0]:null);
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
