using System.Windows;
using System.Net.NetworkInformation;
using System.Text.Json;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private bool connectionPreferencesReady;
    private bool onlineLastFailed;
    private record ConnectionPreferences(bool Online,bool WebSearch,int Model,bool GeminiDefaultApplied=false,bool SmartFallback=true);
    private static string ConnectionPath=>IO.Path.Combine(IO.Path.GetDirectoryName(PreferencesPath)!,"connection-v0810.json");
    private void LoadConnectionPreferences(){
        var p=new ConnectionPreferences(true,true,AiRoutingPolicy.DefaultModel,true);
        try{if(IO.File.Exists(ConnectionPath))p=JsonSerializer.Deserialize<ConnectionPreferences>(IO.File.ReadAllText(ConnectionPath))??p;}catch{}
        if(p.Model==(int)AiProviderId.ChatGptPlan)p=p with{Model=(int)AiProviderId.Ollama};
        SmartFallbackEnabled.IsChecked=p.SmartFallback;Online.IsChecked=p.Online;WebSearch.IsChecked=p.WebSearch;ChatModel.SelectedIndex=AiRoutingPolicy.RestoreModel(p.Model,p.GeminiDefaultApplied);
        connectionPreferencesReady=true;
        SaveConnectionPreferences();UpdateConnectionStatus();
    }
    private void SaveConnectionPreferences(){
        if(!connectionPreferencesReady)return;
        try{
            IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(ConnectionPath)!);
            NovaPreferenceFile.WriteAllText(ConnectionPath,JsonSerializer.Serialize(new ConnectionPreferences(Online.IsChecked==true,WebSearch.IsChecked==true,ChatModel.SelectedIndex,true,SmartFallback)));
        }catch{Status.Text="Não foi possível salvar preferências de conexão.";}
    }
    private void ConnectionChanged(object sender,RoutedEventArgs e){
        if(WebSearch?.IsChecked==false)CancelPublicSearch();
        if(!connectionPreferencesReady)return;
        if(ReferenceEquals(sender,Online)){
            VisionPermissionsChanged(sender,e);
            if(Online.IsChecked!=true){CancelAiTransport();CancelAccountRequests();webCancelGeneration++;}
            if(Online.IsChecked!=true&&conversation)EndConversation(this,new RoutedEventArgs());
            onlineLastFailed=false;
        }
        SaveConnectionPreferences();UpdateConnectionStatus();
    }
    private string ConnectionStatus(){
        if(AiIndex==5)return AiConfigured(5)?"IA local • Ollama configurado":"IA local • configure o modelo";
        if(Online.IsChecked!=true)return "Offline • escolhido";
        if(AiIndex==2)return "Nova Smart API • "+(Online.IsChecked==true?"rota gratuita":"local");
        if(AiIndex>=2)return HasChatProvider?"IA • "+AiProviders[AiIndex].Name:"IA • configure "+AiProviders[AiIndex].Name;
        if(string.IsNullOrWhiteSpace(ApiKey.Password))return "IA online • falta chave Groq";
        if(chatBlockedUntil>DateTimeOffset.UtcNow)return "Offline • limite da API atingido";
        if(!NetworkInterface.GetIsNetworkAvailable())return "Offline • sem conexão";
        if(onlineLastFailed)return "Offline • IA indisponível";
        return "IA online habilitada";
    }
    private void UpdateConnectionStatus(){if(!closed&&Status!=null){Status.Text=ConnectionStatus();RefreshConnectionCards();}}
}