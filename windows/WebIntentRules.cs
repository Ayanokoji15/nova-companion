using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
namespace NovaCompanion;
internal static class WebIntentRules {
    private static readonly Dictionary<string,string> Sites=new(StringComparer.OrdinalIgnoreCase){
        ["google"]="https://www.google.com/",["chatgpt"]="https://chatgpt.com/",["chat gpt"]="https://chatgpt.com/",
        ["youtube"]="https://www.youtube.com/",["war thunder live"]="https://live.warthunder.com/",["warthunder live"]="https://live.warthunder.com/",
        ["github"]="https://github.com/",["roblox"]="https://www.roblox.com/",["wikipedia"]="https://pt.wikipedia.org/",["bing"]="https://www.bing.com/",
        ["steam"]="https://store.steampowered.com/",["discord"]="https://discord.com/",["gmail"]="https://mail.google.com/",["google maps"]="https://maps.google.com/"
    };
    internal static string Normalize(string text){
        var s=new string(text.Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark).ToArray()).Normalize(NormalizationForm.FormC).ToLowerInvariant();
        return Regex.Replace(s,@"[^\p{L}\p{N}]+"," ").Trim();
    }
    internal static string? Resolve(string target){
        target=target.Trim().TrimEnd('.','?','!').Trim();
        if(Sites.TryGetValue(Normalize(target),out var known))return known;
        if(!target.Contains("://")&&Regex.IsMatch(target,@"^(?:[a-zA-Z0-9-]+\.)+[a-zA-Z]{2,}(?:/[^\s]*)?$"))target="https://"+target;
        if(Uri.TryCreate(target,UriKind.Absolute,out var u)&&u.Scheme=="https"&&u.UserInfo.Length==0&&u.HostNameType==UriHostNameType.Dns&&!u.IsLoopback&&u.Host.Contains('.')&&u.IsDefaultPort)return u.AbsoluteUri;
        return null;
    }
    private static string[] MatchSites(string t){
        var hits=new List<(int start,int length,string url)>();
        foreach(var p in Sites.OrderByDescending(p=>p.Key.Length))
            foreach(Match m in Regex.Matches(t,@"(?<!\w)"+Regex.Escape(p.Key)+@"(?!\w)"))
                if(!hits.Any(h=>m.Index<h.start+h.length&&m.Index+m.Length>h.start))hits.Add((m.Index,m.Length,p.Value));
        return hits.Select(h=>h.url).Distinct().ToArray();
    }
    internal static string? Website(string text){
        var t=Normalize(text);
        if(Regex.IsMatch(t,@"^(?:nova )?(?:como|por que|porque|o que|qual a maneira de) \b"))return null;
        if(Regex.IsMatch(t,@"\b(nao abra|nao abrir|nao acesse|nao entre|nao quero que (?:voce )?abra|nao quero abrir|nao precisa abrir|nao quero que (?:voce )?acesse|nao quero que (?:voce )?entre)\b"))return null;
        if(NonWebCommand(t))return null;
        if(Search(text)!=null)return null;
        var explicitSite=Regex.IsMatch(t,@"\b(site|pagina|navegador|website)\b");
        var verb=Regex.Match(t,@"\b(abr[ae]|abrir|entr[ae]|entrar|acess[ae]|acessar|naveg[ae]|navegar|va para|ir para)\b");
        if(!verb.Success)return null;
        var prefix=t[..verb.Index].Trim();
        if(prefix.Length>0&&!Regex.IsMatch(prefix,@"\b(nova|consegue|pode|poderia|quero|gostaria|por favor|favor|preciso)\b")&&!Regex.IsMatch(prefix,@"^(ah|ei|oi|ola|entao|agora|e)( (ah|ei|oi|ola|entao|agora|e))*$"))return null;
        if(Regex.IsMatch(text,@"\b(?:http|file|ftp|javascript|data|steam|roblox):",RegexOptions.IgnoreCase))return "";
        var urls=Regex.Matches(text,@"https://[^\s,]+",RegexOptions.IgnoreCase).Select(m=>m.Value.TrimEnd('.','?','!')).Distinct().ToArray();
        if(urls.Length==1)return Resolve(urls[0])??"";
        if(urls.Length>1)return "";
        var tail=t[(verb.Index+verb.Length)..];
        if(!explicitSite&&Regex.IsMatch(tail,@"^\s*(?:o |a )?(?:pasta|arquivo|programa|aplicativo|jogo|google chrome)\b"))return null;
        var matches=MatchSites(tail);
        if(!explicitSite&&matches.Length==0&&!Regex.IsMatch(text,@"\b(?:[a-zA-Z0-9-]+\.)+[a-zA-Z]{2,}(?:/[^\s,]*)?"))return null;
        if(!explicitSite&&matches.Length==1&&Regex.IsMatch(tail,@"^\s*(?:o |a )?(roblox|steam|discord)(?: pra mim| para mim| por favor)?\s*$"))return null;
        var domains=Regex.Matches(text,@"\b(?:[a-zA-Z0-9-]+\.)+[a-zA-Z]{2,}(?:/[^\s,]*)?").Select(m=>m.Value).Distinct().ToArray();
        if(domains.Length==1)return Resolve(domains[0])??"";
        if(domains.Length>1)return "";
        if(matches.Length==1)return matches[0];
        return "";
    }
    internal static string? Followup(string text){
        var t=Normalize(text);
        t=Regex.Replace(t,@"^(?:nova |ah |e |o |a |site |do |da |quero |quero o |quero a )+","");
        t=Regex.Replace(t,@" (?:pra mim|para mim|por favor)$","");
        return Sites.TryGetValue(t,out var site)?site:Resolve(text);
    }
    internal static string? Search(string text){
        var t=Normalize(text);
        if(NonWebCommand(t)||Regex.IsMatch(t,@"\b(?:arquivo|pasta) (?:local|no computador)\b"))return null;
        if(Regex.IsMatch(t,@"\b(nao pesquise|nao pesquisar|nao procure|nao busque|nao quero que (?:voce )?pesquise|nao precisa pesquisar)\b"))return null;
        if(Regex.IsMatch(t,@"^(?:nova )?(?:como|por que|porque|o que) \b"))return null;
        if(Regex.IsMatch(t,@"^(?:(?:nova|ah|oi) )*(?:(?:quais (?:sao )?as|me (?:mostre|diga|fale)(?: as)?|quero (?:ver|saber)(?: as)?) )?(?:(?:ultimas|recentes) )?noticias(?: (?:de hoje|hoje|agora|mais recentes))?$"))return "notícias de hoje";
        var news=Regex.Match(text,@"^(?:(?:Nova|Ah|Oi)[, ]+)*(?:quais (?:são |sao )?as|me (?:mostre|diga|fale) (?:as )?)\s*(?:últimas|ultimas|recentes)?\s*not[ií]cias\s+(?:sobre|de|do|da)\s+(.+)$",RegexOptions.IgnoreCase);if(news.Success)return "notícias recentes "+news.Groups[1].Value.Trim().TrimEnd('?','!','.');
        var m=Regex.Match(text,@"\b(?:pesquise|pesquisar|procure|procurar|busque|buscar|encontre|consulte|faça (?:uma )?pesquisa|faca (?:uma )?pesquisa)\b[\s,:]*(.*)$",RegexOptions.IgnoreCase|RegexOptions.Singleline);
        if(!m.Success)return null;
        var prefix=Normalize(text[..m.Index]);
        if(prefix.Length>0&&!Regex.IsMatch(prefix,@"\b(nova|consegue|pode|poderia|quero|gostaria|por favor|favor|preciso|agora|entao|oi|ah)\b"))return null;
        var q=Regex.Replace(m.Groups[1].Value,@"^(?:(?:para mim|pra mim|na internet|na web|no google|no navegador|pelo navegador|sobre|por favor)\b[\s,:]*)+","",RegexOptions.IgnoreCase);
        q=Regex.Replace(q,@"(?:[\s,.]+(?:na internet|na web|no google|no navegador|pelo navegador|pra mim|para mim|por favor))+\s*[,.!?]*$","",RegexOptions.IgnoreCase).Trim().TrimEnd('?','!','.');
        return q;
    }
    private static bool NonWebCommand(string t)=>Regex.IsMatch(t,@"^(?:nova )?(?:executar tarefa|crie|criar|digite|digitar|escreva|memorize|lembre|feche|fechar|mover|ler arquivo|me explique como|explique como)\b");
    internal static bool IsCancel(string text)=>Regex.IsMatch(Normalize(text),@"^(?:nova )?(?:pare|parar|cancelar pesquisa|cancele a pesquisa|pare de pesquisar)$");
    internal static bool BrowserSearch(string text)=>Regex.IsMatch(Normalize(text),@"\b(no google|no navegador|pelo navegador)\b");
    internal static bool IsReference(string query)=>Regex.IsMatch(Normalize(query),@"^(isso|isto|aquilo|esse assunto|essa noticia|a mesma coisa|de novo)$");
    internal static string GoogleSearch(string q)=>"https://www.google.com/search?q="+Uri.EscapeDataString(q);
}