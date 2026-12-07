using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using System.Text.Json;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private WebView2? avatarWeb;
    private Border? activeAvatarHost,floating3DHost;
    private bool avatarWebReady,avatar3DReady,avatar3DClosing;
    private int avatarSession;
    private bool avatarLoaded;
    private bool avatarFailed,avatarSlotChanging;
    private string? avatarLastState;
    private static string AvatarData=>IO.Path.Combine(IO.Path.GetDirectoryName(PreferencesPath)!,"avatar3d");
    private static string AvatarModel=>IO.Path.Combine(AvatarData,"model.vrm");
    private static string SecondaryAvatarModel=>IO.Path.Combine(AvatarData,"secondary.vrm");
    private static string BundledAvatar=>IO.Path.Combine(System.AppContext.BaseDirectory,"avatar-pack","model.vrm");
    private static string AvatarSettingsPath=>IO.Path.Combine(AvatarData,"settings.json");
    private sealed record AvatarSettings(bool Enabled,int Quality,int Framing,int Presentation=1,int VisualSchema=0,int Slot=-1);
    private int RequestedAvatarSlot=>NovaVrmRules.NormalizeSlot(AvatarSlotChoice?.SelectedIndex??-1,IO.File.Exists(AvatarModel));
    private int EffectiveAvatarSlot=>NovaVrmRules.ResolveSlot(RequestedAvatarSlot,IO.File.Exists(AvatarModel),IO.File.Exists(SecondaryAvatarModel));
    private string? SelectedAvatarFile()=>EffectiveAvatarSlot switch{1=>AvatarModel,2=>SecondaryAvatarModel,_=>IO.File.Exists(BundledAvatar)?BundledAvatar:null};
    private string SelectedAvatarStatus()=>EffectiveAvatarSlot switch{1=>"Avatar pessoal • VRM importado.",2=>"Avatar secundário • VRM local.",_=>RequestedAvatarSlot!=0?"Avatar selecionado ausente; usando NOVA V2.":"NOVA V2 • modelo padrão (base VRoid Project)"};
    private void InitAvatar3D(){
        voiceStagePresentation=1;
        Avatar3DEnabled.IsChecked=true;
        AvatarSlotChoice.SelectedIndex=NovaVrmRules.NormalizeSlot(-1,IO.File.Exists(AvatarModel));
        try{if(IO.File.Exists(AvatarSettingsPath)){var p=JsonSerializer.Deserialize<AvatarSettings>(IO.File.ReadAllText(AvatarSettingsPath));if(p!=null){AvatarSlotChoice.SelectedIndex=NovaVrmRules.NormalizeSlot(p.Slot,IO.File.Exists(AvatarModel));Avatar3DEnabled.IsChecked=p.Enabled;Avatar3DQuality.SelectedIndex=Math.Clamp(p.Quality,0,2);Avatar3DFraming.SelectedIndex=Math.Clamp(p.Framing,0,1);voiceStagePresentation=p.VisualSchema<1&&p.Enabled&&p.Presentation==0?1:Math.Clamp(p.Presentation,0,2);if(voiceStagePresentation==1&&!p.Enabled)voiceStagePresentation=2;}}}catch{}
        avatar3DReady=true;VoiceStageView.SetPresentation(voiceStagePresentation);SaveAvatar3DSettings();
        Loaded+=(_,_)=>RefreshAvatar3D();
        AvatarPreviewPanel.IsVisibleChanged+=(_,_)=>Dispatcher.BeginInvoke(new Action(()=>{if(!closed)RefreshAvatar3D();}));
    }
    private void SaveAvatar3DSettings(){
        if(!avatar3DReady)return;
        try{IO.Directory.CreateDirectory(AvatarData);NovaPreferenceFile.WriteAllText(AvatarSettingsPath,JsonSerializer.Serialize(new AvatarSettings(Avatar3DEnabled.IsChecked==true,Avatar3DQuality.SelectedIndex,Avatar3DFraming.SelectedIndex,voiceStagePresentation,1,RequestedAvatarSlot)));}catch{}
    }
    private void RefreshAvatar3D(){
        if(!avatar3DReady||avatar3DClosing||closed||!IsLoaded)return;
        if(voiceStagePresentation!=1){if(avatarWeb!=null)StopAvatar3D();return;}
        // Settings preview takes priority only while its own tab is visible.
        var target=AvatarPreviewPanel.IsVisible?AvatarPreviewHost:floating3DHost??(VoiceStageView.IsVisible?VoiceStageView.AvatarHost:null);
        if(target==null){if(avatarWeb!=null)StopAvatar3D();return;}
        if(avatarFailed&&Avatar3DEnabled.IsChecked==true)return;
        if(Avatar3DEnabled.IsChecked!=true||SelectedAvatarFile()==null){
            StopAvatar3D();
            SetAvatarStatus(SelectedAvatarFile()==null?"Modelo 3D ausente. Extraia o pacote completo ou importe um VRM nas configurações.":"Avatar 3D desativado.",true);
            return;
        }
        if(ReferenceEquals(activeAvatarHost,target)&&avatarWeb!=null)return;
        StopAvatar3D();_=StartAvatar3D(target);
    }
    private async Task StartAvatar3D(Border target){
        int session=++avatarSession;
        WebView2? web=null;
        try{
            var assets=IO.Path.Combine(System.AppContext.BaseDirectory,"avatar3d");
            if(!IO.File.Exists(IO.Path.Combine(assets,"index.html")))throw new InvalidOperationException("Renderizador ausente. Extraia o pacote de atualização inteiro.");
            IO.Directory.CreateDirectory(AvatarData);
            web=new WebView2();avatarWeb=web;activeAvatarHost=target;
            target.Child=web;
            // Keep the WebView visible while initializing; report loading separately.
            SetAvatarFallback(target,false);
            SetAvatarStatus("Carregando modelo 3D...",false);
            var env=await CoreWebView2Environment.CreateAsync(null,IO.Path.Combine(AvatarData,"browser"));
            if(closed||session!=avatarSession)return;
            await web.EnsureCoreWebView2Async(env);
            if(closed||session!=avatarSession)return;
            var core=web.CoreWebView2;
            core.Settings.AreDevToolsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.IsStatusBarEnabled=false;
            core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
            core.WebResourceRequested+=(_,e)=>{
                if(Uri.TryCreate(e.Request.Uri,UriKind.Absolute,out var uri)&&uri.Scheme=="https"&&uri.Host=="nova-avatar.local"&&uri.Port==443){
                    if(uri.AbsolutePath=="/model.vrm"){
                        try{
                            var path=SelectedAvatarFile()??throw new IO.FileNotFoundException();
                            var info=new IO.FileInfo(path);if(info.Length>100*1024*1024||info.Length<20)throw new InvalidOperationException();
                            e.Response=env.CreateWebResourceResponse(IO.File.OpenRead(path),200,"OK","Content-Type: application/octet-stream\r\nCache-Control: no-store");
                        }catch{e.Response=env.CreateWebResourceResponse(null,404,"Model not available","");}
                        return;
                    }
                    if(uri.AbsolutePath=="/index.html"||System.Text.RegularExpressions.Regex.IsMatch(uri.AbsolutePath,@"^/assets/[A-Za-z0-9_-][A-Za-z0-9._-]*\.(js|css)$")){
                        try{
                            var file=IO.Path.Combine(assets,uri.AbsolutePath.TrimStart('/').Replace('/',IO.Path.DirectorySeparatorChar));
                            var mime=uri.AbsolutePath.EndsWith(".js",StringComparison.Ordinal)?"text/javascript":uri.AbsolutePath.EndsWith(".css",StringComparison.Ordinal)?"text/css":"text/html; charset=utf-8";
                            e.Response=env.CreateWebResourceResponse(IO.File.OpenRead(file),200,"OK","Content-Type: "+mime+"\r\nCache-Control: no-store");
                        }catch{e.Response=env.CreateWebResourceResponse(null,404,"Not found","");}
                        return;
                    }
                }
                if(e.Request.Uri.StartsWith("blob:",StringComparison.Ordinal)||e.Request.Uri.StartsWith("data:",StringComparison.Ordinal))return;
                e.Response=env.CreateWebResourceResponse(null,403,"Blocked","");
            };
            core.NavigationStarting+=(_,e)=>{if(e.Uri!="https://nova-avatar.local/index.html")e.Cancel=true;};
            core.NavigationCompleted+=(_,e)=>{if(!e.IsSuccess&&session==avatarSession&&!closed)AvatarFailure("Falha ao abrir o renderizador local do avatar.");};
            core.NewWindowRequested+=(_,e)=>e.Handled=true;
            core.PermissionRequested+=(_,e)=>e.State=CoreWebView2PermissionState.Deny;
            core.DownloadStarting+=(_,e)=>e.Cancel=true;
            core.ProcessFailed+=(_,_)=>Dispatcher.BeginInvoke(new Action(()=>{if(session==avatarSession&&!closed)AvatarFailure("Renderizador interrompido. Reative o avatar para tentar novamente.");}));
            core.WebMessageReceived+=(_,e)=>{
                if(session!=avatarSession||e.Source!="https://nova-avatar.local/index.html"||closed)return;
                try{
                    using var doc=JsonDocument.Parse(e.WebMessageAsJson);
                    var type=doc.RootElement.GetProperty("type").GetString();
                    if(type=="ready"){avatarWebReady=true;LoadAvatarModel();}
                    else if(type=="materials"&&doc.RootElement.TryGetProperty("names",out var names)&&names.ValueKind==JsonValueKind.Array){AvatarMaterial.Items.Clear();foreach(var name in names.EnumerateArray().Take(100)){if(name.ValueKind==JsonValueKind.String)AvatarMaterial.Items.Add(name.GetString()??"Material");}AvatarMaterial.SelectedIndex=AvatarMaterial.Items.Count>0?0:-1;AvatarTint.SelectedIndex=0;}
                    else if(type=="loaded"){avatarLoaded=true;SetAvatarStatus(SelectedAvatarStatus(),false);SetAvatarFallback(target,false);}
                    else if(type=="error"){AvatarFailure("Não foi possível renderizar o modelo VRM. Confira o arquivo ou o WebView2.");}
                }catch{}
            };
            core.Navigate("https://nova-avatar.local/index.html");
            await Task.Delay(TimeSpan.FromSeconds(25));
            if(session==avatarSession&&!avatarLoaded&&!closed)AvatarFailure("O avatar não terminou de carregar. Reative para tentar novamente.");
        }catch(Exception ex){if(session==avatarSession&&!closed)AvatarFailure(ex is InvalidOperationException?ex.Message:"Motor 3D indisponível. Verifique o WebView2 Runtime do Windows.");}
    }
    private void SetAvatarFallback(Border host,bool visible){
        host.Visibility=visible?Visibility.Collapsed:Visibility.Visible;
        if(ReferenceEquals(host,VoiceStageView.AvatarHost))VoiceStageView.ShowAvatar(!visible);
        else if(ReferenceEquals(host,AvatarPreviewHost))AvatarPreviewPlaceholder.Visibility=visible?Visibility.Visible:Visibility.Collapsed;
        else if(ReferenceEquals(host,Avatar3DHost))AvatarFallback.Visibility=visible?Visibility.Visible:Visibility.Collapsed;
        else if(ReferenceEquals(host,floating3DHost)&&floatingFallback!=null)floatingFallback.Visibility=visible?Visibility.Visible:Visibility.Collapsed;
    }
    private void SetAvatarStatus(string message,bool retry){Avatar3DStatus.Text=message;VoiceStageView.SetAvatarStatus(message,retry);if(floatingVisualStatus!=null)floatingVisualStatus.Text=message;}
    private void AvatarFailure(string message){avatarFailed=true;StopAvatar3D();SetAvatarStatus(message,true);}
    private void RetryAvatar3D(object sender,RoutedEventArgs e){avatarFailed=false;StopAvatar3D();SelectVoicePresentation(1);SaveAvatar3DSettings();}
    private void LoadAvatarModel(){
        if(avatarWebReady&&avatarWeb?.CoreWebView2!=null){
            avatarLoaded=false;avatarWeb.CoreWebView2.PostWebMessageAsJson("{\"type\":\"load\"}");
        }
    }
    private void AvatarSlotChanged(object sender,SelectionChangedEventArgs e){if(avatar3DReady&&!closed&&!avatarSlotChanging)SwitchAvatarSlot(RequestedAvatarSlot);}
    private void SwitchAvatarSlot(int slot){
        avatarSlotChanging=true;try{AvatarSlotChoice.SelectedIndex=NovaVrmRules.NormalizeSlot(slot,IO.File.Exists(AvatarModel));}finally{avatarSlotChanging=false;}
        avatarFailed=false;StopAvatar3D();SelectVoicePresentation(1);SaveAvatar3DSettings();
    }
    private void ImportAvatar3D(object sender,RoutedEventArgs e)=>ImportAvatarSlot(1);
    private void ImportSecondaryAvatar3D(object sender,RoutedEventArgs e)=>ImportAvatarSlot(2);
    private void ImportAvatarSlot(int slot){
        var destination=slot==2?SecondaryAvatarModel:AvatarModel;
        var dialog=new Microsoft.Win32.OpenFileDialog{Title=slot==2?"Importar avatar secundário (local)":"Importar avatar pessoal",Filter="Avatar VRM (*.vrm)|*.vrm",CheckFileExists=true};
        if(dialog.ShowDialog(this)!=true)return;
        try{
            using(var input=new IO.FileStream(dialog.FileName,IO.FileMode.Open,IO.FileAccess.Read,IO.FileShare.Read)){
                NovaVrmRules.Validate(input);
                IO.Directory.CreateDirectory(AvatarData);NovaProtectedStorage.CheckPath(destination);
                if(!string.Equals(IO.Path.GetFullPath(dialog.FileName),IO.Path.GetFullPath(destination),StringComparison.OrdinalIgnoreCase)){
                    var tmp=IO.Path.Combine(AvatarData,".nova-vrm-"+Guid.NewGuid().ToString("N")+".tmp");bool created=false;
                    try{
                        input.Position=0;
                        using(var output=new IO.FileStream(tmp,IO.FileMode.CreateNew,IO.FileAccess.Write,IO.FileShare.None)){created=true;input.CopyTo(output);output.Flush(true);}
                        NovaProtectedStorage.CheckPath(destination);
                        IO.File.Move(tmp,destination,true);created=false;
                    }finally{if(created)try{IO.File.Delete(tmp);}catch{}}
                }
            }
            SwitchAvatarSlot(slot);
        }catch(Exception ex){MessageBox.Show(this,ex is InvalidOperationException?ex.Message:"Não foi possível importar o modelo. Confira o arquivo e as permissões.","NOVA • importar VRM",MessageBoxButton.OK,MessageBoxImage.Warning);}
    }
    private void ResetAvatar3D(object sender,RoutedEventArgs e){
        if(!IO.File.Exists(BundledAvatar)){Avatar3DStatus.Text="Modelo padrão ausente. Extraia o ZIP completo da Nova.";return;}
        SwitchAvatarSlot(0); // Keep both private imports available for later selection.
    }
    private void Avatar3DChanged(object sender,RoutedEventArgs e){
        if(!avatar3DReady||closed)return;
        avatarFailed=false;
        if(Avatar3DEnabled.IsChecked==true)voiceStagePresentation=1;
        else if(voiceStagePresentation==1)voiceStagePresentation=2;
        VoiceStageView.SetPresentation(voiceStagePresentation);
        RefreshAvatar3D();RefreshFloatingVisual();SaveAvatar3DSettings();
    }
    private void Avatar3DOptionsChanged(object sender,RoutedEventArgs e){if(avatar3DReady&&!closed)SaveAvatar3DSettings();}
    private void StopAvatar3D(){
        avatarSession++;avatarWebReady=false;avatarLoaded=false;avatarLastState=null;
        var web=avatarWeb;var target=activeAvatarHost;avatarWeb=null;activeAvatarHost=null;
        if(target!=null){target.Child=null;SetAvatarFallback(target,true);}
        try{web?.Dispose();}catch{}
        Avatar3DHost.Visibility=Visibility.Collapsed;AvatarFallback.Visibility=Visibility.Visible;
    }
    private void UpdateAvatar3D(string state){
        if(!avatarWebReady||avatarWeb?.CoreWebView2==null)return;
        try{
            var isFloating=ReferenceEquals(activeAvatarHost,floating3DHost)&&floating3DHost!=null;
            bool paused=AvatarPause.IsChecked==true||(isFloating?floatingCompanion?.WindowState==WindowState.Minimized:WindowState==WindowState.Minimized||!IsVisible||activeAvatarHost?.IsVisible!=true);
            var message=JsonSerializer.Serialize(new{type="state",mood=state,level=Math.Round(avatarSmooth,3),secondary=EffectiveAvatarSlot==2,motion=AvatarMotion.IsChecked==true&&SystemParameters.ClientAreaAnimation,quality=Math.Clamp(Avatar3DQuality.SelectedIndex,0,2),framing=Math.Clamp(Avatar3DFraming.SelectedIndex,0,1),material=AvatarMaterial.SelectedIndex,tint=Math.Clamp(AvatarTint.SelectedIndex,0,4),paused});
            if(message==avatarLastState)return;avatarWeb.CoreWebView2.PostWebMessageAsJson(message);avatarLastState=message;
        }catch{}
    }
    private void CloseAvatar3D(){SaveAvatar3DSettings();avatar3DClosing=true;StopAvatar3D();}
}