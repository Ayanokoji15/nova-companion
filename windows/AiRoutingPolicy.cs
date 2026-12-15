namespace NovaCompanion;
internal enum AiProviderId
{
    Groq20B = 0,
    Groq120B = 1,
    Smart = 2,
    GeminiFlash = 3,
    OpenRouterFree = 4,
    Ollama = 5,
    OpenAi = 6,
    Grok = 7,
    Claude = 8,
    GeminiPremium = 9,
    DeepSeek = 10,
    GeminiLite = 11,
    GroqQwen = 12,
    ChatGptPlan = 13,
    Cerebras = 14,
    Mistral = 15,
    SambaNova = 16,
    OpenRouterSpecific = 17,
    SambaGemma = 18,
    OpenRouterPremium = 19,
    Universal = 20,
}

internal enum AiTransport { OpenAiCompatible, Anthropic, Ollama, Automatic, ConnectedPlan, Universal }

internal sealed record AiProvider(AiProviderId Id,string Name,string Endpoint,string DefaultModel,
    bool Paid=false,AiTransport Transport=AiTransport.OpenAiCompatible,int FallbackRank=0,bool Editable=false)
{
    internal bool Local => Transport == AiTransport.Ollama;
    internal bool Anthropic => Transport == AiTransport.Anthropic;
}

internal static class AiRoutingPolicy {

    // Integer inputs are the legacy preference, credential and selector values.
    internal static readonly AiProvider[] Providers = new AiProvider[]
    {
        new(AiProviderId.Groq20B,"Groq 20B","https://api.groq.com/openai/v1/chat/completions","openai/gpt-oss-20b",FallbackRank:8),
        new(AiProviderId.Groq120B,"Groq 120B","https://api.groq.com/openai/v1/chat/completions","openai/gpt-oss-120b",FallbackRank:7),
        new(AiProviderId.Smart,"Nova Smart API • gratuito","","",Transport:AiTransport.Automatic),
        new(AiProviderId.GeminiFlash,"Gemini 3.8 Flash","https://generativelanguage.googleapis.com/v1beta/openai/chat/completions","gemini-3.8-flash",FallbackRank:2,Editable:true),
        new(AiProviderId.OpenRouterFree,"OpenRouter Free","https://openrouter.ai/api/v1/chat/completions","openrouter/free",FallbackRank:1,Editable:true),
        new(AiProviderId.Ollama,"Ollama local","http://127.0.0.1:11434/api/chat","",Transport:AiTransport.Ollama,FallbackRank:12,Editable:true),
        new(AiProviderId.OpenAi,"OpenAI GPT","https://api.openai.com/v1/chat/completions","gpt-5.4-mini",Paid:true,Editable:true),
        new(AiProviderId.Grok,"Grok / xAI","https://api.x.ai/v1/chat/completions","grok-4.3",Paid:true,Editable:true),
        new(AiProviderId.Claude,"Claude / Anthropic","https://api.anthropic.com/v1/messages","claude-sonnet-5-5",Paid:true,Transport:AiTransport.Anthropic,Editable:true),
        new(AiProviderId.GeminiPremium,"Gemini premium","https://generativelanguage.googleapis.com/v1beta/openai/chat/completions","gemini-4-argon",Paid:true,Editable:true),
        new(AiProviderId.DeepSeek,"DeepSeek","https://api.deepseek.com/chat/completions","deepseek-flash",Paid:true,Editable:true),
        new(AiProviderId.GeminiLite,"Gemini 3.5 Flash-Lite","https://generativelanguage.googleapis.com/v1beta/openai/chat/completions","gemini-3.5-flash-lite",FallbackRank:3),
        new(AiProviderId.GroqQwen,"Qwen 3.8 27B","https://api.groq.com/openai/v1/chat/completions","qwen/qwen3.8-27b",FallbackRank:6),
        new(AiProviderId.ChatGptPlan,"Perfil antigo • indisponível","","",Transport:AiTransport.ConnectedPlan),
        new(AiProviderId.Cerebras,"Cerebras • cota gratuita","https://api.cerebras.ai/v1/chat/completions","qwen-3.8-27b",FallbackRank:4,Editable:true),
        new(AiProviderId.Mistral,"Mistral • Experiment","https://api.mistral.ai/v1/chat/completions","mistral-medium-latest",FallbackRank:5,Editable:true),
        new(AiProviderId.SambaNova,"SambaNova • gratuito","https://api.sambanova.ai/v1/chat/completions","gpt-oss-120b",FallbackRank:9,Editable:true),
        new(AiProviderId.OpenRouterSpecific,"OpenRouter • modelo gratuito específico","https://openrouter.ai/api/v1/chat/completions","",FallbackRank:11,Editable:true),
        new(AiProviderId.SambaGemma,"SambaNova • Gemma","https://api.sambanova.ai/v1/chat/completions","gemma-4-31B-it",FallbackRank:10),
        new(AiProviderId.OpenRouterPremium,"OpenRouter • catálogo premium","https://openrouter.ai/api/v1/chat/completions","",Paid:true,Editable:true),
        new(AiProviderId.Universal,"Nova Universal • API personalizada","","",Paid:true,Transport:AiTransport.Universal),
    }.OrderBy(provider => provider.Id).ToArray();

    private static readonly int[] AutomaticRoute = Providers
        .Where(provider => provider.FallbackRank > 0 && !provider.Paid &&
            provider.Transport is AiTransport.OpenAiCompatible or AiTransport.Ollama)
        .OrderBy(provider => provider.FallbackRank)
        .Select(provider => (int)provider.Id)
        .ToArray();

    internal const int DefaultModel = (int)AiProviderId.Smart;
    private static bool Known(int index) => index >= 0 && index < Providers.Length;
    internal static int RestoreModel(int selected,bool defaultApplied) =>
        !Known(selected) || (!defaultApplied && selected <= (int)AiProviderId.Groq120B) ? DefaultModel : selected;
    internal static bool IsPaid(int index) => Known(index) && Providers[index].Paid;
    internal static int[] Chain(int selected) =>
        selected == DefaultModel ? AutomaticRoute.ToArray() : Known(selected) ? new[] { selected } : Array.Empty<int>();
    internal static bool IsFreeOnline(int index) => Known(index) &&
        Providers[index] is { Paid: false, FallbackRank: > 0, Transport: AiTransport.OpenAiCompatible };
    internal static int[] SmartChain(int selected,bool fallback) =>
        fallback && IsFreeOnline(selected)
            ? new[] { selected }.Concat(AutomaticRoute.Where(index => index != selected)).ToArray()
            : Chain(selected);
    internal static bool FreeRouterModel(string id)=>id=="openrouter/free"||id.EndsWith(":free",StringComparison.Ordinal);
    internal static int RequestLimit(string value)=>int.TryParse(value,out var n)?Math.Clamp(n,0,30):0;
    internal static bool CanSendPaid(int index,int attempted,int limit,bool confirmed)=>IsPaid(index)&&attempted>=0&&attempted<Math.Clamp(limit,0,30)&&confirmed;
}