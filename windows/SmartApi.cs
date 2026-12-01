using System.Windows;
using System.Net.Http;
using System.Text.Json;
using System.Text;
using System.Security.Cryptography;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private static readonly HttpClient localDiscovery=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseProxy=false}){Timeout=TimeSpan.FromSeconds(3),MaxResponseContentBufferSize=1_000_000};
    private void SmartFallbackChanged(object sender,RoutedEventArgs e){if(connectionPreferencesReady)SaveConnectionPreferences();}
    private void OpenSmartApi(object sender,RoutedEventArgs e){ShowSettings(sender,e);SettingsTabs.SelectedItem=IntelligenceTab;RefreshSmartStatus();}
    private void UseSmartApi(object sender,RoutedEventArgs e){if(busy)return;ChatModel.SelectedIndex=2;RefreshSmartStatus();}
    private void StartSmartEasy(object sender,RoutedEventArgs e){
        if(busy||closed)return;
        if(AiRoutingPolicy.Chain(2).Any(id=>id!=5&&AiConfigured(id))||localVerified){ChatModel.SelectedIndex=2;SmartFallbackEnabled.IsChecked=true;RefreshSmartStatus();ShowChat(sender,e);return;}
        ConnectOpenRouter(sender,e);
    }
    private void UseEasyPlan(object sender,RoutedEventArgs e){
        if(busy||closed)return;if(!PlanAllowed(planProfile)){ConnectChatGpt(sender,e);return;}
        ChatModel.SelectedIndex=13;RefreshSmartStatus();ShowChat(sender,e);
    }
    private async void UseEasyLocal(object sender,RoutedEventArgs e){
        if(busy||closed)return;busy=true;
        try{
            if(HasOfflineBundle&&!portableLocal){
                if(MessageBox.Show(this,"Iniciar o Ollama incluído no pacote Offline? O serviço ficará restrito a este computador e será encerrado ao sair da Nova.","Nova Offline",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
                portableLocal=true;
            }
            if(await EnsureLocalService(CancellationToken.None,true)&&await DiscoverLocalModel(true)&&!closed){SaveLocalChoice(ReadAiConfig(5).Model);ChatModel.SelectedIndex=5;RefreshAiPanel();ShowChat(sender,e);}
            else if(!closed)OfflineStatus.Text="Nenhum modelo encontrado. Clique em Preparar IA local.";
        }catch{if(!closed)OfflineStatus.Text="Não foi possível iniciar a IA local. Tente Preparar IA local.";}
        finally{busy=false;UpdateConnectionStatus();}
    }
    private void RefreshSmartStatus(){
        if(!providerReady||SmartApiStatus==null||closed)return;
        var now=DateTimeOffset.UtcNow;
        bool configured=AiRoutingPolicy.Chain(2).Any(id=>id!=5&&AiConfigured(id))||localVerified;
        SmartEasyStatus.Text=configured?"Há IAs configuradas. Você pode começar a conversar.":"Conecte uma conta gratuita OpenRouter para começar. Não é necessário copiar uma chave.";
        SmartStartButton.Content=configured?"Começar a conversar":"Conectar e começar";
        RefreshConnectionCards();
        ChatModeButton.Content=AiIndex==2?"IA: Automático":AiIndex==5?"IA: Local":AiIndex==13?"IA: ChatGPT":"IA: "+AiProviders[AiIndex].Name;
        WelcomeConnect.Visibility=(!configured&&!PlanAllowed(planProfile)&&!AiConfigured(AiIndex))?Visibility.Visible:Visibility.Collapsed;
        var lines=AiRoutingPolicy.Chain(2).Where(AiConfigured).Select(id=>AiProviders[id].Name+" • "+(providerCooldown.TryGetValue(id,out var end)&&end>now?"em espera até "+end.ToLocalTime().ToString("HH:mm:ss"):id is 0 or 1 or 12&&chatBlockedUntil>now?"em espera até "+chatBlockedUntil.ToLocalTime().ToString("HH:mm:ss"):"configurado")).ToArray();
        SmartApiStatus.Text=lines.Length==0?"Nenhuma credencial ou modelo detectado. Conecte OpenRouter ou detecte Ollama.":string.Join("\n",lines)+"\nConfigurado não significa cota ou conexão validada.";
    }
    private async Task<bool> DiscoverLocalModel(bool force=false){
        if(!force&&AiConfigured(5))return true;
        try{
            using var res=await localDiscovery.GetAsync(LocalBase+"/api/tags");
            if(!res.IsSuccessStatusCode||closed)return false;
            using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            var candidates=new List<(string Name,long Bytes)>();
            foreach(var item in doc.RootElement.GetProperty("models").EnumerateArray()){
                if(!item.TryGetProperty("name",out var n)||n.ValueKind!=JsonValueKind.String||!item.TryGetProperty("size",out var sz)||!sz.TryGetInt64(out var bytes)||bytes<=0)continue;
                var name=n.GetString()??"";
                if(!ValidProviderModel(name)||IsCloudModel(name)||name.Contains("embed",StringComparison.OrdinalIgnoreCase)||name.Contains("rerank",StringComparison.OrdinalIgnoreCase))continue;
                if(item.TryGetProperty("remote_host",out var remote)&&remote.ValueKind!=JsonValueKind.Null&&!(remote.ValueKind==JsonValueKind.String&&string.IsNullOrEmpty(remote.GetString())))continue;
                candidates.Add((name,bytes));
            }
            if(candidates.Count==0)return false;
            var chosen=candidates.FirstOrDefault(m=>m.Name==ReadAiConfig(5).Model);if(string.IsNullOrEmpty(chosen.Name))chosen=candidates.OrderBy(m=>m.Bytes).ThenBy(m=>m.Name,StringComparer.Ordinal).First();
            providerConfigs[5]=new AiConfig(chosen.Name,"");localVerified=true;RefreshSmartStatus();return true;
        }catch{return false;}
    }
    private async void DetectSmartLocal(object sender,RoutedEventArgs e){
        if(busy||closed)return;busy=true;
        try{bool found=await DiscoverLocalModel();if(closed)return;RefreshAiPanel();ProviderHint.Text=found?"Modelo Ollama local: "+ReadAiConfig(5).Model+" (detecção nesta sessão).":"Nenhum modelo local detectado. Use Preparar IA local para instalar e baixar um modelo.";}
        finally{busy=false;}
    }
    private static string ReadExistingKey(params string[] names){
        foreach(var name in names){var key=Environment.GetEnvironmentVariable(name)?.Trim();if(!string.IsNullOrWhiteSpace(key)&&key.Length<=4096&&!key.Any(char.IsWhiteSpace))return key;}
        return "";
    }
    private void ImportSmartKeys(object sender,RoutedEventArgs e){
        if(busy||closed)return;
        if(MessageBox.Show(this,"Importar chaves já presentes nas variáveis de ambiente deste processo para rotas gratuitas? Confirme que as contas não têm cobrança/faturamento habilitado. Não substitui chaves salvas. A Nova não lê senhas ou cookies e não envia mensagens nesta operação.","Nova Smart API • importar",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
        var imports=new (int Id,string[] Names)[]{(0,new[]{"GROQ_API_KEY"}),(3,new[]{"GEMINI_API_KEY","GOOGLE_API_KEY"}),(4,new[]{"OPENROUTER_API_KEY"}),(14,new[]{"CEREBRAS_API_KEY"}),(15,new[]{"MISTRAL_API_KEY"}),(16,new[]{"SAMBANOVA_API_KEY"})};
        int count=0,errors=0;
        foreach(var entry in imports){
            try{
                if(AiConfigured(entry.Id))continue;
                var key=ReadExistingKey(entry.Names);if(key.Length==0)continue;
                if(entry.Id==0){
                    IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(KeyPath)!);
                    var temp=KeyPath+".tmp";IO.File.WriteAllBytes(temp,ProtectedData.Protect(Encoding.UTF8.GetBytes(key),null,DataProtectionScope.CurrentUser));IO.File.Move(temp,KeyPath,true);ApiKey.Password=key;chatBlockedUntil=DateTimeOffset.MinValue;
                }else{
                    var cfg=new AiConfig(AiProviders[entry.Id].DefaultModel,key);
                    var path=ProviderPath(entry.Id);IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(path)!);var temp=path+".tmp";
                    IO.File.WriteAllBytes(temp,ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(cfg),null,DataProtectionScope.CurrentUser));IO.File.Move(temp,path,true);providerConfigs[entry.Id]=cfg;
                }
                approvedFreeProviders.Remove(entry.Id);providerCooldown.Remove(entry.Id);count++;
            }catch{errors++;}
        }
        if(count>0)ChatModel.SelectedIndex=2;
        RefreshAiPanel();ProviderHint.Text=count+" credencial(is) importada(s) e protegida(s). "+errors+" falha(s). Nenhuma chave criada sem autorização; nenhum teste de rede realizado.";
        UpdateConnectionStatus();
    }
}
