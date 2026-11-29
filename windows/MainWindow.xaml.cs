using System.Windows;
using System.Windows.Input;
using System.Speech.Synthesis;
using System.Speech.Recognition;
using System.Windows.Documents;
using System.Security.Cryptography;
using System.Text;
using System.Diagnostics;
using System.Globalization;
namespace NovaCompanion;
public partial class MainWindow : Window
{
    private SpeechSynthesizer? speech;
    private bool busy;
    private SpeechRecognitionEngine? recognizer;
    private bool listening;
    private readonly System.Windows.Threading.DispatcherTimer mouthTimer=new(){Interval=TimeSpan.FromMilliseconds(150)};
    private static readonly string KeyPath=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NovaCompanion","groq.dpapi");
    private bool closed;
    private record Message(string role,string content);
    private readonly List<Message> messages = new();
    private static readonly string HistoryPath=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NovaCompanion","history-v03.json");
    private static readonly System.Net.Http.HttpClient http = new(){Timeout=TimeSpan.FromSeconds(25)};
    public MainWindow()
    {
        InitializeComponent();
        try { speech = new SpeechSynthesizer();foreach(var v in speech.GetInstalledVoices().Where(v=>v.Enabled))VoiceChoice.Items.Add(v.VoiceInfo.Name);VoiceChoice.SelectedItem=speech.Voice.Name;speech.SpeakStarted+=(_,_)=>Dispatcher.BeginInvoke(new Action(()=>{if(!closed)mouthTimer.Start();}));speech.SpeakCompleted+=(_,_)=>Dispatcher.BeginInvoke(new Action(()=>{mouthTimer.Stop();Mouth.Visibility=Visibility.Collapsed;})); } catch { }
        mouthTimer.Tick+=(_,_)=>Mouth.Visibility=Mouth.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible;
        try{if(System.IO.File.Exists(KeyPath))ApiKey.Password=Encoding.UTF8.GetString(ProtectedData.Unprotect(System.IO.File.ReadAllBytes(KeyPath),null,DataProtectionScope.CurrentUser));}catch{Status.Text="Chave salva indisponível";}
        Add("Nova", "Olá! Sou a Nova. Digite ajuda para conhecer meus comandos.");
        if(System.IO.File.Exists(HistoryPath)&&MessageBox.Show("Restaurar histórico local salvo?","Nova",MessageBoxButton.YesNo)==MessageBoxResult.Yes){try{var loaded=System.Text.Json.JsonSerializer.Deserialize<List<Message>>(System.IO.File.ReadAllText(HistoryPath));if(loaded!=null){messages.AddRange(loaded.Where(m=>m.role is "user" or "assistant").TakeLast(100));foreach(var m in messages)Add(m.role=="user"?"Você":"Nova",m.content);Memory.IsChecked=true;}}catch{Status.Text="Histórico indisponível";}}
    }
    private void Add(string name,string text){
        var p=new Paragraph{Margin=new Thickness(0,0,0,14)};p.Inlines.Add(new Bold(new Run(name+": ")));
        foreach(var part in System.Text.RegularExpressions.Regex.Split(text,@"(\*\*[^*\r\n]+\*\*)")){if(part.StartsWith("**")&&part.EndsWith("**")&&part.Length>4)p.Inlines.Add(new Bold(new Run(part[2..^2])));else p.Inlines.Add(new Run(part));}
        Chat.Document.Blocks.Add(p);Chat.ScrollToEnd();
    }
    private void StoreKey(object sender,RoutedEventArgs e){try{if(string.IsNullOrWhiteSpace(ApiKey.Password))return;System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(KeyPath)!);System.IO.File.WriteAllBytes(KeyPath,ProtectedData.Protect(Encoding.UTF8.GetBytes(ApiKey.Password.Trim()),null,DataProtectionScope.CurrentUser));Status.Text="Chave protegida no Windows";}catch{Status.Text="Não foi possível guardar a chave";}}
    private void ForgetKey(object sender,RoutedEventArgs e){ApiKey.Clear();try{System.IO.File.Delete(KeyPath);Status.Text="Chave removida";}catch{Status.Text="Não foi possível excluir a chave salva";}}
    private void FloatChanged(object sender,RoutedEventArgs e){Topmost=FloatMode?.IsChecked==true;}
    private void Listen(object sender,RoutedEventArgs e){
        if(busy)return;
        try{
            if(listening){recognizer?.RecognizeAsyncCancel();return;}
            if(recognizer==null){var info=SpeechRecognitionEngine.InstalledRecognizers().FirstOrDefault(x=>x.Culture.Name=="pt-BR")??SpeechRecognitionEngine.InstalledRecognizers().FirstOrDefault(x=>x.Culture.TwoLetterISOLanguageName=="pt");if(info==null){Status.Text="Reconhecimento português não instalado no Windows";return;}
            recognizer=new SpeechRecognitionEngine(info);recognizer.LoadGrammar(new DictationGrammar());recognizer.SetInputToDefaultAudioDevice();
            recognizer.SpeechRecognized+=(_,ev)=>Dispatcher.BeginInvoke(new Action(()=>{if(!closed&&ev.Result.Confidence>=0.45)Input.Text=ev.Result.Text;}));
            recognizer.RecognizeCompleted+=(_,_)=>Dispatcher.BeginInvoke(new Action(()=>{listening=false;Mic.Content="Microfone";if(!closed)Status.Text="Revise a transcrição e envie";}));}
            speech?.SpeakAsyncCancelAll();listening=true;Mic.Content="Parar";Status.Text="Ouvindo...";recognizer.RecognizeAsync(RecognizeMode.Single);
        }catch{listening=false;Mic.Content="Microfone";Status.Text="Microfone ou reconhecimento indisponível";}
    }
    private void SaveMemory(){if(Memory.IsChecked!=true)return;try{System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(HistoryPath)!);System.IO.File.WriteAllText(HistoryPath,System.Text.Json.JsonSerializer.Serialize(messages.TakeLast(100)));}catch{Status.Text="Não foi possível salvar o histórico";}}
    private void ClearMemory(object sender,RoutedEventArgs e){if(busy)return;if(MessageBox.Show("Apagar conversa e histórico salvo?","Nova",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;messages.Clear();Chat.Document.Blocks.Clear();try{System.IO.File.Delete(HistoryPath);}catch{Status.Text="Não foi possível apagar o arquivo";return;}Status.Text="Memória apagada";}
    private void Send(object sender,RoutedEventArgs e)=>Submit();
    private void InputKey(object sender,KeyEventArgs e){if(e.Key==Key.Enter){e.Handled=true;Submit();}}
    private async void Submit(){var text=Input.Text.Trim();if(text.Length==0||busy)return;busy=true;Input.Clear();Add("Você",text);messages.Add(new("user",text));try{var answer=Respond(text);if(answer.StartsWith("Comando não reconhecido")&&Online.IsChecked==true&&!string.IsNullOrWhiteSpace(ApiKey.Password)){Status.Text="Consultando IA...";try{answer=await AskOnline(ApiKey.Password);if(closed)return;Status.Text="Online";}catch{Status.Text="Offline • IA indisponível";}}else Status.Text="Offline • comando local";if(closed)return;Add("Nova",answer);messages.Add(new("assistant",answer));if(messages.Count>100)messages.RemoveRange(0,messages.Count-100);SaveMemory();if(Voice.IsChecked==true)try{speech?.SpeakAsyncCancelAll();if(speech!=null){if(VoiceChoice.SelectedItem is string voiceName)speech.SelectVoice(voiceName);speech.Rate=(int)VoiceRate.Value;speech.Volume=(int)VoiceVolume.Value;speech.SpeakAsync(answer.Replace("**",""));}}catch{Add("Sistema","Voz indisponível neste dispositivo.");}}finally{busy=false;}}
    private async Task<string> AskOnline(string key){
        using var req=new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Post,"https://api.groq.com/openai/v1/chat/completions");
        req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",key.Trim());
        req.Content=System.Net.Http.Json.JsonContent.Create(new {model="openai/gpt-oss-120b",messages=new[]{new Message("system","Você é Nova. Estilo: "+(Personality.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content+". Responda em português. Data e horário local do dispositivo: "+DateTimeOffset.Now.ToString("O")+". Não alegue executar ações no dispositivo.")}.Concat(messages.TakeLast(12)).ToArray(),max_completion_tokens=1024});
        using var response=await http.SendAsync(req);response.EnsureSuccessStatusCode();
        using var json=System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()??"Sem resposta.";
    }
    private static string Respond(string text)
    {
        var cmd=text.Trim().ToLowerInvariant().TrimEnd('?','!','.');
        if(cmd is "oi" or "ola" or "olá" or "bom dia" or "boa noite" or "boa tarde")return "Olá! Que bom conversar com você. Como posso ajudar?";
        if(cmd is "tudo bem" or "como vai")return "Estou pronta para ajudar! E você?";
        if(cmd=="ajuda")return "Comandos: hora, data, calc 2+3, abrir calculadora, abrir bloco de notas.";
        if(cmd is "hora" or "que horas são" or "que hora é" or "qual é a hora" or "horário")return "Agora são "+DateTime.Now.ToString("HH:mm");
        if(cmd is "data" or "que dia é hoje" or "que dia é esse" or "qual é a data" or "que dia é")return "Hoje é "+DateTime.Now.ToString("dd/MM/yyyy");
        if(cmd.StartsWith("calc "))return Calculate(cmd[5..]);
        if(cmd is "abrir calculadora" or "abrir bloco de notas"){try{Process.Start(new ProcessStartInfo(cmd=="abrir calculadora"?"calc.exe":"notepad.exe"){UseShellExecute=true});return "Aplicativo aberto.";}catch{return "Não consegui abrir o aplicativo.";}}
        return "Comando não reconhecido no modo offline. Digite ajuda.";
    }
    private static string Calculate(string s)
    {
        var m=System.Text.RegularExpressions.Regex.Match(s,@"^\s*(-?\d+(?:[.,]\d+)?)\s*([+\-*/])\s*(-?\d+(?:[.,]\d+)?)\s*$");
        if(!m.Success)return "Use dois números e um operador, por exemplo calc 5*3.";
        if(!double.TryParse(m.Groups[1].Value.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out var a)||!double.TryParse(m.Groups[3].Value.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out var b))return "Número inválido.";
        if(m.Groups[2].Value=="/"&&b==0)return "Não é possível dividir por zero.";
        double r=m.Groups[2].Value switch {"+"=>a+b,"-"=>a-b,"*"=>a*b,_=>a/b};return double.IsFinite(r)?r.ToString(CultureInfo.GetCultureInfo("pt-BR")):"Resultado fora do limite.";
    }
    protected override void OnClosed(EventArgs e){closed=true;mouthTimer.Stop();recognizer?.Dispose();speech?.Dispose();base.OnClosed(e);}
}