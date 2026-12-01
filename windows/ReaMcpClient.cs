using System.Diagnostics;
using System.Text;
using System.Text.Json;
using IO=System.IO;
namespace NovaCompanion;
internal sealed class ReaMcpClient:IDisposable {
    private readonly Process process;
    private readonly char[] readBuffer=new char[4096];
    private readonly StringBuilder pending=new();
    private int nextId;
    private readonly HashSet<string> discovered=new(StringComparer.Ordinal);
    internal ReaMcpClient(string node,string entry):this(node,new[]{entry,"mcp"},IO.Path.GetDirectoryName(entry)!){}
    internal ReaMcpClient(string executable,string[] args,string directory){
        var psi=new ProcessStartInfo(executable){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardInputEncoding=new UTF8Encoding(false),StandardOutputEncoding=Encoding.UTF8,WorkingDirectory=directory};
        foreach(var arg in args)psi.ArgumentList.Add(arg);
        // Keep only ordinary OS variables, not API keys or Node injection options.
        var allowed=new HashSet<string>(new[]{"PATH","SystemRoot","WINDIR","TEMP","TMP","USERPROFILE","APPDATA","LOCALAPPDATA","ProgramFiles","ProgramFiles(x86)","ProgramData","HOMEDRIVE","HOMEPATH","COMSPEC","PATHEXT","PROCESSOR_ARCHITECTURE","NUMBER_OF_PROCESSORS","USERNAME"},StringComparer.OrdinalIgnoreCase);
        foreach(var key in psi.Environment.Keys.ToArray())if(!allowed.Contains(key))psi.Environment.Remove(key);
        process=Process.Start(psi)??throw new InvalidOperationException("Não foi possível iniciar REA.");
        _=DrainError();
    }
    private async Task DrainError(){try{var buffer=new char[2048];while(await process.StandardError.ReadAsync(buffer.AsMemory())>0){}}catch{}}
    private async Task<string> Line(CancellationToken token){
        while(true){
            for(int i=0;i<pending.Length;i++)if(pending[i]=='\n'){string line=pending.ToString(0,i).TrimEnd('\r');pending.Remove(0,i+1);return line;}
            if(pending.Length>4_000_000)throw new InvalidOperationException("Resposta REA acima do limite.");
            int n=await process.StandardOutput.ReadAsync(readBuffer.AsMemory(),token);
            if(n==0)throw new InvalidOperationException("REA encerrou sem resposta. Confira Node e instalação.");
            pending.Append(readBuffer,0,n);
        }
    }
    private async Task Send(object body,CancellationToken token){
        await process.StandardInput.WriteLineAsync(JsonSerializer.Serialize(body).AsMemory(),token);
        await process.StandardInput.FlushAsync(token);
    }
    private async Task<JsonElement> Request(string method,object args,CancellationToken token){
        int id=++nextId;
        await Send(new{jsonrpc="2.0",id,method,@params=args},token);
        for(int i=0;i<256;i++){
            var line=await Line(token);if(string.IsNullOrWhiteSpace(line))continue;
            using var doc=JsonDocument.Parse(line,new JsonDocumentOptions{MaxDepth=96});var root=doc.RootElement;
            if(root.ValueKind!=JsonValueKind.Object||!root.TryGetProperty("jsonrpc",out var version)||version.GetString()!="2.0")throw new InvalidOperationException("Resposta MCP inválida.");
            if(root.TryGetProperty("method",out var incoming)){if(root.TryGetProperty("id",out var serverId)){if(incoming.GetString()=="ping")await Send(new{jsonrpc="2.0",id=serverId.Clone(),result=new{}},token);else await Send(new{jsonrpc="2.0",id=serverId.Clone(),error=new{code=-32601,message="Client capability not supported"}},token);}continue;}
            if(!root.TryGetProperty("id",out var responseId)||!responseId.TryGetInt32(out var n)||n!=id)continue;
            if(root.TryGetProperty("error",out _))throw new InvalidOperationException("REA retornou erro MCP em "+method+".");
            return root.GetProperty("result").Clone();
        }
        throw new InvalidOperationException("Excesso de mensagens MCP.");
    }
    internal async Task Initialize(CancellationToken token){
        var init=await Request("initialize",new{protocolVersion="2025-11-25",capabilities=new{},clientInfo=new{name="Nova MCP Hub",version="0.9.38"}},token);
        if(!init.TryGetProperty("protocolVersion",out var protocol)||!McpHubRules.SupportedProtocol(protocol.GetString()))throw new InvalidOperationException("Versão MCP incompatível.");
        await Send(new{jsonrpc="2.0",method="notifications/initialized"},token);
    }
    internal async Task<List<McpToolInfo>> Discover(CancellationToken token){
        discovered.Clear();var result=new List<McpToolInfo>();string? cursor=null;
        for(int i=0;i<8;i++){
            var list=await Request("tools/list",cursor==null?new Dictionary<string,string>():new Dictionary<string,string>{{"cursor",cursor}},token);
            if(!list.TryGetProperty("tools",out var tools)||tools.ValueKind!=JsonValueKind.Array)throw new InvalidOperationException("Lista de ferramentas inválida.");
            foreach(var tool in tools.EnumerateArray()){
                string name=tool.GetProperty("name").GetString()??"";
                if(name.Length==0||name.Length>200||!discovered.Add(name))continue;
                var description=tool.TryGetProperty("description",out var d)&&d.ValueKind==JsonValueKind.String?d.GetString()??"":"";
                string schema=tool.TryGetProperty("inputSchema",out var s)?s.GetRawText():"{}";
                if(schema.Length>40000)continue;
                result.Add(new(name,description.Length>3000?description[..3000]:description,schema));
                if(result.Count>=256)return result;
            }
            if(!list.TryGetProperty("nextCursor",out var next)||string.IsNullOrWhiteSpace(cursor=next.GetString()))break;
        }
        return result;
    }
    internal async Task<string> Invoke(string tool,JsonElement args,CancellationToken token){
        if(!discovered.Contains(tool)||args.ValueKind!=JsonValueKind.Object)throw new InvalidOperationException("Ferramenta não descoberta ou parâmetros inválidos.");
        using var registration=token.Register(Kill);
        var result=await Request("tools/call",new{name=tool,arguments=args},token);
        return JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true});
    }
    internal async Task<string> Analyze(string tool,string path,CancellationToken token){
        if(!ReaMcpRules.AllowedTool(tool))throw new InvalidOperationException("Ferramenta não autorizada.");
        using var registration=token.Register(Kill);
        var init=await Request("initialize",new{protocolVersion="2025-11-25",capabilities=new{},clientInfo=new{name="Nova Analyze",version="0.9.38"}},token);
        if(!init.TryGetProperty("protocolVersion",out var protocol)||protocol.GetString()!="2025-11-25")throw new InvalidOperationException("Versão MCP incompatível.");
        await Send(new{jsonrpc="2.0",method="notifications/initialized"},token);
        string? cursor=null;bool found=false;
        for(int i=0;i<8;i++){
            var list=await Request("tools/list",cursor==null?new Dictionary<string,string>():new Dictionary<string,string>{{"cursor",cursor}},token);
            if(ReaMcpRules.HasTool(list,tool)){found=true;break;}
            if(!list.TryGetProperty("nextCursor",out var next)||string.IsNullOrWhiteSpace(cursor=next.GetString()))break;
        }
        if(!found)throw new InvalidOperationException("A ferramenta esperada não está disponível nesta instalação.");
        var result=await Request("tools/call",new{name=tool,arguments=ReaMcpRules.Arguments(tool,path)},token);
        if(result.TryGetProperty("isError",out var err)&&err.ValueKind==JsonValueKind.True)throw new InvalidOperationException("REA não conseguiu analisar este formato. Confira o arquivo e os requisitos.");
        if(!result.TryGetProperty("structuredContent",out var facts)||facts.ValueKind!=JsonValueKind.Object)throw new InvalidOperationException("REA não devolveu evidência estruturada.");
        return JsonSerializer.Serialize(facts,new JsonSerializerOptions{WriteIndented=true});
    }
    private void Kill(){try{if(!process.HasExited)process.Kill(true);}catch{}}
    public void Dispose(){Kill();try{process.StandardInput.Dispose();}catch{}process.Dispose();}
}
