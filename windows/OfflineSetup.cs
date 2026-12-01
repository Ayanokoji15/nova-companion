using System.Windows;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Diagnostics;
using System.Security.Cryptography;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private sealed record LocalPreset(string Model,string Label,long Bytes,int RamGb);
    private static readonly LocalPreset[] LocalPresets={
        new("qwen2.5:1.5b","Leve",986_000_000,8),
        new("qwen3:4b","Equilibrado",2_500_000_000,12),
        new("qwen2.5:7b","Avançado",4_700_000_000,16)
    };
    private static readonly HttpClient localSetupHttp=new(new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false,UseCookies=false}){Timeout=Timeout.InfiniteTimeSpan};
    private static readonly HttpClient localChatHttp=new(new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false,UseCookies=false}){Timeout=TimeSpan.FromMinutes(3),MaxResponseContentBufferSize=2_000_000};
    private CancellationTokenSource? offlineSetup;
    private Process? ownedOllama;
    private bool portableLocal,localStartApproved;
    private string OfflineRoot=>IO.Path.Combine(AppContext.BaseDirectory,"offline");
    private string PortableExe=>IO.Path.Combine(OfflineRoot,"ollama","ollama.exe");
    private string PortableModels=>IO.Path.Combine(OfflineRoot,"models");
    private bool HasOfflineBundle=>IO.File.Exists(PortableExe)&&IO.Directory.Exists(PortableModels);
    private string LocalBase=>portableLocal?"http://127.0.0.1:11435":"http://127.0.0.1:11434";
    private string OfflineChoicePath=>IO.Path.Combine(IO.Path.GetDirectoryName(PreferencesPath)!,"offline-runtime.dpapi");
    private sealed record OfflineChoice(bool Portable,bool Start,string Root);
    private void LoadOfflineChoice(){
        try{
            if(IO.File.Exists(OfflineChoicePath)){
                var c=JsonSerializer.Deserialize<OfflineChoice>(ProtectedData.Unprotect(IO.File.ReadAllBytes(OfflineChoicePath),null,DataProtectionScope.CurrentUser));
                if(c!=null){portableLocal=c.Portable&&HasOfflineBundle&&string.Equals(c.Root,OfflineRoot,StringComparison.OrdinalIgnoreCase);localStartApproved=c.Start&&(!c.Portable||portableLocal);}
            }
        }catch{}
        if(HasOfflineBundle){OfflineSetupButton.Content="Ativar pacote Offline";OfflineStatus.Text="Pacote local detectado. Não é necessário baixar o modelo incluso.";}
    }
    private void SaveLocalChoice(string model){
        if(!ValidProviderModel(model)||IsCloudModel(model))throw new InvalidOperationException("Modelo local inválido.");
        var cfg=new AiConfig(model,"");var path=ProviderPath(5);IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(path)!);
        IO.File.WriteAllBytes(path+".tmp",ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(cfg),null,DataProtectionScope.CurrentUser));IO.File.Move(path+".tmp",path,true);
        providerConfigs[5]=cfg;localStartApproved=true;
        IO.File.WriteAllBytes(OfflineChoicePath+".tmp",ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(new OfflineChoice(portableLocal,true,OfflineRoot)),null,DataProtectionScope.CurrentUser));IO.File.Move(OfflineChoicePath+".tmp",OfflineChoicePath,true);
    }
    private static string InstalledOllama=>IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Ollama","ollama.exe");
    private async Task<bool> LocalReady(CancellationToken token){
        try{using var res=await localDiscovery.GetAsync(LocalBase+"/api/tags",token);if(!res.IsSuccessStatusCode)return false;using var json=JsonDocument.Parse(await res.Content.ReadAsStringAsync(token));return json.RootElement.TryGetProperty("models",out var models)&&models.ValueKind==JsonValueKind.Array;}
        catch(OperationCanceledException) when(token.IsCancellationRequested){throw;}catch{return false;}
    }
    private async Task<bool> EnsureLocalService(CancellationToken token,bool explicitStart){
        if(closed)return false;
        if(await LocalReady(token))return true;
        token.ThrowIfCancellationRequested();
        if(!explicitStart&&!localStartApproved)return false;
        var exe=portableLocal?PortableExe:InstalledOllama;
        if(!IO.File.Exists(exe))return false;
        if(portableLocal&&!HasOfflineBundle)return false;
        if(ownedOllama!=null){try{if(ownedOllama.HasExited){ownedOllama.Dispose();ownedOllama=null;}}catch{ownedOllama=null;}}
        if(ownedOllama==null){
            var psi=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=IO.Path.GetDirectoryName(exe)!};
            psi.ArgumentList.Add("serve");psi.Environment["OLLAMA_HOST"]=portableLocal?"127.0.0.1:11435":"127.0.0.1:11434";psi.Environment["OLLAMA_NO_CLOUD"]="1";
            if(portableLocal)psi.Environment["OLLAMA_MODELS"]=PortableModels;
            ownedOllama=Process.Start(psi);
        }
        for(int i=0;i<30;i++){token.ThrowIfCancellationRequested();if(closed)return false;if(await LocalReady(token))return true;await Task.Delay(700,token);}
        return false;
    }
    private void OpenOllamaDownload(object sender,RoutedEventArgs e){try{Process.Start(new ProcessStartInfo("https://ollama.com/download/windows"){UseShellExecute=true});}catch{OfflineStatus.Text="Abra ollama.com/download/windows no navegador.";} }
    private void CancelOffline(object sender,RoutedEventArgs e){offlineSetup?.Cancel();OfflineStatus.Text="Cancelamento solicitado. Arquivos já baixados podem ser reutilizados.";}
    private void StopOfflineRuntime(){
        offlineSetup?.Cancel();
        if(ownedOllama!=null){try{if(!ownedOllama.HasExited)ownedOllama.Kill(true);}catch{}ownedOllama.Dispose();ownedOllama=null;}
    }
    private async Task InstallOllama(CancellationToken token){
        var winget=IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Microsoft","WindowsApps","winget.exe");
        if(!IO.File.Exists(winget))throw new InvalidOperationException("WinGet não encontrado. Use o instalador oficial e volte aqui.");
        var psi=new ProcessStartInfo(winget){UseShellExecute=false,CreateNoWindow=true};
        foreach(var arg in new[]{"install","--id","Ollama.Ollama","--exact","--source","winget","--accept-package-agreements","--accept-source-agreements","--disable-interactivity"})psi.ArgumentList.Add(arg);
        using var proc=Process.Start(psi)??throw new InvalidOperationException("Não foi possível iniciar WinGet.");
        using var reg=token.Register(()=>{try{if(!proc.HasExited)proc.Kill(true);}catch{}});
        await proc.WaitForExitAsync(token);token.ThrowIfCancellationRequested();
        if(proc.ExitCode!=0&&!IO.File.Exists(InstalledOllama))throw new InvalidOperationException("Instalação não concluída. Use o instalador oficial ou tente novamente.");
    }
    private async Task PullLocalModel(string model,CancellationToken token){
        using var req=new HttpRequestMessage(HttpMethod.Post,LocalBase+"/api/pull"){Content=JsonContent.Create(new{model,stream=true})};
        using var res=await localSetupHttp.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,token);
        if(!res.IsSuccessStatusCode)throw new InvalidOperationException("Ollama não aceitou o download (HTTP "+(int)res.StatusCode+").");
        using var stream=await res.Content.ReadAsStreamAsync(token);using var reader=new IO.StreamReader(stream);
        bool success=false;var layers=new Dictionary<string,(long Total,long Done)>();
        while(await reader.ReadLineAsync(token) is string line){
            token.ThrowIfCancellationRequested();if(line.Length>65536)throw new InvalidOperationException("Resposta de progresso inválida.");
            using var doc=JsonDocument.Parse(line);var root=doc.RootElement;
            if(root.TryGetProperty("error",out _))throw new InvalidOperationException("Ollama não conseguiu baixar o modelo. Confira a rede e o espaço.");
            var status=root.TryGetProperty("status",out var st)?st.GetString()??"":"";
            if(status=="success"){success=true;OfflineProgress.Value=100;break;}
            if(root.TryGetProperty("digest",out var digest)&&root.TryGetProperty("total",out var t)&&t.TryGetInt64(out var total)&&total>0&&root.TryGetProperty("completed",out var c)&&c.TryGetInt64(out var done)){
                layers[digest.GetString()??""]=(total,Math.Clamp(done,0,total));var sum=layers.Values.Sum(v=>v.Total);var downloaded=layers.Values.Sum(v=>v.Done);
                OfflineProgress.IsIndeterminate=false;OfflineProgress.Value=Math.Min(99,100d*downloaded/sum);
                OfflineStatus.Text="Baixando modelo • "+(downloaded/1_000_000d).ToString("N0")+" / "+(sum/1_000_000d).ToString("N0")+" MB";
            }else{OfflineProgress.IsIndeterminate=true;OfflineStatus.Text="Ollama está preparando ou verificando o modelo...";}
        }
        if(!success)throw new InvalidOperationException("Download interrompido antes da confirmação.");
    }
    private async Task<bool> LocalModelPresent(string model,CancellationToken token){
        try{using var res=await localDiscovery.GetAsync(LocalBase+"/api/tags",token);res.EnsureSuccessStatusCode();using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync(token));return doc.RootElement.GetProperty("models").EnumerateArray().Any(v=>v.TryGetProperty("name",out var n)&&n.GetString()==model&&v.TryGetProperty("size",out var sz)&&sz.TryGetInt64(out var size)&&size>0&&(!v.TryGetProperty("remote_host",out var remote)||remote.ValueKind==JsonValueKind.Null||remote.ValueKind==JsonValueKind.String&&string.IsNullOrEmpty(remote.GetString())));}
        catch(OperationCanceledException) when(token.IsCancellationRequested){throw;}catch{return false;}
    }
    private async void PrepareOffline(object sender,RoutedEventArgs e){
        if(busy||closed||offlineSetup!=null)return;
        var preset=LocalPresets[Math.Clamp(OfflineModelChoice.SelectedIndex,0,LocalPresets.Length-1)];
        bool bundle=HasOfflineBundle;
        string prompt=bundle?"Ativar o Ollama e o modelo que já acompanham este pacote? Não será feito download.":"Preparar "+preset.Label+" ("+preset.Model+")? A Nova poderá instalar Ollama pelo WinGet e baixar cerca de "+(preset.Bytes/1_000_000_000d).ToString("0.00")+" GB de modelo, além do instalador. RAM sugerida: "+preset.RamGb+" GB. Nenhuma chave ou assinatura necessária.";
        if(MessageBox.Show(this,prompt,"Nova • confirmar IA local",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        busy=true;using var cts=new CancellationTokenSource(TimeSpan.FromHours(2));offlineSetup=cts;var token=cts.Token;
        OfflineSetupButton.IsEnabled=false;OfflineCancelButton.IsEnabled=true;OfflineProgress.IsIndeterminate=true;OfflineStatus.Text="Verificando Ollama...";
        try{
            if(bundle)portableLocal=true;
            if(!bundle&&!await LocalReady(token)&&!IO.File.Exists(InstalledOllama)){
                var drive=new IO.DriveInfo(IO.Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))!);
                if(drive.AvailableFreeSpace<preset.Bytes+5_000_000_000L)throw new InvalidOperationException("Espaço insuficiente no disco do Windows. Libere espaço para o Ollama e o modelo.");
                OfflineStatus.Text="Instalando Ollama pelo WinGet...";await InstallOllama(token);
            }
            if(!await EnsureLocalService(token,true))throw new InvalidOperationException("O serviço local não iniciou. Abra o Ollama e tente novamente.");
            string model=preset.Model;
            if(bundle){
                if(!await DiscoverLocalModel(true))throw new InvalidOperationException("O pacote não contém um modelo válido.");
                model=ReadAiConfig(5).Model;
            }else if(!await LocalModelPresent(model,token)){
                var models=Environment.GetEnvironmentVariable("OLLAMA_MODELS");if(string.IsNullOrWhiteSpace(models))models=IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".ollama","models");
                var root=IO.Path.GetPathRoot(IO.Path.GetFullPath(models));
                if(!string.IsNullOrWhiteSpace(root)&&new IO.DriveInfo(root).AvailableFreeSpace<preset.Bytes+1_000_000_000L)throw new InvalidOperationException("Espaço insuficiente no disco de modelos. Libere espaço e tente novamente.");
                OfflineStatus.Text="Preparando download do modelo...";await PullLocalModel(model,token);
                if(!await LocalModelPresent(model,token))throw new InvalidOperationException("O modelo não foi confirmado como local.");
            }
            token.ThrowIfCancellationRequested();if(closed)return;
            SaveLocalChoice(model);ChatModel.SelectedIndex=5;RefreshAiPanel();OfflineStatus.Text="Pronto! "+model+" está instalado. Sem chave de API.";OfflineProgress.IsIndeterminate=false;OfflineProgress.Value=100;ShowChat(sender,e);
        }catch(OperationCanceledException){OfflineStatus.Text="Preparação cancelada. Nenhum modelo novo foi selecionado.";}
        catch(InvalidOperationException ex){OfflineStatus.Text=ex.Message;}
        catch{OfflineStatus.Text="Falha ao preparar IA local. Verifique internet, espaço e Ollama; tente novamente.";}
        finally{offlineSetup=null;busy=false;OfflineSetupButton.IsEnabled=true;OfflineCancelButton.IsEnabled=false;OfflineProgress.IsIndeterminate=false;UpdateConnectionStatus();}
    }
}
