using System.Windows;
using System.Diagnostics;
using System.Text.RegularExpressions;
namespace NovaCompanion;
public partial class MainWindow {
    private static readonly Dictionary<string,string> KnownSites=new(StringComparer.OrdinalIgnoreCase){
        ["google"]="https://www.google.com/",["chatgpt"]="https://chatgpt.com/",["chat gpt"]="https://chatgpt.com/",
        ["youtube"]="https://www.youtube.com/",["war thunder live"]="https://live.warthunder.com/",["warthunder live"]="https://live.warthunder.com/",
        ["github"]="https://github.com/",["roblox"]="https://www.roblox.com/",["wikipedia"]="https://pt.wikipedia.org/",["bing"]="https://www.bing.com/"
    };
    private static string? ResolveWebsite(string target){
        target=target.Trim().TrimEnd('.','?','!').Trim();
        if(KnownSites.TryGetValue(target,out var known))return known;
        if(!target.Contains("://")&&Regex.IsMatch(target,@"^(?:[a-zA-Z0-9-]+\.)+[a-zA-Z]{2,}(?:/[^\s]*)?$"))target="https://"+target;
        if(Uri.TryCreate(target,UriKind.Absolute,out var u)&&u.Scheme=="https"&&u.UserInfo.Length==0&&u.HostNameType==UriHostNameType.Dns&&!u.IsLoopback&&u.Host.Contains('.')&&u.IsDefaultPort)return u.AbsoluteUri;
        return null;
    }
    private string? WebsiteIntent(string text){
        var t=NormalizeWake(text);
        var explicitSite=Regex.IsMatch(t,@"\b(site|pagina|navegador|website)\b");
        if(!Regex.IsMatch(t,@"\b(abr[ae]|abrir|entr[ae]|entrar|acess[ae]|acessar|navegar|va para|ir para)\b"))return null;
        if(Regex.IsMatch(t,@"\b(nao abra|nao abrir|nao acesse|nao entre)\b"))return null;
        if(!explicitSite&&!Regex.IsMatch(t,@"\b(google|youtube|chat ?gpt|war thunder live|warthunder live|github|wikipedia|bing)\b"))return null;
        var urls=Regex.Matches(text,@"https://[^\s,]+",RegexOptions.IgnoreCase).Select(m=>m.Value.TrimEnd('.','?','!')).Distinct().ToArray();
        if(urls.Length==1)return ResolveWebsite(urls[0])??"";
        if(urls.Length>1)return "";
        var matches=KnownSites.Where(p=>Regex.IsMatch(t,@"(?<!\w)"+Regex.Escape(p.Key)+@"(?!\w)")).Select(p=>p.Value).Distinct().ToArray();
        if(matches.Length==1)return matches[0];
        if(matches.Length>1)return "";
        var domain=Regex.Match(text,@"\b(?:[a-zA-Z0-9-]+\.)+[a-zA-Z]{2,}(?:/[^\s,]*)?");
        return domain.Success?ResolveWebsite(domain.Value)??"":"";
    }
    private string OpenWebsiteConfirmed(string url){
        if(string.IsNullOrEmpty(url))return "Qual site você quer abrir? Diga o nome ou endereço HTTPS. Se houver dois nomes, escolha um.";
        if(!JarvisAllowed)return "Ative as automações locais em Nova JARVIS para abrir o navegador.";
        var safe=ResolveWebsite(url);if(safe==null)return "Endereço HTTPS não reconhecido.";
        if(MessageBox.Show(this,"Abrir no navegador padrão?\n"+safe,"Nova • navegador",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return "Abertura cancelada.";
        if(!JarvisAllowed)return "Automação interrompida.";
        try{Process.Start(new ProcessStartInfo(safe){UseShellExecute=true});return "Solicitei a abertura de "+safe+" no navegador padrão.";}catch{return "O Windows não conseguiu abrir o navegador.";}
    }
    private string? WebSearchIntent(string text){
        var t=CleanCommand(text);
        var m=Regex.Match(t,@"\b(?:pesquis[ae]|pesquisar|procur[ae]|procurar|busqu[ae]|buscar|encontre|consulte)\s+(?:para mim\s+)?(?:na internet\s+|na web\s+|no google\s+)?(?:sobre\s+)?(.+)$",RegexOptions.IgnoreCase);
        if(!m.Success)return null;
        var q=Regex.Replace(m.Groups[1].Value,@"\s+(?:na internet|na web|no google|pra mim|para mim|por favor)[,.!? ]*$","",RegexOptions.IgnoreCase).Trim();
        return q.Length==0?null:q;
    }
}