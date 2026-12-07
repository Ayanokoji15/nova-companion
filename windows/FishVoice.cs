using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;

namespace NovaCompanion;
public partial class MainWindow {
    private const string FishVoiceFile="fish-voice.dpapi";
    // Keep the Project Riko voice profile on the free Fish Audio model.
    private const string RikoFishVoice="98655a12fa944e26b274c535e5e03842";
    private const string RikoFishModel="s3-pro-free";
    private static readonly HttpClient fishVoiceHttp=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){
        Timeout=TimeSpan.FromSeconds(60),
        MaxResponseContentBufferSize=16_000_000
    };
    private bool fishVoiceApproved;

    private string FishVoiceKey(){
        try{return ReadAccount<string>(FishVoiceFile)??"";}
        catch{return "";}
    }
    private void ConfigureFishVoice(object sender,RoutedEventArgs e){
        var window=new Window{Owner=this,Title="NOVA • Voz Riko",Width=460,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var content=new StackPanel{Margin=new Thickness(16)};
        content.Children.Add(new TextBlock{Text="Chave da API Fish Audio",TextWrapping=TextWrapping.Wrap});
        var key=new PasswordBox{MaxLength=512,Margin=new Thickness(0,8,0,8)};
        content.Children.Add(key);
        var save=new Button{Content="Salvar e usar voz Riko",IsDefault=true};
        content.Children.Add(save);
        save.Click+=(_,_)=>{
            var value=key.Password.Trim();
            if(value.Length==0){key.Focus();return;}
            try{WriteAccount(FishVoiceFile,value);}
            catch{MessageBox.Show(window,"Não foi possível salvar a chave neste perfil.","NOVA • Fish Audio");return;}
            fishVoiceApproved=false;
            VoiceEngineChoice.SelectedIndex=3;
            SaveVoiceOptions();
            window.DialogResult=true;
        };
        window.Content=content;
        window.ShowDialog();
    }
    private bool AuthorizeFishVoice(){
        if(fishVoiceApproved)return true;
        fishVoiceApproved=MessageBox.Show(this,"Enviar o texto das respostas à Fish Audio para gerar a voz Riko nesta sessão? O NOVA usará o motor gratuito S3 Pro Free.","NOVA • Fish Audio",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
        return fishVoiceApproved;
    }
    private static async Task<byte[]> GenerateFishSpeech(string text,string key,CancellationToken token){
        using var request=new HttpRequestMessage(HttpMethod.Post,"https://api.fish.audio/v1/tts");
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
        request.Headers.Add("model",RikoFishModel);
        request.Content=JsonContent.Create(new {text,reference_id=RikoFishVoice,format="mp3"});
        using var response=await fishVoiceHttp.SendAsync(request,token);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(token);
    }
}
