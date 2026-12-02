using System.Windows;
using System.Windows.Controls;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using IO=System.IO;
namespace NovaCompanion;
public partial class CodeIdeWindow{
    internal async void CreateDemoProject(object sender,RoutedEventArgs e){
        if(working||assistantBusy())return;
        if(!DiscardDirty())return;
        var picker=new Microsoft.Win32.OpenFolderDialog{Title="Escolha onde criar uma NOVA pasta para o exemplo (pode ser no disco D:)"};
        if(picker.ShowDialog(HostWindow)!=true)return;
        try{
            var parent=IO.Path.GetFullPath(picker.FolderName);
            if(new IO.DriveInfo(IO.Path.GetPathRoot(parent)!).DriveType!=IO.DriveType.Fixed||hasLink(parent))throw new InvalidOperationException("Escolha uma pasta local sem links.");
            var folder=IO.Path.Combine(parent,"Nova-Demo-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")[..6]);
            if(MessageBox.Show(HostWindow,"Criar dois arquivos de exemplo nesta nova pasta? Nenhum arquivo existente será substituído.\n"+folder,"Nova Code • exemplo",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            if(IO.Directory.Exists(folder)||IO.File.Exists(folder))throw new InvalidOperationException("Pasta já existe.");
            IO.Directory.CreateDirectory(folder);
            if(hasLink(folder))throw new InvalidOperationException("Pasta inválida.");
            void Create(string name,string value){using var stream=new IO.FileStream(IO.Path.Combine(folder,name),IO.FileMode.CreateNew,IO.FileAccess.Write,IO.FileShare.None);var bytes=new UTF8Encoding(false,true).GetBytes(value);stream.Write(bytes);}
            Create("index.html",NovaDemoRules.DemoHtml);Create("README.md",NovaDemoRules.DemoReadme);
            root=folder;lastStagedBatch=null;ClearProjectProposal();open.Clear();Editors.Items.Clear();WelcomePane.Visibility=Visibility.Visible;FileTree.Items.Clear();files=Array.Empty<string>();ClearAgent(this,new RoutedEventArgs());FileFilter.Clear();
            ProjectTitle.Text=IO.Path.GetFileName(folder);await Index();LoadFile("index.html");
            AgentInput.Text="Melhore a aparência do painel de estudos, mantendo HTML e CSS em um único arquivo, sem JavaScript ou dependências externas.";
            IncludeFile.IsChecked=true;IdeStatus.Text="Exemplo local criado. Abra Prévia HTML ou revise o pedido preparado no agente.";
        }catch(Exception ex){IdeStatus.Text="Não foi possível concluir o exemplo: "+ex.Message;}
    }
    private async void OpenSafeHtmlPreview(object sender,RoutedEventArgs e){
        if(working||Current is not OpenFile file||!IO.Path.GetExtension(file.Relative).Equals(".html",StringComparison.OrdinalIgnoreCase)){IdeStatus.Text="Abra um arquivo .html para a prévia estática.";return;}
        var source=file.Editor.Text;
        if(Encoding.UTF8.GetByteCount(source)>128000){IdeStatus.Text="Prévia limitada a 128 KB.";return;}
        var w=new Window{Owner=HostWindow,Title="Nova Code • prévia HTML estática",Width=1000,Height=720,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var p=new DockPanel{Margin=new Thickness(10)};w.Content=p;
        var note=new TextBlock{Text="Prévia da aba atual, inclusive mudanças não salvas. JavaScript, recursos externos, links e formulários ficam bloqueados. Não é um servidor web.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)};DockPanel.SetDock(note,Dock.Top);p.Children.Add(note);
        var web=new WebView2();p.Children.Add(web);bool disposed=false,started=false;
        w.Closed+=(_,_)=>{disposed=true;try{web.Dispose();}catch{}};
        w.Loaded+=async (_,_)=>{
            try{
                var profile=IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NovaCompanion","static-preview");
                var env=await CoreWebView2Environment.CreateAsync(null,profile);
                if(disposed)return;
                await web.EnsureCoreWebView2Async(env);if(disposed)return;
                var core=web.CoreWebView2;core.Settings.IsScriptEnabled=false;core.Settings.IsWebMessageEnabled=false;core.Settings.AreHostObjectsAllowed=false;core.Settings.AreDevToolsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;
                core.PermissionRequested+=(_,args)=>args.State=CoreWebView2PermissionState.Deny;
                core.NewWindowRequested+=(_,args)=>args.Handled=true;
                core.DownloadStarting+=(_,args)=>args.Cancel=true;
                core.NavigationStarting+=(_,args)=>{if(started||!args.Uri.StartsWith("data:text/html",StringComparison.OrdinalIgnoreCase)&&args.Uri!="about:blank")args.Cancel=true;else started=true;};
                core.FrameNavigationStarting+=(_,args)=>args.Cancel=true;
                core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
                core.WebResourceRequested+=(_,args)=>{if(!args.Request.Uri.StartsWith("data:",StringComparison.OrdinalIgnoreCase)&&args.Request.Uri!="about:blank")args.Response=env.CreateWebResourceResponse(null,403,"Blocked","");};
                core.NavigateToString(NovaDemoRules.PreviewDocument(source));
            }catch(Exception ex){if(!disposed)note.Text="Prévia indisponível: "+ex.Message+". Verifique se o Microsoft Edge WebView2 Runtime está instalado. O arquivo não foi alterado.";}
        };
        w.ShowDialog();await Task.CompletedTask;
    }
    private sealed record FileCheckpoint(string Root,string Relative,DateTimeOffset Created,byte[] Content);
    private void OpenFileCheckpoint(object sender,RoutedEventArgs e){
        if(working||root==null||Current is not OpenFile file){IdeStatus.Text="Abra um arquivo primeiro.";return;}
        var projectRoot=root;
        var w=new Window{Owner=HostWindow,Title="Nova Code • checkpoint",Width=610,Height=450,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var p=new StackPanel{Margin=new Thickness(18)};w.Content=p;
        var info=new TextBlock{Text="Uma cópia por arquivo, criptografada para seu usuário Windows. Criar substitui a cópia anterior. Restaurar prepara a aba e não grava no projeto. Não inclua segredos.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};p.Children.Add(info);
        var state=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,6)};p.Children.Add(state);
        string dir=IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NovaCompanion","code-checkpoints");
        string path=IO.Path.Combine(dir,NovaDemoRules.CheckpointId(projectRoot,file.Relative)+".dpapi");
        FileCheckpoint? Read(){
            if(!IO.File.Exists(path))return null;
            if(hasLink(dir)||(IO.File.GetAttributes(path)&IO.FileAttributes.ReparsePoint)!=0||new IO.FileInfo(path).Length>450000)throw new InvalidOperationException("Checkpoint inválido.");
            var checkpoint=JsonSerializer.Deserialize<FileCheckpoint>(ProtectedData.Unprotect(IO.File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser));
            if(checkpoint==null||!NovaDemoRules.ValidCheckpoint(projectRoot,file.Relative,checkpoint.Root,checkpoint.Relative,checkpoint.Content))throw new InvalidOperationException("Checkpoint incompatível.");
            Decode(checkpoint.Content);return checkpoint;
        }
        void Refresh(){try{var old=Read();state.Text=old==null?"Nenhum checkpoint salvo.":"Checkpoint salvo: "+old.Created.ToLocalTime().ToString("g");}catch{state.Text="Checkpoint ilegível. Nenhuma alteração realizada.";}}
        void Button(string label,Action action){var b=new Button{Content=label};b.Click+=(_,_)=>{try{action();}catch(Exception ex){state.Text=ex.Message;}};p.Children.Add(b);}
        Button("Criar / substituir checkpoint",()=>{
            if(root!=projectRoot||Current!=file)return;
            var data=Encode(file,file.Editor.Text);if(data.Length>NovaDemoRules.MaxCheckpointBytes||LooksSensitive(file.Editor.Text))throw new InvalidOperationException("Arquivo grande ou possível credencial. Remova segredos antes de criar a cópia.");
            if(MessageBox.Show(w,"Guardar o conteúdo atual deste arquivo em uma cópia protegida? A cópia anterior será substituída.","Nova Code",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            IO.Directory.CreateDirectory(dir);if(hasLink(dir))throw new InvalidOperationException("Pasta de checkpoints inválida.");
            if(IO.File.Exists(path)&&(IO.File.GetAttributes(path)&IO.FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("Link bloqueado.");
            var temp=IO.Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp");
            try{var bytes=ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(new FileCheckpoint(projectRoot,file.Relative,DateTimeOffset.UtcNow,data)),null,DataProtectionScope.CurrentUser);using(var stream=new IO.FileStream(temp,IO.FileMode.CreateNew,IO.FileAccess.Write,IO.FileShare.None)){stream.Write(bytes);stream.Flush(true);}IO.File.Move(temp,path,true);}finally{if(IO.File.Exists(temp))IO.File.Delete(temp);}Refresh();
        });
        Button("Revisar e restaurar na aba",()=>{
            if(root!=projectRoot||Current!=file)return;var old=Read();if(old==null){state.Text="Nenhuma cópia.";return;}
            var before=file.Editor.Text;var proposed=Decode(old.Content);
            var review=new Window{Owner=w,Title="Revisar restauração",Width=950,Height=620,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            var panel=new DockPanel{Margin=new Thickness(12)};var apply=new Button{Content="Restaurar na aba (não salvar)"};apply.Click+=(_,_)=>review.DialogResult=true;DockPanel.SetDock(apply,Dock.Bottom);panel.Children.Add(apply);panel.Children.Add(BuildChangePreview(before,proposed,false));review.Content=panel;
            if(review.ShowDialog()==true&&root==projectRoot&&Current==file&&file.Editor.Text==before){lastStagedBatch=null;file.Editor.Text=proposed;IdeStatus.Text="Checkpoint restaurado na aba. Revise e salve se desejar.";w.Close();}
        });
        Button("Excluir checkpoint",()=>{if(MessageBox.Show(w,"Excluir apenas a cópia protegida? O projeto não será alterado.","Nova Code",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;if(IO.File.Exists(path)){if(hasLink(dir)||(IO.File.GetAttributes(path)&IO.FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("Link bloqueado.");IO.File.Delete(path);}Refresh();});
        Refresh();w.ShowDialog();
    }
    private async void OpenCommandPanel(object sender,RoutedEventArgs e){
        if(working||root==null){IdeStatus.Text="Abra um projeto para executar comandos.";return;}
        var w=new Window{Owner=HostWindow,Title="Nova Code • comandos supervisionados",Width=540,Height=450,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var p=new StackPanel{Margin=new Thickness(18)};w.Content=p;
        p.Children.Add(new TextBlock{Text="Comandos predefinidos, sem shell livre. Resultados e código de saída aparecem no painel inferior. Build e testes podem executar código do projeto e exigem autorização.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)});
        int mode=0;
        void Choice(string title,int value){var b=new Button{Content=title};b.Click+=(_,_)=>{mode=value;w.DialogResult=true;};p.Children.Add(b);}
        Choice("Git • status",1);Choice("Git • histórico e diferenças",2);Choice(".NET • compilar projeto",3);Choice(".NET • executar testes",4);Choice("JavaScript • verificar sintaxe do arquivo salvo",5);
        if(w.ShowDialog()!=true)return;
        if(mode==1){GitStatus(sender,e);return;}if(mode==2){OpenGitReadTools(sender,e);return;}if(mode==4){RunTests(sender,e);return;}
        try{
            var pf=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            if(mode==3){var picker=new Microsoft.Win32.OpenFileDialog{InitialDirectory=root,Filter="Projeto .NET|*.csproj;*.sln"};if(picker.ShowDialog(HostWindow)!=true)return;var path=Resolve(IO.Path.GetRelativePath(root,picker.FileName));var exe=IO.Path.Combine(pf,"dotnet","dotnet.exe");if(!IO.File.Exists(exe)){IdeStatus.Text="SDK .NET não encontrado.";return;}await RunCommand(exe,new[]{"build",path,"--no-restore"},true);}
            if(mode==5){if(Current is not OpenFile file||file.Dirty||!IO.Path.GetExtension(file.Relative).Equals(".js",StringComparison.OrdinalIgnoreCase)){IdeStatus.Text="Abra e salve um arquivo .js primeiro.";return;}var exe=IO.Path.Combine(pf,"nodejs","node.exe");if(!IO.File.Exists(exe)){IdeStatus.Text="Node.js não encontrado.";return;}await RunCommand(exe,new[]{"--check",Resolve(file.Relative)},true);}
        }catch(Exception ex){IdeStatus.Text=ex.Message;}
    }
}
