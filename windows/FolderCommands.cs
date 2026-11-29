using System.Windows;
using System.Diagnostics;
using System.Text.RegularExpressions;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private string? lastCreatedFolder;
    private bool IsRecentCreatedFolder(string name)=>lastCreatedFolder!=null&&IO.Path.GetFileName(lastCreatedFolder).Equals(name,StringComparison.OrdinalIgnoreCase)&&IO.Directory.Exists(lastCreatedFolder)&&!HasReparseAncestor(lastCreatedFolder);
    private JarvisStep? ParseFolderCommand(string text){
        var m=Regex.Match(text,@"^(?:crie|criar|fa[çc]a)\s+(?:uma )?pasta(?:\s+(?:chamada|com nome))?\s+(.+)$",RegexOptions.IgnoreCase);
        if(m.Success){
            var name=m.Groups[1].Value.Trim();
            if(Regex.IsMatch(name,@"^(?:no disco\s+[A-Za-z]:?|na [aá]rea de trabalho|em documentos)$",RegexOptions.IgnoreCase))return new("folder_at","",Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
            var dest=Regex.Match(name,@"^(.*?)\s+(?:no disco\s+([A-Za-z]):?|na [aá]rea de trabalho|em documentos)$",RegexOptions.IgnoreCase);
            if(dest.Success){
                string root=dest.Groups[2].Success?dest.Groups[2].Value.ToUpperInvariant()+@":\":NormalizeWake(name).EndsWith("em documentos")?Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments):Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                return new("folder_at",dest.Groups[1].Value.Trim(),root);
            }
            return new("folder",name);
        }
        m=Regex.Match(text,@"^(?:abra|abrir)\s+(?:a )?pasta\s+(.+)$",RegexOptions.IgnoreCase);
        if(m.Success)return new("open_folder",m.Groups[1].Value.Trim());
        return null;
    }
    private static string SafeNewFolder(string root,string name){
        if(!IO.Directory.Exists(root)||HasReparseAncestor(root))throw new InvalidOperationException("Destino inexistente ou não permitido.");
        if(string.IsNullOrWhiteSpace(name)||name.Length>80||name.IndexOfAny(IO.Path.GetInvalidFileNameChars())>=0||name is "." or ".."||name.EndsWith('.')||name.EndsWith(' ')||Regex.IsMatch(name,@"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(?:\.|$)",RegexOptions.IgnoreCase))throw new InvalidOperationException("Informe um nome de pasta válido, sem barras ou caracteres especiais.");
        var full=IO.Path.GetFullPath(IO.Path.Combine(root,name));
        if(!Within(full,root)||full.Equals(root,StringComparison.OrdinalIgnoreCase)||HasReparseAncestor(full))throw new InvalidOperationException("Destino fora da pasta autorizada ou link simbólico.");
        foreach(var restricted in new[]{Environment.GetFolderPath(Environment.SpecialFolder.Windows),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)}){
            if(!string.IsNullOrEmpty(restricted)&&Within(full,restricted))throw new InvalidOperationException("Pasta de sistema não permitida.");
        }
        return full;
    }
    private string CreateConfirmedFolder(string root,string name){
        var path=SafeNewFolder(root,name);
        if(MessageBox.Show(this,"Criar esta pasta?\n"+path,"Nova • destino da pasta",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return "Criação cancelada.";
        if(!JarvisAllowed)throw new OperationCanceledException();
        path=SafeNewFolder(root,name);
        var existed=IO.Directory.Exists(path);
        IO.Directory.CreateDirectory(path);lastCreatedFolder=path;
        return (existed?"Pasta já existente: ":"Pasta criada: ")+path;
    }
    private string OpenConfirmedFolder(string name){
        var path=IsRecentCreatedFolder(name)?lastCreatedFolder!:SafeJarvisPath(name);
        if(!IO.Directory.Exists(path))return "Pasta não encontrada: "+path;
        Process.Start(new ProcessStartInfo(path){UseShellExecute=true});return "Pasta aberta: "+path;
    }
}