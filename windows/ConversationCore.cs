using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace NovaCompanion;

internal sealed record Message(string role,string content);

internal static class ConversationCore
{
    private static readonly string[] Providers = AiRoutingPolicy.Providers.Select(p => p.Name)
        .Concat(["Groq","OpenRouter","Gemini","Ollama","OpenAI","Claude","Mistral"]).ToArray();

    internal static string Speech(string answer)
    {
        var text = NovaInteractionRules.StripProviderHeaders(answer, Providers);
        var separator = text.IndexOf(':');
        if (separator is > 0 and < 80 && Providers.Contains(text[..separator].Trim('*',' '), StringComparer.OrdinalIgnoreCase))
            text = text[(separator+1)..];
        text = NovaInteractionRules.CleanSpeechFormatting(text);
        text = Regex.Replace(text, @"\[\d{1,3}\]|[|*_#~<>•→]+", " ");
        return Regex.Replace(text, @"\s+", " ").Trim();
    }

    internal static string Normalize(string text) =>
        string.Concat(text.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
            .ToLowerInvariant().Trim().TrimEnd('.','!','?');

    internal static string? BasicReply(string text, IEnumerable<Message> history, string assistant)
    {
        var prompt = Normalize(text);
        if (prompt.StartsWith("meu nome e ") && prompt.Length is > 11 and < 65)
            return "Prazer, " + text.Trim()[11..].TrimEnd('.','!','?') + "!";
        if (prompt is "como eu me chamo" or "qual e o meu nome" or "qual meu nome")
        {
            var introduction = history.LastOrDefault(m => m.role=="user" && Normalize(m.content).StartsWith("meu nome e "));
            return introduction == null ? "Como você gostaria que eu te chamasse?" :
                "Você me disse que se chama " + introduction.content.Trim()[11..].TrimEnd('.','!','?') + ".";
        }
        return prompt.Replace(", ", " ") switch
        {
            "ola tudo bem" or "oi tudo bem" or "tudo bem" or "como vai" or "oi como vai" => "Tudo bem! E você?",
            "hora" or "que horas sao" or "que hora e" or "qual e a hora" or "horario" => "Agora são "+DateTime.Now.ToString("HH:mm"),
            "data" or "que dia e hoje" or "que dia e esse" or "qual e a data" or "que dia e" => "Hoje é "+DateTime.Now.ToLongDateString(),
            "qual e o seu nome" or "qual seu nome" or "qual e seu nome" or "como voce se chama" or "quem e voce" or "what is your name" => "Meu nome é "+assistant+". Sou sua assistente virtual.",
            "obrigado" or "obrigada" or "valeu" => "De nada! Estou aqui para ajudar.",
            "voce esta me ouvindo" or "esta me ouvindo" or "esta ai" => "Sim, recebi sua mensagem.",
            "vamos conversar" or "vamos conversar um pouco" => "Claro! Sobre o que você gostaria de conversar?",
            _ => null
        };
    }
}

// Compare only during playback and its acoustic tail. Never filter ordinary conversation.
internal sealed class SpeechGate
{
    private string reference = "";
    private long quietUntil;
    private string candidate = "";
    private int repeats;

    internal void Begin(string spoken)
    {
        reference = " " + Words(spoken) + " ";
        quietUntil = long.MaxValue;
        candidate = "";
        repeats = 0;
    }

    internal void End(long now) => quietUntil = now + 400;
    internal bool InTail(long now) => now < quietUntil;
    private static string Words(string text) => Regex.Replace(ConversationCore.Normalize(text),@"[^\p{L}\p{N}]+"," ").Trim();

    internal bool IsInterruption(string transcript,bool final)
    {
        var words = Words(transcript);
        if (words.Length == 0 || reference.Contains(" "+words+" ",StringComparison.Ordinal))
        {
            candidate = "";
            repeats = 0;
            return false;
        }
        repeats = words == candidate ? repeats+1 : 1;
        candidate = words;
        if (NovaVoiceRules.IsStopWord(words)) return true;
        return final || repeats >= 2 || words.Contains(' ');
    }
}
