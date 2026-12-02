using System.Windows;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private sealed record AiProvider(string Name,string Endpoint,string DefaultModel,bool Paid=false,bool Local=false,bool Anthropic=false);
    // Indices 0 and 1 preserve existing Groq preferences and voice/vision credentials.
    private static readonly AiProvider[] AiProviders={
        new("Groq 20B","https://api.groq.com/openai/v1/chat/completions","openai/gpt-oss-20b"),
        new("Groq 120B","https://api.groq.com/openai/v1/chat/completions","openai/gpt-oss-120b"),
        new("Nova Smart API • gratuito","",""),
        new("Gemini 3.8 Flash","https://generativelanguage.googleapis.com/v1beta/openai/chat/completions","gemini-3.8-flash"),
        new("OpenRouter Free","https://openrouter.ai/api/v1/chat/completions","openrouter/free"),
        new("Ollama local","http://127.0.0.1:11434/api/chat","",Local:true),
        new("OpenAI GPT","https://api.openai.com/v1/chat/completions","gpt-5.4-mini",Paid:true),
        new("Grok / xAI","https://api.x.ai/v1/chat/completions","grok-4.3",Paid:true),
        new("Claude / Anthropic","https://api.anthropic.com/v1/messages","claude-sonnet-5-5",Paid:true,Anthropic:true),
        new("Gemini premium","https://generativelanguage.googleapis.com/v1beta/openai/chat/completions","gemini-4-argon",Paid:true),
        new("DeepSeek","https://api.deepseek.com/chat/completions","deepseek-flash",Paid:true),
        new("Gemini 3.5 Flash-Lite","https://generativelanguage.googleapis.com/v1beta/openai/chat/completions","gemini-3.5-flash-lite"),
        new("Qwen 3.8 27B","https://api.groq.com/openai/v1/chat/completions","qwen/qwen3.8-27b"),
        new("ChatGPT • plano conectado","",""),
        new("Cerebras • cota gratuita","https://api.cerebras.ai/v1/chat/completions","qwen-3.8-27b"),
        new("Mistral • Experiment","https://api.mistral.ai/v1/chat/completions","mistral-medium-latest"),
        new("SambaNova • gratuito","https://api.sambanova.ai/v1/chat/completions","gpt-oss-120b"),
        new("OpenRouter • modelo gratuito específico","https://openrouter.ai/api/v1/chat/completions",""),
        new("SambaNova • Gemma","https://api.sambanova.ai/v1/chat/completions","gemma-4-31B-it"),
        new("OpenRouter • catálogo premium","https://openrouter.ai/api/v1/chat/completions","",Paid:true),
        new("Nova Universal • API personalizada","","",Paid:true)
    };
    private sealed record AiConfig(string Model,string Key);
    private static readonly HttpClient providerHttp=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(55),MaxResponseContentBufferSize=2_000_000};
    private readonly Dictionary<int,AiConfig> providerConfigs=new();
    private readonly HashSet<int> approvedFreeProviders=new();
    private readonly Dictionary<int,DateTimeOffset> providerCooldown=new();
    private int paidAttempts;
    private int PaidLimit=>AiRoutingPolicy.RequestLimit(PaidRequestLimit.Text);
    private bool providerReady;
    private string ProviderPath(int id)=>IO.Path.Combine(IO.Path.GetDirectoryName(PreferencesPath)!,"ai-"+id+".dpapi");
    private int AiIndex=>Math.Clamp(ChatModel.SelectedIndex,0,AiProviders.Length-1);
    private AiConfig ReadAiConfig(int id){
        if(id==20){var universal=ActiveUniversalProfile();return universal==null?new("",""):new(universal.Model,"");}
        if(id==13)return new("","");
        if(id<2||id==12)return new(AiProviders[id].DefaultModel,ApiKey.Password.Trim());
        if(id==18)return new(AiProviders[id].DefaultModel,ReadAiConfig(16).Key);
        if(id==11)return new(AiProviders[id].DefaultModel,ReadAiConfig(3).Key);
        if(providerConfigs.TryGetValue(id,out var cached))return id==17&&string.IsNullOrWhiteSpace(cached.Key)?cached with{Key=ReadAiConfig(4).Key}:cached;
        AiConfig cfg=new(AiProviders[id].DefaultModel,"");
        try{if(IO.File.Exists(ProviderPath(id)))cfg=NovaProtectedStorage.ReadJson<AiConfig>(ProviderPath(id))??cfg;}catch{}
        if(id is 3 or 4 or 14 or 15 or 16)cfg=cfg with{Model=AiProviders[id].DefaultModel};
        if(id==17&&!AiRoutingPolicy.FreeRouterModel(cfg.Model))cfg=cfg with{Model=""};
        providerConfigs[id]=cfg;return id==17&&string.IsNullOrWhiteSpace(cfg.Key)?cfg with{Key=ReadAiConfig(4).Key}:cfg;
    }
    private void InitMultiAi(){InitAccounts();providerReady=true;RefreshAiPanel();}
    private void RefreshAiPanel(){
        if(!providerReady)return;
        int id=AiIndex;var p=AiProviders[id];var cfg=ReadAiConfig(id);
        ProviderKey.Password=id>=3?cfg.Key:"";ProviderModel.Text=cfg.Model;
        bool editable=CanEditProvider(id);ProviderKey.IsEnabled=editable&&!p.Local;ProviderModel.IsEnabled=id!=20&&(p.Paid||p.Local||id==17);
        ProviderSave.IsEnabled=editable;ProviderForget.IsEnabled=editable;
        ProviderHint.Text=id==20?"Abra API universal para escolher e configurar um perfil. Cobrança possível, confirmação por consulta.":id==18?"Compartilha a chave SambaNova da opção gratuita.":id==17?"Escolha um modelo :free no catálogo abaixo.":id==13?"Conecte a conta ChatGPT abaixo. A Nova usará somente a franquia autorizada, sem fallback à API paga.":id==11?"Usa a mesma chave gratuita do Gemini 3.8 Flash. Configure-a nessa opção.":id==12?"Usa a chave Groq abaixo. Utilize somente conta gratuita.":id<2?"Use a chave Groq abaixo.":id==2?"Conecte OpenRouter com um login, importe chaves existentes ou use Ollama local. Apenas rotas gratuitas autorizadas.":p.Paid?"Pago: informe o ID exato do modelo e uma chave própria. Confirmação por requisição.":p.Local?"Use Preparar IA local para instalar Ollama e baixar um modelo com sua autorização.":"Use exclusivamente uma conta sem cobrança; cotas e disponibilidade dependem do provedor.";
        ProviderUsage.Text="Solicitações pagas nesta sessão: "+paidAttempts+" / "+PaidLimit+". Limite de solicitações, não de valor monetário.";RefreshSmartStatus();
    }
    private void SaveProvider(object sender,RoutedEventArgs e){
        if(busy||!CanEditProvider(AiIndex))return;
        int id=AiIndex;var p=AiProviders[id];var model=p.Paid||p.Local||id==17?ProviderModel.Text.Trim():p.DefaultModel;var key=p.Local?"":ProviderKey.Password.Trim();
        if(id==17&&key==ReadAiConfig(4).Key)key="";
        if(!ValidProviderModel(model)||(!p.Local&&key.Length==0&&!(id==17&&!string.IsNullOrWhiteSpace(ReadAiConfig(4).Key)))){ProviderHint.Text="Informe uma chave e um ID de modelo válido, quando necessário.";return;}
        if(p.Local&&IsCloudModel(model)){ProviderHint.Text="Escolha um modelo instalado localmente, sem sufixo cloud.";return;}
        if(id==17&&!AiRoutingPolicy.FreeRouterModel(model)){ProviderHint.Text="Somente IDs com :free são aceitos neste modo.";return;}
        if(id is 3 or 14 or 15 or 16){if(MessageBox.Show(this,"Confirme que a chave pertence a uma conta gratuita/experimental SEM cobrança ou método de pagamento habilitado. A Nova não consegue verificar seu plano pela chave.","Nova • cota gratuita",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;}
        try{
            var cfg=new AiConfig(model,key);IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(ProviderPath(id))!);
            NovaProtectedStorage.WriteJson(ProviderPath(id),cfg);
            providerConfigs[id]=cfg;if(id==4){routerVerified=false;routerStateMessage="Chave atualizada. Verifique a conexão.";}approvedFreeProviders.Remove(id);if(id==16){approvedFreeProviders.Remove(18);providerCooldown.Remove(18);}if(id==3){approvedFreeProviders.Remove(11);providerCooldown.Remove(11);}providerCooldown.Remove(id);RefreshAiPanel();ProviderHint.Text="Configuração protegida e salva neste usuário Windows.";
        }catch{ProviderHint.Text="Não foi possível salvar a configuração.";}
    }
    private void ForgetProvider(object sender,RoutedEventArgs e){
        if(busy||!CanEditProvider(AiIndex))return;
        int id=AiIndex;try{IO.File.Delete(ProviderPath(id));providerConfigs.Remove(id);if(id==4){routerVerified=false;routerStateMessage="Chave removida.";}approvedFreeProviders.Remove(id);providerCooldown.Remove(id);if(id==3){approvedFreeProviders.Remove(11);providerCooldown.Remove(11);}if(id==16){approvedFreeProviders.Remove(18);providerCooldown.Remove(18);}if(id==4){approvedFreeProviders.Remove(17);providerCooldown.Remove(17);}RefreshAiPanel();ProviderHint.Text="Credencial removida do computador.";}catch{ProviderHint.Text="Não consegui remover a credencial.";}
    }
    private static bool CanEditProvider(int id)=>(id>=3&&id<=10)||id is 14 or 15 or 16 or 17 or 19;
    private static bool ValidProviderModel(string model)=>Regex.IsMatch(model??"",@"^[A-Za-z0-9][A-Za-z0-9._:/-]{0,159}$");
    private static bool IsCloudModel(string model)=>Regex.IsMatch(model,@"(?:[-:]cloud)(?:$|[-:])",RegexOptions.IgnoreCase);
    private bool AiConfigured(int id){
        if(id==20)return ActiveUniversalProfile() is UniversalProfile profile&&UniversalApiRules.ValidEndpoint(profile.Endpoint)&&ValidProviderModel(profile.Model);
        if(id==13)return PlanAllowed(planProfile);
        var c=ReadAiConfig(id);return ValidProviderModel(c.Model)&&(AiProviders[id].Local||!string.IsNullOrWhiteSpace(c.Key));
    }
    private bool SmartFallback=>SmartFallbackEnabled?.IsChecked==true;
    private bool HasChatProvider=>AiIndex==2||AiIndex==5||SmartFallback&&AiRoutingPolicy.IsFreeOnline(AiIndex)||AiConfigured(AiIndex);
    private bool CanUseSelectedChat=>AiIndex==2||AiIndex==5||Online.IsChecked==true||SmartFallback&&AiRoutingPolicy.IsFreeOnline(AiIndex);
    private bool ConfirmFreeProvider(int id,bool fallback){
        if(AiProviders[id].Local||!fallback&&(id<2||id==12))return true;
        if(approvedFreeProviders.Contains(id))return true;
        var note=id is 0 or 1 or 12?" Confirme que a chave Groq pertence a uma conta sem faturamento.":id is 14 or 15 or 16 or 18?" Confirme que a conta é gratuita/experimental sem faturamento habilitado.":id is 3 or 11?" Confirme que o projeto Google não possui faturamento habilitado. Não é possível verificar isso pela chave.":" A rota openrouter/free é restrita a modelos gratuitos.";
        if(MessageBox.Show(this,(fallback?"Alternar automaticamente para ":"Enviar conversa a ")+AiProviders[id].Name+"? Até 24 mensagens no modo programação, contexto do projeto se ativo e perfil serão enviados a esse provedor."+note+"\nAutorizar nesta sessão?","Nova • provedor gratuito",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return false;
        approvedFreeProviders.Add(id);return true;
    }
    private sealed record AiReply(string Text,bool Success,bool Retryable=false);
    private async Task<AiReply> CallProvider(int id,List<Message> history,int generation){
        if(id==20)return await CallUniversal(history,generation);
        var p=AiProviders[id];var cfg=ReadAiConfig(id);
        if(!AiConfigured(id))return new("Configure a chave e o modelo de "+p.Name+".",false);
        if(providerCooldown.TryGetValue(id,out var blocked)&&blocked>DateTimeOffset.UtcNow)return new(p.Name+" em espera até "+blocked.ToLocalTime().ToString("HH:mm:ss")+".",false,true);
        if(closed||generation!=webCancelGeneration||(!p.Local&&Online.IsChecked!=true))return new("Consulta interrompida.",false);
        if(id==17&&!AiRoutingPolicy.FreeRouterModel(cfg.Model))return new("Modelo não gratuito bloqueado.",false);
        if(p.Paid){
            if(paidAttempts>=PaidLimit)return new("Limite de solicitações pagas nesta sessão atingido. Nenhuma chamada enviada.",false);
            if(MessageBox.Show(this,"Enviar mensagens recentes, contexto de programação se ativo e perfil para "+p.Name+"?\nModelo: "+cfg.Model+"\nEsta chamada pode gerar cobrança do provedor. Até "+(p.Anthropic&&ideRequestActive?8192:CodingOutput)+" tokens de saída. Não há limite monetário verificável pela Nova.\nAutorizar somente esta requisição?","Nova • confirmar cobrança",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return new("Requisição paga cancelada.",false);
            if(closed||generation!=webCancelGeneration||Online.IsChecked!=true)return new("Consulta interrompida.",false);
            if(!AiRoutingPolicy.CanSendPaid(id,paidAttempts,PaidLimit,true))return new("Limite de requisições atingido.",false);
            paidAttempts++;ProviderUsage.Text="Solicitações pagas nesta sessão: "+paidAttempts+" / "+PaidLimit;
        }
        try{
            int outputLimit=p.Anthropic&&ideRequestActive?8192:CodingOutput;
            if(p.Local){
                if(IsCloudModel(cfg.Model))return new("Modelo remoto bloqueado.",false);
                if(!await EnsureLocalService(AiTransportToken,false))return new("Ollama não está iniciado. Abra Configurações > Inteligência > Preparar IA local.",false,true);
                using var tags=await localDiscovery.GetAsync(LocalBase+"/api/tags");
                tags.EnsureSuccessStatusCode();using var models=JsonDocument.Parse(await tags.Content.ReadAsStringAsync());
                bool installed=models.RootElement.GetProperty("models").EnumerateArray().Any(m=>m.TryGetProperty("name",out var n)&&n.GetString()==cfg.Model&&m.TryGetProperty("size",out var size)&&size.TryGetInt64(out var bytes)&&bytes>0&&(!m.TryGetProperty("remote_host",out var remote)||remote.ValueKind==JsonValueKind.Null||remote.ValueKind==JsonValueKind.String&&string.IsNullOrEmpty(remote.GetString())));
                if(!installed)return new("Modelo local não encontrado. Use Preparar IA local. A Nova não usa Ollama Cloud.",false);
            }
            if(closed||generation!=webCancelGeneration||(!p.Local&&Online.IsChecked!=true))return new("Consulta interrompida.",false);
            using var req=new HttpRequestMessage(HttpMethod.Post,p.Local?LocalBase+"/api/chat":p.Endpoint);
            if(p.Anthropic){
                req.Headers.Add("x-api-key",cfg.Key);req.Headers.Add("anthropic-version","2023-06-01");
                var body=new Dictionary<string,object>{{"model",cfg.Model},{"max_tokens",outputLimit},{"system",history[0].content},{"messages",history.Skip(1).ToArray()}};
                if(ideRequestActive&&history.Skip(1).Any(v=>v.role=="user"&&v.content.StartsWith("NOVA_PROJECT_V1",StringComparison.Ordinal)))body["output_config"]=ClaudeProjectFormat();
                req.Content=JsonContent.Create(body);
            }else{
                if(!p.Local)req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",cfg.Key);
                var body=new Dictionary<string,object>{{"model",cfg.Model},{"messages",history},{"stream",false}};
                if(p.Local)body["options"]=new{num_predict=CodingOutput,num_ctx=CodingActive?8192:4096};
                else if(id==6||id<2||id==12)body["max_completion_tokens"]=CodingActive?4096:id==12?2048:1024;
                else body["max_tokens"]=(CodingActive||id is 3 or 11)?4096:1024;
                if(id==10)body["thinking"]=new{type="disabled"};
                if(id<2){body["reasoning_effort"]=id==1?"medium":"low";body["include_reasoning"]=false;}
                req.Content=JsonContent.Create(body);
            }
            using var res=await (p.Local?localChatHttp:p.Anthropic?claudeCodeHttp:providerHttp).SendAsync(req,AiTransportToken);
            if(closed||generation!=webCancelGeneration||(!p.Local&&Online.IsChecked!=true))return new("Consulta interrompida.",false);
            int status=(int)res.StatusCode;
            if(!res.IsSuccessStatusCode){
                if(status==429){var delay=res.Headers.RetryAfter?.Delta??TimeSpan.FromMinutes(2);providerCooldown[id]=DateTimeOffset.UtcNow+TimeSpan.FromSeconds(Math.Clamp((res.Headers.RetryAfter?.Date-DateTimeOffset.UtcNow)?.TotalSeconds??delay.TotalSeconds,10,604800));}
                return new(p.Name+" • HTTP "+status+". "+(status==429?"Cota ou limite atingido.":status==401||status==403?"Confira a chave e acesso.":"Não foi possível completar."),false,status==429||status>=500||status==402);
            }
            using var json=JsonDocument.Parse(await res.Content.ReadAsStringAsync());var root=json.RootElement;
            if(p.Anthropic&&root.TryGetProperty("stop_reason",out var stop)&&stop.GetString() is "max_tokens" or "refusal")return new("Claude não concluiu a proposta. Reduza a tarefa ou escolha outro modelo. Nenhuma nova chamada automática.",false);
            string? answer=p.Anthropic?string.Join("\n",root.GetProperty("content").EnumerateArray().Where(x=>x.TryGetProperty("type",out var t)&&t.GetString()=="text").Select(x=>x.GetProperty("text").GetString())):p.Local?root.GetProperty("message").GetProperty("content").GetString():root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
            if(string.IsNullOrWhiteSpace(answer))return new(p.Name+" retornou uma resposta vazia.",false,!p.Paid);
            return new(answer,true);
        }catch(OperationCanceledException){return new(p.Name+" excedeu o tempo limite.",false,!p.Paid);}
        catch(HttpRequestException){return new(p.Name+" indisponível. Confira a conexão ou serviço local.",false,!p.Paid);}
        catch{return new(p.Name+" retornou dados inválidos ou configuração incompatível.",false);}
    }
    private CancellationTokenSource? activeAiTransport;
    private CancellationToken AiTransportToken=>activeAiTransport?.Token??CancellationToken.None;
    private void CancelAiTransport()=>activeAiTransport?.Cancel();
    private async Task<string> AskMultiAi(List<Message>? ideContext=null,int? providerOverride=null){
        using var transport=new CancellationTokenSource(TimeSpan.FromMinutes(4));activeAiTransport=transport;
        try{return await AskMultiAiCore(ideContext,providerOverride);}
        finally{if(ReferenceEquals(activeAiTransport,transport))activeAiTransport=null;}
    }
    private async Task<string> AskMultiAiCore(List<Message>? ideContext,int? providerOverride){
        int id=providerOverride??AiIndex;int generation=webCancelGeneration;
        bool automatic=id==2||providerOverride==null&&SmartFallback&&AiRoutingPolicy.IsFreeOnline(id);
        if(!(id==2||id==5||SmartFallback&&AiRoutingPolicy.IsFreeOnline(id)||AiConfigured(id)))return "Configure uma chave ou modelo para "+AiProviders[id].Name+". No Nova Code, use Configurar Claude ou escolha outra IA.";
        bool groqToolsAttempted=false;
        if(id<2&&!CodingActive&&ideContext==null&&Online.IsChecked==true&&AiConfigured(id)&&chatBlockedUntil<=DateTimeOffset.UtcNow&&(!providerCooldown.TryGetValue(id,out var wait)||wait<=DateTimeOffset.UtcNow)){
            if(!automatic)return await AskWithTools(ApiKey.Password);
            groqToolsAttempted=true;
            try{return await AskWithTools(ApiKey.Password);}
            catch(HttpRequestException){if(closed||generation!=webCancelGeneration||AiTransportToken.IsCancellationRequested)return "Consulta interrompida.";}
            catch(TaskCanceledException){if(closed||generation!=webCancelGeneration||AiTransportToken.IsCancellationRequested)return "Consulta interrompida.";}
        }else if(id<2&&!automatic&&chatBlockedUntil>DateTimeOffset.UtcNow)return ChatFailure();
        var history=ideContext??BuildAiHistory();if(ideContext==null)AddCodeAttachment(history);
        bool isolated=ideContext!=null&&history.Count==1&&history[0].content.StartsWith("NOVA_IDE_ISOLATED ",StringComparison.Ordinal);
        if(isolated)history[0]=new Message("user",history[0].content["NOVA_IDE_ISOLATED ".Length..]);
        history.Insert(0,new Message("system","Você é "+AssistantName+", assistente pessoal. "+NovaInteractionRules.LanguageInstruction(LanguageCode)+" Estilo: "+(Personality.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content+". Não alegue executar ações, pesquisar ou ver a tela sem resultado fornecido pelo aplicativo. Para buscas que não foram atendidas pelo aplicativo, oriente o usuário a dizer 'pesquise ...'; nunca invente fontes. Responda perguntas educativas de saúde, biologia e sexualidade de maneira factual, respeitosa, adequada à idade e de acordo com as políticas do provedor. Data local: "+DateTimeOffset.Now.ToString("O")+(isolated?"":CompanionPrompt()+CodingPrompt())+(conversation||localFreeTalk?"\nConversa falada: responda naturalmente em uma a três frases, sem listas longas, links ou markdown, a menos que o usuário peça detalhes.":"")));
        if(id==13)return await AskChatGptPlan(history,generation);
        int[] chain=AiRoutingPolicy.SmartChain(id,providerOverride==null&&!isolated&&SmartFallback);
        var failures=new List<string>();var started=DateTimeOffset.UtcNow;
        foreach(int candidate in chain){
            if(DateTimeOffset.UtcNow-started>TimeSpan.FromMinutes(3)){failures.Add("Limite de tempo da rota atingido; tente novamente manualmente.");break;}
            if(closed||generation!=webCancelGeneration||AiTransportToken.IsCancellationRequested)return "Consulta interrompida.";
            if(automatic&&(AiProviders[candidate].Paid||AiRoutingPolicy.IsPaid(candidate)||candidate==13))continue;
            if(candidate!=5&&Online.IsChecked!=true)continue;
            if(groqToolsAttempted&&candidate==id){failures.Add(AiProviders[candidate].Name+" indisponível; tentando alternativa.");continue;}
            if(candidate is 0 or 1 or 12&&chatBlockedUntil>DateTimeOffset.UtcNow){failures.Add(AiProviders[candidate].Name+" em espera até "+chatBlockedUntil.ToLocalTime().ToString("HH:mm:ss")+".");continue;}
            if(providerCooldown.TryGetValue(candidate,out var until)&&until>DateTimeOffset.UtcNow){failures.Add(AiProviders[candidate].Name+" em espera até "+until.ToLocalTime().ToString("HH:mm:ss")+".");continue;}
            if(candidate==5&&!AiConfigured(5)){if(await EnsureLocalService(AiTransportToken,false))await DiscoverLocalModel();}
            if(closed||generation!=webCancelGeneration||AiTransportToken.IsCancellationRequested)return "Consulta interrompida.";
            if(!AiConfigured(candidate)){if(!automatic)failures.Add("Configure "+AiProviders[candidate].Name+" em Inteligência.");continue;}
            if(!AiProviders[candidate].Paid&&!ConfirmFreeProvider(candidate,candidate!=id)){if(!automatic||candidate==id)return "Envio cancelado.";continue;}
            if(closed||generation!=webCancelGeneration||AiTransportToken.IsCancellationRequested)return "Consulta interrompida.";
            Status.Text="Consultando "+AiProviders[candidate].Name+"...";
            var result=await CallProvider(candidate,history,generation);
            if(closed||generation!=webCancelGeneration||AiTransportToken.IsCancellationRequested)return "Consulta interrompida.";
            if(result.Success){RefreshSmartStatus();var body=NovaInteractionRules.StripProviderHeaders(result.Text,AiProviders.Select(p=>p.Name));return (automatic?"**"+AiProviders[candidate].Name+"**\n\n":"")+body;}
            failures.Add(result.Text);
            if(!automatic)break;
        }
        RefreshSmartStatus();
        return (failures.Count==0?"Nenhum provedor disponível. Use Nova Smart API em Configurações para conectar OpenRouter, importar chaves ou detectar Ollama.":string.Join("\n",failures))+"\nOs comandos locais continuam disponíveis. Nenhuma troca automática para modelo pago.";
    }
}