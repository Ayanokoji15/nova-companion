using NovaCompanion;
using System.Text.Json;
if(args.Length==1&&args[0]=="--mcp-fixture"){McpFixture.Run();return 0;}
int failures=0,tests=0;
void Equal(string label,string? actual,string? expected){
    tests++;if(actual!=expected){failures++;Console.Error.WriteLine($"FAIL {label}: expected [{expected}], got [{actual}]");}
    else Console.WriteLine("PASS "+label);
}
var cases=new (string input,string? expected)[]{
    ("Nova, abra o War Thunder Live.","https://live.warthunder.com/"),
    ("Não, não quero dizer o aplicativo War Thunder Quero saber se você consegue abrir o site chamado War Thunder Live","https://live.warthunder.com/"),
    ("Ah, nova. É, consegue entrar no site chamado Google, é, ChatGPT? Pra mim?",""),
    ("Nova, consegue entrar no Google?","https://www.google.com/"),
    ("Nova, acesse o ChatGPT.","https://chatgpt.com/"),
    ("Abra Google Maps","https://maps.google.com/"),
    ("Nova, abra o Roblox",null),
    ("Nova, abra o site do Roblox","https://www.roblox.com/"),
    ("Nova, abra o War Thunder",null),
    ("Abra example.org","https://example.org/"),
    ("Abra https://example.org/a?b=1","https://example.org/a?b=1"),
    ("Abra o site chamado desconhecido",""),
    ("Abra o site http://example.org",""),
    ("Abra https://user@example.org",""),
    ("Abra https://localhost",""),
    ("Não abra o YouTube",null),
    ("Nova, não quero que você abra o YouTube",null),
    ("Nova, como abrir o YouTube?",null),
    ("Nova, pesquise notícias de War Thunder",null),
    ("Nova, crie um bloco de notas escrito: abra o Google",null),
    ("Nova, executar tarefa: abrir site https://example.org",null)
};
foreach(var (input,expected) in cases)Equal(input,WebIntentRules.Website(input),expected);
Equal("clarification",WebIntentRules.Followup("ChatGPT"),"https://chatgpt.com/");
Equal("clarification polite",WebIntentRules.Followup("O ChatGPT, por favor"),"https://chatgpt.com/");
Equal("search spoken",WebIntentRules.Search("Ah, Nova, consegue pesquisar na internet sobre War Thunder pra mim?"),"War Thunder");
Equal("search google",WebIntentRules.Search("Nova, pesquise no Google War Thunder"),"War Thunder");
Equal("search suffix",WebIntentRules.Search("Nova, pesquise War Thunder na internet."),"War Thunder");
Equal("news today spoken",WebIntentRules.Search("Nova, me fale as notícias de hoje"),"notícias de hoje");
Equal("news today short",WebIntentRules.Search("Notícias de hoje"),"notícias de hoje");
Equal("news today negative",WebIntentRules.Search("Não me fale as notícias de hoje"),null);
Equal("news topic preserved",WebIntentRules.Search("Quais são as últimas notícias de War Thunder?"),"notícias recentes War Thunder");
Equal("news question",WebIntentRules.Search("Nova, quais são as últimas notícias de War Thunder?"),"notícias recentes War Thunder");
Equal("search negative",WebIntentRules.Search("Nova, não quero que você pesquise War Thunder"),null);
Equal("note content",WebIntentRules.Search("Nova, crie um bloco de notas escrito: pesquise isso"),null);
Equal("browser search",WebIntentRules.BrowserSearch("pesquise no Google War Thunder").ToString(),"True");
Equal("context reference",WebIntentRules.IsReference("isso").ToString(),"True");
Equal("URL escaping",WebIntentRules.GoogleSearch("a & b"),"https://www.google.com/search?q=a%20%26%20b");
Equal("invalid scheme",WebIntentRules.Resolve("javascript:alert(1)"),null);
Equal("invalid userinfo",WebIntentRules.Resolve("https://user@example.org"),null);
Equal("cancel explicit",WebIntentRules.IsCancel("Nova, cancele a pesquisa").ToString(),"True");
Equal("cancel false",WebIntentRules.IsCancel("Como parar a pesquisa?").ToString(),"False");
Equal("local file",WebIntentRules.Search("Procure arquivo no computador"),null);
Equal("free route",string.Join(",",AiRoutingPolicy.Chain(2)),"4,3,11,14,15,12,1,0,16,18,17,5");
Equal("provider IDs match saved selector positions",AiRoutingPolicy.Providers.Select((provider,index)=>(int)provider.Id==index).All(match=>match).ToString(),"True");
Equal("connected plan is not a free API route",AiRoutingPolicy.IsFreeOnline((int)AiProviderId.ChatGptPlan).ToString(),"False");
Equal("Mistral keeps its saved provider ID",((int)AiProviderId.Mistral).ToString(),"15");
Equal("free route excludes premium",AiRoutingPolicy.Chain(2).Any(AiRoutingPolicy.IsPaid).ToString(),"False");
Equal("premium never falls back",string.Join(",",AiRoutingPolicy.Chain(8)),"8");
Equal("invalid selection",AiRoutingPolicy.Chain(99).Length.ToString(),"0");
Equal("paid consent required",AiRoutingPolicy.CanSendPaid(8,0,10,false).ToString(),"False");
Equal("paid limit respected",AiRoutingPolicy.CanSendPaid(8,10,10,true).ToString(),"False");
Equal("zero disables premium",AiRoutingPolicy.CanSendPaid(6,0,0,true).ToString(),"False");
Equal("valid paid request",AiRoutingPolicy.CanSendPaid(6,0,10,true).ToString(),"True");
Equal("invalid budget fails closed",AiRoutingPolicy.RequestLimit("abc").ToString(),"0");
Equal("limit capped",AiRoutingPolicy.RequestLimit("99").ToString(),"30");
Equal("strong model default",AiRoutingPolicy.DefaultModel.ToString(),"2");
Equal("legacy default migration",AiRoutingPolicy.RestoreModel(0,false).ToString(),"2");
Equal("preserve explicit economy",AiRoutingPolicy.RestoreModel(0,true).ToString(),"0");
Equal("preserve chosen premium",AiRoutingPolicy.RestoreModel(8,true).ToString(),"8");
Equal("legacy 120B migration",AiRoutingPolicy.RestoreModel(1,false).ToString(),"2");
Equal("Qwen selectable",string.Join(",",AiRoutingPolicy.Chain(12)),"12");
Equal("Flash Lite selectable",string.Join(",",AiRoutingPolicy.Chain(11)),"11");
Equal("ChatGPT plan manual only",string.Join(",",AiRoutingPolicy.Chain(13)),"13");
Equal("ChatGPT plan excluded from automatic",AiRoutingPolicy.Chain(2).Contains(13).ToString(),"False");
Equal("ChatGPT plan selection persisted",AiRoutingPolicy.RestoreModel(13,true).ToString(),"13");
Equal("free explicit suffix",AiRoutingPolicy.FreeRouterModel("vendor/model:free").ToString(),"True");
Equal("paid model blocked",AiRoutingPolicy.FreeRouterModel("vendor/model").ToString(),"False");
Equal("free router",AiRoutingPolicy.FreeRouterModel("openrouter/free").ToString(),"True");
Equal("premium catalog manual",string.Join(",",AiRoutingPolicy.Chain(19)),"19");
Equal("premium catalog paid",AiRoutingPolicy.IsPaid(19).ToString(),"True");
Equal("Samba model selection",AiRoutingPolicy.RestoreModel(18,true).ToString(),"18");
Equal("smart fallback preserves selected",AiRoutingPolicy.SmartChain(0,true)[0].ToString(),"0");
Equal("smart fallback excludes paid and plan",AiRoutingPolicy.SmartChain(0,true).Any(i=>AiRoutingPolicy.IsPaid(i)||i==13).ToString(),"False");
Equal("smart fallback local last",AiRoutingPolicy.SmartChain(0,true)[^1].ToString(),"5");
Equal("smart fallback no duplicates",AiRoutingPolicy.SmartChain(4,true).Distinct().Count().ToString(),AiRoutingPolicy.SmartChain(4,true).Length.ToString());
Equal("manual when disabled",string.Join(",",AiRoutingPolicy.SmartChain(0,false)),"0");
Equal("paid remains manual",string.Join(",",AiRoutingPolicy.SmartChain(8,true)),"8");
Equal("connected plan remains manual",string.Join(",",AiRoutingPolicy.SmartChain(13,true)),"13");
Equal("local remains local",string.Join(",",AiRoutingPolicy.SmartChain(5,true)),"5");
Equal("empty chat title",ChatSessionRules.Title("  "),"Nova conversa");
Equal("normalized chat title",ChatSessionRules.Title("hello\n  world"),"hello world");
Equal("bounded chat title",ChatSessionRules.Title(new string('x',200)).Length.ToString(),"68");
Equal("case insensitive search",ChatSessionRules.Matches("Nova Code","code").ToString(),"True");
Equal("pdf supported",ChatSessionRules.TextExtension(".PDF").ToString(),"True");
Equal("exe rejected",ChatSessionRules.TextExtension(".exe").ToString(),"False");
Equal("jpeg supported",ChatSessionRules.ImageExtension(".JPG").ToString(),"True");
Equal("svg rejected",ChatSessionRules.ImageExtension(".svg").ToString(),"False");
Equal("patch unique match",ProjectPatchRules.TryApply("one two",new[]{("two","three")},out var patched).ToString(),"True");
Equal("patch result",patched,"one three");
Equal("patch ambiguous rejected",ProjectPatchRules.TryApply("x x",new[]{("x","y")},out _).ToString(),"False");
Equal("patch missing rejected",ProjectPatchRules.TryApply("abc",new[]{("zzz","y")},out _).ToString(),"False");
Equal("patch empty anchor rejected",ProjectPatchRules.TryApply("abc",new[]{("","y")},out _).ToString(),"False");
Equal("patch CRLF",ProjectPatchRules.TryApply("a\r\nb",new[]{("a\nb","c\nd")},out var crlf).ToString(),"True");
Equal("patch CRLF preserved",crlf,"c\r\nd");
Equal("patch failure atomic",ProjectPatchRules.TryApply("abc",new[]{("a","x"),("z","y")},out var unchanged).ToString(),"False");
Equal("patch original on failure",unchanged,"abc");
Equal("REA managed allow",ReaMcpRules.AllowedTool("inspect_managed_artifact").ToString(),"True");
Equal("REA execution denied",ReaMcpRules.AllowedTool("run_process").ToString(),"False");
Equal("REA archive extension",ReaMcpRules.AllowedExtension("inspect_artifact",".APK").ToString(),"True");
Equal("REA script denied",ReaMcpRules.AllowedExtension("inspect_artifact",".ps1").ToString(),"False");
Equal("REA managed archive denied",ReaMcpRules.AllowedExtension("inspect_managed_artifact",".zip").ToString(),"False");
Equal("universal manual only",string.Join(",",AiRoutingPolicy.SmartChain(20,true)),"20");
Equal("universal not in automatic",AiRoutingPolicy.Chain(2).Contains(20).ToString(),"False");
Equal("universal persisted",AiRoutingPolicy.RestoreModel(20,true).ToString(),"20");
Equal("universal requires consent",AiRoutingPolicy.CanSendPaid(20,0,10,false).ToString(),"False");
Equal("universal HTTPS",UniversalApiRules.ValidEndpoint("https://example.com/v1/chat/completions").ToString(),"True");
Equal("universal local HTTP",UniversalApiRules.ValidEndpoint("http://127.0.0.1:1234/v1/chat/completions").ToString(),"True");
Equal("universal remote HTTP denied",UniversalApiRules.ValidEndpoint("http://example.com/v1/chat/completions").ToString(),"False");
Equal("universal credentials in URL denied",UniversalApiRules.ValidEndpoint("https://user:pass@example.com/v1/chat/completions").ToString(),"False");
Equal("universal query denied",UniversalApiRules.ValidEndpoint("https://example.com/v1/chat/completions?key=secret").ToString(),"False");
Equal("MCP old stdio protocol",McpHubRules.SupportedProtocol("2024-11-05").ToString(),"True");
Equal("MCP unknown protocol denied",McpHubRules.SupportedProtocol("unknown").ToString(),"False");
Equal("MCP arguments parsed",McpHubRules.ParseArgs("[\"server.mjs\",\"mcp\"]",out var launchArgs).ToString(),"True");
Equal("MCP argument count",launchArgs.Length.ToString(),"2");
Equal("MCP malformed args denied",McpHubRules.ParseArgs("{}",out _).ToString(),"False");
Equal("MCP object accepted",McpHubRules.ParseObject("{\"path\":\"demo\"}",out _).ToString(),"True");
Equal("MCP array denied",McpHubRules.ParseObject("[]",out _).ToString(),"False");
try{
    string executable=Environment.ProcessPath??throw new InvalidOperationException("Missing process path");
    string[] fixtureArgs=System.IO.Path.GetFileNameWithoutExtension(executable).Equals("dotnet",StringComparison.OrdinalIgnoreCase)?new[]{typeof(McpFixture).Assembly.Location,"--mcp-fixture"}:new[]{"--mcp-fixture"};
    using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(20));
    using var client=new ReaMcpClient(executable,fixtureArgs,AppContext.BaseDirectory);
    await client.Initialize(timeout.Token);
    var tools=await client.Discover(timeout.Token);
    Equal("MCP end-to-end discovered",tools.Count.ToString(),"1");
    Equal("MCP end-to-end name",tools.First().Name,"fixture_echo");
    using var payload=JsonDocument.Parse("{\"text\":\"Nova\"}");
    var response=await client.Invoke("fixture_echo",payload.RootElement,timeout.Token);
    using var evidence=JsonDocument.Parse(response);
    Equal("MCP end-to-end response",evidence.RootElement.GetProperty("structuredContent").GetProperty("echo").GetString(),"Nova");
    bool denied=false;try{await client.Invoke("unknown",payload.RootElement,timeout.Token);}catch(InvalidOperationException){denied=true;}
    Equal("MCP undiscovered call denied",denied.ToString(),"True");
}catch(Exception ex){Equal("MCP end-to-end integration",ex.GetType().Name,"success");}
var diff=CodeDiffRules.Compare("a\r\nb\r\nc","a\nbeta\nc");
Equal("diff added",diff.Added.ToString(),"1");
Equal("diff removed",diff.Removed.ToString(),"1");
Equal("diff context",diff.Lines.Count(v=>v.Kind==' ').ToString(),"2");
Equal("diff unchanged",CodeDiffRules.Compare("a\r\nb","a\nb").Added.ToString(),"0");
Equal("diff create",CodeDiffRules.Compare("","one\ntwo").Added.ToString(),"2");
Equal("diff repeated lines",CodeDiffRules.Compare("a\na\nb","a\nb\na").Removed.ToString(),"1");
Equal("diff bounded",CodeDiffRules.Compare(string.Join("\n",Enumerable.Repeat("a",1100)),string.Join("\n",Enumerable.Repeat("b",1100))).Simplified.ToString(),"True");
Equal("Voxtral limit",VoxtralRules.CanCall(20,true).ToString(),"False");
Equal("Voxtral consent",VoxtralRules.CanCall(0,false).ToString(),"False");
Equal("Voxtral valid voice",VoxtralRules.VoiceId("voice_480").ToString(),"True");
Equal("Voxtral invalid voice",VoxtralRules.VoiceId("voice\n480").ToString(),"False");
Equal("Voxtral batch model official",VoxtralRules.TranscriptionModel,"voxtral-mini-transcribe-3");
Equal("Voxtral realtime secure endpoint",new Uri(VoxtralRules.RealtimeEndpoint).Scheme,"wss");
Equal("Voxtral realtime sample rate",VoxtralRules.RealtimeRate.ToString(),"16000");
Equal("Voxtral realtime configured delay",VoxtralRules.RealtimeDelay.ToString(),"480");
Equal("Swarm separate families",NovaModuleRules.SwarmPair(4,5).ToString(),"True");
Equal("Swarm shared family",NovaModuleRules.SwarmPair(0,12).ToString(),"False");
Equal("Swarm paid blocked",NovaModuleRules.SwarmPair(4,8).ToString(),"False");
Equal("Swarm plan blocked",NovaModuleRules.SwarmPair(13,5).ToString(),"False");
Equal("Research query cap",NovaModuleRules.Queries("A\nB\nA\nC\nD").Length.ToString(),"3");
Equal("Research oversized",NovaModuleRules.Queries(new string('x',251)).Length.ToString(),"0");
Equal("Reminder past blocked",NovaModuleRules.ValidReminder("teste",DateTimeOffset.UnixEpoch,DateTimeOffset.UnixEpoch.AddMinutes(1)).ToString(),"False");
Equal("Reminder valid",NovaModuleRules.ValidReminder("teste",DateTimeOffset.UnixEpoch.AddMinutes(1),DateTimeOffset.UnixEpoch).ToString(),"True");
Equal("Local code completion",NovaModuleRules.Completions("cust","customerName custom customerName").Contains("customerName").ToString(),"True");
Equal("Local completion empty prefix",NovaModuleRules.Completions("","customerName").Length.ToString(),"0");
Equal("Local completion unique",NovaModuleRules.Completions("cust","customer customer").Count(v=>v=="customer").ToString(),"1");
Equal("Switch Claude",NovaInteractionRules.TryProvider("use o claude",out var claudeSwitch)&&claudeSwitch==8?"yes":"no","yes");
Equal("Switch auto",NovaInteractionRules.TryProvider("mude para automático",out var autoSwitch)&&autoSwitch==2?"yes":"no","yes");
Equal("Switch quoted content not a command",NovaInteractionRules.TryProvider("explique como usar o Claude",out _).ToString(),"False");
Equal("Switch cannot run extra task",NovaInteractionRules.TryProvider("use Claude para criar arquivo",out _).ToString(),"False");
Equal("Chinese interface maps conversation",NovaInteractionRules.ConversationIndex(3).ToString(),"3");
Equal("Korean interface maps conversation",NovaInteractionRules.ConversationIndex(2).ToString(),"6");
Equal("Switch polite question",NovaInteractionRules.TryProvider("pode usar o Claude?",out var politeSwitch)&&politeSwitch==8?"yes":"no","yes");
Equal("Switch informal pra",NovaInteractionRules.TryProvider("troque a IA pra Gemini",out var informalSwitch)&&informalSwitch==3?"yes":"no","yes");
Equal("Chinese greeting",NovaInteractionRules.Greeting("zh-CN"),"你好！我能帮你什么？");
Equal("Checkpoint path case and separators",NovaDemoRules.CheckpointId(@"D:\Demo",@"src\index.html"),NovaDemoRules.CheckpointId(@"d:\demo","src/index.html"));
Equal("Checkpoint wrong file rejected",NovaDemoRules.ValidCheckpoint("D:/demo","a.html","D:/demo","b.html",new byte[1]).ToString(),"False");
Equal("Checkpoint size cap",NovaDemoRules.ValidCheckpoint("D:/demo","a.html","D:/demo","a.html",new byte[128001]).ToString(),"False");
Equal("Preview blocks scripts",NovaDemoRules.PreviewDocument("<script>alert(1)</script>").Contains("script-src 'none'").ToString(),"True");
Equal("Preview blocks connections",NovaDemoRules.PreviewPolicy.Contains("connect-src 'none'").ToString(),"True");
Equal("Security image normal",NovaSecurityRules.SafeImageDimensions(1920,1080).ToString(),"True");
Equal("Security oversized image",NovaSecurityRules.SafeImageDimensions(8192,8192).ToString(),"False");
Equal("Security pixel overflow",NovaSecurityRules.SafeImageDimensions(int.MaxValue,int.MaxValue).ToString(),"False");
Equal("Security no API env",NovaSecurityRules.AllowedEnvironment("OPENAI_API_KEY").ToString(),"False");
Equal("Security no node injection",NovaSecurityRules.AllowedEnvironment("NODE_OPTIONS").ToString(),"False");
Equal("Security OS env",NovaSecurityRules.AllowedEnvironment("SystemRoot").ToString(),"True");
Equal("Security OAuth state mismatch",NovaSecurityRules.FixedState("abc","abd").ToString(),"False");
Equal("Security OAuth state equal",NovaSecurityRules.FixedState("abc","abc").ToString(),"True");
Equal("Security OAuth code controls",NovaSecurityRules.ValidOAuthCode("abc\n").ToString(),"False");
Equal("Spoken polite launch",NovaInteractionRules.NormalizeAppOpen("Nova, você consegue abrir o War Thunder pra mim?"),"abrir War Thunder");
Equal("Spoken direct launch",NovaInteractionRules.NormalizeAppOpen("Abre o Roblox."),"abrir Roblox");
Equal("Spoken app label",NovaInteractionRules.NormalizeAppOpen("Inicie o aplicativo Discord por favor."),"abrir Discord");
Equal("Spoken launch negation",NovaInteractionRules.NormalizeAppOpen("Nova, não abra o Roblox"),null);
Equal("Spoken launch tutorial",NovaInteractionRules.NormalizeAppOpen("Como abrir o Roblox?"),null);
Equal("Spoken launch website",NovaInteractionRules.NormalizeAppOpen("Abra o site do Roblox"),null);
Equal("Spoken launch multiple actions",NovaInteractionRules.NormalizeAppOpen("Abra o Roblox e feche a Steam"),null);
Equal("Spoken launch conditional",NovaInteractionRules.NormalizeAppOpen("Abra o Roblox se puder"),null);
Equal("Speech markdown heading and emoji",NovaInteractionRules.CleanSpeechFormatting("### 📝 Passo a passo super tranquilo"),"Passo a passo super tranquilo");
Equal("Speech list and bold",NovaInteractionRules.CleanSpeechFormatting("- **Abra o aplicativo.**"),"Abra o aplicativo.");
Equal("Speech punctuation preserved",NovaInteractionRules.CleanSpeechFormatting("Olá! Tudo bem? 3,5 - 2 = 1,5."),"Olá! Tudo bem? 3,5 - 2 = 1,5.");
Equal("Speech link label",NovaInteractionRules.CleanSpeechFormatting("[Documentação](https://example.com)"),"Documentação");
Equal("Speech divider",NovaInteractionRules.CleanSpeechFormatting("---"),"");
Equal("Provider speech strips one header",NovaInteractionRules.StripProviderHeaders("**OpenRouter Free**\n\nOlá!",new[]{"OpenRouter Free"}),"Olá!");
Equal("Provider speech strips repeated headers",NovaInteractionRules.StripProviderHeaders("**OpenRouter Free**\r\n\r\nOpenRouter Free\r\n\r\nOlá!",new[]{"OpenRouter Free"}),"Olá!");
Equal("Provider speech preserves inline mention",NovaInteractionRules.StripProviderHeaders("O OpenRouter Free é um provedor.",new[]{"OpenRouter Free"}),"O OpenRouter Free é um provedor.");
Equal("Provider speech preserves unknown heading",NovaInteractionRules.StripProviderHeaders("**Estudos**\n\nOlá!",new[]{"OpenRouter Free"}),"**Estudos**\n\nOlá!");
Equal("Stop exact command",NovaVoiceRules.IsStopWord("Nova, pare!").ToString(),"False");
Equal("Stop wake command",NovaVoiceRules.IsStopWord("Nova pare!").ToString(),"True");
Equal("Stop accented",NovaVoiceRules.IsStopWord("Silêncio.").ToString(),"True");
Equal("Stop rejects longer sentence",NovaVoiceRules.IsStopWord("não pare de falar").ToString(),"False");
Equal("Stop rejects unknown",NovaVoiceRules.IsStopWord("[unk]").ToString(),"False");
var prefDir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"nova-pref-test-"+Guid.NewGuid().ToString("N"));
try{
    System.IO.Directory.CreateDirectory(prefDir);
    var pref=System.IO.Path.Combine(prefDir,"settings.txt");
    NovaPreferenceFile.WriteAllText(pref,"primeiro");
    Equal("Atomic preference create",System.IO.File.ReadAllText(pref),"primeiro");
    NovaPreferenceFile.WriteAllText(pref,"segundo");
    Equal("Atomic preference replacement",System.IO.File.ReadAllText(pref),"segundo");
    Equal("Atomic preference no orphan",System.IO.Directory.GetFiles(prefDir).Length.ToString(),"1");
}finally{System.IO.Directory.Delete(prefDir,true);}
Equal("Balance nested delimiters",NovaModuleRules.BalanceHint("class C { void F() { int[] a = {1}; } }"),"");
Equal("Balance mismatched order",NovaModuleRules.BalanceHint(")(").Contains("ordem").ToString(),"True");
Equal("Balance crossed delimiters",NovaModuleRules.BalanceHint("{[}]").Contains("ordem").ToString(),"True");
Equal("Balance missing delimiter",NovaModuleRules.BalanceHint("if (x) {").Contains("chaves +1").ToString(),"True");
Equal("Balance comments ignored",NovaModuleRules.BalanceHint("/* { */ // )"),"");
Equal("Balance quoted content",NovaModuleRules.BalanceHint("var s = \"{[(\";"),"");
Equal("Balance oversized skipped",NovaModuleRules.BalanceHint(new string('{',128001)),"");
// Synthetic GLB containers exercise import checks without any network or model asset.
bool AcceptVrm(string json,bool badHeader=false,bool truncated=false){
    var data=System.Text.Encoding.UTF8.GetBytes(json.PadRight((json.Length+3)/4*4));
    using var stream=new System.IO.MemoryStream();
    using(var writer=new System.IO.BinaryWriter(stream,System.Text.Encoding.UTF8,true)){
        writer.Write(badHeader?0u:0x46546C67u);writer.Write(2u);writer.Write((uint)(20+data.Length));
        writer.Write((uint)data.Length);writer.Write(0x4E4F534Au);writer.Write(data);
    }
    if(truncated)stream.SetLength(stream.Length-1);
    try{NovaVrmRules.Validate(stream);return true;}catch(InvalidOperationException){return false;}
}
const string vrm0Fixture="""{"extensions":{"VRM":{"humanoid":{"humanBones":[{"bone":"head","node":0}]}}},"meshes":[{}],"skins":[{}]}""";
const string vrm1Fixture="""{"extensions":{"VRMC_vrm":{"humanoid":{"humanBones":{"head":{"node":0}}}}},"meshes":[{}],"skins":[{}]}""";
Equal("VRM0 import structure",AcceptVrm(vrm0Fixture).ToString(),"True");
Equal("VRM1 import structure",AcceptVrm(vrm1Fixture).ToString(),"True");
Equal("VRM rejects non VRM GLB",AcceptVrm("""{"meshes":[{}],"skins":[{}]}""").ToString(),"False");
Equal("VRM rejects missing head",AcceptVrm(vrm1Fixture.Replace("head","hand")).ToString(),"False");
Equal("VRM rejects external texture",AcceptVrm(vrm1Fixture[..^1]+""","images":[{"uri":"https://example.org/a.png"}]}""").ToString(),"False");
Equal("VRM accepts embedded texture declaration",AcceptVrm(vrm1Fixture[..^1]+""","images":[{"uri":"data:image/png;base64,AA=="}]}""").ToString(),"True");
Equal("VRM rejects header",AcceptVrm(vrm1Fixture,badHeader:true).ToString(),"False");
Equal("VRM rejects truncated container",AcceptVrm(vrm1Fixture,truncated:true).ToString(),"False");
Equal("Normal speech permits Piper fallback",NovaVoiceRules.AllowPiperFallback(false,false,false).ToString(),"True");
Equal("Explicit Piper test disallows fallback",NovaVoiceRules.AllowPiperFallback(true,false,false).ToString(),"False");
Equal("Canceled Piper disallows fallback",NovaVoiceRules.AllowPiperFallback(false,false,true).ToString(),"False");
Equal("Closed window disallows fallback",NovaVoiceRules.AllowPiperFallback(false,true,false).ToString(),"False");
Equal("Legacy personal avatar preserved",NovaVrmRules.NormalizeSlot(-1,true).ToString(),"1");
Equal("Legacy default remains NOVA",NovaVrmRules.NormalizeSlot(-1,false).ToString(),"0");
Equal("Explicit default overrides existing personal model",NovaVrmRules.NormalizeSlot(0,true).ToString(),"0");
Equal("Secondary saved selection",NovaVrmRules.NormalizeSlot(2,true).ToString(),"2");
Equal("Select private secondary",NovaVrmRules.ResolveSlot(2,true,true).ToString(),"2");
Equal("Missing private secondary falls back to NOVA",NovaVrmRules.ResolveSlot(2,true,false).ToString(),"0");
Equal("Select personal import",NovaVrmRules.ResolveSlot(1,true,true).ToString(),"1");
Equal("Missing personal import falls back to NOVA",NovaVrmRules.ResolveSlot(1,false,true).ToString(),"0");
Equal("Explicit NOVA remains default",NovaVrmRules.ResolveSlot(0,true,true).ToString(),"0");
var gate=new SpeechGate();
gate.Begin("Vamos conversar sobre o seu dia.");
Equal("Echo suppressed",gate.IsInterruption("sobre o seu dia",true).ToString(),"False");
Equal("Early stop",gate.IsInterruption("pare",false).ToString(),"True");
Equal("Barge in",gate.IsInterruption("outra pergunta",false).ToString(),"True");
gate.End(1000);
Equal("Echo tail blocked",gate.InTail(1100).ToString(),"True");
Equal("Listening resumes",gate.InTail(1400).ToString(),"False");
Equal("No spoken header or citation",ConversationCore.Speech("**Groq 20B**\n\n**Olá** [1]"),"Olá");
Equal("Inline header",ConversationCore.Speech("Groq: Tudo bem?"),"Tudo bem?");
Equal("Combined offline greeting",ConversationCore.BasicReply("Olá, tudo bem?",Array.Empty<Message>(),"Nova"),"Tudo bem! E você?");
Equal("Recall offline",ConversationCore.BasicReply("Qual é o meu nome?",new[]{new Message("user","Meu nome é Ana")},"Nova"),"Você me disse que se chama Ana.");
Console.WriteLine($"{tests-failures}/{tests} tests passed.");
return failures==0?0:1;

internal static class McpFixture {
    internal static void Run(){
        string? line;
        while((line=Console.ReadLine())!=null){
            using var doc=JsonDocument.Parse(line);var request=doc.RootElement;
            if(!request.TryGetProperty("id",out var id))continue;
            string method=request.GetProperty("method").GetString()??"";
            object result=method switch{
                "initialize"=>new{protocolVersion="2025-03-26",capabilities=new{tools=new{}},serverInfo=new{name="fixture",version="1"}},
                "tools/list"=>new{tools=new[]{new{name="fixture_echo",description="Local deterministic test",inputSchema=new{type="object",properties=new{text=new{type="string"}}}}}},
                "tools/call"=>new{structuredContent=new{echo=request.GetProperty("params").GetProperty("arguments").GetProperty("text").GetString()}},
                _=>new{}
            };
            Console.WriteLine(JsonSerializer.Serialize(new{jsonrpc="2.0",id=id.Clone(),result}));
        }
    }
}
