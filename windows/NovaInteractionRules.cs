using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
namespace NovaCompanion;
internal static class NovaInteractionRules{
    internal static int ConversationIndex(int index)=>new[]{1,2,6,3,4,5,7,8,9,10}[Math.Clamp(index,0,9)];
    internal static string LanguageInstruction(string code)=>code=="auto"?"Responda no idioma da última mensagem do usuário.":"Responda em "+CultureInfo.GetCultureInfo(code).EnglishName+" ("+code+"), mesmo se a pergunta estiver em outro idioma, salvo pedido explícito de tradução ou de outro idioma.";
    internal static string Greeting(string code)=>code.Split('-')[0] switch{"en"=>"Hello! How can I help?","zh"=>"你好！我能帮你什么？","es"=>"¡Hola! ¿Cómo puedo ayudarte?","ko"=>"안녕하세요! 무엇을 도와드릴까요?","ja"=>"こんにちは！何をお手伝いしましょうか？","fr"=>"Bonjour ! Comment puis-je vous aider ?","de"=>"Hallo! Wie kann ich dir helfen?","ru"=>"Привет! Чем могу помочь?","it"=>"Ciao! Come posso aiutarti?",_=>"Olá! Como posso ajudar?"};
    internal static string? NormalizeAppOpen(string text){
        var t=string.Concat(text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)).Normalize(NormalizationForm.FormC);
        t=Regex.Replace(t,@"[.!?]+$","").Trim();
        var m=Regex.Match(t,@"^(?:(?:nova|jarvis|ah|ei|por favor|agora)[,\s]+)*(?:(?:voce\s+)?(?:pode|poderia|consegue|conseguiria)\s+)?(?:abra|abre|abrir|inicie|iniciar|execute|executar)\s+(?:(?:o|a|um|uma)\s+)?(?:(?:aplicativo|app|programa|jogo)\s+)?(.+?)(?:[,\s]+(?:pra mim|para mim|por favor))*$");
        if(!m.Success)return null;
        var name=m.Groups[1].Value.Trim();
        var app=name switch{"war thunder" or "warthunder" => "War Thunder","roblox" or "roblox player" => "Roblox","calculadora" or "calculator" => "calculadora","bloco de notas" or "notepad" => "bloco de notas","gerenciador de tarefas" or "task manager" => "gerenciador de tarefas","google chrome" or "chrome" => "Chrome","steam" => "Steam","discord" => "Discord","paint" => "Paint","explorador" => "explorador",_=>null};
        return app==null?null:"abrir "+app;
    }
    internal static string StripProviderHeaders(string text,IEnumerable<string> names){
        var known=new HashSet<string>(names,StringComparer.OrdinalIgnoreCase);
        var rest=text.TrimStart();
        while(rest.Length>0){
            int end=rest.IndexOf('\n');
            if(end<0)break;
            var line=rest[..end].Trim().Trim('*','_','#',' ').Trim();
            if(!known.Contains(line))break;
            rest=rest[(end+1)..].TrimStart();
        }
        return rest;
    }
    internal static string CleanSpeechFormatting(string text){
        if(string.IsNullOrWhiteSpace(text))return "";
        // Format only the spoken copy; leave the chat and source code intact.
        text=Regex.Replace(text,@"(?ms)^[ \t]*(?:\x60{3,}|~{3,})[^\r\n]*\r?\n.*?(?:^[ \t]*(?:\x60{3,}|~{3,})[ \t]*$|\z)","\n");
        text=Regex.Replace(text,@"!?\[([^\]\r\n]*)\]\([^\r\n)]*\)","$1");
        text=Regex.Replace(text,@"(?i)\bhttps?://[^\s<>]+","");
        text=Regex.Replace(text,@"(?m)^[ \t]*(?:[-*_][ \t]*){3,}\r?$","");
        text=Regex.Replace(text,@"(?m)^[ \t]*(?:#{1,6}[ \t]+|>[ \t]*|[-*+][ \t]+|[•●▪◦][ \t]*)","");
        text=Regex.Replace(text,@"(?m)^[ \t]*\d{1,3}[.)][ \t]+","");
        text=Regex.Replace(text,@"(?m)^[ \t]*\[[ xX]\][ \t]*","");
        text=Regex.Replace(text,@"(\*\*|__|~~)(?=\S)([^\r\n]+?)\1","$2");
        text=Regex.Replace(text,@"(?<!\w)([*_])(?=\S)([^\r\n]+?)\1(?!\w)","$2");
        text=Regex.Replace(text,@"\x60+","");
        text=Regex.Replace(text,@"[\uD83C-\uD83E][\uDC00-\uDFFF]|[\u2600-\u27BF\uFE0F\u200D\u20E3]","");
        text=Regex.Replace(text,@"(?m)^[ \t]*\|(?:[ \t]*:?-+:?[ \t]*\|)+[ \t]*\r?$","");
        text=Regex.Replace(text,@"(?m)^[ \t]*\|(.+?)\|[ \t]*\r?$",m=>string.Join(", ",m.Groups[1].Value.Split('|').Select(x=>x.Trim()).Where(x=>x.Length>0)));
        text=Regex.Replace(text,@"(?m)^[ \t]*#{2,}[ \t]*","");
        text=Regex.Replace(text,@"[ \t]{2,}"," ");
        return text.Trim();
    }
    internal static bool TryProvider(string text,out int id){
        id=-1;var normalized=string.Concat(text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)).Normalize(NormalizationForm.FormC);
        normalized=Regex.Replace(normalized,@"[.!?。！？]+$","").Trim();
        var match=Regex.Match(normalized,@"^(?:nova,?\s+)?(?:(?:por favor,?\s+)?(?:(?:pode|poderia|consegue)\s+(?:usar|utilizar)|use|usar|utilize|utilizar|selecione|ative|troque(?:\s+(?:a\s+ia|o\s+modelo))?\s+(?:para|pra)|mude(?:\s+a\s+ia)?\s+(?:para|pra)|switch to|select|choose)\s+(?:(?:a|o|the)\s+)?)(.+?)(?:\s+por favor)?$");
        if(!match.Success)return false;
        id=match.Groups[1].Value.Trim() switch{"claude" or "anthropic"=>8,"chatgpt" or "chat gpt"=>13,"openai" or "gpt api"=>6,"gemini"=>3,"grok" or "xai"=>7,"deepseek"=>10,"mistral"=>15,"openrouter"=>4,"groq" or "groq 120b"=>1,"groq 20b"=>0,"ollama" or "local" or "offline"=>5,"automatico" or "automatica" or "automatic" or "smart api" or "nova smart api"=>2,"cerebras"=>14,"sambanova"=>16,"qwen"=>12,"api universal" or "universal api"=>20,_=>-1};
        return id>=0;
    }
}
