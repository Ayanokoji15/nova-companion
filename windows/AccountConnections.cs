using System.Windows;
using System.Net;
using System.Net.Sockets;
using System.Net.Http;
using System.Net.Http.Json;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private const string OaiIssuer="https://auth.openai.com";
    private const string OaiResource="https://api.openai.com/v1";
    private const string OaiToken=OaiIssuer+"/api/accounts/oauth/token";
    private const string OaiPlanScope="chatgpt.tokens.use.direct";
    private static readonly HttpClient accountHttp=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(30),MaxResponseContentBufferSize=2_000_000};
    private sealed record PlanProfile(string ClientId,string Subject,string Email,string Access,string Refresh,string IdToken,string Scope,DateTimeOffset Expires);
    private sealed record PlanModel(string Slug,string Name){public override string ToString()=>Name;}
    private PlanProfile? planProfile;
    private CancellationTokenSource? accountOperation;
    private bool planContextApproved;
    private string AccountDirectory=>IO.Path.Combine(IO.Path.GetDirectoryName(PreferencesPath)!,"account-connections");
    private string AccountFile(string name)=>IO.Path.Combine(AccountDirectory,name);
    private static string B64Url(byte[] bytes)=>Convert.ToBase64String(bytes).TrimEnd('=').Replace('+','-').Replace('/','_');
    private static string RandomOAuth()=>B64Url(RandomNumberGenerator.GetBytes(32));
    private static string QueryString(IEnumerable<KeyValuePair<string,string>> fields)=>string.Join("&",fields.Select(x=>Uri.EscapeDataString(x.Key)+"="+Uri.EscapeDataString(x.Value)));
    private static string AccountField(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
    private static bool PlanAllowed(PlanProfile? p)=>p!=null&&p.Scope.Split(' ',StringSplitOptions.RemoveEmptyEntries).Contains(OaiPlanScope)&&p.Scope.Split(' ',StringSplitOptions.RemoveEmptyEntries).Contains("resource.invoke")&&!string.IsNullOrWhiteSpace(p.Access);
    private void WriteAccount<T>(string name,T data){
        IO.Directory.CreateDirectory(AccountDirectory);
        var path=AccountFile(name);var temp=path+".tmp";
        IO.File.WriteAllBytes(temp,ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(data),null,DataProtectionScope.CurrentUser));
        IO.File.Move(temp,path,true);
    }
    private T? ReadAccount<T>(string name) where T:class {
        var path=AccountFile(name);
        if(!IO.File.Exists(path))return null;
        return JsonSerializer.Deserialize<T>(ProtectedData.Unprotect(IO.File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser));
    }
    private IO.FileStream LockAccount(){
        IO.Directory.CreateDirectory(AccountDirectory);
        return new IO.FileStream(AccountFile("session.lock"),IO.FileMode.OpenOrCreate,IO.FileAccess.ReadWrite,IO.FileShare.None);
    }
    private string HostId(){
        var id=ReadAccount<string>("host.dpapi");
        if(id!=null)return id;
        id="urn:uuid:"+Guid.NewGuid().ToString("D");WriteAccount("host.dpapi",id);return id;
    }
    private void InitAccounts(){
        try{planProfile=ReadAccount<PlanProfile>("chatgpt.dpapi");}catch{planProfile=null;}
        RefreshAccountStatus();
    }
    private void RefreshAccountStatus(){
        if(ChatGptAccountStatus==null)return;
        ChatGptAccountStatus.Text=PlanAllowed(planProfile)?"Conta conectada localmente • "+planProfile!.Email+"\nFranquia do ChatGPT autorizada; disponibilidade será confirmada na consulta.":planProfile!=null?"Conta identificada, mas uso do plano não autorizado. Conecte novamente.":"Nenhuma conta ChatGPT conectada.";
        ChatGptSignOut.IsEnabled=planProfile!=null;
        ChatGptRefreshModels.IsEnabled=PlanAllowed(planProfile);RefreshSmartStatus();
    }
    private void AccountBrowser(string url)=>Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
    private void ManageChatGptUsage(object sender,RoutedEventArgs e){try{AccountBrowser("https://chatgpt.com/#settings/Usage");}catch{ChatGptAccountStatus.Text="Abra ChatGPT > Configurações > Uso pelo navegador.";} }
    private void ManageChatGptConnection(object sender,RoutedEventArgs e){try{AccountBrowser("https://chatgpt.com/#settings/Security");}catch{ChatGptAccountStatus.Text="Abra ChatGPT > Configurações > Segurança e login.";} }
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
                var host=lines.FirstOrDefault(l=>l.StartsWith("Host:",StringComparison.OrdinalIgnoreCase))?[5..].Trim();
                var valid=header.Contains("\r\n\r\n",StringComparison.Ordinal)&&request.Length==3&&request[0]=="GET"&&request[1].StartsWith("/auth/callback?",StringComparison.Ordinal)&&host=="127.0.0.1:"+port&&Uri.TryCreate("http://127.0.0.1:"+port+request[1],UriKind.Absolute,out _);
                var q=valid?System.Web.HttpUtility.ParseQueryString(new Uri("http://127.0.0.1:"+port+request[1]).Query):null;
                valid=valid&&q?.GetValues("state") is string[] states&&states.Length==1&&states[0]==state;
                var body=Encoding.UTF8.GetBytes(valid?"Autorização recebida. Volte à Nova para verificar o resultado.":"Solicitação não reconhecida. Volte à Nova e mantenha a janela aberta.");
                var response=Encoding.ASCII.GetBytes("HTTP/1.1 "+(valid?"200 OK":"400 Bad Request")+"\r\nContent-Type: text/plain; charset=utf-8\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nConnection: close\r\nContent-Length: "+body.Length+"\r\n\r\n");
                await stream.WriteAsync(response,shortWait.Token);await stream.WriteAsync(body,shortWait.Token);
                if(!valid)continue;
                if(!string.IsNullOrEmpty(q!["error"])||string.IsNullOrEmpty(q["code"]))throw new InvalidOperationException("Autorização recusada.");
                return new(){{"code",q["code"]!},{"client_id",q["client_id"]??""},{"verifier",verifier},{"redirect_uri",callback}};
            }catch(OperationCanceledException) when(!token.IsCancellationRequested){}catch(IO.IOException){}
        }
    }
    private async Task<JsonDocument> AccountJson(HttpRequestMessage req,CancellationToken token){
        using var response=await accountHttp.SendAsync(req,token);
        if(!response.IsSuccessStatusCode)throw new InvalidOperationException("Serviço retornou HTTP "+(int)response.StatusCode+".");
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
    }
    private async Task<JsonDocument> OaiExchange(Dictionary<string,string> form,CancellationToken token){
        using var req=new HttpRequestMessage(HttpMethod.Post,OaiToken){Content=new FormUrlEncodedContent(form)};
        return await AccountJson(req,token);
    }
    private async Task<string> DiscoveryEndpoint(string property,CancellationToken token){
        using var req=new HttpRequestMessage(HttpMethod.Get,OaiIssuer+"/.well-known/openid-configuration");
        using var doc=await AccountJson(req,token);
        var url=AccountField(doc.RootElement,property);
        if(AccountField(doc.RootElement,"issuer")!=OaiIssuer||!Uri.TryCreate(url,UriKind.Absolute,out var u)||u.Scheme!="https"||u.Host!="auth.openai.com"||u.UserInfo.Length!=0||!u.IsDefaultPort)throw new InvalidOperationException("Configuração de identidade inválida.");
        return url;
    }
    private async Task<(string Subject,string Email)> VerifyIdentity(string idToken,string client,string nonce,CancellationToken token){
        var endpoint=await DiscoveryEndpoint("jwks_uri",token);
        using var req=new HttpRequestMessage(HttpMethod.Get,endpoint);using var keys=await AccountJson(req,token);
        var handler=new JwtSecurityTokenHandler{MapInboundClaims=false};
        var principal=handler.ValidateToken(idToken,new TokenValidationParameters{
            ValidateIssuer=true,ValidIssuer=OaiIssuer,ValidateAudience=true,ValidAudience=client,
            ValidateLifetime=true,RequireExpirationTime=true,RequireSignedTokens=true,ValidateIssuerSigningKey=true,
            IssuerSigningKeys=new JsonWebKeySet(keys.RootElement.GetRawText()).GetSigningKeys(),
            ValidAlgorithms=new[]{SecurityAlgorithms.RsaSha256,SecurityAlgorithms.RsaSha384,SecurityAlgorithms.RsaSha512,SecurityAlgorithms.EcdsaSha256},
            ClockSkew=TimeSpan.FromMinutes(1)
        },out var validated);
        string Claim(string k)=>principal.FindFirst(k)?.Value??"";
        if(Claim("nonce")!=nonce||string.IsNullOrWhiteSpace(Claim("sub")))throw new InvalidOperationException("Identidade retornada não corresponde à autorização.");
        if(validated is JwtSecurityToken jwt&&jwt.Audiences.Count()>1&&Claim("azp")!=client)throw new InvalidOperationException("Identidade retornada não corresponde ao cliente.");
        return (Claim("sub"),Claim("email"));
    }
    private static DateTimeOffset Expiry(JsonElement j){
        if(!j.TryGetProperty("expires_in",out var seconds)||!seconds.TryGetInt32(out int ttl)||ttl<=0)throw new InvalidOperationException("Validade da sessão ausente.");
        return DateTimeOffset.UtcNow.AddSeconds(Math.Min(ttl,3600));
    }
    private async void ConnectChatGpt(object sender,RoutedEventArgs e){
        if(busy||closed)return;
        if(MessageBox.Show(this,"A Nova abrirá o navegador oficial da OpenAI. O login é feito lá. Você pode autorizar o uso de sua franquia ChatGPT; o texto da conversa e o perfil ativo serão enviados somente quando você usar esse modelo. Tokens ficam criptografados neste PC. Não é acesso ao histórico do ChatGPT. Confira limites e créditos em Configurações > Uso. A Nova não contrata serviços nem compra créditos.","Nova • conectar conta",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        busy=true;using var cts=new CancellationTokenSource(TimeSpan.FromMinutes(10));accountOperation=cts;
        try{
            using var guard=LockAccount();
            var old=ReadAccount<PlanProfile>("chatgpt.dpapi");
            var registration=old?.ClientId??ReadAccount<string>("chatgpt-client.dpapi");
            var host=HostId();var nonce=RandomOAuth();
            planVerified=false;ChatGptAccountStatus.Text="Conclua o login no navegador oficial.";SetAccountProgress(13);
            var callback=await OAuthCallback((redirect,state,challenge)=>{
                var query=new Dictionary<string,string>{{"client_id",registration??"dynamic_agent_client"},{"ext_agent_host_id",host},{"response_type","code"},{"redirect_uri",redirect},{"scope","openid profile email offline_access resource.invoke chatgpt.tokens.use.direct"},{"resource",OaiResource},{"state",state},{"nonce",nonce},{"code_challenge_method","S256"},{"code_challenge",challenge}};
                if(registration==null)query["agent_name_hint"]="Nova Companion";
                else if(old!=null&&!string.IsNullOrWhiteSpace(old.IdToken))query["id_token_hint"]=old.IdToken;
                return OaiIssuer+"/api/accounts/authorize?"+QueryString(query);
            },cts.Token);
            var client=string.IsNullOrEmpty(callback["client_id"])?registration:callback["client_id"];
            if(string.IsNullOrWhiteSpace(client)||client=="dynamic_agent_client"||(registration!=null&&client!=registration))throw new InvalidOperationException("Registro de cliente inválido.");
            WriteAccount("chatgpt-client.dpapi",client);
            using var response=await OaiExchange(new(){{"grant_type","authorization_code"},{"client_id",client},{"code",callback["code"]},{"code_verifier",callback["verifier"]},{"redirect_uri",callback["redirect_uri"]},{"resource",OaiResource}},cts.Token);
            var j=response.RootElement;var idToken=AccountField(j,"id_token");
            var identity=await VerifyIdentity(idToken,client,nonce,cts.Token);
            if(old!=null&&old.Subject!=identity.Subject)throw new InvalidOperationException("Outra conta retornou. Desconecte a anterior primeiro.");
            var savedSubject=ReadAccount<string>("chatgpt-subject.dpapi");
            if(savedSubject!=null&&savedSubject!=identity.Subject)throw new InvalidOperationException("Identidade diferente da conta registrada.");
            var p=new PlanProfile(client,identity.Subject,identity.Email,AccountField(j,"access_token"),AccountField(j,"refresh_token"),idToken,AccountField(j,"scope"),Expiry(j));
            if(!AccountField(j,"token_type").Equals("Bearer",StringComparison.OrdinalIgnoreCase)||string.IsNullOrEmpty(p.Access))throw new InvalidOperationException("Credencial inválida.");
            cts.Token.ThrowIfCancellationRequested();
            WriteAccount("chatgpt-subject.dpapi",identity.Subject);WriteAccount("chatgpt.dpapi",p);planProfile=p;planContextApproved=false;
            if(PlanAllowed(p)){ChatGptModel.ItemsSource=null;ChatModel.SelectedIndex=13;try{await LoadPlanModels(p,cts.Token);}catch{RefreshAccountStatus();ChatGptAccountStatus.Text+="\nLista de modelos indisponível. Use Atualizar modelos.";return;}}
            RefreshAccountStatus();
        }catch(OperationCanceledException){ChatGptAccountStatus.Text="Conexão cancelada ou tempo limite. Nenhum login confirmado nesta tentativa.";}
        catch{planVerified=false;ChatGptAccountStatus.Text="Não foi possível concluir ou verificar a conexão. Reabra o login na Nova, mantenha o aplicativo aberto e confira a elegibilidade do plano. Não envie senhas ou tokens ao suporte.";}
        finally{accountOperation=null;busy=false;accountLoginKind=0;RefreshConnectionCards();UpdateConnectionStatus();}
    }
    private async Task<PlanProfile?> RenewPlan(CancellationToken token){
        var p=ReadAccount<PlanProfile>("chatgpt.dpapi");
        if(planProfile!=null&&p!=null&&(p.ClientId!=planProfile.ClientId||p.Subject!=planProfile.Subject)){planProfile=null;planContextApproved=false;ChatGptModel.ItemsSource=null;RefreshAccountStatus();return null;}
        planProfile=p;
        if(!PlanAllowed(p))return null;
        if(p!.Expires>DateTimeOffset.UtcNow.AddMinutes(2))return p;
        if(string.IsNullOrEmpty(p.Refresh))return null;
        using var doc=await OaiExchange(new(){{"grant_type","refresh_token"},{"client_id",p.ClientId},{"refresh_token",p.Refresh},{"resource",OaiResource}},token);
        var j=doc.RootElement;
        var scope=AccountField(j,"scope");var access=AccountField(j,"access_token");var refresh=AccountField(j,"refresh_token");
        if(string.IsNullOrEmpty(access)||string.IsNullOrEmpty(refresh)||!AccountField(j,"token_type").Equals("Bearer",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Renovação incompleta.");
        var next=p with{Access=access,Refresh=refresh,Scope=string.IsNullOrEmpty(scope)?p.Scope:scope,Expires=Expiry(j)};
        WriteAccount("chatgpt.dpapi",next);planProfile=next;return PlanAllowed(next)?next:null;
    }
    private async Task LoadPlanModels(PlanProfile p,CancellationToken token){
        using var req=new HttpRequestMessage(HttpMethod.Get,OaiResource+"/models");
        req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",p.Access);
        using var doc=await AccountJson(req,token);
        var old=(ChatGptModel.SelectedItem as PlanModel)?.Slug;
        var models=doc.RootElement.GetProperty("models").EnumerateArray().Where(m=>AccountField(m,"visibility")=="list"&&ValidProviderModel(AccountField(m,"slug"))).Select(m=>new PlanModel(AccountField(m,"slug"),AccountField(m,"display_name"))).Take(150).ToArray();
        ChatGptModel.ItemsSource=models;planVerified=models.Length>0;ChatGptModel.SelectedItem=models.FirstOrDefault(m=>m.Slug==old)??models.FirstOrDefault();
        if(models.Length==0)throw new InvalidOperationException("Nenhum modelo liberado para esta conta.");
    }
    private async void RefreshChatGptModels(object sender,RoutedEventArgs e){
        if(busy||closed)return;busy=true;
        using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(45));accountOperation=cts;
        try{SetAccountProgress(13);using var guard=LockAccount();var p=await RenewPlan(cts.Token);if(p==null)throw new InvalidOperationException();await LoadPlanModels(p,cts.Token);RefreshAccountStatus();}
        catch{planVerified=false;ChatGptAccountStatus.Text="Não foi possível listar os modelos. Reconecte se a sessão expirou.";}
        finally{accountOperation=null;busy=false;accountLoginKind=0;RefreshConnectionCards();}
    }
    private void CancelAccountOperation(object sender,RoutedEventArgs e){accountOperation?.Cancel();}
    private void CancelAccountRequests(){accountOperation?.Cancel();}
    private void ResetChatGptRegistration(object sender,RoutedEventArgs e){if(busy||closed||planProfile!=null)return;if(MessageBox.Show(this,"Esquecer o registro local anterior e permitir outra conta? Revogue a conexão anterior nas configurações do ChatGPT se necessário.","Nova • trocar conta",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;try{using var guard=LockAccount();if(ReadAccount<PlanProfile>("chatgpt.dpapi")!=null)return;IO.File.Delete(AccountFile("chatgpt-client.dpapi"));IO.File.Delete(AccountFile("chatgpt-subject.dpapi"));ChatGptAccountStatus.Text="Registro local removido. Agora conecte outra conta.";}catch{ChatGptAccountStatus.Text="Não foi possível alterar o registro local.";}}
    private async void DisconnectChatGpt(object sender,RoutedEventArgs e){
        if(busy||closed)return;
        if(MessageBox.Show(this,"Desconectar a conta desta instalação? A Nova tentará revogar a sessão e apagará as credenciais locais. Para remover a autorização do aplicativo, confira também as configurações do ChatGPT.","Nova • desconectar",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        busy=true;using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(25));accountOperation=cts;
        bool revoked=false,cleared=false;
        try{
            using var guard=LockAccount();var p=ReadAccount<PlanProfile>("chatgpt.dpapi");
            try{if(p!=null&&!string.IsNullOrEmpty(p.Refresh)){var endpoint=await DiscoveryEndpoint("revocation_endpoint",cts.Token);using var req=new HttpRequestMessage(HttpMethod.Post,endpoint){Content=new FormUrlEncodedContent(new Dictionary<string,string>{{"token",p.Refresh},{"token_type_hint","refresh_token"},{"client_id",p.ClientId}})};using var res=await accountHttp.SendAsync(req,cts.Token);revoked=res.StatusCode==HttpStatusCode.OK;}}catch{}
            IO.File.Delete(AccountFile("chatgpt.dpapi"));planProfile=null;planVerified=false;planContextApproved=false;ChatGptModel.ItemsSource=null;cleared=true;
            if(AiIndex==13)ChatModel.SelectedIndex=2;RefreshAccountStatus();
        }catch{}
        finally{accountOperation=null;busy=false;ChatGptAccountStatus.Text=!cleared?"Não foi possível apagar a sessão local. Tente novamente com apenas uma Nova aberta.":revoked?"Sessão revogada e credenciais locais removidas.":"Credenciais locais removidas. Revogação remota não confirmada; desconecte a Nova nas configurações do ChatGPT.";UpdateConnectionStatus();}
    }
    private async Task<string> AskChatGptPlan(List<Message> history,int generation){
        if(Online.IsChecked!=true)return "Ative a IA online.";
        if(!planContextApproved){
            if(MessageBox.Show(this,"Usar a franquia da conta ChatGPT conectada para a conversa da Nova? Enviaremos mensagens recentes, contexto de programação se ativo e perfil à OpenAI. O consumo conta no limite do seu plano; confira se uso de créditos adicionais está desativado nas configurações do ChatGPT.","Nova • usar plano ChatGPT",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return "Consulta cancelada.";
            planContextApproved=true;
        }
        using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(100));accountOperation=cts;
        try{
            using var guard=LockAccount();var p=await RenewPlan(cts.Token);
            if(p==null)return "Conecte uma conta ChatGPT com permissão para usar o plano.";
            if(ChatGptModel.SelectedItem is not PlanModel)await LoadPlanModels(p,cts.Token);
            if(ChatGptModel.SelectedItem is not PlanModel model)return "Nenhum modelo liberado. Atualize a lista.";
            if(closed||generation!=webCancelGeneration||Online.IsChecked!=true)return "Consulta interrompida.";
            using var req=new HttpRequestMessage(HttpMethod.Post,OaiResource+"/responses");
            req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",p.Access);
            req.Content=JsonContent.Create(new{model=model.Slug,instructions=history[0].content,input=history.Skip(1).Select(m=>new{role=m.role,content=m.content}).ToArray(),store=false,stream=true});
            Status.Text="Usando plano ChatGPT • "+model.Name;
            using var res=await accountHttp.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,cts.Token);
            if(!res.IsSuccessStatusCode)return "ChatGPT • HTTP "+(int)res.StatusCode+". Confira os limites ou reconecte a conta. Nenhum fallback para API paga.";
            using var stream=await res.Content.ReadAsStreamAsync(cts.Token);using var reader=new IO.StreamReader(stream);
            var output=new StringBuilder();bool completed=false;
            while(await reader.ReadLineAsync(cts.Token) is string line){
                if(closed||generation!=webCancelGeneration||Online.IsChecked!=true)return "Consulta interrompida.";
                if(!line.StartsWith("data:"))continue;
                var data=line[5..].TrimStart();if(data=="[DONE]")break;
                using var evt=JsonDocument.Parse(data);var j=evt.RootElement;var type=AccountField(j,"type");
                if(type=="response.output_text.delta"){output.Append(AccountField(j,"delta"));if(output.Length>100_000)return "Resposta excedeu o limite de exibição.";}
                else if(type=="response.refusal.delta")output.Append(AccountField(j,"delta"));
                else if(type=="response.completed"){completed=true;break;}
                else if(type is "response.failed" or "response.incomplete" or "error")return "A resposta do ChatGPT não foi concluída. Confira o uso do plano; não houve fallback para API paga.";
            }
            return completed&&output.Length>0?output.ToString():"Resposta não concluída pelo ChatGPT. Tente novamente manualmente.";
        }catch(OperationCanceledException){return "Consulta ChatGPT cancelada ou tempo limite.";}catch{return "Não consegui acessar o plano ChatGPT. Reconecte ou atualize os modelos; nenhuma chamada à API paga foi feita.";}
        finally{accountOperation=null;}
    }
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
            var path=ProviderPath(4);IO.File.WriteAllBytes(path+".tmp",ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(cfg),null,DataProtectionScope.CurrentUser));IO.File.Move(path+".tmp",path,true);
            providerConfigs[4]=cfg;routerVerified=true;routerStateMessage="Autorização concluída. Rota gratuita selecionada.";approvedFreeProviders.Remove(4);providerCooldown.Remove(4);ChatModel.SelectedIndex=2;RefreshAiPanel();ProviderHint.Text="Conta OpenRouter autorizada. Chave protegida neste PC. Nova Smart API selecionada.";ShowChat(this,new RoutedEventArgs());
        }catch(OperationCanceledException){routerVerified=false;routerStateMessage="Login cancelado ou expirado. Tente novamente.";}catch{routerVerified=false;routerStateMessage="Conexão não confirmada. Tente novamente ou configure a chave manualmente.";}
        finally{accountOperation=null;busy=false;accountLoginKind=0;RefreshConnectionCards();UpdateConnectionStatus();}
    }
    private void OpenProviderPortal(object sender,RoutedEventArgs e){
        var url=AiIndex switch{3 or 9 or 11=>"https://aistudio.google.com/apikey",4 or 17 or 19=>"https://openrouter.ai/settings/keys",14=>"https://cloud.cerebras.ai/",15=>"https://console.mistral.ai/",16 or 18=>"https://cloud.sambanova.ai/",6=>"https://platform.openai.com/api-keys",7=>"https://console.x.ai/",8=>"https://console.anthropic.com/",10=>"https://platform.deepseek.com/api_keys",5=>"https://ollama.com/",13=>"https://chatgpt.com/",_=>"https://console.groq.com/keys"};
        try{AccountBrowser(url);}catch{ProviderHint.Text="Não consegui abrir o portal do provedor.";}
    }
}