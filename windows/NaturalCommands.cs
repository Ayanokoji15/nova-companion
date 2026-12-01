using System.Windows;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.Net.Http;
namespace NovaCompanion;
public partial class MainWindow {
    private string CleanCommand(string text){
        var t=Regex.Replace(text.Trim(),@"^(?:(?:"+Regex.Escape(AssistantName)+@"|Nova|olá|oi|ei)[, ]+)+","",RegexOptions.IgnoreCase);
        return Regex.Replace(t,@"^(?:(?:por favor|me fale|me diga|me informe|voc[eê] pode|voc[eê] poderia|poderia|pode|consegue)[, ]+)+","",RegexOptions.IgnoreCase).Trim().TrimEnd('?','!','.');
    }
    private string? NavigateCommand(string text){
        var t=CleanCommand(text);
        var m=Regex.Match(t,@"^(?:abr[ae]|abrir|mostr[ae]|mostrar|v[aá] para|ir para)\s+(?:as? |os? )?(configura[çc][õo]es|nova vision|vis[aã]o|conversas?|chat|a[çc][õo]es r[aá]pidas|nova jarvis|jarvis)(?: da nova)?$",RegexOptions.IgnoreCase);
        if(!m.Success)return null;
        var target=m.Groups[1].Value.ToLowerInvariant();
        if(target.StartsWith("configura"))ShowSettings(this,new RoutedEventArgs());
        else if(target=="nova vision"||target.StartsWith("vis"))ShowVision(this,new RoutedEventArgs());
        else if(target.StartsWith("aç")||target.StartsWith("ac")||target.EndsWith("jarvis"))ShowActions(this,new RoutedEventArgs());
        else ShowChat(this,new RoutedEventArgs());
        return "Abri "+target+".";
    }
    private string? DirectSearchQuery(string text){
        var m=Regex.Match(CleanCommand(text),@"^(?:pesquise|pesquisar|procure|buscar|busque|encontre)\s+(?:na internet |na web )?(?:sobre )?(.+)$",RegexOptions.IgnoreCase);
        return m.Success?m.Groups[1].Value.Trim():null;
    }
    private string SelectedChatModel=>ChatModel.SelectedIndex==1?"openai/gpt-oss-120b":"openai/gpt-oss-20b";
    private void ChangeChatModel(object sender,System.Windows.Controls.SelectionChangedEventArgs e){if(providerReady&&busy){webCancelGeneration++;CancelAiTransport();CancelPublicSearch();}chatError="";onlineLastFailed=false;if(connectionPreferencesReady){SaveConnectionPreferences();UpdateConnectionStatus();}if(providerReady)RefreshAiPanel();ideWindow?.SyncModel();}
    private async Task<string> ReadGroqCode(HttpResponseMessage res){
        try{using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync());var err=doc.RootElement.GetProperty("error");if(err.TryGetProperty("code",out var code)&&code.ValueKind==JsonValueKind.String){var s=code.GetString()??"";if(Regex.IsMatch(s,@"^[a-zA-Z0-9_-]{1,80}$"))return s;}}catch{}return "";
    }
    private async Task<string> PlainChat(string key,List<object> history,string model){
        using var req=new HttpRequestMessage(HttpMethod.Post,"https://api.groq.com/openai/v1/chat/completions");
        req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",key.Trim());
        req.Content=System.Net.Http.Json.JsonContent.Create(new{model,messages=history,max_completion_tokens=1024,reasoning_effort="low",include_reasoning=false});
        using var res=await http.SendAsync(req,AiTransportToken);if(!res.IsSuccessStatusCode){RecordChatError(res);var code=await ReadGroqCode(res);if(code.Length>0)chatError+=" ("+code+")";res.EnsureSuccessStatusCode();}
        using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync());return doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()??"Sem resposta.";
    }
}