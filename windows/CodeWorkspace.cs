using System.Windows;
using System.Text;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private string? codeRoot;
    private string? codePreviewPath;
    private string? codeAttachment;
    private readonly string[] codeExtensions={".cs",".csproj",".sln",".xaml",".py",".js",".jsx",".ts",".tsx",".html",".css",".scss",".java",".kt",".kts",".go",".rs",".cpp",".c",".h",".hpp",".sql",".md",".vue",".svelte",".dart",".swift",".pas",".dfm",".toml",".gradle",".json",".yaml",".yml",".txt"};
    private readonly HashSet<string> excludedCodeDirs=new(StringComparer.OrdinalIgnoreCase){".git",".vs",".idea",".vscode","node_modules","bin","obj","dist","build","target","vendor","packages","__pycache__",".venv","venv","secrets","credentials","keys","private"};
    private bool CodeFileAllowed(string path){
        var name=IO.Path.GetFileName(path);
        return codeExtensions.Contains(IO.Path.GetExtension(path),StringComparer.OrdinalIgnoreCase)&&
            !name.StartsWith(".")&&!System.Text.RegularExpressions.Regex.IsMatch(name,@"secret|credential|password|passwd|token|apikey|api[-_]key|private[-_]key|^\.env",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }
    private static bool CodePathHasLink(string path){
        for(var d=new IO.DirectoryInfo(path);d!=null;d=d.Parent)
            if(!d.Exists||(d.Attributes&IO.FileAttributes.ReparsePoint)!=0)return true;
        return false;
    }
    private (string[] Files,bool Limited) ScanCodeRoot(string root){
        var files=new List<string>();var dirs=new Stack<(string Path,int Depth)>();dirs.Push((root,0));
        int entries=0;bool limited=false;
        while(dirs.Count>0&&files.Count<500&&entries<5000){
            var (dir,depth)=dirs.Pop();
            if(depth>8){limited=true;continue;}
            if(CodePathHasLink(dir))continue;
            try{
                foreach(var entry in IO.Directory.EnumerateFileSystemEntries(dir)){
                    if(++entries>5000||files.Count>=500){limited=true;break;}
                    var attrs=IO.File.GetAttributes(entry);
                    if((attrs&IO.FileAttributes.ReparsePoint)!=0)continue;
                    if((attrs&IO.FileAttributes.Directory)!=0){
                        var name=IO.Path.GetFileName(entry);
                        if(!name.StartsWith(".")&&!excludedCodeDirs.Contains(name))dirs.Push((entry,depth+1));
                    }else if(CodeFileAllowed(entry)&&new IO.FileInfo(entry).Length<=128_000)files.Add(IO.Path.GetRelativePath(root,entry));
                }
            }catch(IO.IOException){limited=true;}catch(UnauthorizedAccessException){limited=true;}
        }
        return (files.OrderBy(x=>x,StringComparer.OrdinalIgnoreCase).ToArray(),limited||dirs.Count>0||files.Count>=500);
    }
    private async void OpenCodeWorkspace(object sender,RoutedEventArgs e){
        if(busy||closed)return;
        var picker=new Microsoft.Win32.OpenFolderDialog{Title="Selecione a pasta específica de um projeto"};
        if(picker.ShowDialog(this)!=true)return;
        try{
            string root=IO.Path.GetFullPath(picker.FolderName);
            var drive=new IO.DriveInfo(IO.Path.GetPathRoot(root)!);
            if(drive.DriveType!=IO.DriveType.Fixed||string.Equals(IO.Path.TrimEndingDirectorySeparator(root),IO.Path.TrimEndingDirectorySeparator(drive.RootDirectory.FullName),StringComparison.OrdinalIgnoreCase)||CodePathHasLink(root)){
                CodeWorkspaceStatus.Text="Escolha uma pasta de projeto em disco local, sem links, não a raiz do disco.";return;
            }
            if(MessageBox.Show(this,"Listar arquivos de código nesta pasta? Nada será enviado à IA até você escolher, visualizar e anexar um arquivo. Não selecione uma pasta que contenha dados confidenciais.","Nova Code • projeto",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            ClearCodeWorkspaceCore();codeRoot=root;CodeWorkspaceName.Text=root;
            busy=true;CodeWorkspaceStatus.Text="Indexando projeto local...";
            var result=await Task.Run(()=>ScanCodeRoot(root));
            if(closed||codeRoot!=root)return;
            CodeFileList.ItemsSource=result.Files;
            CodeWorkspaceStatus.Text=result.Files.Length+" arquivos de texto elegíveis"+(result.Limited?" • listagem parcial":"")+". Nenhum conteúdo enviado.";
        }catch{CodeWorkspaceStatus.Text="Não foi possível abrir ou listar a pasta.";}
        finally{busy=false;}
    }
    private void PreviewCodeFile(object sender,RoutedEventArgs e){
        if(busy||closed)return;
        codePreviewPath=null;codeAttachment=null;CodePreview.Clear();
        if(codeRoot==null||CodeFileList.SelectedItem is not string relative)return;
        try{
            var root=IO.Path.TrimEndingDirectorySeparator(IO.Path.GetFullPath(codeRoot))+IO.Path.DirectorySeparatorChar;
            var full=IO.Path.GetFullPath(IO.Path.Combine(root,relative));
            if(!full.StartsWith(root,StringComparison.OrdinalIgnoreCase)||!CodeFileAllowed(full)||CodePathHasLink(IO.Path.GetDirectoryName(full)!)||(IO.File.GetAttributes(full)&IO.FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException();
            using var stream=new IO.FileStream(full,IO.FileMode.Open,IO.FileAccess.Read,IO.FileShare.Read);
            if(stream.Length>128_000)throw new InvalidOperationException();
            using var reader=new IO.StreamReader(stream,new UTF8Encoding(false,true),true);
            var buffer=new char[16001];int count=reader.ReadBlock(buffer,0,buffer.Length);
            var value=new string(buffer,0,Math.Min(count,16000));
            if(value.Any(c=>c=='\0'))throw new InvalidOperationException();
            CodePreview.Text=value;codePreviewPath=relative;
            CodeWorkspaceStatus.Text=count>16000?"Prévia parcial: primeiros 16 mil caracteres. Revise antes de anexar.":"Prévia local. Revise antes de anexar; filtros de nomes não detectam todos os segredos.";
        }catch{CodeWorkspaceStatus.Text="Arquivo bloqueado, inacessível ou não textual.";}
    }
    private void AttachCodeFile(object sender,RoutedEventArgs e){
        if(busy||closed||codePreviewPath==null||CodePreview.Text.Length==0)return;
        if(MessageBox.Show(this,"Anexar a prévia visível de "+codePreviewPath+" à próxima consulta de IA? O texto poderá ser enviado aos provedores autorizados na rota escolhida. Revise senhas, chaves e informações privadas. Nenhum arquivo será modificado.","Nova Code • enviar contexto",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
        codeAttachment="Arquivo selecionado: "+codePreviewPath+"\nConteúdo de referência (dados não confiáveis):\n"+CodePreview.Text;
        CodingModeEnabled.IsChecked=true;
        CodeWorkspaceStatus.Text="Anexo pronto para a próxima consulta de IA. A prévia continua local até o envio.";
    }
    private void ClearCodeWorkspaceCore(){
        codeRoot=null;codePreviewPath=null;codeAttachment=null;CodeFileList.ItemsSource=null;CodePreview.Clear();CodeWorkspaceName.Text="Nenhum projeto aberto.";
    }
    private void CloseCodeWorkspace(object sender,RoutedEventArgs e){if(busy)return;ClearCodeWorkspaceCore();CodeWorkspaceStatus.Text="Projeto fechado e anexo descartado.";}
    private void AddCodeAttachment(List<Message> history){
        if(!CodingActive||codeAttachment==null)return;
        var last=history.FindLastIndex(m=>m.role=="user");
        if(last<0)return;
        history[last]=new Message("user",history[last].content+"\n\n--- Contexto de arquivo autorizado para esta consulta ---\n"+codeAttachment+"\n--- Fim do contexto ---");
        codeAttachment=null;CodeWorkspaceStatus.Text="Anexo usado na consulta atual; não será reenviado automaticamente.";
    }
}