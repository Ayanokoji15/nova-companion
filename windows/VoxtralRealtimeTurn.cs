using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
namespace NovaCompanion;
// One authenticated, bounded WebSocket per microphone turn. Never reconnects or falls back to another API.
internal sealed class VoxtralRealtimeTurn:IDisposable {
    private readonly CancellationTokenSource stop=new(TimeSpan.FromSeconds(150));
    private readonly Channel<byte[]> frames=Channel.CreateBounded<byte[]>(new BoundedChannelOptions(80){SingleReader=true,SingleWriter=false,FullMode=BoundedChannelFullMode.Wait});
    private readonly Task<string> worker;
    private string partial="";
    private string failure="";
    private string stage="Conectando à Mistral";
    internal string Failure=>Volatile.Read(ref failure);
    internal string Stage=>Volatile.Read(ref stage);
    private int disposed;
    internal string Partial=>Volatile.Read(ref partial);
    internal bool Failed=>worker.IsFaulted||worker.IsCanceled||stop.IsCancellationRequested;
    internal VoxtralRealtimeTurn(string key,string language){
        worker=Task.Run(()=>Run(key,language));
        _=worker.ContinueWith(t=>{_ = t.Exception;},CancellationToken.None,TaskContinuationOptions.OnlyOnFaulted|TaskContinuationOptions.ExecuteSynchronously,TaskScheduler.Default);
    }
    internal void Append(byte[] buffer,int count){
        if(stop.IsCancellationRequested||Volatile.Read(ref disposed)!=0||count<=0||count>64000||count>buffer.Length||count%2!=0)return;
        var copy=buffer.AsSpan(0,count).ToArray();
        if(!frames.Writer.TryWrite(copy)){Array.Clear(copy);Volatile.Write(ref failure,"Fila de áudio cheia; conexão lenta ou indisponível.");Cancel();}
    }
    internal void Cancel(){try{stop.Cancel();}catch(ObjectDisposedException){}frames.Writer.TryComplete();}
    internal async Task<string> Complete(CancellationToken token){frames.Writer.TryComplete();using var registration=token.Register(Cancel);return await worker.WaitAsync(token);}
    private async Task<string> Run(string key,string language){
        var token=stop.Token;using var ws=new ClientWebSocket();
        ws.Options.SetRequestHeader("Authorization","Bearer "+key);
        ws.Options.SetRequestHeader("User-Agent","NovaCompanion/"+(System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3)??"1.0"));
        ws.Options.KeepAliveInterval=TimeSpan.FromSeconds(15);
        try{
            using(var handshake=CancellationTokenSource.CreateLinkedTokenSource(token)){
                handshake.CancelAfter(TimeSpan.FromSeconds(12));
                await ws.ConnectAsync(new Uri(VoxtralRules.RealtimeEndpoint),handshake.Token);
                Volatile.Write(ref stage,"Aguardando sessão Mistral");await Expect(ws,"session.created",handshake.Token);
                var settings=new Dictionary<string,object>{{"audio_format",new{encoding="pcm_s16le",sample_rate=VoxtralRules.RealtimeRate}},{"target_streaming_delay_ms",VoxtralRules.RealtimeDelay}};
                var lang=language.Split('-')[0].ToLowerInvariant();if(lang.Length==2&&lang.All(char.IsAsciiLetter))settings["language"]=lang;
                await Send(ws,new{type="session.update",session=settings},handshake.Token);
                await Expect(ws,"session.updated",handshake.Token);
                Volatile.Write(ref stage,"Transcrição ao vivo ativa");
            }
            var send=SendAudio(ws,token);var receive=ReadTranscript(ws,token);
            // If either side fails, cancel the other immediately instead of waiting on a blocked stream.
            var first=await Task.WhenAny(send,receive);
            if(first.IsFaulted||first.IsCanceled){stop.Cancel();}
            try{await Task.WhenAll(send,receive);}catch{stop.Cancel();throw;}
            token.ThrowIfCancellationRequested();
            return await receive;
        }catch(Exception ex){
            if(string.IsNullOrEmpty(Failure))Volatile.Write(ref failure,ex is WebSocketException?DescribeWebSocketFailure(ex):ex is OperationCanceledException?"Sessão cancelada ou tempo limite em "+Stage+".":ex is InvalidOperationException?"Falha interna ao iniciar a transcrição. Tente novamente.":"Falha no protocolo de transcrição.");throw;
        }finally{
            frames.Writer.TryComplete();while(frames.Reader.TryRead(out var frame))Array.Clear(frame);
            ws.Abort();
        }
    }
    private static string DescribeWebSocketFailure(Exception ex){
        var detail=new string(ex.Message.Where(c=>!char.IsControl(c)).ToArray());
        var status="";for(int i=0;i<detail.Length-2;i++){if(char.IsDigit(detail[i])&&char.IsDigit(detail[i+1])&&char.IsDigit(detail[i+2])){status=detail.Substring(i,3);break;}}
        var hint=status switch{"401"=>"A chave foi recusada. Confira a chave Nova Voice.","403"=>"A conta não tem acesso ao Voxtral. Confira o plano e a autorização.","404"=>"Endpoint ou modelo não encontrado. Pode ter mudado na Mistral.","429"=>"Limite de uso da Mistral atingido. Tente mais tarde.",_=>"Confira a chave, o acesso ao modelo e a rede."};
        return "Conexão WebSocket recusada ou interrompida"+(status.Length==3?" (HTTP "+status+")":"")+". "+hint;
    }
    private async Task SendAudio(ClientWebSocket ws,CancellationToken token){
        await foreach(var frame in frames.Reader.ReadAllAsync(token)){
            try{await Send(ws,new{type="input_audio.append",audio=Convert.ToBase64String(frame)},token);}
            finally{Array.Clear(frame);}
        }
        token.ThrowIfCancellationRequested();await Send(ws,new{type="input_audio.end"},token);
    }
    private async Task<string> ReadTranscript(ClientWebSocket ws,CancellationToken token){
        var text=new StringBuilder();
        for(int i=0;i<4000;i++){
            using var ev=await Receive(ws,token);var root=ev.RootElement;
            var kind=EventType(root);
            if(kind=="transcription.text.delta"){
                var delta=root.GetProperty("text").GetString()??"";
                if(text.Length+delta.Length>32000)throw new InvalidOperationException("Transcrição excedeu limite.");
                text.Append(delta);Volatile.Write(ref partial,text.ToString());
            }else if(kind=="transcription.done"){
                var final=root.GetProperty("text").GetString()??"";
                if(final.Length>32000)throw new InvalidOperationException("Transcrição excedeu limite.");
                return final;
            }
        }
        throw new InvalidOperationException("Excesso de eventos Voxtral.");
    }
    private static string EventType(JsonElement root){
        string kind=root.GetProperty("type").GetString()??"";
        if(kind=="error"){
            var code=root.TryGetProperty("error",out var e)&&e.ValueKind==JsonValueKind.Object&&e.TryGetProperty("code",out var c)?c.ToString():"";
            if(code.Length>60||!code.All(ch=>char.IsAsciiLetterOrDigit(ch)||ch is '_' or '-'))code="";
            throw new InvalidOperationException("Voxtral rejeitou a sessão"+(code.Length==0?".":" ("+code+").")+" Confira a chave e o acesso ao modelo.");
        }
        return kind;
    }
    private static async Task Expect(ClientWebSocket ws,string expected,CancellationToken token){
        for(int i=0;i<16;i++){using var ev=await Receive(ws,token);if(EventType(ev.RootElement)==expected)return;}throw new InvalidOperationException("Negociação Voxtral não confirmou "+expected+".");
    }
    private static async Task Send(ClientWebSocket ws,object value,CancellationToken token){
        byte[] data=JsonSerializer.SerializeToUtf8Bytes(value);
        try{await ws.SendAsync(data.AsMemory(),WebSocketMessageType.Text,true,token);}finally{Array.Clear(data);}
    }
    private static async Task<JsonDocument> Receive(ClientWebSocket ws,CancellationToken token){
        using var stream=new System.IO.MemoryStream();var bytes=new byte[8192];
        while(true){
            var read=await ws.ReceiveAsync(bytes.AsMemory(),token);
            if(read.MessageType!=WebSocketMessageType.Text)throw new InvalidOperationException("Conexão Voxtral encerrada ou mensagem inválida.");
            if(stream.Length+read.Count>1_000_000)throw new InvalidOperationException("Resposta Voxtral acima do limite.");
            stream.Write(bytes,0,read.Count);
            if(read.EndOfMessage)return JsonDocument.Parse(stream.ToArray(),new JsonDocumentOptions{MaxDepth=32});
        }
    }
    public void Dispose(){
        if(Interlocked.Exchange(ref disposed,1)!=0)return;
        Cancel();
        _=worker.ContinueWith(_=>stop.Dispose(),CancellationToken.None,TaskContinuationOptions.ExecuteSynchronously,TaskScheduler.Default);
    }
}
