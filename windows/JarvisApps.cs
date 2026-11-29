using System.Windows;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private static readonly Dictionary<string,string[]> AppAliases=new(StringComparer.OrdinalIgnoreCase){
        ["war thunder"]=new[]{"War Thunder","aces","aces64"},["roblox"]=new[]{"Roblox Player","Roblox","RobloxPlayerBeta"},
        ["gerenciador de tarefas"]=new[]{"Taskmgr","Task Manager","Gerenciador de Tarefas"},["bloco de notas"]=new[]{"notepad","Notepad","Bloco de notas"},
        ["paint"]=new[]{"mspaint","Paint"},["calculadora"]=new[]{"CalculatorApp","Calculator","Calculadora"},
        ["steam"]=new[]{"Steam"},["discord"]=new[]{"Discord"},["chrome"]=new[]{"chrome","Google Chrome"}
    };
    private static string AppLabel(string name)=>NormalizeWake(name).TrimEnd('.','!','?');
    private static bool SameApp(string name,string candidate){
        var a=AppLabel(name);var b=AppLabel(candidate);
        if(a==b)return true;
        return AppAliases.TryGetValue(a,out var aliases)&&aliases.Any(x=>AppLabel(x)==b);
    }
    private static string? FindStartShortcut(string name){
        foreach(var root in new[]{Environment.GetFolderPath(Environment.SpecialFolder.Programs),Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)}){
            if(!IO.Directory.Exists(root))continue;
            try{
                var options=new IO.EnumerationOptions{RecurseSubdirectories=true,MaxRecursionDepth=5,IgnoreInaccessible=true,AttributesToSkip=IO.FileAttributes.ReparsePoint};
                foreach(var path in IO.Directory.EnumerateFiles(root,"*.lnk",options).Take(4000)){
                    if(SameApp(name,IO.Path.GetFileNameWithoutExtension(path)))return path;
                }
            }catch{}
        }return null;
    }
    private static bool RegisteredProtocol(string name){try{using var k=Registry.ClassesRoot.OpenSubKey(name);return k?.GetValue("URL Protocol")!=null;}catch{return false;}}
    private string LaunchInstalledApp(string name){
        string? path=FindStartShortcut(name);
        if(path!=null){Process.Start(new ProcessStartInfo(path){UseShellExecute=true});return "Abertura solicitada pelo atalho instalado: "+name+".";}
        if(AppLabel(name)=="war thunder"&&RegisteredProtocol("steam")){
            Process.Start(new ProcessStartInfo("steam://rungameid/236390"){UseShellExecute=true});return "Solicitei a abertura de War Thunder pela Steam. A Steam pode pedir instalação.";
        }
        if(AppLabel(name)=="roblox"&&RegisteredProtocol("roblox")){
            Process.Start(new ProcessStartInfo("roblox://"){UseShellExecute=true});return "Solicitei a abertura do Roblox pelo protocolo instalado.";
        }
        return "Não encontrei um atalho instalado para "+name+". Use o menu Iniciar para verificar a instalação.";
    }
    private List<JarvisWindow> FindNamedWindows(string name){
        var found=new List<JarvisWindow>();
        foreach(var p in Process.GetProcesses()){using(p){try{
            if(p.Id==Environment.ProcessId||p.MainWindowHandle==IntPtr.Zero||!IsWindowVisible(p.MainWindowHandle))continue;
            if(SameApp(name,p.ProcessName))found.Add(new JarvisWindow(p.MainWindowHandle,p.Id,p.ProcessName+" ["+p.Id+"]"));
        }catch{}}}
        return found;
    }
    private string CloseNamedApp(string name){
        var found=FindNamedWindows(name);
        if(found.Count!=1)return found.Count==0?"Não encontrei uma janela aberta de "+name+".":"Há várias janelas correspondentes. Selecione a janela no painel JARVIS.";
        var target=found[0];
        if(!ValidateTarget(target,false)||!PostMessage(target.Handle,0x0010,IntPtr.Zero,IntPtr.Zero))return "O Windows não permitiu fechar a janela. Verifique se ela está executando como administrador.";
        return "Fechamento normal solicitado: "+target.Label+".";
    }
    private async Task<JarvisWindow> ResolveNotepad(CancellationToken token){
        var found=FindNamedWindows("bloco de notas");
        if(found.Count==1)return found[0];
        if(found.Count>1)throw new InvalidOperationException("Há várias janelas do Bloco de notas. Escolha uma no painel JARVIS.");
        Process.Start(new ProcessStartInfo(IO.Path.Combine(Environment.SystemDirectory,"notepad.exe")){UseShellExecute=true});
        for(int i=0;i<20;i++){await Task.Delay(250,token);found=FindNamedWindows("bloco de notas");if(found.Count==1)return found[0];if(found.Count>1)break;}
        throw new InvalidOperationException("Não consegui identificar uma janela única do Bloco de notas.");
    }
    private async Task<JarvisWindow> OpenNewNotepad(CancellationToken token){
        var existing=FindNamedWindows("bloco de notas").Select(x=>x.Handle).ToHashSet();
        Process.Start(new ProcessStartInfo(IO.Path.Combine(Environment.SystemDirectory,"notepad.exe")){UseShellExecute=true});
        for(int i=0;i<24;i++){
            await Task.Delay(250,token);
            var found=FindNamedWindows("bloco de notas").Where(x=>!existing.Contains(x.Handle)).ToList();
            if(found.Count==1)return found[0];
            if(found.Count>1)break;
        }
        throw new InvalidOperationException("Não consegui confirmar uma nova janela do Bloco de notas. Se o Windows abriu uma aba na janela existente, selecione o editor manualmente e use digitar texto.");
    }
    private bool EnsureWorkspace(){
        if(jarvisRoot!=null&&IO.Directory.Exists(jarvisRoot)&&!HasReparseAncestor(jarvisRoot))return true;
        ChooseJarvisFolder(this,new RoutedEventArgs());
        return jarvisRoot!=null&&IO.Directory.Exists(jarvisRoot)&&!HasReparseAncestor(jarvisRoot);
    }
}