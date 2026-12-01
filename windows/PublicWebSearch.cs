using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
namespace NovaCompanion;
public partial class MainWindow {
    private CancellationTokenSource? activePublicSearch;
    private void CancelPublicSearch(){activePublicSearch?.Cancel();}
    private sealed record WebHit(string Title,string Snippet,string Url,string Source,string? Date=null);
    private sealed record WebBatch(string Provider,List<WebHit> Hits,string? Error=null);
    // Separate public-data client: no API credentials or user cookies are sent to search engines.
    private static readonly HttpClient publicSearchHttp=new(new HttpClientHandler{
        AllowAutoRedirect=false,UseCookies=false,AutomaticDecompression=System.Net.DecompressionMethods.All
    }){Timeout=TimeSpan.FromSeconds(13),MaxResponseContentBufferSize=1_500_000};
    private static string WebText(string? value,int limit){
        var s=System.Net.WebUtility.HtmlDecode(Regex.Replace(value??"",@"<[^>]+>"," "));
        s=Regex.Replace(s,@"\s+"," ").Trim();
        return s.Length<=limit?s:s[..limit]+"…";
    }
    private static string? WebLink(string? value){
        if(value==null||value.Length>1500||!Uri.TryCreate(value,UriKind.Absolute,out var u)||u.Scheme!="https"||u.UserInfo.Length!=0||u.IsLoopback||u.HostNameType!=UriHostNameType.Dns||!u.Host.Contains('.')||!u.IsDefaultPort)return null;
        return u.AbsoluteUri;
    }
    private static async Task<string> ReadPublic(string url,CancellationToken token){
        using var req=new HttpRequestMessage(HttpMethod.Get,url);
        req.Headers.UserAgent.ParseAdd("NovaCompanion/0.9.20 (educational desktop assistant)");
        using var res=await publicSearchHttp.SendAsync(req,HttpCompletionOption.ResponseContentRead,token);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadAsStringAsync(token);
    }
    private static string? PublishedDate(string? value)=>DateTimeOffset.TryParse(value,System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var dt)?dt.ToLocalTime().ToString("dd/MM/yyyy"):null;
    private static async Task<WebBatch> SearchRss(string provider,string url,int max,bool news,CancellationToken token){
        try{
            var raw=await ReadPublic(url,token);
            using var sr=new System.IO.StringReader(raw);
            using var reader=XmlReader.Create(sr,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=1_500_000});
            var doc=XDocument.Load(reader);
            if(doc.Root?.Name.LocalName!="rss")throw new InvalidOperationException();
            var items=doc.Descendants("item");
            if(news)items=items.OrderByDescending(i=>DateTimeOffset.TryParse((string?)i.Element("pubDate"),out var dt)?dt:DateTimeOffset.MinValue);
            var hits=new List<WebHit>();
            foreach(var item in items.Take(20)){
                var link=WebLink((string?)item.Element("link"));var title=WebText((string?)item.Element("title"),180);
                if(link==null||title.Length==0)continue;
                var source=news?WebText((string?)item.Element("source")??provider,100):new Uri(link).Host;
                hits.Add(new(title,news?"":WebText((string?)item.Element("description"),340),link,source,PublishedDate((string?)item.Element("pubDate"))));
                if(hits.Count>=max)break;
            }
            return new(provider,hits);
        }catch(Exception ex){return new(provider,new(),ex is OperationCanceledException?"tempo limite":ex is HttpRequestException httpError&&httpError.StatusCode.HasValue?"HTTP "+(int)httpError.StatusCode.Value:"indisponível");}
    }
    private static async Task<WebBatch> SearchWiki(string lang,string escaped,CancellationToken token){
        const string provider="Wikipedia";
        try{
            var raw=await ReadPublic("https://"+lang+".wikipedia.org/w/api.php?action=query&list=search&srlimit=4&format=json&srsearch="+escaped,token);
            using var json=JsonDocument.Parse(raw);
            var hits=new List<WebHit>();
            foreach(var item in json.RootElement.GetProperty("query").GetProperty("search").EnumerateArray()){
                hits.Add(new(WebText(item.GetProperty("title").GetString(),180),WebText(item.GetProperty("snippet").GetString(),340),"https://"+lang+".wikipedia.org/?curid="+item.GetProperty("pageid").GetInt64(),provider));
            }
            return new(provider,hits);
        }catch(Exception ex){return new(provider,new(),ex is OperationCanceledException?"tempo limite":"indisponível");}
    }
    private async Task<string> SearchPublic(string query){
        if(WebSearch.IsChecked!=true)return "Pesquisa externa desativada.";
        query=query.Trim();if(query.Length==0||query.Length>250)return "Informe um assunto de até 250 caracteres.";
        if(closed)return "Pesquisa interrompida.";
        Status.Text="Consultando fontes públicas em paralelo...";
        string lang=LanguageCode=="auto"?"pt":LanguageCode.Split('-')[0];
        if(!new[]{"pt","en","zh","ko","ja","es","fr","de","ru","it"}.Contains(lang))lang="en";
        var today=Regex.IsMatch(query,@"\b(hoje|today)\b",RegexOptions.IgnoreCase);var escaped=Uri.EscapeDataString(query);
        var newsOnly=Regex.IsMatch(query,@"\b(not[ií]cias|manchetes|news|atualiza[çc][õo]es recentes)\b",RegexOptions.IgnoreCase);
        using var userCancel=new CancellationTokenSource();
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(userCancel.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(14));
        CancelPublicSearch();activePublicSearch=userCancel;
        try{
        var tasks=new List<Task<WebBatch>>();
        tasks.Add(SearchRss(newsOnly?"Bing RSS • busca":"Bing RSS","https://www.bing.com/search?format=rss&q="+escaped+"&setlang="+lang,5,newsOnly,timeout.Token));
        if(!newsOnly){
            tasks.Add(SearchWiki(lang,escaped,timeout.Token));
        }
        var region=lang=="pt"?"BR":"US";var locale=lang=="pt"?"pt-BR":lang;
        tasks.Add(SearchRss("Google News","https://news.google.com/rss/search?q="+escaped+"&hl="+locale+"&gl="+region+"&ceid="+region+":"+lang,newsOnly?6:3,true,timeout.Token));
        if(newsOnly&&Regex.IsMatch(query,@"^\s*(?:(?:pesquise|busque|procure|quais s[aã]o|mostre|me mostre)\s+)?(?:as\s+)?(?:not[ií]cias|manchetes)(?:\s+(?:de\s+)?hoje|\s+atuais)?[?.!\s]*$",RegexOptions.IgnoreCase)){
            tasks.Add(SearchRss("Google News • manchetes","https://news.google.com/rss?hl="+locale+"&gl="+region+"&ceid="+region+":"+lang,6,true,timeout.Token));
            if(lang=="pt"){
                tasks.Add(SearchRss("Agência Brasil","https://agenciabrasil.ebc.com.br/rss/ultimasnoticias/feed.xml",6,true,timeout.Token));
                tasks.Add(SearchRss("G1","https://g1.globo.com/rss/g1/",6,true,timeout.Token));
                tasks.Add(SearchRss("BBC Brasil","https://feeds.bbci.co.uk/portuguese/rss.xml",6,true,timeout.Token));
            }else if(lang=="en")tasks.Add(SearchRss("BBC News","https://feeds.bbci.co.uk/news/rss.xml",6,true,timeout.Token));
        }
        var batches=await Task.WhenAll(tasks);
        if(closed||userCancel.IsCancellationRequested||WebSearch.IsChecked!=true)return "Pesquisa interrompida.";
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var eligible=batches.SelectMany(b=>b.Hits).Where(h=>!newsOnly||!today||h.Date==DateTime.Now.ToString("dd/MM/yyyy")).Where(h=>seen.Add(h.Url));var hits=(newsOnly?eligible.OrderByDescending(h=>DateTime.TryParseExact(h.Date,"dd/MM/yyyy",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var date)?date:DateTime.MinValue):eligible).Take(10).ToArray();
        var notes=string.Join("; ",batches.Select(b=>b.Provider+": "+(b.Error??(b.Hits.Count==0?"sem resultados":b.Hits.Count+" resultados"))));
        var browser=WebIntentRules.GoogleSearch(query);
        if(hits.Length==0)return (newsOnly&&today?"Não encontrei manchetes verificáveis publicadas hoje. ":"Não consegui obter resultados das fontes públicas. ")+notes+". Você pode continuar no Google:\n"+browser;
        var lines=hits.Select((h,i)=>"**"+(i+1)+". "+h.Title+"**\n"+(h.Snippet.Length>0?h.Snippet+"\n":"")+"Fonte: "+h.Source+(h.Date!=null?" · "+h.Date:"")+"\n"+h.Url);
        return "Encontrei "+hits.Length+" referências públicas. São trechos ou manchetes, não páginas completas.\n\n"+string.Join("\n\n",lines)+"\n\nFontes consultadas: "+notes+".\nPesquisa completa no navegador:\n"+browser;
        }finally{if(ReferenceEquals(activePublicSearch,userCancel))activePublicSearch=null;}
    }
}