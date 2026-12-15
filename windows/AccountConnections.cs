using System.Windows;
using System.Net;
using System.Net.Sockets;
using System.Net.Http;
using System.Net.Http.Json;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private static readonly HttpClient accountHttp=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(30),MaxResponseContentBufferSize=2_000_000};
    private CancellationTokenSource? accountOperation;
    private string AccountDirectory=>IO.Path.Combine(IO.Path.GetDirectoryName(PreferencesPath)!,"account-connections");
    private string AccountFile(string name)=>IO.Path.Combine(AccountDirectory,name);
    private void WriteAccount<T>(string name,T data){
        NovaProtectedStorage.WriteJson(AccountFile(name),data);
    }
    private T? ReadAccount<T>(string name) where T:class {
        var path=AccountFile(name);
        if(!IO.File.Exists(path))return null;
        return NovaProtectedStorage.ReadJson<T>(path);
    }
    private static string B64Url(byte[] bytes)=>Convert.ToBase64String(bytes).TrimEnd('=').Replace('+','-').Replace('/','_');
    private static string RandomOAuth()=>B64Url(RandomNumberGenerator.GetBytes(32));
    private static string QueryString(IEnumerable<KeyValuePair<string,string>> fields)=>string.Join("&",fields.Select(x=>Uri.EscapeDataString(x.Key)+"="+Uri.EscapeDataString(x.Value)));
    private static string AccountField(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
    private void AccountBrowser(string url)=>Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
    private async Task<Dictionary<string,string>> OAuthCallback(Func<string,string,string,string> authorizationUrl,CancellationToken token){
        var verifier=RandomOAuth();var state=RandomOAuth();
        var challenge=B64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        using var listener=new TcpListener(IPAddress.Loopback,0);
        listener.Server.ExclusiveAddressUse=true;listener.Start(8);
        int port=((IPEndPoint)listener.LocalEndpoint).Port;
        string callback="http://127.0.0.1:"+port+"/auth/callback";
        AccountBrowser(authorizationUrl(callback,state,challenge));
        while(true){
            using var client=await listener.AcceptTcpClientAsync(token);
            using var shortWait=CancellationTokenSource.CreateLinkedTokenSource(token);shortWait.CancelAfter(TimeSpan.FromSeconds(8));
            try{
                using var stream=client.GetStream();
                var buffer=new byte[16384];int used=0;string header="";
                while(used<buffer.Length){
                    int n=await stream.ReadAsync(buffer.AsMemory(used),shortWait.Token);if(n==0)break;used+=n;
                    header=Encoding.ASCII.GetString(buffer,0,used);if(header.Contains("\r\n\r\n",StringComparison.Ordinal))break;
                }
                var lines=header.Split("\r\n");var request=lines[0].Split(' ');
                var hosts=lines.Where(l=>l.StartsWith("Host:",StringComparison.OrdinalIgnoreCase)).ToArray();var host=hosts.Length==1?hosts[0][5..].Trim():null;
                var valid=header.Contains("\r\n\r\n",StringComparison.Ordinal)&&request.Length==3&&request[0]=="GET"&&request[1].StartsWith("/auth/callback?",StringComparison.Ordinal)&&host=="127.0.0.1:"+port&&Uri.TryCreate("http://127.0.0.1:"+port+request[1],UriKind.Absolute,out _);
                var q=valid?System.Web.HttpUtility.ParseQueryString(new Uri("http://127.0.0.1:"+port+request[1]).Query):null;
                valid=valid&&q?.GetValues("state") is string[] states&&states.Length==1&&NovaSecurityRules.FixedState(states[0],state);
                var body=Encoding.UTF8.GetBytes(valid?"Autorização recebida. Volte à Nova para verificar o resultado.":"Solicitação não reconhecida. Volte à Nova e mantenha a janela aberta.");
                var response=Encoding.ASCII.GetBytes("HTTP/1.1 "+(valid?"200 OK":"400 Bad Request")+"\r\nContent-Type: text/plain; charset=utf-8\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nConnection: close\r\nContent-Length: "+body.Length+"\r\n\r\n");
                await stream.WriteAsync(response,shortWait.Token);await stream.WriteAsync(body,shortWait.Token);
                if(!valid)continue;
                if(!string.IsNullOrEmpty(q!["error"])||q.GetValues("code") is not {Length:1} codes||!NovaSecurityRules.ValidOAuthCode(codes[0])||q.GetValues("client_id") is {Length:>1})throw new InvalidOperationException("Autorização recusada.");
                return new(){{"code",q["code"]!},{"client_id",q["client_id"]??""},{"verifier",verifier},{"redirect_uri",callback}};
            }catch(OperationCanceledException) when(!token.IsCancellationRequested){}catch(IO.IOException){}
        }
    }
    private async Task<JsonDocument> AccountJson(HttpRequestMessage req,CancellationToken token){
        using var response=await accountHttp.SendAsync(req,token);
        if(!response.IsSuccessStatusCode)throw new InvalidOperationException("Serviço retornou HTTP "+(int)response.StatusCode+".");
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
    }
    private void CancelAccountOperation(object sender,RoutedEventArgs e){accountOperation?.Cancel();}
    private void CancelAccountRequests(){accountOperation?.Cancel();}
    private async void ConnectOpenRouter(object sender,RoutedEventArgs e){
        if(busy||closed)return;
        if(MessageBox.Show(this,"Conectar sua conta OpenRouter pelo navegador oficial? A Nova receberá uma chave autorizada por você e usará somente a rota openrouter/free. Revogue a chave no OpenRouter quando desejar.","Nova • OpenRouter",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        busy=true;using var cts=new CancellationTokenSource(TimeSpan.FromMinutes(10));accountOperation=cts;
        try{
            SetAccountProgress(4);
            var callback=await OAuthCallback((redirect,state,challenge)=>"https://openrouter.ai/auth?"+QueryString(new Dictionary<string,string>{{"callback_url",redirect+"?state="+Uri.EscapeDataString(state)},{"code_challenge",challenge},{"code_challenge_method","S256"},{"key_label","Nova Companion Free"}}),cts.Token);
            using var req=new HttpRequestMessage(HttpMethod.Post,"https://openrouter.ai/api/v1/auth/keys"){Content=JsonContent.Create(new{code=callback["code"],code_verifier=callback["verifier"],code_challenge_method="S256"})};
            using var response=await AccountJson(req,cts.Token);var key=AccountField(response.RootElement,"key");if(closed||cts.IsCancellationRequested||string.IsNullOrWhiteSpace(key))throw new InvalidOperationException();
            var cfg=new AiConfig(AiProviders[4].DefaultModel,key);
            IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(ProviderPath(4))!);
            NovaProtectedStorage.WriteJson(ProviderPath(4),cfg);
            providerConfigs[4]=cfg;routerVerified=true;routerStateMessage="Autorização concluída. Rota gratuita selecionada.";approvedFreeProviders.Remove(4);providerCooldown.Remove(4);ChatModel.SelectedIndex=2;RefreshAiPanel();ProviderHint.Text="Conta OpenRouter autorizada. Chave protegida neste PC. Nova Smart API selecionada.";ShowChat(this,new RoutedEventArgs());
        }catch(OperationCanceledException){routerVerified=false;routerStateMessage="Login cancelado ou expirado. Tente novamente.";}catch{routerVerified=false;routerStateMessage="Conexão não confirmada. Tente novamente ou configure a chave manualmente.";}
        finally{accountOperation=null;busy=false;accountLoginKind=0;RefreshConnectionCards();UpdateConnectionStatus();}
    }
    private void OpenProviderPortal(object sender,RoutedEventArgs e){
        var url=AiIndex switch{3 or 9 or 11=>"https://aistudio.google.com/apikey",4 or 17 or 19=>"https://openrouter.ai/settings/keys",14=>"https://cloud.cerebras.ai/",15=>"https://console.mistral.ai/",16 or 18=>"https://cloud.sambanova.ai/",6=>"https://platform.openai.com/api-keys",7=>"https://console.x.ai/",8=>"https://console.anthropic.com/",10=>"https://platform.deepseek.com/api_keys",5=>"https://ollama.com/",_=>"https://console.groq.com/keys"};
        try{AccountBrowser(url);}catch{ProviderHint.Text="Não consegui abrir o portal do provedor.";}
    }
}
