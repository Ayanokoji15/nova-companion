using System.Windows;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Globalization;
namespace NovaCompanion;
public partial class MainWindow {
    private string AssistantName=>string.IsNullOrWhiteSpace(WakeName.Text)?"Nova":WakeName.Text.Trim();
    private string NamePath=>System.IO.Path.Combine(System.IO.Path.GetDirectoryName(PreferencesPath)!,"assistant-name.txt");
    private void LoadName(){try{if(System.IO.File.Exists(NamePath)){var n=System.IO.File.ReadAllText(NamePath).Trim();if(ValidName(n))WakeName.Text=n;}}catch{}}
    private static bool ValidName(string n)=>Regex.IsMatch(n,@"^[\p{L}\p{N}][\p{L}\p{N} -]{0,29}$");
    private void SaveName(){try{System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(NamePath)!);System.IO.File.WriteAllText(NamePath,ValidName(AssistantName)?AssistantName:"Nova");}catch{}}
    private string? LocalDialogue(string text){
        var t=CleanCommand(text);
        var rename=Regex.Match(t,@"^(?:(?:voc[eê] )?(?:pode|poderia) )?(?:mudar|alterar|trocar) (?:o |seu |o seu )?nome para (.+)$|^(?:seu nome (?:agora )?[ée]|vou te chamar de|chame-se) (.+)$",RegexOptions.IgnoreCase);
        if(rename.Success){var n=(rename.Groups[1].Success?rename.Groups[1].Value:rename.Groups[2].Value).Trim();if(!ValidName(n))return "Escolha um nome de até 30 caracteres, com letras, números, espaços ou hífen.";WakeName.Text=n;wakeWord=n;SaveName();return "Claro! Agora meu nome é "+n+". Também vou usar esse nome para ativação por voz.";}
        var cmd=t.ToLowerInvariant();
        return cmd switch{
            "qual é o seu nome" or "qual seu nome" or "qual é seu nome" or "como você se chama" or "quem é você" or "what is your name"=> "Meu nome é "+AssistantName+". Sou sua assistente virtual.",
            "obrigado" or "obrigada" or "valeu"=>"De nada! Estou aqui para ajudar.",
            "você está me ouvindo" or "está me ouvindo" or "está aí"=>"Sim, recebi sua mensagem.",
            "vamos conversar" or "vamos conversar um pouco"=>"Claro! Sobre o que você gostaria de conversar? No modo offline consigo responder a assuntos básicos.",
            "o que você sabe fazer" or "o que você pode fazer"=>"Posso executar comandos locais, consultar hora e data, fazer cálculos e, com internet autorizada, consultar clima e usar inteligência artificial.",
            _=>null};
    }
    private DateTimeOffset chatBlockedUntil=DateTimeOffset.MinValue;
    private string chatError="";
    private void RecordChatError(HttpResponseMessage res){
        int code=(int)res.StatusCode;
        chatError=code switch{401=>"Chave Groq inválida.",403=>"Acesso ao modelo negado.",429=>"Limite da Groq atingido.",400=>"Solicitação rejeitada pelo modelo (HTTP 400).",_=>"Groq indisponível (HTTP "+code+")."};
        if(code==429){var delay=res.Headers.RetryAfter?.Delta??(res.Headers.RetryAfter?.Date is DateTimeOffset dt?dt-DateTimeOffset.UtcNow:TimeSpan.FromMinutes(2));chatBlockedUntil=DateTimeOffset.UtcNow+(delay>TimeSpan.Zero?delay:TimeSpan.FromSeconds(60));}
    }
    private string ChatFailure()=>chatError+(chatBlockedUntil>DateTimeOffset.UtcNow?" Nova tentativa manual disponível após "+chatBlockedUntil.ToLocalTime().ToString("HH:mm:ss")+".":"")+" Os comandos locais continuam disponíveis.";
    private async void TestVisualModel(object sender,RoutedEventArgs e){if(busy||visionBusy)return;if(Online.IsChecked!=true||string.IsNullOrWhiteSpace(ApiKey.Password)){VisionState.Text="Ative IA online e informe a chave.";return;}busy=true;try{using var req=new HttpRequestMessage(HttpMethod.Get,"https://api.groq.com/openai/v1/models");req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",ApiKey.Password.Trim());using var res=await http.SendAsync(req);if(!res.IsSuccessStatusCode){VisionState.Text="Falha de diagnóstico: HTTP "+(int)res.StatusCode;return;}using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync());VisionState.Text=doc.RootElement.GetProperty("data").EnumerateArray().Any(x=>x.GetProperty("id").GetString()==VisionModel)?"Modelo visual listado. Isso não confirma cota ou análise de imagens.":"Modelo visual não listado nesta conta.";}catch{VisionState.Text="Diagnóstico indisponível.";}finally{busy=false;}}
    private string? WeatherPlace(string text){
        var m=Regex.Match(CleanCommand(text),@"^(?:quantos graus(?: est[áa]| faz| est[aã]o fazendo)?|qual (?:é )?a temperatura|temperatura|clima|previs[aã]o do tempo|como est[áa] o tempo)\s+(?:em|no|na|de)\s+(?:(?:cidade|munic[íi]pio) de\s+)?(.+?)(?:\s+hoje|\s+agora)?$",RegexOptions.IgnoreCase);
        return m.Success?m.Groups[1].Value.Trim():null;
    }
    private static readonly Dictionary<string,string> States=new(StringComparer.OrdinalIgnoreCase){{"AC","Acre"},{"AL","Alagoas"},{"AP","Amapá"},{"AM","Amazonas"},{"BA","Bahia"},{"CE","Ceará"},{"DF","Distrito Federal"},{"ES","Espírito Santo"},{"GO","Goiás"},{"MA","Maranhão"},{"MT","Mato Grosso"},{"MS","Mato Grosso do Sul"},{"MG","Minas Gerais"},{"PA","Pará"},{"PB","Paraíba"},{"PR","Paraná"},{"PE","Pernambuco"},{"PI","Piauí"},{"RJ","Rio de Janeiro"},{"RN","Rio Grande do Norte"},{"RS","Rio Grande do Sul"},{"RO","Rondônia"},{"RR","Roraima"},{"SC","Santa Catarina"},{"SP","São Paulo"},{"SE","Sergipe"},{"TO","Tocantins"}};
    private static (string city,string? state) ParseWeatherCity(string value){
        value=Regex.Replace(value.Trim(),@"^(?:em|no|na)\s+","",RegexOptions.IgnoreCase);
        var m=Regex.Match(value,@"^(.*?)\s*[, ]\s*([a-z]{2})$",RegexOptions.IgnoreCase);
        if(m.Success&&States.TryGetValue(m.Groups[2].Value,out var state))return (m.Groups[1].Value.Trim().TrimEnd(','),state);
        var parts=value.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
        return (parts[0],parts.Length>1?parts[1]:null);
    }
    private async Task<string> WeatherAnswer(string place){
        if(WebSearch.IsChecked!=true)return "Ative a pesquisa pública nas configurações.";
        if(place.Length>180)return "Informe até quatro cidades.";
        var pieces=Regex.Split(place,@"\s+e\s+|\s*;\s*",RegexOptions.IgnoreCase).Where(x=>!string.IsNullOrWhiteSpace(x)).ToArray();
        if(pieces.Length==0||pieces.Length>4)return "Informe de uma a quatro cidades.";
        var cities=pieces.Select(ParseWeatherCity).ToArray();
        var common=cities.Last().state;
        var answers=new List<string>();
        foreach(var city in cities){if(closed||WebSearch.IsChecked!=true)break;var state=city.state??common;answers.Add(await WeatherSingle(city.city+(state==null?"":", "+state))); }
        return string.Join("\n\n",answers);
    }
    private async Task<string> WeatherSingle(string place){
        if(WebSearch.IsChecked!=true)return "Ative a pesquisa pública nas configurações para consultar o clima. Não é necessário ativar a IA Groq.";
        if(place.Length>120)return "Informe apenas a cidade e o estado.";
        try{
            using var cts=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(20));
            var parts=place.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
            if(parts.Length==0)return "Informe a cidade.";
            using var geo=await http.GetAsync("https://geocoding-api.open-meteo.com/v1/search?count=20&language=pt&format=json&name="+Uri.EscapeDataString(parts[0]),cts.Token);geo.EnsureSuccessStatusCode();
            using var gd=JsonDocument.Parse(await geo.Content.ReadAsStringAsync(cts.Token));
            if(!gd.RootElement.TryGetProperty("results",out var results))return place+": cidade não encontrada. Informe cidade e estado.";
            string Field(JsonElement x,string k)=>x.TryGetProperty(k,out var v)?v.GetString()??"":"";
            string Norm(string x)=>string.Concat(x.Normalize(System.Text.NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)).ToLowerInvariant();
            var matches=results.EnumerateArray().Where(x=>Norm(Field(x,"name"))==Norm(parts[0])&&(parts.Length<2||Norm(Field(x,"admin1"))==Norm(parts[1])||Norm(Field(x,"country"))==Norm(parts[1])||(parts[1].Equals("SP",StringComparison.OrdinalIgnoreCase)&&Norm(Field(x,"admin1"))=="sao paulo"))).ToArray();
            if(matches.Length!=1)return place+": localização ambígua. Informe cidade e estado.";
            var city=matches[0];var lat=city.GetProperty("latitude").GetDouble().ToString(CultureInfo.InvariantCulture);var lon=city.GetProperty("longitude").GetDouble().ToString(CultureInfo.InvariantCulture);
            using var res=await http.GetAsync("https://api.open-meteo.com/v1/forecast?latitude="+lat+"&longitude="+lon+"&current=temperature_2m,apparent_temperature&daily=temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=1",cts.Token);res.EnsureSuccessStatusCode();
            using var d=JsonDocument.Parse(await res.Content.ReadAsStringAsync(cts.Token));var c=d.RootElement.GetProperty("current");var daily=d.RootElement.GetProperty("daily");var pt=CultureInfo.GetCultureInfo("pt-BR");string Temp(JsonElement v)=>v.GetDouble().ToString("F1",pt)+" °C";
            return Field(city,"name")+", "+Field(city,"admin1")+", "+Field(city,"country")+": temperatura "+Temp(c.GetProperty("temperature_2m"))+", sensação "+Temp(c.GetProperty("apparent_temperature"))+". Hoje: mínima "+Temp(daily.GetProperty("temperature_2m_min")[0])+", máxima "+Temp(daily.GetProperty("temperature_2m_max")[0])+". Horário local dos dados: "+Field(c,"time")+". Fonte: Open-Meteo (estimativa meteorológica), https://open-meteo.com/";
        }catch{return "Não consegui consultar a meteorologia agora. Nenhuma temperatura foi inventada.";}
    }
}