using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using NAudio.Wave;

namespace NovaCompanion;

public partial class MainWindow : Window
{
    private sealed record Preferences(string Microphone,string Output,int Mode);
    private static readonly string Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NovaVoice");
    private static readonly string Archive = Path.Combine(Data,"history.dpapi");
    private static readonly string Settings = Path.Combine(Data,"settings.json");
    private static readonly string Pack = Path.Combine(AppContext.BaseDirectory,"voice-pack");
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect=false, UseProxy=false, UseCookies=false })
        { Timeout=TimeSpan.FromSeconds(55), MaxResponseContentBufferSize=2_000_000 };
    private List<Message> messages = new();
    private ConversationListener? input;
    private CancellationTokenSource? response;
    private int session;
    private bool active, archiveError;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += StartAvatar;
        StateChanged += (_, _) => SendAvatarState();
        Mic.Items.Add("Padrão do Windows");
        Speaker.Items.Add("Padrão do Windows");
        try
        {
            for(int i=0;i<WaveInEvent.DeviceCount;i++) Mic.Items.Add(WaveInEvent.GetCapabilities(i).ProductName+" ["+(i+1)+"]");
            for(int i=0;i<WaveOut.DeviceCount;i++) Speaker.Items.Add(WaveOut.GetCapabilities(i).ProductName+" ["+(i+1)+"]");
        }
        catch { Status.Text="Confira os dispositivos de áudio."; }
        Mic.SelectedIndex=Speaker.SelectedIndex=0;
        try
        {
            if(File.Exists(Settings) && JsonSerializer.Deserialize<Preferences>(File.ReadAllText(Settings)) is { } saved)
            {
                if(Mic.Items.Contains(saved.Microphone)) Mic.SelectedItem=saved.Microphone;
                if(Speaker.Items.Contains(saved.Output)) Speaker.SelectedItem=saved.Output;
                Mode.SelectedIndex=saved.Mode==1 ? 1 : 0;
            }
        }
        catch { Status.Text="Usando os dispositivos padrão."; }
        try
        {
            if(File.Exists(Archive))
                messages=NovaProtectedStorage.ReadJson<List<Message>>(Archive,NovaSecurityRules.HistoryLimit)
                    ?.Where(m=>m?.role is "user" or "assistant" && m.content!=null).TakeLast(100).ToList() ?? throw new InvalidDataException();
        }
        catch { archiveError=true; Status.Text="Histórico indisponível. Cópia original preservada."; }
        RefreshHistory();
        ShowMode();
    }

    private void ChangeMode(object sender,SelectionChangedEventArgs args)
    {
        if(KeyBox!=null) ShowMode();
    }

    private void ShowMode()
    {
        KeyBox.Visibility=Mode.SelectedIndex==2 ? Visibility.Visible : Visibility.Collapsed;
        ModeHint.Text=Mode.SelectedIndex switch {
            1=>"Usa o primeiro modelo local instalado no Ollama. A voz fica no PC.",
            2=>"Informe sua chave Groq para esta sessão. As últimas 12 mensagens vão à API. Aplicam-se as cotas da conta.",
            _=>"Sem chave ou internet. Saudações, nome, hora e data. Para respostas abertas, escolha Ollama ou Groq."
        };
    }

    private void SaveSettings()
    {
        try { NovaPreferenceFile.WriteAllText(Settings,JsonSerializer.Serialize(new Preferences(
            (string)Mic.SelectedItem,(string)Speaker.SelectedItem,Mode.SelectedIndex))); }
        catch { Status.Text="Falha ao salvar preferências de áudio."; }
    }

    private void UpdateLayoutForOptions(object sender, RoutedEventArgs e)
    {
        OptionsRow.Height = Options.IsExpanded ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
        HelpText.Visibility = Options.IsExpanded ? Visibility.Collapsed : Visibility.Visible;
        RefreshHistory();
    }

    private void RefreshHistory()
    {
        bool show = messages.Count > 0 && !Options.IsExpanded;
        History.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        HistoryRow.Height = show ? new GridLength(2, GridUnitType.Star) : GridLength.Auto;
        Transcript.Text=string.Join("\n\n",messages.Select(m=>(m.role=="user"?"Você   ":"Nova   ")+m.content));
        History.ScrollToEnd();
    }

    private void Erase(object sender,RoutedEventArgs e)
    {
        if(active || MessageBox.Show(this,"Apagar o histórico desta edição?","NOVA Voice",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
        try { File.Delete(Archive); messages.Clear(); archiveError=false; RefreshHistory(); }
        catch { Status.Text="Falha ao apagar o histórico."; }
    }

    private async void Toggle(object sender,RoutedEventArgs e)
    {
        if(active){End();return;}
        if(Mode.SelectedIndex==2 && string.IsNullOrWhiteSpace(KeyBox.Password)){Status.Text="Informe sua chave Groq.";return;}
        var current=++session;
        active=true;
        SaveSettings();
        Options.IsExpanded=false;
        Options.IsEnabled=false;
        ToggleSession.Content="Encerrar conversa";
        Status.Text="Preparando o microfone…";
        var device=Mic.SelectedIndex-1;
        try
        {
            var listener=await Task.Run(()=>new ConversationListener(Path.Combine(Pack,"vosk-model-small-pt-0.3"),device));
            if(session!=current){listener.Dispose();return;}
            input=listener;
            void Dispatch(Action action)=>Dispatcher.InvokeAsync(()=>{if(current==session)action();});
            listener.Interrupt+=()=>Dispatch(CancelResponse);
            listener.Phrase+=text=>Dispatch(()=>Respond(text));
            listener.Disconnected+=()=>Dispatch(()=>{End();Status.Text="Microfone desconectado.";});
            listener.Start();
            Listening();
        }
        catch { if(current==session){End();Status.Text="Confira o microfone e o pacote de voz."; } }
    }

    private void Listening()
    {
        SetAvatarMood("listening");
        StopReply.IsEnabled=false;
        Status.Text=archiveError?"Ouvindo • histórico indisponível":"Ouvindo…";
    }

    private void CancelResponse()
    {
        response?.Cancel();
        response=null;
        input?.EndPlayback();
        if(active) Listening();
    }

    private void Interrupt(object sender,RoutedEventArgs e)=>CancelResponse();

    private void End()
    {
        session++;
        active=false;
        CancelResponse();
        input?.Dispose();
        input=null;
        SetAvatarMood("idle");
        ToggleSession.Content="Iniciar conversa";
        StopReply.IsEnabled=false;
        Options.IsEnabled=true;
        Status.Text="Conversa encerrada";
    }

    private async void Respond(string text)
    {
        if(text is "encerrar voz" or "parar conversa"){End();return;}
        CancelResponse();
        using var job=new CancellationTokenSource(TimeSpan.FromMinutes(2));
        response=job;
        StopReply.IsEnabled=true;
        SetAvatarMood("thinking");
        Status.Text="Pensando…";
        string? error=null;
        try
        {
            var answer=await Answer(text,job.Token);
            job.Token.ThrowIfCancellationRequested();
            messages.Add(new("user",text));
            messages.Add(new("assistant",answer));
            if(messages.Count>100) messages.RemoveRange(0,messages.Count-100);
            RefreshHistory();
            if(!archiveError)
            {
                try { NovaProtectedStorage.WriteJson(Archive,messages,NovaSecurityRules.HistoryLimit); }
                catch { archiveError=true; }
            }
            var speech=ConversationCore.Speech(answer);
            if(speech.Length==0)return;
            input!.BeginPlayback(speech);
            Status.Text="Preparando a voz…";
            await PiperPlayback.PlayAsync(speech,Pack,0,0,Speaker.SelectedIndex-1,1,
                level=>OnSpeechLevel(job,level),(_,_)=>{SetAvatarMood("speaking");Status.Text="Falando…";},job.Token);
        }
        catch(OperationCanceledException){error="Tempo limite atingido.";}
        catch(HttpRequestException){error="Confira o modelo local ou a chave e a cota da API.";}
        catch(Exception){error="Falha na resposta. Confira o modelo, a voz e a saída de áudio.";}
        finally
        {
            if(response==job)
            {
                input?.EndPlayback();
                response=null;
                Listening();
                if(error!=null) Status.Text=error+" Continuo ouvindo.";
            }
        }
    }

    private async Task<string> Answer(string text,CancellationToken token)
    {
        var basic=ConversationCore.BasicReply(text,messages,"Nova");
        if(basic!=null)return basic;
        if(Mode.SelectedIndex==0) return ConversationCore.Normalize(text) switch
        {
            "oi" or "ola" or "bom dia" or "boa tarde" or "boa noite"=>NovaInteractionRules.Greeting("pt"),
            _=>"Estou no modo básico. Para conversar sobre esse assunto, escolha um modelo local ou configure sua chave."
        };
        var local=Mode.SelectedIndex==1;
        var provider=AiRoutingPolicy.Providers[(int)(local?AiProviderId.Ollama:AiProviderId.Groq20B)];
        var model=provider.DefaultModel;
        if(local)
        {
            using var models=await Client.GetFromJsonAsync<JsonDocument>("http://127.0.0.1:11434/api/tags",token);
            model=models!.RootElement.GetProperty("models").EnumerateArray()
                .Where(m=>!m.TryGetProperty("remote_host",out _) && !m.TryGetProperty("remote_model",out _))
                .Select(m=>m.GetProperty("name").GetString()!)
                .First(name=>!name.Contains("cloud",StringComparison.OrdinalIgnoreCase));
        }
        var context=new List<Message>{new("system","Você é Nova. Converse em português com frases breves e naturais. Não use Markdown. Você só conversa por voz.")};
        context.AddRange(messages.TakeLast(11));
        context.Add(new("user",text));
        using var request=new HttpRequestMessage(HttpMethod.Post,provider.Endpoint);
        if(!local) request.Headers.Authorization=new("Bearer",KeyBox.Password.Trim());
        request.Content=JsonContent.Create(new { model,messages=context,stream=false });
        using var result=await Client.SendAsync(request,token);
        result.EnsureSuccessStatusCode();
        using var body=JsonDocument.Parse(await result.Content.ReadAsStringAsync(token));
        var msg=local?body.RootElement:body.RootElement.GetProperty("choices")[0];
        var reply=msg.GetProperty("message").GetProperty("content").GetString();
        if(string.IsNullOrWhiteSpace(reply))throw new InvalidDataException();
        return reply;
    }

    protected override void OnClosed(EventArgs e)
    {
        DisposeAvatar();
        End();
        SaveSettings();
        base.OnClosed(e);
    }
}
