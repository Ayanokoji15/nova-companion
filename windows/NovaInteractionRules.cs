using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
namespace NovaCompanion;
internal static class NovaInteractionRules{
    internal static int ConversationIndex(int index)=>new[]{1,2,6,3,4,5,7,8,9,10}[Math.Clamp(index,0,9)];
    internal static string LanguageInstruction(string code)=>code=="auto"?"Responda no idioma da última mensagem do usuário.":"Responda em "+CultureInfo.GetCultureInfo(code).EnglishName+" ("+code+"), mesmo se a pergunta estiver em outro idioma, salvo pedido explícito de tradução ou de outro idioma.";
    internal static bool TryProvider(string text,out int id){
        id=-1;var normalized=string.Concat(text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)).Normalize(NormalizationForm.FormC);
        normalized=Regex.Replace(normalized,@"[.!?。！？]+$","").Trim();
        var match=Regex.Match(normalized,@"^(?:nova,?\s+)?(?:(?:por favor,?\s+)?(?:use|usar|utilize|utilizar|selecione|ative|troque(?:\s+(?:a\s+ia|o\s+modelo))?\s+para|mude(?:\s+a\s+ia)?\s+para|switch to|select|choose)\s+(?:(?:a|o|the)\s+)?)(.+?)(?:\s+por favor)?$");
        if(!match.Success)return false;
        id=match.Groups[1].Value.Trim() switch{"claude" or "anthropic"=>8,"chatgpt" or "chat gpt"=>13,"openai" or "gpt api"=>6,"gemini"=>3,"grok" or "xai"=>7,"deepseek"=>10,"mistral"=>15,"openrouter"=>4,"groq" or "groq 120b"=>1,"groq 20b"=>0,"ollama" or "local" or "offline"=>5,"automatico" or "automatica" or "automatic" or "smart api" or "nova smart api"=>2,"cerebras"=>14,"sambanova"=>16,"qwen"=>12,"api universal" or "universal api"=>20,_=>-1};
        return id>=0;
    }
}
