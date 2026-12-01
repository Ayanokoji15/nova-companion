using System.Windows;
using System.Windows.Controls;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private sealed record UniversalProfile(Guid Id,string Name,string Endpoint,string Model,string Key,bool CompletionTokens);
    private sealed record UniversalRegistry(Guid Active,List<UniversalProfile> Profiles);
    private UniversalRegistry? universalRegistry;
    private const string UniversalFile="universal-api.dpapi";
    private UniversalRegistry UniversalProfiles(){
        if(universalRegistry!=null)return universalRegistry;
        try{universalRegistry=ReadAccount<UniversalRegistry>(UniversalFile);}catch{}
        return universalRegistry??=new(Guid.Empty,new());
    }
    private UniversalProfile? ActiveUniversalProfile()=>UniversalProfiles().Profiles.FirstOrDefault(p=>p.Id==UniversalProfiles().Active);
    private void SaveUniversalRegistry(UniversalRegistry registry){WriteAccount(UniversalFile,registry);universalRegistry=registry;}
    private void OpenUniversalApi(object sender,RoutedEventArgs e){
        if(busy||listening||conversation||localFreeTalk||closed)return;
        var w=new Window{Owner=this,Title="Nova Universal • API personalizada",Width=660,Height=680,MinHeight=450,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,Foreground=Foreground};
        var panel=new StackPanel{Margin=new Thickness(18)};
        TextBlock Label(string value){var t=new TextBlock{Text=value,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,5)};panel.Children.Add(t);return t;}
        panel.Children.Add(new TextBlock{Text="Adicionar outro serviço de IA",FontSize=27,FontWeight=FontWeights.SemiBold});
        Label("Conecte qualquer serviço que implemente OpenAI Chat Completions. Cada serviço exige suas próprias credenciais e pode cobrar. Nenhum envio ou fallback pago automático.");
        var picker=new ComboBox{DisplayMemberPath="Name",Margin=new Thickness(0,4,0,8)};panel.Children.Add(picker);
        var name=new TextBox{MaxLength=60};Label("Nome do perfil");panel.Children.Add(name);
        var endpoint=new TextBox{MaxLength=1500};Label("URL completa de Chat Completions (HTTPS ou HTTP localhost)");panel.Children.Add(endpoint);
        var model=new TextBox{MaxLength=160};Label("ID do modelo");panel.Children.Add(model);
        var key=new PasswordBox{MaxLength=4096};Label("Chave de API (opcional se o servidor não exigir)");panel.Children.Add(key);
        var tokens=new CheckBox{Content="Usar max_completion_tokens (em vez de max_tokens)",Foreground=Foreground,Margin=new Thickness(0,6,0,6)};panel.Children.Add(tokens);
        var buttons=new WrapPanel();panel.Children.Add(buttons);var status=Label("Perfis são protegidos pela conta Windows.");
        Guid editing=Guid.Empty;bool refreshing=false;
        void Load(UniversalProfile? profile){editing=profile?.Id??Guid.Empty;name.Text=profile?.Name??"";endpoint.Text=profile?.Endpoint??"https://openrouter.ai/api/v1/chat/completions";model.Text=profile?.Model??"";key.Password=profile?.Key??"";tokens.IsChecked=profile?.CompletionTokens??false;}
        void Refresh(Guid id){refreshing=true;try{picker.ItemsSource=UniversalProfiles().Profiles.ToArray();picker.SelectedItem=UniversalProfiles().Profiles.FirstOrDefault(v=>v.Id==id);Load(picker.SelectedItem as UniversalProfile);}finally{refreshing=false;}}
        picker.SelectionChanged+=(_,_)=>{if(!refreshing)Load(picker.SelectedItem as UniversalProfile);};
        Button Btn(string caption,Action action){var button=new Button{Content=caption,Margin=new Thickness(0,3,5,3),Padding=new Thickness(10,6,10,6)};button.Click+=(_,_)=>action();buttons.Children.Add(button);return button;}
        Btn("Novo perfil",()=>{picker.SelectedIndex=-1;Load(null);});
        bool Save(bool useChat,bool useCode){
            string url=endpoint.Text.Trim(),id=model.Text.Trim(),k=key.Password.Trim();
            if(!UniversalApiRules.ValidEndpoint(url)||!ValidProviderModel(id)||string.IsNullOrWhiteSpace(name.Text)||k.Any(char.IsWhiteSpace)){status.Text="Confira nome, URL completa, ID do modelo e chave.";return false;}
            if(MessageBox.Show(w,"Salvar o perfil para "+new Uri(url).Authority+"? Use somente servidores confiáveis. Sua chave será enviada exclusivamente ao endpoint escolhido quando você autorizar uma consulta.","Nova Universal",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return false;
            var all=UniversalProfiles().Profiles.ToList();if(editing==Guid.Empty&&all.Count>=12){status.Text="Limite de 12 perfis.";return false;}
            var profile=new UniversalProfile(editing==Guid.Empty?Guid.NewGuid():editing,name.Text.Trim(),url,id,k,tokens.IsChecked==true);
            all.RemoveAll(v=>v.Id==profile.Id);all.Add(profile);
            try{SaveUniversalRegistry(new(profile.Id,all));Refresh(profile.Id);if(useChat)ChatModel.SelectedIndex=20;if(useCode){ideProvider=20;SaveIdeProvider();ideWindow?.SyncModel();}RefreshAiPanel();status.Text="Perfil salvo e ativo: "+profile.Name+(useChat?" • selecionado no chat":"")+(useCode?" • selecionado no editor":"");return true;}catch{status.Text="Não foi possível salvar perfil.";return false;}
        }
        Btn("Salvar perfil ativo",()=>Save(false,false));Btn("Usar no chat",()=>Save(true,false));Btn("Usar no Nova Code",()=>Save(false,true));
        Btn("Excluir perfil",()=>{if(editing==Guid.Empty||MessageBox.Show(w,"Excluir o perfil e a credencial local?","Nova",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;try{var all=UniversalProfiles().Profiles.Where(v=>v.Id!=editing).ToList();var active=UniversalProfiles().Active==editing?all.FirstOrDefault()?.Id??Guid.Empty:UniversalProfiles().Active;SaveUniversalRegistry(new(active,all));Refresh(active);RefreshAiPanel();status.Text="Perfil removido.";}catch{status.Text="Não foi possível remover."; }});
        Refresh(UniversalProfiles().Active);w.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};w.ShowDialog();
    }
    private async Task<AiReply> CallUniversal(List<Message> history,int generation){
        var profile=ActiveUniversalProfile();
        if(profile==null||!UniversalApiRules.ValidEndpoint(profile.Endpoint)||!ValidProviderModel(profile.Model))return new("Configure um perfil na API universal.",false);
        if(Online.IsChecked!=true||closed||generation!=webCancelGeneration)return new("Consulta interrompida ou conexão desativada.",false);
        if(paidAttempts>=PaidLimit)return new("Limite de consultas potencialmente pagas atingido.",false);
        if(MessageBox.Show(this,"Enviar mensagens e contexto autorizado ao perfil "+profile.Name+"?\nServidor: "+new Uri(profile.Endpoint).Authority+"\nModelo: "+profile.Model+"\nPode haver cobrança. Autorizar esta única consulta?","Nova Universal",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return new("Consulta cancelada.",false);
        if(closed||generation!=webCancelGeneration||!AiRoutingPolicy.CanSendPaid(20,paidAttempts,PaidLimit,true))return new("Consulta interrompida ou limite atingido.",false);
        paidAttempts++;ProviderUsage.Text="Solicitações potencialmente pagas: "+paidAttempts+" / "+PaidLimit;
        try{
            using var req=new HttpRequestMessage(HttpMethod.Post,profile.Endpoint);
            if(profile.Key.Length>0)req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",profile.Key);
            var body=new Dictionary<string,object>{{"model",profile.Model},{"messages",history},{"stream",false},{profile.CompletionTokens?"max_completion_tokens":"max_tokens",CodingActive?4096:1024}};
            req.Content=JsonContent.Create(body);
            using var res=await providerHttp.SendAsync(req,AiTransportToken);
            if(!res.IsSuccessStatusCode)return new("API universal • HTTP "+(int)res.StatusCode+". Confira URL, chave, modelo e cota.",false);
            using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync(AiTransportToken));var answer=doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
            return string.IsNullOrWhiteSpace(answer)?new("API universal retornou resposta vazia.",false):new(answer,true);
        }catch(OperationCanceledException){return new("Consulta cancelada ou tempo limite.",false);}catch{return new("API universal indisponível ou incompatível com Chat Completions.",false);}
    }
}
