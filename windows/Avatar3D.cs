using System.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using System.Text.Json;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private WebView2? avatarWeb;
    private bool avatarWebReady,avatar3DReady,avatar3DStarting,avatar3DClosing;
    private static string AvatarData=>IO.Path.Combine(IO.Path.GetDirectoryName(PreferencesPath)!,"avatar3d");
    private static string AvatarModel=>IO.Path.Combine(AvatarData,"model.vrm");
    private void InitAvatar3D(){
        avatar3DReady=true;
        Avatar3DEnabled.IsChecked=IO.File.Exists(AvatarModel);
        if(Avatar3DEnabled.IsChecked==true)_=StartAvatar3D();
    }
    private async Task StartAvatar3D(){
        if(!avatar3DReady||avatar3DClosing||avatar3DStarting||avatarWeb!=null)return;
        avatar3DStarting=true;
        try{
            var assets=IO.Path.Combine(AppContext.BaseDirectory,"avatar3d");
            if(!IO.File.Exists(IO.Path.Combine(assets,"index.html")))throw new InvalidOperationException("Renderizador ausente. Extraia o pacote Windows completo.");
            IO.Directory.CreateDirectory(AvatarData);
            var web=new WebView2();avatarWeb=web;Avatar3DHost.Child=web;
            var env=await CoreWebView2Environment.CreateAsync(null,IO.Path.Combine(AvatarData,"browser"));
            if(closed||avatar3DClosing||!ReferenceEquals(avatarWeb,web))return;
            await web.EnsureCoreWebView2Async(env);
            if(closed||avatar3DClosing||!ReferenceEquals(avatarWeb,web))return;
            var core=web.CoreWebView2;
            core.Settings.AreDevToolsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.IsStatusBarEnabled=false;
            core.SetVirtualHostNameToFolderMapping("nova-avatar.local",assets,CoreWebView2HostResourceAccessKind.DenyCors);
            core.SetVirtualHostNameToFolderMapping("nova-model.local",AvatarData,CoreWebView2HostResourceAccessKind.Allow);
            core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
            core.WebResourceRequested+=(_,e)=>{
                if(Uri.TryCreate(e.Request.Uri,UriKind.Absolute,out var uri)&&uri.Scheme=="https"&&(uri.Host=="nova-avatar.local"||uri.Host=="nova-model.local"&&uri.AbsolutePath=="/model.vrm"))return;
                if(e.Request.Uri.StartsWith("blob:",StringComparison.Ordinal)||e.Request.Uri.StartsWith("data:",StringComparison.Ordinal))return;
                e.Response=env.CreateWebResourceResponse(null,403,"Blocked","");
            };
            core.NavigationStarting+=(_,e)=>{if(e.Uri!="https://nova-avatar.local/index.html")e.Cancel=true;};
            core.NewWindowRequested+=(_,e)=>e.Handled=true;
            core.PermissionRequested+=(_,e)=>e.State=CoreWebView2PermissionState.Deny;
            core.WebMessageReceived+=(_,e)=>{
                if(e.Source!="https://nova-avatar.local/index.html"||closed)return;
                try{
                    using var doc=JsonDocument.Parse(e.WebMessageAsJson);
                    var type=doc.RootElement.GetProperty("type").GetString();
                    if(type=="ready"){avatarWebReady=true;Avatar3DStatus.Text="Motor 3D pronto. Selecione um arquivo VRM.";if(IO.File.Exists(AvatarModel))LoadAvatarModel();}
                    else if(type=="loaded"){Avatar3DStatus.Text="Modelo 3D carregado.";CompanionAvatarView.Visibility=Visibility.Collapsed;Avatar3DHost.Visibility=Visibility.Visible;}
                    else if(type=="error"){Avatar3DStatus.Text="Não foi possível carregar o avatar 3D. O avatar 2D continua disponível.";CompanionAvatarView.Visibility=Visibility.Visible;Avatar3DHost.Visibility=Visibility.Collapsed;}
                }catch{}
            };
            core.Navigate("https://nova-avatar.local/index.html");
        }catch(Exception ex){Avatar3DStatus.Text="Motor 3D indisponível: "+(ex is InvalidOperationException?ex.Message:"verifique o WebView2 Runtime do Windows.");StopAvatar3D();}
        finally{avatar3DStarting=false;}
    }
    private void LoadAvatarModel(){if(avatarWebReady&&avatarWeb?.CoreWebView2!=null)avatarWeb.CoreWebView2.PostWebMessageAsJson("{\"type\":\"load\"}");}
    private async void ImportAvatar3D(object sender,RoutedEventArgs e){
        var dialog=new Microsoft.Win32.OpenFileDialog{Filter="Avatar VRM (*.vrm)|*.vrm",CheckFileExists=true};
        if(dialog.ShowDialog(this)!=true)return;
        try{
            var f=new IO.FileInfo(dialog.FileName);
            if(f.Length<20||f.Length>100*1024*1024)throw new InvalidOperationException("Modelo deve ter até 100 MB.");
            using(var stream=f.OpenRead()){var header=new byte[4];stream.ReadExactly(header);if(header[0]!=103||header[1]!=108||header[2]!=84||header[3]!=70)throw new InvalidOperationException("Arquivo não é um modelo GLB/VRM válido.");}
            IO.Directory.CreateDirectory(AvatarData);
            IO.File.Copy(dialog.FileName,AvatarModel,true);
            Avatar3DEnabled.IsChecked=true;
            if(avatarWeb==null)await StartAvatar3D();else LoadAvatarModel();
        }catch(Exception ex){Avatar3DStatus.Text=ex is InvalidOperationException?ex.Message:"Não foi possível importar o modelo.";}
    }
    private void Avatar3DChanged(object sender,RoutedEventArgs e){
        if(!avatar3DReady||closed)return;
        if(Avatar3DEnabled.IsChecked==true)_=StartAvatar3D();else StopAvatar3D();
    }
    private void StopAvatar3D(){
        avatarWebReady=false;var web=avatarWeb;avatarWeb=null;Avatar3DHost.Child=null;
        try{web?.Dispose();}catch{}
        Avatar3DHost.Visibility=Visibility.Collapsed;CompanionAvatarView.Visibility=Visibility.Visible;
    }
    private void UpdateAvatar3D(string state){
        if(!avatarWebReady||avatarWeb?.CoreWebView2==null)return;
        try{avatarWeb.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new{type="state",mood=state,level=avatarSmooth,motion=AvatarMotion.IsChecked==true,quality=Math.Clamp(Avatar3DQuality.SelectedIndex,0,2),paused=WindowState==WindowState.Minimized||Avatar3DHost.Visibility!=Visibility.Visible}));}catch{}
    }
    private void CloseAvatar3D(){avatar3DClosing=true;StopAvatar3D();}
}