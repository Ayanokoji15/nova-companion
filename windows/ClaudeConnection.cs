using System.Windows;
using System.Windows.Controls;
using System.Net.Http;
using System.Text.Json;
using System.Security.Cryptography;
using System.Diagnostics;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private static readonly HttpClient claudeCodeHttp=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromMinutes(3),MaxResponseContentBufferSize=2_000_000};
    private string IdeProviderPath=>IO.Path.Combine(IO.Path.GetDirectoryName(PreferencesPath)!,"ide-provider.txt");
    private void LoadIdeProvider(){try{if(IO.File.Exists(IdeProviderPath)&&int.TryParse(IO.File.ReadAllText(IdeProviderPath),out var id)&&id>=0&&id<AiProviders.Length)ideProvider=id==(int)AiProviderId.ChatGptPlan?(int)AiProviderId.Ollama:id;}catch{}ideWindow?.SyncModel();}
    private void SaveIdeProvider(){try{IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(IdeProviderPath)!);NovaPreferenceFile.WriteAllText(IdeProviderPath,ideProvider.ToString());}catch{Status.Text="Não foi possível salvar a IA de programação.";}}
    private static object ClaudeProjectFormat()=>new{format=new{type="json_schema",schema=new{type="object",additionalProperties=false,required=new[]{"summary","changes"},properties=new{summary=new{type="string"},changes=new{type="array",items=new{type="object",additionalProperties=false,required=new[]{"path","operation","content","edits"},properties=new{path=new{type="string"},operation=new{type="string",@enum=new[]{"replace","create","patch"}},content=new{type="string"},edits=new{type="array",items=new{type="object",additionalProperties=false,required=new[]{"old","new"},properties=new{old=new{type="string"},@new=new{type="string"}}}}}}}}}}};
    private void ConfigureClaude(object sender,RoutedEventArgs e){
        if(busy||listening||closed)return;
        var cfg=ReadAiConfig(8);
        var w=new Window{Owner=this,Title="Claude • IA para programação",Width=610,Height=570,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,Foreground=Foreground,MinWidth=500,MinHeight=450};
        var panel=new StackPanel{Margin=new Thickness(20)};
        TextBlock Label(string value)=>new(){Text=value,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,6),Foreground=Foreground};
        panel.Children.Add(new TextBlock{Text="Claude para o Nova Code",FontSize=24,FontWeight=FontWeights.SemiBold,Foreground=Foreground});
        panel.Children.Add(Label("Conecte sua própria chave da API Anthropic. A programação usa uma IA independente do chat; cada consulta paga exige confirmação. Não conectamos cookies ou credenciais da assinatura Claude."));
        var key=new PasswordBox{Password=cfg.Key,MaxLength=4096,Margin=new Thickness(0,4,0,6)};
        panel.Children.Add(Label("Chave de API Anthropic"));panel.Children.Add(key);
        var links=new WrapPanel();var console=new Button{Content="Criar chave oficial",Margin=new Thickness(0,0,8,0)};console.Click+=(_,_)=>{try{Process.Start(new ProcessStartInfo("https://platform.claude.com/settings/keys"){UseShellExecute=true});}catch{}};
        var import=new Button{Content="Usar chave do ambiente",Margin=new Thickness(0,0,8,0)};import.Click+=(_,_)=>{var value=Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")?.Trim();if(!string.IsNullOrWhiteSpace(value))key.Password=value;else MessageBox.Show(w,"Variável ANTHROPIC_API_KEY não encontrada.","Claude");};links.Children.Add(console);links.Children.Add(import);panel.Children.Add(links);
        panel.Children.Add(Label("Modelo (carregue a lista real da sua conta)"));
        var model=new ComboBox{IsEditable=true,Text=cfg.Model,Margin=new Thickness(0,4,0,6)};panel.Children.Add(model);
        var status=Label("A lista de modelos valida a chave sem enviar código do projeto.");var verify=new Button{Content="Verificar chave e listar modelos",Margin=new Thickness(0,4,0,4)};
        var save=new Button{Content="Salvar e usar no Nova Code",Margin=new Thickness(0,8,0,4),IsDefault=true};
        var remove=new Button{Content="Remover chave salva",Margin=new Thickness(0,4,0,4)};
        bool checking=false;string validatedKey="";var validatedModels=new HashSet<string>(StringComparer.Ordinal);
        verify.Click+=async (_,_)=>{
            if(checking)return;if(Online.IsChecked!=true){status.Text="Ative conexão online nas configurações.";return;}
            string k=key.Password.Trim();if(k.Length==0||k.Any(char.IsWhiteSpace)){status.Text="Informe uma chave válida.";return;}
            checking=true;verify.IsEnabled=false;save.IsEnabled=false;remove.IsEnabled=false;key.IsEnabled=false;model.IsEnabled=false;validatedKey="";validatedModels.Clear();status.Text="Consultando catálogo oficial...";
            try{
                using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(25));using var req=new HttpRequestMessage(HttpMethod.Get,"https://api.anthropic.com/v1/models?limit=100");req.Headers.Add("x-api-key",k);req.Headers.Add("anthropic-version","2023-06-01");
                using var res=await claudeCodeHttp.SendAsync(req,timeout.Token);
                if(!res.IsSuccessStatusCode){status.Text="Anthropic HTTP "+(int)res.StatusCode+". Confira chave e permissões.";return;}
                using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync(timeout.Token));
                var ids=doc.RootElement.GetProperty("data").EnumerateArray().Select(v=>v.GetProperty("id").GetString()??"").Where(v=>v.StartsWith("claude-",StringComparison.Ordinal)&&ValidProviderModel(v)).Distinct().ToArray();
                if(ids.Length==0){status.Text="Nenhum modelo Claude encontrado.";return;}
                string previous=model.Text;model.ItemsSource=ids;model.SelectedItem=ids.Contains(previous)?previous:ids.FirstOrDefault(v=>v.Contains("sonnet",StringComparison.OrdinalIgnoreCase))??ids[0];validatedModels=new(ids,StringComparer.Ordinal);validatedKey=k;status.Text=ids.Length+" modelos encontrados. Escolha Sonnet para equilíbrio ou Opus para tarefas difíceis. Custos variam.";
            }catch{status.Text="Não foi possível consultar a Anthropic.";}finally{checking=false;verify.IsEnabled=true;save.IsEnabled=true;remove.IsEnabled=true;key.IsEnabled=true;model.IsEnabled=true;}
        };
        save.Click+=(_,_)=>{
            string k=key.Password.Trim(),id=model.Text.Trim();
            if(k!=validatedKey||!validatedModels.Contains(id)){status.Text="Verifique a chave e selecione um modelo retornado pela API antes de salvar.";return;}
            try{
                var value=new AiConfig(id,k);var path=ProviderPath(8);IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(path)!);IO.File.WriteAllBytes(path+".tmp",ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(value),null,DataProtectionScope.CurrentUser));IO.File.Move(path+".tmp",path,true);
                providerConfigs[8]=value;providerCooldown.Remove(8);ideProvider=8;SaveIdeProvider();ideWindow?.SyncModel();RefreshAiPanel();w.DialogResult=true;
            }catch{status.Text="Não foi possível guardar a chave protegida.";}
        };
        remove.Click+=(_,_)=>{if(MessageBox.Show(w,"Remover a chave Anthropic deste PC? Isso não revoga a chave no provedor.","Claude",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;try{IO.File.Delete(ProviderPath(8));providerConfigs.Remove(8);providerCooldown.Remove(8);if(ideProvider==8){ideProvider=2;SaveIdeProvider();}ideWindow?.SyncModel();RefreshAiPanel();key.Clear();validatedKey="";validatedModels.Clear();status.Text="Chave removida."; }catch{status.Text="Não foi possível remover a chave.";}};
        w.Closing+=(_,args)=>{if(checking)args.Cancel=true;};
        panel.Children.Add(verify);panel.Children.Add(status);panel.Children.Add(save);panel.Children.Add(remove);
        w.Content=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=panel};w.ShowDialog();
    }
}
