using System.Windows;
using System.Windows.Controls;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
namespace NovaCompanion;
public partial class MainWindow {
    private sealed record VoxtralSettings(string Key,string Voice);
    private const string VoxtralFile="voxtral-voice.dpapi";
    private static readonly HttpClient voxtralHttp=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(60),MaxResponseContentBufferSize=16_000_000};
    private int voxtralCalls;
    private bool voxtralSttApproved,voxtralTtsApproved,voxtralRealtimeApproved;
    private VoxtralSettings VoxtralConfig(){try{return ReadAccount<VoxtralSettings>(VoxtralFile)??new("", "voice_480");}catch{return new("", "voice_480");}}
    private bool VoxtralAvailable=>Online.IsChecked==true&&!string.IsNullOrWhiteSpace(VoxtralConfig().Key);
    private bool AuthorizeVoxtral(string purpose,Window owner){
        bool speech=purpose.StartsWith("Enviar texto",StringComparison.Ordinal);
        if(!VoxtralAvailable||voxtralCalls>=VoxtralRules.MaxCalls)return false;
        if(speech?voxtralTtsApproved:voxtralSttApproved)return true;
        if(MessageBox.Show(owner,purpose+"? A Mistral poderá cobrar por uso. Autorizar nesta sessão do aplicativo, até 20 chamadas no total (transcrição + voz), sem fallback online automático? Não é um limite monetário. Dados já transmitidos não podem ser recuperados.","Nova • Voxtral",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return false;
        if(speech)voxtralTtsApproved=true;else voxtralSttApproved=true;return true;
    }
    private bool AuthorizeVoxtralRealtime(Window owner){
        if(!VoxtralAvailable||voxtralCalls>=VoxtralRules.MaxCalls)return false;
        if(voxtralRealtimeApproved)return true;
        if(MessageBox.Show(owner,"Transmitir o áudio do microfone à Mistral enquanto você fala, inclusive silêncios, até finalizar cada turno? Pode gerar cobrança. Até 20 chamadas Voxtral por sessão, incluindo voz e outros modos; não é limite monetário. Silenciar ou encerrar interrompe o envio futuro, mas não recupera áudio já enviado. Autorizar nesta sessão do aplicativo?","Nova • Voxtral Realtime",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return false;
        voxtralRealtimeApproved=true;return true;
    }
    private bool ReserveVoxtralRequest(){if(!VoxtralRules.CanCall(voxtralCalls,voxtralSttApproved||voxtralTtsApproved||voxtralRealtimeApproved)||!VoxtralAvailable)return false;voxtralCalls++;return true;}
    private void ConfigureVoxtral(object sender,RoutedEventArgs e){
        if(busy||listening||conversation||localFreeTalk||awaitingSpeech)return;
        var config=VoxtralConfig();var w=new Window{Owner=this,Title="Nova Voice • Voxtral",Width=570,Height=420,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,Foreground=Foreground};
        var p=new StackPanel{Margin=new Thickness(18)};
        void Note(string text)=>p.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,6)});
        p.Children.Add(new TextBlock{Text="Voz premium online",FontSize=26,FontWeight=FontWeights.SemiBold});
        Note("Opcional: transcrição Voxtral 3 por turno e síntese de fala online. Pode gerar cobrança. Vosk e Piper continuam disponíveis sem API.");
        Note("Chave Mistral dedicada");var key=new PasswordBox{Password=config.Key,MaxLength=4096};p.Children.Add(key);
        Note("ID da voz (Gabriela, português: voice_480)");var voice=new TextBox{Text=config.Voice,MaxLength=100};p.Children.Add(voice);
        Note("Chamadas nesta sessão: "+voxtralCalls+" / "+VoxtralRules.MaxCalls+". A chave é protegida pelo Windows.");
        var save=new Button{Content="Salvar configuração",Margin=new Thickness(0,12,0,0)};p.Children.Add(save);
        save.Click+=(_,_)=>{if(!VoxtralRules.VoiceId(voice.Text.Trim())||key.Password.Any(char.IsWhiteSpace)){MessageBox.Show(w,"Confira a chave e o ID da voz.");return;}try{WriteAccount(VoxtralFile,new VoxtralSettings(key.Password.Trim(),voice.Text.Trim()));voxtralSttApproved=voxtralTtsApproved=voxtralRealtimeApproved=false;w.DialogResult=true;}catch{MessageBox.Show(w,"Não foi possível salvar.");}};
        var remove=new Button{Content="Remover chave"};p.Children.Add(remove);remove.Click+=(_,_)=>{try{System.IO.File.Delete(AccountFile(VoxtralFile));voxtralSttApproved=voxtralTtsApproved=voxtralRealtimeApproved=false;w.DialogResult=true;}catch{MessageBox.Show(w,"Não foi possível remover.");}};
        w.Content=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};w.ShowDialog();
    }
    private async Task<byte[]> GenerateVoxtralSpeech(string text,CancellationToken token){
        var config=VoxtralConfig();if(!VoxtralRules.VoiceId(config.Voice)||!voxtralTtsApproved)throw new InvalidOperationException();
        using var req=new HttpRequestMessage(HttpMethod.Post,VoxtralRules.SpeechEndpoint);
        req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",config.Key);
        req.Content=JsonContent.Create(new{model=VoxtralRules.SpeechModel,input=text,voice_id=config.Voice,response_format="wav"});
        using var res=await voxtralHttp.SendAsync(req,token);res.EnsureSuccessStatusCode();
        using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync(token));
        var bytes=Convert.FromBase64String(doc.RootElement.GetProperty("audio_data").GetString()??"");
        if(bytes.Length<44||bytes.Length>12_000_000)throw new InvalidOperationException("Áudio fora dos limites.");
        return bytes;
    }
}
